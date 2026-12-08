using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>The source control view, ordered as VS Code's is and drawn as every side window is: the message and the Commit
/// button at the top, then the staged changes, the changes and the stashes, each a section that folds, with its count in a
/// round badge. A file's row is its icon, its name, its folder set back and its status letter; the button that stages it
/// shows under the pointer. What the header
/// above it holds (Commit, Refresh and the menu of Pull, Push, Fetch and Stash) is <see cref="Actions"/>.</summary>
internal sealed class GitPanel : PanelView
{
    /// <summary>The menu's dots, turned to lie along the row.</summary>
    private const double AlongAngle = 90;

    private const string StagedSection = "staged";
    private const string ChangesSection = "changes";
    private const string StashesSection = "stashes";

    private readonly TextBox message = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = Sizes.Control,
        MaxHeight = Sizes.TextAreaMost,
    };

    private readonly Button commit = Buttons.Primary(string.Empty);

    private readonly Button commitAction = ToolButtons.Of(IconKeys.Check, "Commit");
    private readonly Button refresh = ToolButtons.Of(IconKeys.Rerun, "Refresh");
    private readonly Button more = ToolButtons.Of(IconKeys.More, "More actions");
    private readonly SelectableTextBlock report = new() { TextWrapping = TextWrapping.Wrap, Classes = { StyleClasses.Caption }, IsVisible = false };
    private readonly StackPanel lists = new();
    private readonly Border top;
    private readonly HashSet<string> open = [];
    private readonly HashSet<string> folded = [];
    private readonly Dictionary<string, IReadOnlyList<GitChange>> held = [];
    private IReadOnlyList<GitStash> stashes = [];
    private Git? git;
    private GitStatus? status;
    private bool busy;

    /// <summary>Commit, Refresh and the menu of the rest, for the header above this panel.</summary>
    public Control Actions { get; }

    public GitPanel()
    {
        Actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, Children = { commitAction, refresh, more } };
        commit.HorizontalAlignment = HorizontalAlignment.Stretch;
        commit.HorizontalContentAlignment = HorizontalAlignment.Center;
        commit.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Small,
            Children =
            {
                new PathIcon { Data = FileLook.Icon(IconKeys.Check), Width = Sizes.IconSmall, Height = Sizes.IconSmall },
                new TextBlock { Text = "Commit", VerticalAlignment = VerticalAlignment.Center },
            },
        };

        StackPanel form = new() { Spacing = Gaps.Small, Children = { report, message, commit } };
        top = AddBar(form);
        form.Margin = new Thickness(Insets.Filter.Left, Gaps.Hair, Insets.Filter.Right, Gaps.Normal);
        Children.Add(new ScrollViewer { Content = lists });

        message.TextChanged += (_, _) => Enable();
        message.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Control)
            {
                e.Handled = true;
                Commit();
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        commit.Click += (_, _) => Commit();
        commitAction.Click += (_, _) => Commit();
        refresh.Click += (_, _) => Do("Refreshing…", _ => Task.CompletedTask);
        more.Click += (_, _) => ShowMore();
        if (more.Content is StackPanel { Children: [PathIcon dots, ..] })
        {
            dots.RenderTransform = new RotateTransform(AlongAngle);
        }
        Update(null, null, []);
    }

    /// <summary>Raised to open a change's diff, with whether it is the staged side.</summary>
    public event Action<GitChange, bool>? DiffRequested;

    /// <summary>Raised to open what a stash holds of one file.</summary>
    public event Action<GitStash, GitChange>? StashDiffRequested;

    /// <summary>Set by the window: runs a Git operation, saving and refreshing around it.</summary>
    public Func<Func<Git, Task>, bool, Task<string?>> Operate { get; set; } = (_, _) => Task.FromResult<string?>(null);

    /// <summary>Set by the window: asks before something that cannot be taken back (what is asked, and the button that
    /// does it).</summary>
    public Func<string, string, IReadOnlyList<string>?, Task<bool>> Confirm { get; set; } = (_, _, _) => Task.FromResult(false);

    /// <summary>Set by the window: asks for a line of text (a title and what it starts as); null when cancelled.</summary>
    public Func<string, string, Task<string?>> Ask { get; set; } = (_, _) => Task.FromResult<string?>(null);

    /// <summary>Raised to open a changed file itself, by its path from the repository's root.</summary>
    public event Action<GitChange>? OpenRequested;

    /// <summary>Raised to copy a changed file's full path.</summary>
    public event Action<GitChange>? CopyPathRequested;

    /// <summary>Raised to show a changed file in the computer's file manager.</summary>
    public event Action<GitChange>? ShowRequested;

    /// <summary>Raised just before changes are discarded.</summary>
    public event Action<IReadOnlyList<GitChange>>? Discarding;

    public void Update(Git? repository, GitStatus? now, IReadOnlyList<GitStash> saved)
    {
        bool same = git?.Root == repository?.Root && status is not null && now is not null
            && status.Staged.SequenceEqual(now.Staged) && status.Unstaged.SequenceEqual(now.Unstaged)
            && status.Branch == now.Branch && stashes.SequenceEqual(saved);
        if (git?.Root != repository?.Root)
        {
            open.Clear();
            held.Clear();
        }
        stashes = saved;
        git = repository;
        status = now;
        if (!same)
        {
            Show();
        }
        Enable();
    }

    private int Changed() => status is null ? 0 : status.Staged.Concat(status.Unstaged).Select(change => change.Path).Distinct().Count();

    /// <summary>Builds the message, the button and the sections.</summary>
    private void Show()
    {
        bool repository = status is not null;
        top.IsVisible = repository;
        Actions.IsVisible = repository;
        message.PlaceholderText = status is null ? string.Empty : "Message (Ctrl+Enter to commit)";

        lists.Children.Clear();
        if (status is null)
        {
            lists.Children.Add(Note("This folder is not in a Git repository."));
            return;
        }
        Section(StagedSection, "Staged Changes", status.Staged, staged: true);
        Section(ChangesSection, "Changes", status.Unstaged, staged: false);
        if (status.Staged.Count == 0 && status.Unstaged.Count == 0)
        {
            lists.Children.Add(Note("No changes."));
        }
        if (stashes.Count > 0)
        {
            StashSection();
        }
    }

    /// <summary>A section's header, with its count and what can be done with all of it. A click folds it.</summary>
    private PanelSection Header(string id, string title, int count, params Button[] all)
    {
        PanelSection header = new(title, !folded.Contains(id), end: Tags.Count(count), actions: all);
        header.Toggled += () =>
        {
            if (!folded.Remove(id))
            {
                folded.Add(id);
            }
            Show();
        };
        return header;
    }

    private void Section(string id, string title, IReadOnlyList<GitChange> changes, bool staged)
    {
        if (changes.Count == 0)
        {
            return;
        }
        Button all = staged
            ? ToolButtons.Small(IconKeys.Remove, "Unstage all", () => Do(null, repository => repository.UnstageAllAsync()))
            : ToolButtons.Small(IconKeys.Add, "Stage all", () => Do(null, repository => repository.StageAllAsync()));
        lists.Children.Add(Header(id, title, changes.Count, all));
        if (folded.Contains(id))
        {
            return;
        }

        ListBox list = Files(SelectionMode.Multiple);
        foreach (GitChange change in changes)
        {
            list.Items.Add(Row(list, change, staged));
        }
        // One click, or Enter, shows the file's changes; with Ctrl or Shift a click picks rows.
        ListKeys.Act(list, new ListActs { Enter = DiffChosen, Click = DiffChosen });
        OfferMenu(list, staged);
        lists.Children.Add(list);

        void DiffChosen()
        {
            if (list.SelectedItem is ListBoxItem { Tag: GitChange chosen })
            {
                DiffRequested?.Invoke(chosen, staged);
            }
        }
    }

    /// <summary>A section's list of files, which the view around it scrolls.</summary>
    private static ListBox Files(SelectionMode mode)
    {
        ListBox list = new() { SelectionMode = mode, Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };
        ScrollViewer.SetVerticalScrollBarVisibility(list, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        return list;
    }

    /// <summary>A change's row: its icon, its name, its folder set back, any button, and its status letter at the end.</summary>
    private static ListBoxItem FileRow(GitChange change, int level, params Button[] actions)
    {
        int slash = change.Path.LastIndexOf('/');
        TextBlock letter = new()
        {
            Text = change.Letter.ToString(),
            Foreground = GitLook.Of(change.Letter),
            Classes = { StyleClasses.Strong },
            MinWidth = Sizes.Icon,
            TextAlignment = TextAlignment.Right,
        };
        (Geometry glyph, IBrush tint) = FileLook.File(change.Path);
        ListBoxItem item = new()
        {
            Content = ListRow.Content(glyph, tint, change.Path[(slash + 1)..],
                slash > 0 ? change.Path[..slash].Replace('/', System.IO.Path.DirectorySeparatorChar) : null,
                level, letter, detailIsPath: true, actions),
            Tag = change,
        };
        Tips.Text(item, change.OldPath is null ? change.Path : $"{change.OldPath} → {change.Path}");
        return item;
    }

    /// <summary>A change's row, and the button that moves it, or every selected row with it.</summary>
    private ListBoxItem Row(ListBox list, GitChange change, bool staged)
    {
        ListBoxItem? item = null;
        Button move = ToolButtons.Small(staged ? IconKeys.Remove : IconKeys.Add, staged ? "Unstage" : "Stage", () =>
        {
            IReadOnlyList<GitChange> chosen = item!.IsSelected
                ? [.. list.SelectedItems!.OfType<ListBoxItem>().Select(selected => (GitChange)selected.Tag!)]
                : [change];
            Do(null, repository => staged ? repository.UnstageAsync(chosen) : repository.StageAsync(chosen));
        });
        // Pressing the button must not first narrow the selection to this row.
        move.AddHandler(PointerPressedEvent, (_, e) => e.Handled = true, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
        item = FileRow(change, level: 1, move);
        return item;
    }

    /// <summary>A change's right-click menu, for the rows chosen (a right-click outside them chooses its own row first):
    /// what shows one file acts on the row in front, the rest on all of them.</summary>
    private void OfferMenu(ListBox list, bool staged)
    {
        ContextMenu menu = new();
        menu.Opening += (_, e) =>
        {
            IReadOnlyList<GitChange> chosen = [.. list.SelectedItems!.OfType<ListBoxItem>().Select(item => (GitChange)item.Tag!)];
            if (list.SelectedItem is not ListBoxItem { Tag: GitChange front } || chosen.Count == 0)
            {
                e.Cancel = true;
                return;
            }
            menu.Items.Clear();
            menu.Items.Add(ListMenus.Item("Open Changes", () => DiffRequested?.Invoke(front, staged)));
            menu.Items.Add(ListMenus.Item("Open File", () => OpenRequested?.Invoke(front), enabled: front.Letter != 'D'));
            menu.Items.Add(new Separator());
            if (staged)
            {
                menu.Items.Add(ListMenus.Item("Unstage Changes", () => Do(null, repository => repository.UnstageAsync(chosen)), enabled: !busy));
            }
            else
            {
                menu.Items.Add(ListMenus.Item("Stage Changes", () => Do(null, repository => repository.StageAsync(chosen)), enabled: !busy));
                menu.Items.Add(ListMenus.Item("Discard Changes…", () => Discard(chosen), enabled: !busy && chosen.All(Git.CanDiscard)));
                // Only a file Git does not track yet: a rule does nothing for one it does.
                menu.Items.Add(ListMenus.Item("Add to .gitignore", () => Do(null, repository => repository.IgnoreAsync(chosen)),
                    enabled: !busy && chosen.All(change => change.Letter == 'U')));
            }
            menu.Items.Add(new Separator());
            menu.Items.Add(ListMenus.Item("Copy Path", () => CopyPathRequested?.Invoke(front)));
            menu.Items.Add(ListMenus.Item(FileManager.Words, () => ShowRequested?.Invoke(front), enabled: front.Letter != 'D'));
        };
        list.ContextMenu = menu;
    }

    /// <summary>Throws away what is not staged in these files, once the person agrees, told what cannot be taken back.</summary>
    private async void Discard(IReadOnlyList<GitChange> changes)
    {
        int added = changes.Count(change => change.Letter == 'U');
        string name = changes.Count == 1 ? changes[0].Path : $"{changes.Count} files";
        string asked = added == changes.Count
            ? Trash.Keeps ? $"Move {name} to the Recycle Bin?" : $"Delete {name}? This cannot be undone."
            : $"Discard the changes in {name}? This cannot be undone."
                + (added == 0 ? string.Empty : Trash.Keeps ? " New files go to the Recycle Bin." : " New files are deleted.");
        if (await Confirm(asked, added == changes.Count ? "Delete" : "Discard",
            changes.Count == 1 ? null : [.. changes.Select(change => change.Path)]))
        {
            Discarding?.Invoke(changes);
            await Run(null, repository => repository.DiscardAsync(changes), changesFiles: true);
        }
    }

    private void StashSection()
    {
        lists.Children.Add(Header(StashesSection, "Stashes", stashes.Count));
        if (folded.Contains(StashesSection))
        {
            return;
        }
        foreach (GitStash saved in stashes)
        {
            lists.Children.Add(StashEntry(saved));
        }
    }

    /// <summary>One stash: its name and how long ago, and opened, what it holds and what can be done with it.</summary>
    private StackPanel StashEntry(GitStash saved)
    {
        bool opened = open.Contains(saved.Commit);
        StackPanel entry = new();
        TextBlock when = new() { Text = saved.When, Classes = { StyleClasses.Muted, StyleClasses.Caption }, Margin = new Thickness(Gaps.Small, 0, 0, 0) };
        PanelSection head = new(saved.Title, opened, level: 1, end: when);
        Tips.Text(head, $"{saved.Name}: {saved.Message}");
        head.Toggled += () =>
        {
            if (!open.Remove(saved.Commit))
            {
                open.Add(saved.Commit);
                _ = ReadFilesAsync(saved);
            }
            Show();
        };
        entry.Children.Add(head);
        if (!opened)
        {
            return entry;
        }

        // Under the stash's name, where its files' icons stand.
        Thickness under = new(Insets.Tree.Left + ListRow.ContentStart(2), Gaps.Hair, Gaps.Small, Gaps.Hair);
        StackPanel actions = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Small, Margin = under };
        actions.Children.Add(Buttons.Compact("Apply", "Bring the changes back and keep this stash", () => Do("Applying…", repository => repository.ApplyAsync(saved), changesFiles: true)));
        actions.Children.Add(Buttons.Compact("Pop", "Bring the changes back and delete this stash", () => Do("Popping…", repository => repository.PopAsync(saved), changesFiles: true)));
        actions.Children.Add(Buttons.Compact("Drop", "Delete this stash and its changes", () => Drop(saved)));
        entry.Children.Add(actions);

        if (held.TryGetValue(saved.Commit, out IReadOnlyList<GitChange>? files))
        {
            ListBox list = Files(SelectionMode.Single);
            foreach (GitChange change in files)
            {
                list.Items.Add(FileRow(change, level: 2));
            }
            ListKeys.Act(list, new ListActs { Enter = DiffChosen, Click = DiffChosen });
            entry.Children.Add(list);

            void DiffChosen()
            {
                if (list.SelectedItem is ListBoxItem { Tag: GitChange chosen })
                {
                    StashDiffRequested?.Invoke(saved, chosen);
                }
            }
        }
        else
        {
            entry.Children.Add(new TextBlock { Text = "Reading…", Classes = { StyleClasses.Muted, StyleClasses.Small }, Margin = under });
        }
        return entry;
    }

    private async Task ReadFilesAsync(GitStash saved)
    {
        Git? repository = git;
        if (repository is null || held.ContainsKey(saved.Commit))
        {
            return;
        }
        try
        {
            held[saved.Commit] = await repository.StashFilesAsync(saved);
        }
        catch (GitException failed)
        {
            held[saved.Commit] = [];
            report.Text = failed.Message;
            report.IsVisible = true;
        }
        if (open.Contains(saved.Commit))
        {
            Show();
        }
    }

    private async void Drop(GitStash saved)
    {
        if (await Confirm($"Delete the stash \"{saved.Title}\"? Its changes will be lost.", "Delete", null))
        {
            open.Remove(saved.Commit);
            Do(null, repository => repository.DropAsync(saved));
        }
    }

    /// <summary>The menu of what Commit and Refresh leave: Pull, Push and Fetch, and a stash of the changes.</summary>
    private void ShowMore()
    {
        if (status is null)
        {
            return;
        }
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
        void Add(string words, Action action, bool enabled = true)
        {
            menu.Items.Add(ListMenus.Item(words, action, enabled: enabled));
        }
        Add(status.Behind > 0 ? $"Pull  ({status.Behind} behind)" : "Pull", () => Do("Pulling…", repository => repository.PullAsync(), changesFiles: true), !busy);
        Add(status.Ahead > 0 ? $"Push  ({status.Ahead} ahead)" : "Push", () => Do("Pushing…", repository => repository.PushAsync(status!)), !busy);
        Add("Fetch", () => Do("Fetching…", repository => repository.FetchAsync()), !busy);
        menu.Items.Add(new Separator());
        Add("Stash Changes…", Stash, !busy && Changed() > 0);
        menu.ShowAt(more);
    }

    private async void Stash()
    {
        string? text = await Ask("Stash changes", string.Empty);
        if (text is not null)
        {
            await Run("Stashing…", repository => repository.StashAsync(text.Trim()), changesFiles: true);
        }
    }

    private static EmptyState Note(string text)
    {
        EmptyState note = new();
        note.Say(text);
        return note;
    }

    private async void Commit()
    {
        string text = message.Text?.Trim() ?? string.Empty;
        if (commit.IsEnabled && await Run("Committing…", repository => repository.CommitAsync(text), changesFiles: false))
        {
            message.Text = string.Empty;
        }
    }

    private async void Do(string? doing, Func<Git, Task> operation, bool changesFiles = false) =>
        await Run(doing, operation, changesFiles);

    /// <summary>One operation at a time, with what it says on failure kept in view.</summary>
    private async Task<bool> Run(string? doing, Func<Git, Task> operation, bool changesFiles)
    {
        if (busy)
        {
            return false;
        }
        busy = true;
        report.Text = doing;
        report.IsVisible = doing is not null;
        report.Foreground = Theming.Brush(this, BrushKeys.Text);
        Enable();
        string? failed = await Operate(operation, changesFiles);
        busy = false;
        report.Text = failed;
        report.IsVisible = failed is not null;
        report.Foreground = Theming.Brush(this, BrushKeys.DiagnosticError);
        Enable();
        return failed is null;
    }

    private void Enable()
    {
        bool ready = !busy && status?.Staged.Count > 0 && !string.IsNullOrWhiteSpace(message.Text);
        commit.IsEnabled = commitAction.IsEnabled = ready;
        refresh.IsEnabled = more.IsEnabled = !busy;
    }
}
