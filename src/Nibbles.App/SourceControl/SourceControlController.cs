using Nibbles.App.History;
using Nibbles.App.Preferences;
using System.Globalization;
using Nibbles.Core.History;
using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Core.Programs;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Editor;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Nibbles.Core.Trust;
using Nibbles.App.FolderTrust;
using Passenger.Core;

namespace Nibbles.App.SourceControl;

/// <summary>What the window does with the folder's repository: reads it, shows it in the Source Control view, the branch
/// button and the status bar, marks the explorer's files and an editor's gutter, opens diffs, and runs an operation with the
/// editors saved. It holds the controls it fills and asks the window for the rest through <see cref="ISourceControlHost"/>.</summary>
internal sealed class SourceControlController
{
    /// <summary>The local branches the drop-down lists before anything is typed.</summary>
    private const int MostBranches = 10;

    private readonly ISourceControlHost host;
    private readonly Settings settings;
    private readonly GitPanel panel;
    private readonly Button branchButton;
    private readonly TextBlock branchName;
    private readonly StatusItem branchStatus;
    private readonly StatusItem changesStatus;
    private string? folder;

    /// <summary>The folder found to hold a repository that waits for trust, and what is said of it.</summary>
    private (string Folder, GitWaits Waits)? waiting;

    private bool reading;
    private bool readAgain;

    /// <summary>The one operation under way, and what stops it; null while there is none.</summary>
    private GitJob? running;
    private CancellationTokenSource? stopping;

    /// <summary>Why the repository could not be read, while what is shown is older than what is asked for.</summary>
    private string? unread;

    /// <summary>Set once the window has closed: what ends after that has nothing to show and nobody to ask.</summary>
    private bool closed;

    public SourceControlController(ISourceControlHost host, GitPanel panel, Button branchButton, TextBlock branchName,
        StatusItem branchStatus, StatusItem changesStatus, Settings settings)
    {
        this.host = host;
        this.settings = settings;
        this.panel = panel;
        this.branchButton = branchButton;
        this.branchName = branchName;
        this.branchStatus = branchStatus;
        this.changesStatus = changesStatus;

        panel.ByFolder = settings.GitByFolder;
        panel.SignOff = settings.SignOff;
        panel.ChoicesChanged += () =>
        {
            settings.Change(Declared.GitByFolder, panel.ByFolder);
            settings.Change(Declared.SignOff, panel.SignOff);
        };
        panel.DiffRequested += (change, staged) => OpenDiff(change, staged);
        panel.StashDiffRequested += OpenStashDiff;
        panel.Operate = OperateAsync;
        panel.StopRequested += Stop;
        panel.RetryRequested += Retry;
        panel.TrustRequested += () => UnawaitedWork.Observe(host.AskTrustAsync());
        host.Owner.Closed += (_, _) => closed = true;
        panel.Confirm = (message, button, files) => Dialogs.ConfirmAsync(host.Owner, "Git", message, button, files);
        panel.OpenRequested += change => host.OpenFile(FullPath(change));
        panel.CopyPathRequested += change => host.CopyText(FullPath(change));
        panel.ShowRequested += change => host.ShowInFileManager(FullPath(change));
        panel.Discarding += changes =>
        {
            foreach (GitChange change in changes.Where(change => change.Letter != 'D'))
            {
                host.KeepFile(FullPath(change), VersionKind.Discarded);
            }
        };
        panel.Ask = (title, value) => Dialogs.AskAsync(host.Owner, title, value);
        branchButton.Click += (_, _) => ShowBranches();
    }

    /// <summary>The folder's repository, or null where there is none.</summary>
    public Git? Repository { get; private set; }

    /// <summary>Set while the open folder holds a repository that Git may not be run for; null otherwise.</summary>
    public GitWaits? Waiting => waiting is { } held && held.Folder == host.Folder ? held.Waits : null;

    /// <summary>What the repository holds now, or null where there is none.</summary>
    public GitStatus? Status { get; private set; }

    public IReadOnlyList<GitStash> Stashes { get; private set; } = [];

    /// <summary>How long Git may take, and where it is looked for; a test gives its own, and the repository is then opened
    /// again by the next read.</summary>
    internal GitLimits Limits
    {
        get;
        set
        {
            field = value;
            folder = null;
        }
    } = GitLimits.Default;

    /// <summary>Why the repository could not be read in time, or null: with it, no repository does not mean there is none.</summary>
    public string? Unread => unread;

    /// <summary>The job under way, one instance for each run, with the repository it works on; null while there is
    /// none.</summary>
    internal GitJob? Working => running;

    /// <summary>Whether <see cref="Stop"/> would end something.</summary>
    public bool CanStop => running is { CanStop: true } && stopping is { IsCancellationRequested: false };

    /// <summary>Whether a read of the repository (its status, then the open diffs and marks) is under way.</summary>
    public bool Reading => reading;

    /// <summary>Each changed file's status letter by its full path, which the explorer marks its files by.</summary>
    public Dictionary<string, char> Decorations { get; } = new(Paths.Comparer);

    /// <summary>Reads the repository again; a request made meanwhile is honoured once this one ends. One that Git is too
    /// slow for leaves what was last read, and says so.</summary>
    public async void Read()
    {
        if (closed)
        {
            return;
        }
        if (reading)
        {
            readAgain = true;
            return;
        }
        reading = true;
        do
        {
            readAgain = false;
            string? at = host.Folder;
            Git? repository = null;
            (string Folder, GitWaits Waits)? waits = null;
            try
            {
                // With no folder Git is not started, and what is shown is cleared.
                // One whose trust has gone is let go: the folder is asked about again.
                repository = at is not null && Repository is { TrustEnded: false } && folder == at ? Repository : null;
                if (at is not null && repository is null)
                {
                    (TrustGrant? grant, bool? installed) = await LookAsync(at);
                    waits = installed is { } git ? (at, new GitWaits(git)) : null;
                    repository = grant is null ? null : await Git.OpenAsync(grant, Limits);
                }
                GitStatus? status = repository is null ? null : await repository.StatusAsync();
                IReadOnlyList<GitStash> stashes = repository is null ? [] : await repository.StashesAsync();
                if (at != host.Folder)
                {
                    readAgain = true;
                    continue;
                }
                (Repository, folder, Status, Stashes, unread, waiting) = (repository, at, status, stashes, null, waits);
            }
            catch (GitEndedException ended) when (ended.TrustTaken)
            {
                // What was read under that trust goes: the next turn finds what there is without it.
                (Repository, folder, Status, Stashes, unread, waiting) = (null, null, null, [], null, null);
                readAgain = true;
                continue;
            }
            catch (GitEndedException ended)
            {
                if (closed)
                {
                    break;
                }
                if (at != host.Folder)
                {
                    readAgain = true;
                    continue;
                }
                // Another folder's repository is not left on show under this one.
                if (folder != at)
                {
                    (Repository, folder, Status, Stashes) = (repository, at, null, []);
                }
                else
                {
                    Repository ??= repository;
                }
                (unread, waiting) = (ended.Message, null);
                // The diffs and the marks stay as they were: each would only be waited for in turn.
                Show();
                continue;
            }
            catch (GitException failed)
            {
                // Not that there is none, which would offer to make one inside it.
                (Repository, Status, Stashes, unread, waiting) = (null, null, [], at == host.Folder ? failed.Message : null, null);
                host.Say($"Git: {failed.Message}");
            }
            if (closed)
            {
                break;
            }
            Show();
            await ReadDiffsAndMarksAsync();
        }
        while (readAgain && !closed);
        reading = false;
    }

    /// <summary>Leave to run Git for a folder, null where it is not trusted, and for one that is not and holds a repository
    /// whether there is a Git to run. The disk is read off the window's thread.</summary>
    private Task<(TrustGrant? Grant, bool? Installed)> LookAsync(string at)
    {
        TrustedFolders trust = host.Trust;
        GitLimits limits = Limits;
        return Task.Run(() =>
        {
            TrustLook look = trust.Look(at);
            bool? installed = look is { Grant: null, Place.Top: { } top } ? Git.IsInstalled(at, top, limits) : null;
            return (look.Grant, installed);
        });
    }

    /// <summary>Reads again after a read that was ended, saying that it is reading until that ends.</summary>
    public void Retry()
    {
        panel.Unread(GitWords.Reading, offerRetry: false);
        host.Refresh();
    }

    /// <summary>Shows what can be done with the change on a line (from zero) of an editor's file.</summary>
    public async void ShowChange(EditorTab tab, int line)
    {
        if (await ChangeOnAsync(tab, line) is var (hunk, text))
        {
            ChangeCard.Show(tab.Editor, hunk, () => Discard(tab, hunk, text), () => OpenDiff(new GitChange(Repository!.Relative(tab.Path), 'M'), staged: false));
        }
    }

    /// <summary>Puts back the staged lines of the change at the caret of the tab in front: an editor's or a diff's.</summary>
    public async void DiscardAtCaret()
    {
        if (host.ActiveEditor is { } tab)
        {
            if (await ChangeOnAsync(tab, tab.Editor.CaretPosition.Line) is var (hunk, text))
            {
                Discard(tab, hunk, text);
            }
        }
        else if (host.ActiveDiff is { } diff && diff.DiscardAtCaret())
        {
            Read();
        }
    }

    /// <summary>The change on a line and the text it is in, the file saved first so that Git compares what is shown.</summary>
    private async Task<(ChangeHunk Hunk, string Text)?> ChangeOnAsync(EditorTab tab, int line)
    {
        tab.Save();
        if (Repository is null || tab.IsDirty)
        {
            return null;
        }
        try
        {
            string text = tab.Editor.Text;
            FileDiff diff = await Repository.FileDiffAsync(tab.Path);
            // Found among the changes that are marked: Git may tell a line put in among others like it by another of them.
            IReadOnlyList<ChangeHunk> hunks = tab.FollowsStaged && StagedText.From(text, diff) is { } staged
                ? await Task.Run(() => EditorTab.Hunks(staged, text))
                : diff.Hunks;
            return ChangeHunk.At(hunks, line + 1) is { } hunk ? (hunk, text) : null;
        }
        catch (GitEndedException ended)
        {
            host.Say($"Git: {ended.Message}");
            return null;
        }
        catch (GitException)
        {
            return null;
        }
    }

    /// <summary>Puts a change's staged lines back where it is, which is known only in the text it was found in.</summary>
    private async void Discard(EditorTab tab, ChangeHunk hunk, string text)
    {
        if (tab.Editor.Text != text)
        {
            host.Say("The text was edited meanwhile, so the change was not discarded. Try again.");
            return;
        }
        if (tab.Discard(hunk))
        {
            await ReadMarksAsync(tab);
            Read();
        }
    }

    /// <summary>Marks an editor's gutter with what changed in its file, from here on at each edit: Git is asked what is
    /// staged, which the editor then compares its text with.</summary>
    public async Task ReadMarksAsync(EditorTab tab)
    {
        if (Repository is null)
        {
            tab.Mark([]);
            return;
        }
        if (tab.IsDirty && tab.FollowsStaged)
        {
            // Edits still to be saved are marked as they are made, and their save has this read again.
            return;
        }
        string? saved = tab.SavedText;
        try
        {
            FileDiff diff = await Repository.FileDiffAsync(tab.Path);
            if (saved is not null && StagedText.From(saved, diff) is { } staged)
            {
                tab.MarkAgainst(staged);
            }
            else if (!tab.FollowsStaged || tab.SavedText == saved)
            {
                // Not so where the text was edited or saved meanwhile: that save has this read again.
                tab.Mark(diff.Hunks);
            }
        }
        catch (GitEndedException)
        {
            // The marks stay as they were.
        }
        catch (GitException)
        {
            // A file outside the repository.
            tab.Mark([]);
        }
    }

    /// <summary>Runs a Git operation with the editors saved. Only one runs at a time: a second is refused, saying which is
    /// running. A stop of the person's own is told here; any other failure is left to the caller to say.</summary>
    public async Task<GitDone> OperateAsync(GitJob job)
    {
        if (closed)
        {
            return new GitDone(false);
        }
        if (running is not null)
        {
            host.Say(GitWords.Busy(running.Words, CanStop));
            return new GitDone(false);
        }
        if ((job.For ?? Repository) is not { } repository)
        {
            return new GitDone(false, Failed: "There is no repository.");
        }
        host.SaveAll();
        if (job.ChangesFiles && host.HasUnsavedEdits)
        {
            return new GitDone(false, Failed: "Save or discard the edits Nibbles could not save first.");
        }
        using CancellationTokenSource stop = new();
        (running, stopping) = (job with { For = repository }, stop);
        panel.Told(null);
        ShowWork();
        GitException? problem = null;
        try
        {
            await job.Run(repository, stop.Token);
        }
        catch (GitException failed)
        {
            problem = failed;
        }
        finally
        {
            (running, stopping) = (null, null);
            ShowWork();
        }
        bool stopped = stop.IsCancellationRequested;
        if (closed)
        {
            return new GitDone(problem is null, stopped);
        }
        host.Refresh();
        if (problem is null)
        {
            return new GitDone(true, stopped);
        }
        if (problem is not GitEndedException ended)
        {
            return new GitDone(false, stopped, problem.Message);
        }
        if (ended.Committed)
        {
            // It did its work: only what comes after a commit was cut short.
            panel.Told(ended.Message);
            host.Say(ended.Message.Split('\n')[0]);
            if (ended.Why != ChildEnd.Cancelled || ended.Locks.Count > 0)
            {
                Report(ended.Message);
            }
            return new GitDone(true, Stopped: true);
        }
        string words = job.Sends && ended.Ran ? $"{ended.Message}\n\n{GitWords.MayHaveReached}" : ended.Message;
        // Trust taken back is no Stop of the person's: it is told as a failure is.
        if (ended.Why != ChildEnd.Cancelled || ended.TrustTaken)
        {
            return new GitDone(false, stopped && !ended.TrustTaken, words);
        }
        // Their own stop is no fault to be told in a dialog, unless it has left something for them to see to.
        panel.Told(words);
        string first = ended.Message.Split('\n')[0];
        host.Say(job.Sends ? $"{first} {GitWords.MayHaveReached}" : first);
        if (ended.Locks.Count > 0)
        {
            Report(words);
        }
        return new GitDone(false, Stopped: true);
    }

    /// <summary>Ends the fetch, pull, push or commit under way.</summary>
    public void Stop()
    {
        if (CanStop)
        {
            stopping!.Cancel();
            ShowWork();
        }
    }

    private void ShowWork()
    {
        if (closed)
        {
            return;
        }
        string? words = running is null ? null : stopping!.IsCancellationRequested ? GitWords.Stopping : running.Words;
        panel.Working(words, running is { Quiet: true }, CanStop);
        host.ShowGitWork(running is { CanStop: true } ? words : null, CanStop);
    }

    /// <summary>Runs a Git operation and says in a dialog why it failed, if it did.</summary>
    public async void Run(GitJob job) => Report((await OperateAsync(job)).Failed);

    /// <summary>The branch button's drop-down: the repository's commands, then its branches, narrowed by typing; where there
    /// is no repository, the offer to make one.</summary>
    public async void ShowBranches()
    {
        if (Repository is null && unread is not null)
        {
            host.Drop(branchButton, "Version Control", "Version control", [new Choice(unread, GitWords.TryAgain, Retry)]);
            return;
        }
        if (Repository is null)
        {
            if (host.Folder is not { } at)
            {
                host.Say(ShellWords.CannotRun("Branches", NoFolderWords.Why));
                return;
            }
            if (Waiting is { } waits)
            {
                if (waits.Installed)
                {
                    host.Drop(branchButton, "Version Control", "Version control",
                        [new Choice(FolderTrustWords.Ask, at, Later(() => UnawaitedWork.Observe(host.AskTrustAsync())))]);
                }
                else
                {
                    host.Say(waits.Why);
                }
                return;
            }
            host.Drop(branchButton, "Version Control", "Version control", [new Choice("Create Git Repository", at, CreateRepository)]);
            return;
        }
        IReadOnlyList<string> local, remote;
        try
        {
            (local, remote) = await Repository.BranchesAsync();
        }
        catch (GitEndedException ended)
        {
            // Said in the list itself, under the commands that need no branch.
            host.Drop(branchButton, "Branches", "Search branches and commands",
                [.. host.GitCommands, new Choice(ended.Message, GitWords.TryAgain, Later(ShowBranches)) { Apart = true }]);
            return;
        }
        catch (GitException failed)
        {
            host.Say($"Git: {failed.Message}");
            return;
        }
        host.Drop(branchButton, "Branches", "Search branches and commands", [.. host.GitCommands, .. Branches(local, remote)]);
    }

    /// <summary>The branches to choose from: the one checked out and the newest of the others, then a row for each remote.
    /// The rest are found by typing.</summary>
    private IEnumerable<Choice> Branches(IReadOnlyList<string> local, IReadOnlyList<string> remote)
    {
        string? current = Status?.Branch;
        List<string> ordered = [.. local.OrderByDescending(branch => branch == current)];
        for (int i = 0; i < ordered.Count; i++)
        {
            string branch = ordered[i];
            yield return new Choice(branch, branch == current ? "current" : "local", Later(() => ShowBranch(branch, remote: false)))
            {
                Apart = i == 0,
                Hidden = i >= MostBranches,
            };
        }
        bool first = true;
        foreach (IGrouping<string, string> group in remote.GroupBy(branch => branch.Split('/')[0]))
        {
            string name = group.Key;
            List<string> theirs = [.. group];
            yield return new Choice(name, theirs.Count == 1 ? "1 remote branch ›" : $"{theirs.Count} remote branches ›",
                Later(() => host.Drop(branchButton, $"Branches of {name}", "Search branches",
                    [.. theirs.Select(branch => new Choice(branch, string.Empty, Later(() => ShowBranch(branch, remote: true))))])))
            {
                Apart = first,
            };
            first = false;
        }
        foreach (string branch in remote)
        {
            yield return new Choice(branch, "remote", Later(() => ShowBranch(branch, remote: true))) { Hidden = true };
        }
    }

    /// <summary>What can be done with one branch: choosing a branch asks, so a stray click does not switch.</summary>
    private void ShowBranch(string branch, bool remote)
    {
        string? current = Status?.Branch;
        List<Choice> acts = [];
        if (branch != current)
        {
            acts.Add(new Choice("Switch to it", string.Empty,
                () => Run(GitJob.Of("Switching…", repository => remote ? repository.TrackAsync(branch) : repository.SwitchAsync(branch), changesFiles: true))));
            acts.Add(new Choice($"Merge into {current}", string.Empty, () => Run(GitJob.Of("Merging…", repository => repository.MergeAsync(branch), changesFiles: true))));
        }
        acts.Add(new Choice("New branch from it…", string.Empty, () => NewBranch(branch)));
        if (!remote && branch != current)
        {
            acts.Add(new Choice("Delete…", string.Empty, () => Delete(branch)) { Apart = true });
        }
        host.Drop(branchButton, branch, "Search actions", acts);
    }

    public async void NewBranch(string? from = null)
    {
        string? name = await Dialogs.AskAsync(host.Owner, from is null ? "New Branch" : $"New Branch from {from}", string.Empty);
        if (!string.IsNullOrEmpty(name))
        {
            Run(GitJob.Of("Creating the branch…", repository => repository.CreateBranchAsync(name, from), from is not null));
        }
    }

    private async void Delete(string branch)
    {
        bool lose = false;
        try
        {
            lose = Repository is not null && !await Repository.IsMergedAsync(branch);
        }
        catch (GitException failed)
        {
            Report(failed.Message);
            return;
        }
        string asked = lose
            ? $"{branch} has commits that are not in {Status?.Branch}. Delete it and lose them?"
            : $"Delete the branch {branch}?";
        if (await Dialogs.ConfirmAsync(host.Owner, "Delete Branch", asked, "Delete"))
        {
            Run(GitJob.Of("Deleting the branch…", repository => repository.DeleteBranchAsync(branch, lose)));
        }
    }

    /// <summary>Asks for a repository's address and a folder, clones it there, and offers to open it.</summary>
    public async void Clone()
    {
        string? open = host.Folder;
        string beside = open is null ? host.Standing : Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(open)) ?? open;
        if (await Dialogs.ShowAsync<string>(new CloneDialog(beside, host.Trust, host.AskTrustForAsync) { OpenFolder = open }, host.Owner) is { } cloned)
        {
            host.OpenFolder(cloned);
        }
    }

    private async void CreateRepository()
    {
        if (host.Folder is not { } at)
        {
            return;
        }
        (TrustGrant? grant, _) = await LookAsync(at);
        if (grant is null && host.Folder == at && await host.AskTrustAsync())
        {
            (grant, _) = await LookAsync(at);
        }
        // Put off or refused, or the window has gone elsewhere meanwhile.
        if (grant is null || closed || host.Folder != at)
        {
            return;
        }
        try
        {
            await Git.InitAsync(grant, Limits);
        }
        catch (GitException failed)
        {
            Report(failed.Message);
        }
        host.Refresh();
    }

    /// <summary>A choice that opens the drop-down again, once this one has gone.</summary>
    private static Action Later(Action show) => () => Dispatcher.UIThread.Post(show);

    /// <summary>The status bar's changes: a pencil with their count, the words in the tip; nothing while there are none.</summary>
    private void ShowChanges(int changed)
    {
        changesStatus.Show(changed > 0 ? [new StatusMark(IconKeys.Edit, BrushKeys.Muted, changed.ToString(CultureInfo.CurrentCulture))] : []);
        if (changed > 0)
        {
            changesStatus.Tip = $"{Plurals.Of(changed, "change", "changes")}: show them in Source Control";
        }
    }

    private void Show()
    {
        panel.Waiting = Waiting;
        panel.ShownFor = host.Folder;
        panel.Update(Repository, Status, Stashes);
        panel.Unread(unread, offerRetry: true);
        branchName.Text = Status?.Branch ?? "Version control";
        branchStatus.Text = Status is null ? string.Empty
            : Status.Branch + (Status.Upstream is null ? string.Empty : $"  ↓{Status.Behind} ↑{Status.Ahead}");
        int changed = Status is null ? 0 : Status.Staged.Concat(Status.Unstaged).Select(change => change.Path).Distinct().Count();
        ShowChanges(changed);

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
        foreach (DiffTab tab in host.OpenTabs.OfType<DiffTab>().Where(tab => tab.Version is null && tab.Compared is null).ToList())
        {
            await ReadDiffAsync(tab);
        }
        if (host.ActiveEditor is { } editor)
        {
            await ReadMarksAsync(editor);
        }
    }

    /// <summary>Whether a path is one the repository's <c>.gitignore</c> could name: inside it, and not its top.</summary>
    public bool CanIgnore(string path) => Repository is not null && !Paths.Same(path, Repository.Root)
        && FileCopies.Inside(path, Repository.Root);

    /// <summary>Adds a file or folder to the repository's <c>.gitignore</c>.</summary>
    public void Ignore(string path)
    {
        if (CanIgnore(path))
        {
            string relative = Path.GetRelativePath(Repository!.Root, path).Replace(Path.DirectorySeparatorChar, '/');
            string rule = Directory.Exists(path) ? relative + "/" : relative;
            Run(GitJob.Ignore([new GitChange(rule, 'U')], changesFiles: true));
        }
    }

    /// <summary>Where a change's file is, by the repository's root.</summary>
    private string FullPath(GitChange change) => Path.GetFullPath(Path.Combine(Repository!.Root, change.Path));

    private async void OpenDiff(GitChange change, bool staged)
    {
        if (Repository is null)
        {
            return;
        }
        host.SaveAll();
        string path = Path.GetFullPath(Path.Combine(Repository.Root, change.Path));
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.IsCurrent && open.Path == path && open.Staged == staged)
            ?? Opened(new DiffTab(path, change, staged, host.Look));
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
            ?? Opened(new DiffTab(path, change, staged: false, host.Look, stash));
        host.Show(tab);
        await ReadDiffAsync(tab);
    }

    /// <summary>Opens what a commit changed in a file.</summary>
    public async void OpenCommit(GitCommit commit)
    {
        if (Repository is null)
        {
            return;
        }
        string path = Path.GetFullPath(Path.Combine(Repository.Root, commit.Change.Path));
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.Commit?.Hash == commit.Hash && open.Change.Path == commit.Change.Path)
            ?? Opened(new DiffTab(path, commit.Change, staged: false, host.Look, commit: commit));
        host.Show(tab);
        await ReadDiffAsync(tab);
    }

    /// <summary>Compares two files in a diff tab, the first as it was and the second as it is now. A file open in an editor is
    /// taken as the editor holds it, edits not yet saved included. A file that cannot be read as text is said so in the
    /// status bar.</summary>
    public void CompareFiles(string left, string right)
    {
        string before, after;
        try
        {
            before = TextOf(left);
            after = TextOf(right);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            host.Say($"Cannot compare: {failed.Message}");
            return;
        }
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.Compared is { } was && Paths.Same(was, left) && Paths.Same(open.Path, right))
            ?? Opened(new DiffTab(left, right, host.Look));
        host.Show(tab);
        tab.Show(VersionDiff.Of(before, after), "The two files are the same.");
    }

    private string TextOf(string path) => host.OpenTabs.OfType<EditorTab>().FirstOrDefault(tab => !tab.IsUntitled && Paths.Same(tab.Path, path))?.Editor.Text
        ?? TextFile.Load(path).Text;

    /// <summary>Commits what the Changes tab would, then pushes, for the Commit and Push command; where it cannot commit yet
    /// (no message, nothing ticked) the Git view is shown with the keys in the message instead.</summary>
    public void CommitAndPush()
    {
        if (running is not null)
        {
            host.Say(GitWords.Busy(running.Words, CanStop));
        }
        host.ShowGitView();
        panel.CommitAndPush();
    }

    /// <summary>Shows the panel's choices and the open diffs' view (Local History's too) as the settings hold them now,
    /// whoever changed them. A diff told what it already shows does nothing and says nothing, so this cannot go round.</summary>
    public void FollowSettings()
    {
        panel.ByFolder = settings.GitByFolder;
        panel.SignOff = settings.SignOff;
        foreach (DiffTab tab in host.OpenTabs.OfType<DiffTab>())
        {
            tab.SideBySide = settings.DiffSideBySide;
        }
    }

    private DiffTab Opened(DiffTab tab)
    {
        tab.OpenFileRequested += host.OpenFileAt;
        tab.SideBySide = settings.DiffSideBySide;
        tab.SideBySideChosen += side =>
        {
            settings.Change(Declared.DiffSideBySide, side);
        };
        tab.Written += (before, after) =>
        {
            host.Keep(tab.Path, before, VersionKind.Opened);
            host.Keep(tab.Path, after, VersionKind.Saved);
        };
        return tab;
    }

    private async Task ReadDiffAsync(DiffTab tab)
    {
        if (Repository is not null && tab.Commit is { } commit)
        {
            try
            {
                tab.Show(await Repository.CommitDiffAsync(commit), "No text to compare: a binary or empty file, or a change of name alone.");
            }
            catch (GitEndedException ended)
            {
                tab.Fail(ended.Message);
            }
            catch (Exception failed) when (failed is GitException or IOException)
            {
                tab.Show([], failed.Message);
            }
            return;
        }
        if (Repository is not null && tab.Stash is { } stash)
        {
            // A stash does not change: what it holds of the file is read as it was saved.
            try
            {
                tab.Show(await Repository.StashDiffAsync(stash, tab.Change), "No text to compare: a binary or empty file.");
            }
            catch (GitEndedException ended)
            {
                tab.Fail(ended.Message);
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
        catch (GitEndedException ended)
        {
            tab.Fail(ended.Message);
        }
        catch (Exception failed) when (failed is GitException or IOException or UnauthorizedAccessException)
        {
            tab.Show([], failed.Message);
        }
    }

    private async void Report(string? failed)
    {
        if (failed is not null)
        {
            await Dialogs.TellAsync(host.Owner, "Git", failed);
        }
    }
}
