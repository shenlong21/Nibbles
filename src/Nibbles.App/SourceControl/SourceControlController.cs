using Avalonia.Controls;
using Nibbles.App.Editors;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>What the window does with the folder's repository: reads it, shows it in the Source Control view, the branch
/// button and the status bar, marks the explorer's files and an editor's gutter, opens diffs, and runs an operation with the
/// editors saved. It holds the controls it fills and asks the window for the rest through <see cref="ISourceControlHost"/>.</summary>
internal sealed class SourceControlController
{
    private readonly ISourceControlHost host;
    private readonly GitPanel panel;
    private readonly Button branchButton;
    private readonly TextBlock branchName;
    private readonly Button branchStatusPanel;
    private readonly TextBlock branchStatus;
    private readonly StatusItem changesStatus;
    private readonly MenuFlyout branches = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
    private string? folder;
    private bool reading;
    private bool readAgain;

    public SourceControlController(ISourceControlHost host, GitPanel panel, Button branchButton, TextBlock branchName,
        Button branchStatusPanel, TextBlock branchStatus, StatusItem changesStatus)
    {
        this.host = host;
        this.panel = panel;
        this.branchButton = branchButton;
        this.branchName = branchName;
        this.branchStatusPanel = branchStatusPanel;
        this.branchStatus = branchStatus;
        this.changesStatus = changesStatus;

        panel.DiffRequested += (change, staged) => OpenDiff(change, staged);
        panel.StashDiffRequested += OpenStashDiff;
        panel.Operate = OperateAsync;
        panel.Confirm = message => Dialogs.ConfirmAsync(host.Owner, "Git", message, "Delete");
        panel.Ask = (title, value) => Dialogs.AskAsync(host.Owner, title, value);
        branchButton.Click += (_, _) => ShowBranches();
        branchStatusPanel.Click += (_, _) => ShowBranches();
    }

    /// <summary>The folder's repository, or null where there is none.</summary>
    public Git? Repository { get; private set; }

    /// <summary>What the repository holds now, or null where there is none.</summary>
    public GitStatus? Status { get; private set; }

    public IReadOnlyList<GitStash> Stashes { get; private set; } = [];

    /// <summary>Each changed file's status letter by its full path, which the explorer marks its files by.</summary>
    public Dictionary<string, char> Decorations { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads the repository again; a request made meanwhile is honoured once this one ends.</summary>
    public async void Read()
    {
        if (reading)
        {
            readAgain = true;
            return;
        }
        reading = true;
        do
        {
            readAgain = false;
            string at = host.Folder;
            try
            {
                Git? repository = Repository is not null && folder == at ? Repository : await Git.OpenAsync(at);
                GitStatus? status = repository is null ? null : await repository.StatusAsync();
                IReadOnlyList<GitStash> stashes = repository is null ? [] : await repository.StashesAsync();
                if (at != host.Folder)
                {
                    readAgain = true;
                    continue;
                }
                (Repository, folder, Status, Stashes) = (repository, at, status, stashes);
            }
            catch (GitException failed)
            {
                (Repository, Status, Stashes) = (null, null, []);
                host.Say($"Git: {failed.Message}");
            }
            Show();
            await ReadDiffsAndMarksAsync();
        }
        while (readAgain);
        reading = false;
    }

    /// <summary>Marks an editor's gutter with what changed in its file.</summary>
    public async Task ReadMarksAsync(EditorTab tab)
    {
        try
        {
            tab.Mark(Repository is null ? [] : await Repository.MarksAsync(tab.Path));
        }
        catch (GitException)
        {
            // A file outside the repository.
            tab.Mark([]);
        }
    }

    /// <summary>Runs a Git operation with the editors saved, and returns why it failed, or null.</summary>
    public async Task<string?> OperateAsync(Func<Git, Task> operation, bool changesFiles)
    {
        if (Repository is null)
        {
            return "There is no repository.";
        }
        host.SaveAll();
        if (changesFiles && host.HasUnsavedEdits)
        {
            return "Save or discard the edits Nibbles could not save first.";
        }
        string? failed = null;
        try
        {
            await operation(Repository);
        }
        catch (GitException problem)
        {
            failed = problem.Message;
        }
        host.Refresh();
        return failed;
    }

    /// <summary>Runs a Git operation and says in a dialog why it failed, if it did.</summary>
    public async void Run(Func<Git, Task> operation, bool changesFiles) => Report(await OperateAsync(operation, changesFiles));

    /// <summary>The menu of branches, under the branch button: switch to one, track a remote's, or make a new one.</summary>
    public async void ShowBranches()
    {
        if (await FillBranchesAsync())
        {
            branches.ShowAt(branchButton);
        }
    }

    private void Show()
    {
        panel.Update(Repository, Status, Stashes);
        branchButton.IsVisible = Status is not null;
        branchName.Text = Status?.Branch;
        branchStatusPanel.IsVisible = Status is not null;
        branchStatus.Text = Status is null ? string.Empty
            : Status.Branch + (Status.Upstream is null ? string.Empty : $"  ↓{Status.Behind} ↑{Status.Ahead}");
        int changed = Status is null ? 0 : Status.Staged.Concat(Status.Unstaged).Select(change => change.Path).Distinct().Count();
        changesStatus.Text = changed > 0 ? changed == 1 ? "1 change" : $"{changed} changes" : string.Empty;

        Decorations.Clear();
        if (Repository is not null && Status is not null)
        {
            // What is not yet staged says more about a file than what is, so it is written last.
            foreach (GitChange change in Status.Staged.Concat(Status.Unstaged))
            {
                Decorations[Path.GetFullPath(Path.Combine(Repository.Root, change.Path))] = change.Letter;
            }
        }
        host.Redecorate();
    }

    private async Task ReadDiffsAndMarksAsync()
    {
        foreach (DiffTab tab in host.OpenTabs.OfType<DiffTab>().ToList())
        {
            await ReadDiffAsync(tab);
        }
        if (host.ActiveEditor is { } editor)
        {
            await ReadMarksAsync(editor);
        }
    }

    private async void OpenDiff(GitChange change, bool staged)
    {
        if (Repository is null)
        {
            return;
        }
        host.SaveAll();
        string path = Path.GetFullPath(Path.Combine(Repository.Root, change.Path));
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.Path == path && open.Staged == staged)
            ?? Opened(new DiffTab(path, change, staged, host.FontSize));
        host.Show(tab);
        await ReadDiffAsync(tab);
    }

    private async void OpenStashDiff(GitStash stash, GitChange change)
    {
        if (Repository is null)
        {
            return;
        }
        string path = Path.GetFullPath(Path.Combine(Repository.Root, change.Path));
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.Stash?.Commit == stash.Commit && open.Change.Path == change.Path)
            ?? Opened(new DiffTab(path, change, staged: false, host.FontSize, stash));
        host.Show(tab);
        await ReadDiffAsync(tab);
    }

    private DiffTab Opened(DiffTab tab)
    {
        tab.OpenFileRequested += host.OpenFileAt;
        return tab;
    }

    private async Task ReadDiffAsync(DiffTab tab)
    {
        if (Repository is not null && tab.Stash is { } stash)
        {
            // A stash does not change: what it holds of the file is read as it was saved.
            try
            {
                tab.Show(await Repository.StashDiffAsync(stash, tab.Change), "No text to compare: a binary or empty file.");
            }
            catch (Exception failed) when (failed is GitException or IOException)
            {
                tab.Show([], failed.Message);
            }
            return;
        }
        if (Repository is null || Status is null)
        {
            return;
        }
        // The change as it is now: staging moves it, and a new file stops being untracked.
        GitChange? now = (tab.Staged ? Status.Staged : Status.Unstaged).FirstOrDefault(c => c.Path == tab.Change.Path);
        try
        {
            tab.Show(now is null ? [] : await Repository.DiffAsync(now, tab.Staged),
                now is null ? "No changes left here." : "No text to compare: a binary or empty file, or a change of name or mode alone.");
        }
        catch (Exception failed) when (failed is GitException or IOException or UnauthorizedAccessException)
        {
            tab.Show([], failed.Message);
        }
    }

    private async Task<bool> FillBranchesAsync()
    {
        if (Repository is null)
        {
            return false;
        }
        IReadOnlyList<string> local, remote;
        try
        {
            (local, remote) = await Repository.BranchesAsync();
        }
        catch (GitException failed)
        {
            host.Say($"Git: {failed.Message}");
            return false;
        }
        branches.Items.Clear();
        MenuItem create = new() { Header = "New branch…" };
        create.Click += async (_, _) =>
        {
            string? name = await Dialogs.AskAsync(host.Owner, "New Branch", string.Empty);
            if (!string.IsNullOrEmpty(name))
            {
                Run(repository => repository.CreateBranchAsync(name), false);
            }
        };
        branches.Items.Add(create);
        branches.Items.Add(new Separator());
        foreach (string branch in local)
        {
            // A header's underscore would otherwise mark an access key and vanish.
            MenuItem item = new() { Header = new TextBlock { Text = branch == Status?.Branch ? $"✓ {branch}" : branch } };
            item.Click += (_, _) => Run(repository => repository.SwitchAsync(branch), true);
            branches.Items.Add(item);
        }
        if (remote.Count > 0)
        {
            branches.Items.Add(new Separator());
        }
        foreach (string branch in remote)
        {
            MenuItem item = new() { Header = new TextBlock { Text = branch } };
            item.Click += (_, _) => Run(repository => repository.TrackAsync(branch), true);
            branches.Items.Add(item);
        }
        return true;
    }

    private async void Report(string? failed)
    {
        if (failed is not null)
        {
            await Dialogs.TellAsync(host.Owner, "Git", failed);
        }
    }
}
