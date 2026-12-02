using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>An icon button with a tip, and a count beside the icon where there is one.</summary>
internal sealed class ToolButton : Button
{
    private readonly TextBlock count = new() { FontSize = TextSizes.Small, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };

    public ToolButton(string icon, string tip)
    {
        Classes.Add("flat");
        Classes.Add("tool");
        // As wide as the icon's square, wider where a count stands beside the icon.
        Width = double.NaN;
        MinWidth = Sizes.Control;
        Padding = new Thickness(Gaps.Small, 0);
        Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Tight,
            Children = { new PathIcon { Data = FileLook.Icon(icon), Width = Sizes.Icon, Height = Sizes.Icon }, count },
        };
        ToolTip.SetTip(this, tip);
        // The tip is the button's only words, for a screen reader too.
        Avalonia.Automation.AutomationProperties.SetName(this, tip);
    }

    protected override Type StyleKeyOverride => typeof(Button);

    public int Count
    {
        set
        {
            count.Text = value.ToString(System.Globalization.CultureInfo.CurrentCulture);
            count.IsVisible = value > 0;
        }
    }
}

/// <summary>The source control view, laid out as VS Code's is: the message and the Commit button at the top, then the staged
/// changes, the changes and the stashes, each a section that folds, with its count in a round badge. A file's row is its icon,
/// its name, its folder set back and its status letter; the button that stages it shows under the pointer. What the header
/// above it holds (Commit, Refresh and the menu of Pull, Push, Fetch and Stash) is <see cref="Actions"/>.</summary>
internal sealed class GitPanel : DockPanel
{
    /// <summary>A chevron turned to point right when a section or a stash is closed.</summary>
    private const double ClosedAngle = -90;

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
        Margin = Insets.ScmInput,
    };

    private readonly Button commit = new()
    {
        Classes = { "accent" },
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        Margin = Insets.ScmInput,
    };

    private readonly ToolButton commitAction = new("Icon.Check", "Commit");
    private readonly ToolButton refresh = new("Icon.Rerun", "Refresh");
    private readonly ToolButton more = new("Icon.More", "More actions");
    private readonly SelectableTextBlock report = new() { TextWrapping = TextWrapping.Wrap, FontSize = TextSizes.Caption, IsVisible = false, Margin = Insets.ScmInput };
    private readonly StackPanel lists = new();
    private readonly StackPanel top = new();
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
        commit.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Small,
            Children =
            {
                new PathIcon { Data = FileLook.Icon("Icon.Check"), Width = Sizes.IconSmall, Height = Sizes.IconSmall },
                new TextBlock { Text = "Commit", VerticalAlignment = VerticalAlignment.Center },
            },
        };

        top.Children.Add(report);
        top.Children.Add(message);
        top.Children.Add(commit);
        SetDock(top, Dock.Top);
        Children.Add(top);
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

    /// <summary>Set by the window: asks before something that cannot be taken back.</summary>
    public Func<string, Task<bool>> Confirm { get; set; } = _ => Task.FromResult(false);

    /// <summary>Set by the window: asks for a line of text (a title and what it starts as); null when cancelled.</summary>
    public Func<string, string, Task<string?>> Ask { get; set; } = (_, _) => Task.FromResult<string?>(null);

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

    /// <summary>A section's header: its chevron, its title, what can be done with all of it under the pointer, and its count.
    /// A click folds it.</summary>
    private Border Header(string id, string title, int count, Button? all)
    {
        bool closed = folded.Contains(id);
        PathIcon chevron = new()
        {
            Data = FileLook.Icon("Icon.ChevronDown"),
            Width = Sizes.IconTiny,
            Height = Sizes.IconTiny,
            Margin = new Thickness(0, 0, Gaps.Small, 0),
            RenderTransform = closed ? new RotateTransform(ClosedAngle) : null,
        };
        TextBlock name = new() { Text = title, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        TextBlock number = new() { Text = count.ToString(System.Globalization.CultureInfo.CurrentCulture), FontSize = TextSizes.Small, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        number.Bind(TextBlock.ForegroundProperty, number.GetResourceObservable("AccentTextBrush"));
        Border badge = new() { Classes = { "countBadge" }, Child = number, VerticalAlignment = VerticalAlignment.Center };
        DockPanel line = new() { LastChildFill = true };
        SetDock(chevron, Dock.Left);
        SetDock(badge, Dock.Right);
        line.Children.Add(chevron);
        line.Children.Add(badge);
        if (all is not null)
        {
            SetDock(all, Dock.Right);
            all.Margin = new Thickness(0, 0, Gaps.Small, 0);
            line.Children.Add(all);
        }
        line.Children.Add(name);
        Border header = new() { Classes = { "scmHeader" }, Child = line };
        header.PointerPressed += (_, e) =>
        {
            if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null)
            {
                return;
            }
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
            ? Small("Icon.Remove", "Unstage all", () => Do(null, repository => repository.UnstageAllAsync()))
            : Small("Icon.Add", "Stage all", () => Do(null, repository => repository.StageAllAsync()));
        all.Classes.Add("rowAction");
        lists.Children.Add(Header(id, title, changes.Count, all));
        if (folded.Contains(id))
        {
            return;
        }

        ListBox list = new() { SelectionMode = SelectionMode.Multiple, Background = Brushes.Transparent, Classes = { "scm" } };
        ScrollViewer.SetVerticalScrollBarVisibility(list, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        foreach (GitChange change in changes)
        {
            list.Items.Add(Row(list, change, staged));
        }
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && list.SelectedItem is ListBoxItem { Tag: GitChange chosen })
            {
                e.Handled = true;
                DiffRequested?.Invoke(chosen, staged);
            }
        };
        lists.Children.Add(list);
    }

    /// <summary>A change's icon, its name, its folder set back, and its status letter at the end: in a row that has docked its
    /// buttons first.</summary>
    private static void Cells(DockPanel row, GitChange change)
    {
        int slash = change.Path.LastIndexOf('/');
        TextBlock letter = new()
        {
            Text = change.Letter.ToString(),
            Foreground = GitLook.Of(change.Letter),
            FontWeight = FontWeight.Bold,
            MinWidth = Sizes.Icon,
            Margin = new Thickness(Gaps.Small, 0, 0, 0),
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        SetDock(letter, Dock.Right);
        row.Children.Add(letter);

        (Geometry glyph, IBrush tint) = FileLook.File(change.Path);
        PathIcon icon = new() { Data = glyph, Foreground = tint, Width = Sizes.IconSmall, Height = Sizes.IconSmall, Margin = new Thickness(0, 0, Gaps.Small, 0) };
        SetDock(icon, Dock.Left);
        row.Children.Add(icon);

        // The name keeps its room; the folder, set back, takes what is left and is cut first.
        TextBlock name = new() { Text = change.Path[(slash + 1)..], VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        SetDock(name, Dock.Left);
        row.Children.Add(name);
        if (slash > 0)
        {
            TextBlock folder = new()
            {
                Text = change.Path[..slash].Replace('/', System.IO.Path.DirectorySeparatorChar),
                FontSize = TextSizes.Caption,
                Margin = new Thickness(Gaps.Small, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.PrefixCharacterEllipsis,
            };
            folder.Bind(TextBlock.ForegroundProperty, folder.GetResourceObservable("MutedBrush"));
            row.Children.Add(folder);
        }
    }

    /// <summary>A change's row, and the button that moves it, or every selected row with it.</summary>
    private ListBoxItem Row(ListBox list, GitChange change, bool staged)
    {
        DockPanel row = new() { Background = Brushes.Transparent };
        ListBoxItem item = new() { Content = row, Tag = change };
        Button move = Small(staged ? "Icon.Remove" : "Icon.Add", staged ? "Unstage" : "Stage", () =>
        {
            IReadOnlyList<GitChange> chosen = item.IsSelected
                ? [.. list.SelectedItems!.OfType<ListBoxItem>().Select(selected => (GitChange)selected.Tag!)]
                : [change];
            Do(null, repository => staged ? repository.UnstageAsync(chosen) : repository.StageAsync(chosen));
        });
        move.Classes.Add("rowAction");
        // Pressing the button must not first narrow the selection to this row.
        move.AddHandler(PointerPressedEvent, (_, e) => e.Handled = true, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
        SetDock(move, Dock.Right);
        row.Children.Add(move);
        Cells(row, change);
        ToolTip.SetTip(item, change.OldPath is null ? change.Path : $"{change.OldPath} → {change.Path}");
        item.Tapped += (_, e) =>
        {
            // With Ctrl or Shift a click picks rows; alone it shows the file's changes.
            if (e.KeyModifiers == KeyModifiers.None && !(e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null))
            {
                DiffRequested?.Invoke(change, staged);
            }
        };
        return item;
    }

    private void StashSection()
    {
        lists.Children.Add(Header(StashesSection, "Stashes", stashes.Count, null));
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

        PathIcon chevron = new()
        {
            Data = FileLook.Icon("Icon.ChevronDown"),
            Width = Sizes.IconTiny,
            Height = Sizes.IconTiny,
            Margin = new Thickness(0, 0, Gaps.Small, 0),
            RenderTransform = opened ? null : new RotateTransform(ClosedAngle),
        };
        TextBlock title = new() { Text = saved.Title, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        TextBlock when = new() { Text = saved.When, FontSize = TextSizes.Caption, Margin = new Thickness(Gaps.Small, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        when.Bind(TextBlock.ForegroundProperty, when.GetResourceObservable("MutedBrush"));
        DockPanel line = new();
        SetDock(chevron, Dock.Left);
        SetDock(when, Dock.Right);
        line.Children.Add(chevron);
        line.Children.Add(when);
        line.Children.Add(title);
        Button head = new() { Classes = { "flat", "scmRow" }, Content = line };
        ToolTip.SetTip(head, $"{saved.Name}: {saved.Message}");
        head.Click += (_, _) =>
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

        StackPanel inside = new() { Spacing = Gaps.Small, Margin = new Thickness(Gaps.Page, Gaps.Hair, Gaps.Small, Gaps.Small) };
        StackPanel actions = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Small };
        actions.Children.Add(Labelled("Apply", "Bring the changes back and keep this stash", () => Do("Applying…", repository => repository.ApplyAsync(saved), changesFiles: true)));
        actions.Children.Add(Labelled("Pop", "Bring the changes back and delete this stash", () => Do("Popping…", repository => repository.PopAsync(saved), changesFiles: true)));
        actions.Children.Add(Labelled("Drop", "Delete this stash and its changes", () => Drop(saved)));
        inside.Children.Add(actions);

        if (held.TryGetValue(saved.Commit, out IReadOnlyList<GitChange>? files))
        {
            foreach (GitChange change in files)
            {
                DockPanel row = new() { Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand), MinHeight = Sizes.ScmRow };
                Cells(row, change);
                ToolTip.SetTip(row, change.OldPath is null ? change.Path : $"{change.OldPath} → {change.Path}");
                row.PointerEntered += (_, _) => row.Background = Theming.Brush(this, "HoverBrush");
                row.PointerExited += (_, _) => row.Background = Brushes.Transparent;
                row.PointerReleased += (_, e) =>
                {
                    if (e.InitialPressMouseButton == MouseButton.Left)
                    {
                        StashDiffRequested?.Invoke(saved, change);
                    }
                };
                inside.Children.Add(row);
            }
        }
        else
        {
            TextBlock reading = new() { Text = "Reading…", FontSize = TextSizes.Small };
            reading.Bind(TextBlock.ForegroundProperty, reading.GetResourceObservable("MutedBrush"));
            inside.Children.Add(reading);
        }
        entry.Children.Add(inside);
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
        if (await Confirm($"Delete the stash \"{saved.Title}\"? Its changes will be lost."))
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
            MenuItem item = new() { Header = words, IsEnabled = enabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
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

    /// <summary>A small square button with an icon, at the end of a row.</summary>
    private static Button Small(string icon, string tip, Action action)
    {
        Button button = new()
        {
            Classes = { "flat", "small" },
            Content = new PathIcon { Data = FileLook.Icon(icon), Width = Sizes.IconTiny, Height = Sizes.IconTiny },
        };
        Avalonia.Automation.AutomationProperties.SetName(button, tip);
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>A small button with words, for what can be done with one thing.</summary>
    private static Button Labelled(string text, string tip, Action action)
    {
        Button button = new() { Content = text, Padding = Insets.Chip, MinHeight = 0, FontSize = TextSizes.Caption };
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => action();
        return button;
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
        report.Foreground = Theming.Brush(this, "TextBrush");
        Enable();
        string? failed = await Operate(operation, changesFiles);
        busy = false;
        report.Text = failed;
        report.IsVisible = failed is not null;
        report.Foreground = Theming.Brush(this, "DiagnosticErrorBrush");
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
