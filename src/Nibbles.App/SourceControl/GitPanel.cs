using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Nibbles.App.FolderTrust;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>The source control view, as Passenger's Commit window: two tabs, Changes (<see cref="ChangesPage"/>) and Stashes
/// (<see cref="StashesPage"/>), each with its buttons beside the tabs, and what the last operation said over them. Pull, Push,
/// Fetch and Stash are its items in the window's Options menu (<see cref="OptionItems"/>). It runs one operation at a time and
/// raises what the window does for it.</summary>
internal sealed class GitPanel : PanelView
{
    private readonly PanelNotice report = new();
    private readonly Button stop;
    private readonly Button again;

    /// <summary>What the bar and the empty state are made of: the operation under way (null when it is not to be said), what the
    /// last one came to, and why the repository could not be read.</summary>
    private string? working;
    private bool canStop;
    private (string Words, string Brush)? told;
    private string? unread;
    private bool offerRetry;
    private readonly PanelTabs tabs = new();
    private readonly ToggleButton changesTab;
    private readonly ToggleButton stashesTab;
    private readonly ChangesPage changes;
    private readonly StashesPage stashes;
    private readonly EmptyState none = new();
    private readonly Border top;
    private readonly Button refresh = ToolButtons.Of(IconKeys.Rerun, "Refresh");
    private readonly Border said;

    public GitPanel()
    {
        changes = new ChangesPage(this);
        stashes = new StashesPage(this);
        changesTab = tabs.Add("Changes");
        stashesTab = tabs.Add("Stashes");
        tabs.Open(changesTab);
        DockPanel.SetDock(changes.Tools, Dock.Right);
        DockPanel.SetDock(stashes.Tools, Dock.Right);
        top = AddBar(new DockPanel { Children = { changes.Tools, stashes.Tools, tabs } });
        stop = Buttons.Of(GitWords.Stop, () => StopRequested?.Invoke());
        again = Buttons.Link(GitWords.TryAgain, () => RetryRequested?.Invoke());
        said = AddBar(report);
        said.IsVisible = false;
        Children.Add(new Panel { Children = { changes, stashes, none } });

        tabs.Chosen += _ => ShowTab();
        refresh.Click += (_, _) => Refresh();
        Update(null, null, []);
    }

    /// <summary>The button for the header above this panel: what it does is for both tabs, which have no room for it each.</summary>
    public Control Actions => refresh;

    /// <summary>Raised to open a change's diff, with whether it is the staged side.</summary>
    public event Action<GitChange, bool>? DiffRequested;

    /// <summary>Raised to open what a stash holds of one file.</summary>
    public event Action<GitStash, GitChange>? StashDiffRequested;

    /// <summary>Raised to open a changed file itself, by its path from the repository's root.</summary>
    public event Action<GitChange>? OpenRequested;

    /// <summary>Raised to copy a changed file's full path.</summary>
    public event Action<GitChange>? CopyPathRequested;

    /// <summary>Raised to show a changed file in the computer's file manager.</summary>
    public event Action<GitChange>? ShowRequested;

    /// <summary>Raised just before changes are discarded.</summary>
    public event Action<IReadOnlyList<GitChange>>? Discarding;

    /// <summary>Raised when <see cref="ByFolder"/> or <see cref="SignOff"/> is changed here, to be remembered.</summary>
    public event Action? ChoicesChanged;

    /// <summary>Raised by the bar's Stop.</summary>
    public event Action? StopRequested;

    /// <summary>Raised by Try Again, offered where the repository could not be read.</summary>
    public event Action? RetryRequested;

    /// <summary>Raised by the button shown while no folder is open.</summary>
    public event Action? OpenFolderRequested;

    /// <summary>Raised by Trust Folder…, offered where the repository waits for trust.</summary>
    public event Action? TrustRequested;

    /// <summary>Set while the folder's repository waits for trust: then the panel says so.</summary>
    public GitWaits? Waiting
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Say();
            }
        }
    }

    /// <summary>Whether no folder is open: then the panel says so, whatever it was last told of a repository.</summary>
    public bool NoFolder
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                ShowTab();
                Say();
            }
        }
    }

    /// <summary>Set by the window: runs a Git operation, saving and refreshing around it.</summary>
    public Func<GitJob, Task<GitDone>> Operate { get; set; } = _ => Task.FromResult(new GitDone(false));

    /// <summary>Set by the window: asks before something that cannot be taken back (what is asked, and the button that
    /// does it).</summary>
    public Func<string, string, IReadOnlyList<string>?, Task<bool>> Confirm { get; set; } = (_, _, _) => Task.FromResult(false);

    /// <summary>Set by the window: asks for a line of text (a title and what it starts as); null when cancelled.</summary>
    public Func<string, string, Task<string?>> Ask { get; set; } = (_, _) => Task.FromResult<string?>(null);

    /// <summary>Whether the changed files are listed under their folders.</summary>
    public bool ByFolder
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                changes.Show();
                ChoicesChanged?.Invoke();
            }
        }
    }

    /// <summary>Whether a commit is signed off with the committer's name.</summary>
    public bool SignOff
    {
        get => changes.SignOff;
        set => changes.SignOff = value;
    }

    internal Git? Repository { get; private set; }

    internal GitStatus? Status { get; private set; }

    internal IReadOnlyList<GitStash> Saved { get; private set; } = [];

    internal bool Busy { get; private set; }

    /// <summary>The folder what is shown is of: what was told of another's job goes as it changes.</summary>
    public string? ShownFor
    {
        get;
        set
        {
            if (!Paths.Same(field, value))
            {
                field = value;
                Told(null);
            }
        }
    }

    public void Update(Git? repository, GitStatus? now, IReadOnlyList<GitStash> saved)
    {
        bool same = Repository?.Root == repository?.Root && Status is { } was && now is not null
            && was.Staged.SequenceEqual(now.Staged) && was.Unstaged.SequenceEqual(now.Unstaged)
            && was.Branch == now.Branch && Saved.SequenceEqual(saved);
        bool moved = Repository?.Root != repository?.Root;
        // A repository that went with its trust leaves why its job was stopped.
        bool lost = repository is null && Repository is { TrustEnded: true };
        Repository = repository;
        Status = now;
        Saved = saved;
        if (moved)
        {
            if (!lost)
            {
                told = null;
            }
            changes.Forget();
            stashes.Forget();
        }
        if (!same)
        {
            PanelTabs.Title(stashesTab, saved.Count == 0 ? "Stashes" : $"Stashes {saved.Count}");
            changes.Show();
            stashes.Show();
            ShowTab();
        }
        Enable();
        Say();
    }

    private void ShowTab()
    {
        bool repository = Status is not null && !NoFolder;
        bool first = tabs.Choice == 0;
        top.IsVisible = repository;
        none.IsVisible = !repository;
        refresh.IsVisible = repository;
        changes.IsVisible = changes.Tools.IsVisible = repository && first;
        stashes.IsVisible = stashes.Tools.IsVisible = repository && !first;
    }

    internal static TextBlock Letter(GitChange change) => new()
    {
        Text = change.Letter.ToString(),
        Foreground = GitLook.Of(change.Letter),
        Classes = { StyleClasses.Strong },
        MinWidth = Sizes.Icon,
        TextAlignment = TextAlignment.Right,
    };

    /// <summary>The folder a change's file is in, as the computer writes it; null at the repository's top.</summary>
    internal static string? Folder(GitChange change) => change.Path.LastIndexOf('/') is > 0 and var slash
        ? change.Path[..slash].Replace('/', System.IO.Path.DirectorySeparatorChar)
        : null;

    /// <summary>A list of a page, which scrolls by itself.</summary>
    internal static void Fit(ListBox list)
    {
        list.Background = Brushes.Transparent;
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
    }

    internal void ShowDiff(GitChange change, bool staged) => DiffRequested?.Invoke(change, staged);

    internal void ShowStashDiff(GitStash stash, GitChange change) => StashDiffRequested?.Invoke(stash, change);

    internal void OpenFile(GitChange change) => OpenRequested?.Invoke(change);

    internal void CopyPath(GitChange change) => CopyPathRequested?.Invoke(change);

    internal void Reveal(GitChange change) => ShowRequested?.Invoke(change);

    internal void Chose() => ChoicesChanged?.Invoke();

    /// <summary>Commits then pushes where the Changes tab can commit; where it cannot (no message, nothing ticked) puts the keys
    /// in the message.</summary>
    internal void CommitAndPush() => changes.CommitAndPush();

    /// <summary>Throws away what is not staged in these files, once the person agrees, told what cannot be taken back.</summary>
    internal async void Discard(IReadOnlyList<GitChange> files)
    {
        int added = files.Count(change => change.Letter == 'U');
        string name = files.Count == 1 ? files[0].Path : $"{files.Count} files";
        string asked = added == files.Count
            ? Trash.Keeps ? $"Move {name} to the Recycle Bin?" : $"Delete {name}? This cannot be undone."
            : $"Discard the changes in {name}? This cannot be undone."
                + (added == 0 ? string.Empty : Trash.Keeps ? " New files go to the Recycle Bin." : " New files are deleted.");
        if (await Confirm(asked, added == files.Count ? "Delete" : "Discard",
            files.Count == 1 ? null : [.. files.Select(change => change.Path)]))
        {
            Discarding?.Invoke(files);
            await Run(GitJob.Briefly("Discarding…", repository => repository.DiscardAsync(files), changesFiles: true));
        }
    }

    /// <summary>Puts every change away under a name that is asked for.</summary>
    internal async void Stash()
    {
        string? text = await Ask("Stash changes", string.Empty);
        if (text is not null)
        {
            await Run(GitJob.Stash(text.Trim()));
        }
    }

    internal bool HasChanges => Status is { } status && status.Staged.Count + status.Unstaged.Count > 0;

    internal async void Do(GitJob job) => await Run(job);

    internal void Refresh() => Do(GitJob.Of("Refreshing…", _ => Task.CompletedTask));

    /// <summary>Runs an operation, keeping what it says on failure in view.</summary>
    internal async Task<GitDone> Run(GitJob job)
    {
        GitDone done = await Operate(job);
        if (done.Failed is { } failed)
        {
            Fail(failed);
        }
        return done;
    }

    internal void Fail(string message)
    {
        told = (message, BrushKeys.DiagnosticError);
        Say();
    }

    /// <summary>Says what came of the last operation, where that is no failure; null takes it away.</summary>
    internal void Told(string? words)
    {
        told = words is null ? null : (words, BrushKeys.Text);
        Say();
    }

    /// <summary>The operation under way, or null when there is none; a quiet one is not said.</summary>
    internal void Working(string? words, bool quiet, bool stoppable)
    {
        Busy = words is not null;
        working = quiet ? null : words;
        canStop = stoppable;
        Enable();
        Say();
    }

    /// <summary>Why the repository could not be read, or null once it has been.</summary>
    internal void Unread(string? words, bool offerRetry)
    {
        unread = words;
        this.offerRetry = offerRetry;
        Say();
    }

    /// <summary>The report bar, and the empty state while nothing has been read.</summary>
    private void Say()
    {
        if (NoFolder)
        {
            none.Offer(NoFolderWords.Said, NoFolderWords.OpenFolder, () => OpenFolderRequested?.Invoke());
        }
        else if (Status is null && Waiting is { Installed: true } locked)
        {
            none.Offer(locked.Why, FolderTrustWords.Ask, () => TrustRequested?.Invoke());
        }
        else if (Status is null && Waiting is { } missing)
        {
            none.Say(missing.Why);
        }
        else if (Status is not null || unread is null)
        {
            none.Say("This folder is not in a Git repository.");
        }
        else if (offerRetry)
        {
            none.Say(unread, GitWords.TryAgain, () => RetryRequested?.Invoke());
        }
        else
        {
            none.Working(unread);
        }

        if (Busy)
        {
            report.Show(working, BrushKeys.Text, canStop ? stop : null);
        }
        else if (Status is not null && unread is not null)
        {
            report.Show(told is { } before && before.Words != unread ? $"{before.Words}\n\n{unread}" : unread,
                told?.Brush ?? BrushKeys.Text, offerRetry ? again : null);
        }
        else
        {
            report.Show(told?.Words, told?.Brush ?? BrushKeys.Text);
        }
        said.IsVisible = report.IsVisible && !NoFolder;
    }

    private void Enable()
    {
        refresh.IsEnabled = !Busy;
        changes.Enable();
        stashes.Enable();
    }

    /// <summary>The window's own items in its Options menu, what the tabs leave: Pull, Push and Fetch, and a stash of the
    /// changes. None while there is no repository.</summary>
    public IReadOnlyList<Control?> OptionItems()
    {
        if (Status is not { } status || NoFolder)
        {
            return [];
        }
        return
        [
            ListMenus.Item(status.Behind > 0 ? $"Pull  ({status.Behind} behind)" : "Pull",
                () => Do(GitJob.Pull), enabled: !Busy),
            ListMenus.Item(status.Ahead > 0 ? $"Push  ({status.Ahead} ahead)" : "Push",
                () => Do(GitJob.Push(Status!)), enabled: !Busy),
            ListMenus.Item("Fetch", () => Do(GitJob.Fetch), enabled: !Busy),
            null,
            ListMenus.Item("Stash Changes…", Stash, enabled: !Busy && HasChanges),
        ];
    }
}
