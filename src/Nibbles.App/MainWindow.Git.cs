using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>What the window does with the folder's repository.</summary>
internal sealed partial class MainWindow
{
    private readonly Dictionary<string, char> decorations = new(StringComparer.OrdinalIgnoreCase);
    private Git? git;
    private GitStatus? gitStatus;
    private IReadOnlyList<GitStash> gitStashes = [];
    private bool readingGit;
    private bool readGitAgain;

    private void StartGit()
    {
        GitChanges.DiffRequested += (change, staged) => OpenDiff(change, staged);
        GitChanges.StashDiffRequested += OpenStashDiff;
        GitChanges.PaneChanged += ShowPanelHeader;
        PanelActions.Content = GitChanges.Actions;
        GitChanges.Operate = OperateAsync;
        GitChanges.Confirm = message => Dialogs.ConfirmAsync(this, "Git", message, "Delete");
        MenuFlyout branches = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
        // Read before the menu shows: one filled as it opens stays empty.
        BranchButton.Click += async (_, _) =>
        {
            if (await FillBranchesAsync(branches))
            {
                branches.ShowAt(BranchButton);
            }
        };
    }

    /// <summary>Reads the repository again; a request made meanwhile is honoured once this one ends.</summary>
    private async void ReadGit()
    {
        if (readingGit)
        {
            readGitAgain = true;
            return;
        }
        readingGit = true;
        do
        {
            readGitAgain = false;
            string folder = root.Path;
            try
            {
                Git? repository = git is not null && gitFolder == folder ? git : await Git.OpenAsync(folder);
                GitStatus? status = repository is null ? null : await repository.StatusAsync();
                IReadOnlyList<GitStash> stashes = repository is null ? [] : await repository.StashesAsync();
                if (folder != root.Path)
                {
                    readGitAgain = true;
                    continue;
                }
                (git, gitFolder, gitStatus, gitStashes) = (repository, folder, status, stashes);
            }
            catch (GitException failed)
            {
                (git, gitStatus, gitStashes) = (null, null, []);
                PathStatus.Text = $"Git: {failed.Message}";
            }
            ShowGit();
            await ReadDiffsAndMarksAsync();
        }
        while (readGitAgain);
        readingGit = false;
    }

    private string? gitFolder;

    private void ShowGit()
    {
        GitChanges.Update(git, gitStatus, gitStashes);
        ShowPanelHeader();
        BranchButton.IsVisible = gitStatus is not null;
        BranchName.Text = gitStatus?.Branch;
        BranchStatusPanel.IsVisible = gitStatus is not null;
        BranchStatus.Text = gitStatus is null ? string.Empty
            : gitStatus.Branch + (gitStatus.Upstream is null ? string.Empty : $"  ↓{gitStatus.Behind} ↑{gitStatus.Ahead}");
        int changed = gitStatus is null ? 0 : gitStatus.Staged.Concat(gitStatus.Unstaged).Select(change => change.Path).Distinct().Count();
        ChangesStatus.Text = changed > 0 ? changed == 1 ? "1 change" : $"{changed} changes" : string.Empty;

        decorations.Clear();
        if (git is not null && gitStatus is not null)
        {
            // What is not yet staged says more about a file than what is, so it is written last.
            foreach (GitChange change in gitStatus.Staged.Concat(gitStatus.Unstaged))
            {
                decorations[Path.GetFullPath(Path.Combine(git.Root, change.Path))] = change.Letter;
            }
        }
        root.Decorate();
    }

    private async Task ReadDiffsAndMarksAsync()
    {
        foreach (DiffTab tab in tabs.OfType<DiffTab>().ToList())
        {
            await ReadDiffAsync(tab);
        }
        if (Active is { } editor)
        {
            await ReadMarksAsync(editor);
        }
    }

    private async Task ReadMarksAsync(EditorTab tab)
    {
        try
        {
            tab.Mark(git is null ? [] : await git.MarksAsync(tab.Path));
        }
        catch (GitException)
        {
            // A file outside the repository.
            tab.Mark([]);
        }
    }

    /// <summary>Opens a file in an editor tab, on a line.</summary>
    private void OpenFileAt(string path, int line)
    {
        OpenFile(path);
        if (Active is { } tab && string.Equals(tab.Path, path, StringComparison.OrdinalIgnoreCase))
        {
            tab.Go(line, 1, 0);
        }
    }

    private async void OpenDiff(GitChange change, bool staged)
    {
        if (git is null)
        {
            return;
        }
        SaveAll();
        string path = Path.GetFullPath(Path.Combine(git.Root, change.Path));
        DiffTab? tab = tabs.OfType<DiffTab>().FirstOrDefault(open => open.Path == path && open.Staged == staged);
        if (tab is null)
        {
            tab = new DiffTab(path, change, staged, settings.FontSize);
            tab.OpenFileRequested += OpenFileAt;
            tabs.Add(tab);
        }
        Tabs.SelectedItem = tab;
        await ReadDiffAsync(tab);
    }

    /// <summary>The Git view's header: the dropdown that chooses changes or stashes, and the buttons that go with the choice.</summary>
    private void ShowPanelHeader()
    {
        bool gitView = sideButton == GitStrip;
        PanelSwitch.Content = GitChanges.Switcher;
        PanelSwitch.IsVisible = gitView && GitChanges.Switcher.IsVisible;
        PanelTitle.IsVisible = !PanelSwitch.IsVisible;
    }

    private async void OpenStashDiff(GitStash stash, GitChange change)
    {
        if (git is null)
        {
            return;
        }
        string path = Path.GetFullPath(Path.Combine(git.Root, change.Path));
        DiffTab? tab = tabs.OfType<DiffTab>().FirstOrDefault(open => open.Stash?.Commit == stash.Commit && open.Change.Path == change.Path);
        if (tab is null)
        {
            tab = new DiffTab(path, change, staged: false, settings.FontSize, stash);
            tab.OpenFileRequested += OpenFileAt;
            tabs.Add(tab);
        }
        Tabs.SelectedItem = tab;
        await ReadDiffAsync(tab);
    }

    private async Task ReadDiffAsync(DiffTab tab)
    {
        if (git is not null && tab.Stash is { } stash)
        {
            // A stash does not change: what it holds of the file is read as it was saved.
            try
            {
                tab.Show(await git.StashDiffAsync(stash, tab.Change), "No text to compare: a binary or empty file.");
            }
            catch (Exception failed) when (failed is GitException or IOException)
            {
                tab.Show([], failed.Message);
            }
            return;
        }
        if (git is null || gitStatus is null)
        {
            return;
        }
        // The change as it is now: staging moves it, and a new file stops being untracked.
        GitChange? now = (tab.Staged ? gitStatus.Staged : gitStatus.Unstaged).FirstOrDefault(c => c.Path == tab.Change.Path);
        try
        {
            tab.Show(now is null ? [] : await git.DiffAsync(now, tab.Staged),
                now is null ? "No changes left here." : "No text to compare: a binary or empty file, or a change of name or mode alone.");
        }
        catch (Exception failed) when (failed is GitException or IOException or UnauthorizedAccessException)
        {
            tab.Show([], failed.Message);
        }
    }

    /// <summary>Runs a Git operation with the editors saved, and returns why it failed, or null.</summary>
    private async Task<string?> OperateAsync(Func<Git, Task> operation, bool changesFiles)
    {
        if (git is null)
        {
            return "There is no repository.";
        }
        SaveAll();
        if (changesFiles && tabs.OfType<EditorTab>().Any(tab => tab.Dirty))
        {
            return "Save or discard the edits Nibbles could not save first.";
        }
        string? failed = null;
        try
        {
            await operation(git);
        }
        catch (GitException problem)
        {
            failed = problem.Message;
        }
        Refresh();
        return failed;
    }

    private async Task<bool> FillBranchesAsync(MenuFlyout menu)
    {
        if (git is null)
        {
            return false;
        }
        IReadOnlyList<string> local, remote;
        try
        {
            (local, remote) = await git.BranchesAsync();
        }
        catch (GitException failed)
        {
            PathStatus.Text = $"Git: {failed.Message}";
            return false;
        }
        menu.Items.Clear();
        MenuItem create = new() { Header = "New branch…" };
        create.Click += async (_, _) =>
        {
            string? name = await Dialogs.AskAsync(this, "New Branch", string.Empty);
            if (!string.IsNullOrEmpty(name))
            {
                Report(await OperateAsync(repository => repository.CreateBranchAsync(name), false));
            }
        };
        menu.Items.Add(create);
        menu.Items.Add(new Separator());
        foreach (string branch in local)
        {
            // A header's underscore would otherwise mark an access key and vanish.
            MenuItem item = new() { Header = new TextBlock { Text = branch == gitStatus?.Branch ? $"✓ {branch}" : branch } };
            item.Click += async (_, _) => Report(await OperateAsync(repository => repository.SwitchAsync(branch), true));
            menu.Items.Add(item);
        }
        if (remote.Count > 0)
        {
            menu.Items.Add(new Separator());
        }
        foreach (string branch in remote)
        {
            MenuItem item = new() { Header = new TextBlock { Text = branch } };
            item.Click += async (_, _) => Report(await OperateAsync(repository => repository.TrackAsync(branch), true));
            menu.Items.Add(item);
        }
        return true;
    }

    private async void Report(string? failed)
    {
        if (failed is not null)
        {
            await Dialogs.TellAsync(this, "Git", failed);
        }
    }
}
