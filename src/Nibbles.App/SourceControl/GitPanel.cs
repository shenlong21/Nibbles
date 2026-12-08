using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>The source control view, as Passenger's Commit window: two tabs, Changes (<see cref="ChangesPage"/>) and Stashes
/// (<see cref="StashesPage"/>), each with its buttons beside the tabs, and what the last operation said over them. The menu of
/// Pull, Push, Fetch and Stash is <see cref="Actions"/>, for the header above. It runs one operation at a time and raises what
/// the window does for it.</summary>
internal sealed class GitPanel : PanelView
{
    /// <summary>The menu's dots, turned to lie along the row.</summary>
    private const double AlongAngle = 90;

    private readonly Button more = ToolButtons.Of(IconKeys.More, "More actions");
    private readonly SelectableTextBlock report = new() { TextWrapping = TextWrapping.Wrap, Classes = { StyleClasses.Caption } };
    private readonly PanelTabs tabs = new();
    private readonly ToggleButton changesTab;
    private readonly ToggleButton stashesTab;
    private readonly ChangesPage changes;
    private readonly StashesPage stashes;
    private readonly EmptyState none = new();
    private readonly Border top;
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
        said = AddBar(report);
        said.IsVisible = false;
        none.Say("This folder is not in a Git repository.");
        Children.Add(new Panel { Children = { changes, stashes, none } });

        tabs.Chosen += _ => ShowTab();
        more.Click += (_, _) => ShowMore();
        if (more.Content is PathIcon dots)
        {
            dots.RenderTransform = new RotateTransform(AlongAngle);
        }
        Update(null, null, []);
    }

    /// <summary>The menu of Pull, Push, Fetch and Stash, for the header above this panel.</summary>
    public Control Actions => more;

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

    /// <summary>Set by the window: runs a Git operation, saving and refreshing around it.</summary>
    public Func<Func<Git, Task>, bool, Task<string?>> Operate { get; set; } = (_, _) => Task.FromResult<string?>(null);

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

    public void Update(Git? repository, GitStatus? now, IReadOnlyList<GitStash> saved)
    {
        bool same = Repository?.Root == repository?.Root && Status is { } was && now is not null
            && was.Staged.SequenceEqual(now.Staged) && was.Unstaged.SequenceEqual(now.Unstaged)
            && was.Branch == now.Branch && Saved.SequenceEqual(saved);
        bool moved = Repository?.Root != repository?.Root;
        Repository = repository;
        Status = now;
        Saved = saved;
        if (moved)
        {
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
    }

    private void ShowTab()
    {
        bool repository = Status is not null;
        bool first = tabs.Choice == 0;
        top.IsVisible = repository;
        more.IsVisible = repository;
        none.IsVisible = !repository;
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
            await Run(null, repository => repository.DiscardAsync(files), changesFiles: true);
        }
    }

    /// <summary>Puts every change away under a name that is asked for.</summary>
    internal async void Stash()
    {
        string? text = await Ask("Stash changes", string.Empty);
        if (text is not null)
        {
            await Run("Stashing…", repository => repository.StashAsync(text.Trim()), changesFiles: true);
        }
    }

    internal bool HasChanges => Status is { } status && status.Staged.Count + status.Unstaged.Count > 0;

    internal async void Do(string? doing, Func<Git, Task> operation, bool changesFiles = false) =>
        await Run(doing, operation, changesFiles);

    internal void Refresh() => Do("Refreshing…", _ => Task.CompletedTask);

    /// <summary>One operation at a time, with what it says on failure kept in view.</summary>
    internal async Task<bool> Run(string? doing, Func<Git, Task> operation, bool changesFiles)
    {
        if (Busy)
        {
            return false;
        }
        Busy = true;
        Say(doing, BrushKeys.Text);
        Enable();
        string? failed = await Operate(operation, changesFiles);
        Busy = false;
        Say(failed, BrushKeys.DiagnosticError);
        Enable();
        return failed is null;
    }

    internal void Fail(string message) => Say(message, BrushKeys.DiagnosticError);

    private void Say(string? words, string brush)
    {
        report.Text = words;
        report.Foreground = Theming.Brush(this, brush);
        said.IsVisible = words is not null;
    }

    private void Enable()
    {
        more.IsEnabled = !Busy;
        changes.Enable();
        stashes.Enable();
    }

    /// <summary>The menu of what the tabs leave: Pull, Push and Fetch, and a stash of the changes.</summary>
    private void ShowMore()
    {
        if (Status is not { } status)
        {
            return;
        }
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
        menu.Items.Add(ListMenus.Item(status.Behind > 0 ? $"Pull  ({status.Behind} behind)" : "Pull",
            () => Do("Pulling…", repository => repository.PullAsync(), changesFiles: true), enabled: !Busy));
        menu.Items.Add(ListMenus.Item(status.Ahead > 0 ? $"Push  ({status.Ahead} ahead)" : "Push",
            () => Do("Pushing…", repository => repository.PushAsync(Status!)), enabled: !Busy));
        menu.Items.Add(ListMenus.Item("Fetch", () => Do("Fetching…", repository => repository.FetchAsync()), enabled: !Busy));
        menu.Items.Add(new Separator());
        menu.Items.Add(ListMenus.Item("Stash Changes…", Stash, enabled: !Busy && HasChanges));
        menu.ShowAt(more);
    }
}
