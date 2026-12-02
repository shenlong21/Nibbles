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

/// <summary>The two things the Git view shows, kept apart: the changes to commit, and the stashes put aside.</summary>
internal enum GitPane
{
    Changes,
    Stashes,
}

/// <summary>The source control view. Its dropdown in the panel's header chooses between the changes (commit, fetch, pull, push,
/// the staged and unstaged files) and the stashes (each opens to its files, and is applied, popped or dropped).</summary>
internal sealed class GitPanel : DockPanel
{
    /// <summary>A chevron turned to point right when a stash is closed.</summary>
    private const double ClosedAngle = -90;

    private readonly TextBox message = new()
    {
        PlaceholderText = "Message (Ctrl+Enter to commit)",
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = Sizes.TextAreaLeast,
        MaxHeight = Sizes.TextAreaMost,
    };

    private readonly TextBox stashMessage = new()
    {
        PlaceholderText = "Name this stash (optional)",
        AcceptsReturn = false,
    };

    private readonly Button commit = new() { Content = "Commit", Classes = { "accent" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
    private readonly Button stashAll = new() { Content = "Stash changes", Classes = { "accent" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
    private readonly ToolButton fetch = new("Icon.Rerun", "Fetch");
    private readonly ToolButton pull = new("Icon.ArrowDown", "Pull");
    private readonly ToolButton push = new("Icon.ArrowUp", "Push");
    private readonly SelectableTextBlock report = new() { TextWrapping = TextWrapping.Wrap, FontSize = TextSizes.Caption, IsVisible = false };
    private readonly StackPanel lists = new() { Spacing = Gaps.Hair };
    private readonly StackPanel top = new() { Spacing = Gaps.Small, Margin = new Thickness(Gaps.Normal, 0, Gaps.Normal, Gaps.Small) };
    private readonly StackPanel bottom = new() { Spacing = Gaps.Small, Margin = Insets.Small };
    private readonly TextBlock paneName = new() { FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock paneCount = new() { FontSize = TextSizes.Small, VerticalAlignment = VerticalAlignment.Center };
    private readonly HashSet<string> open = [];
    private readonly Dictionary<string, IReadOnlyList<GitChange>> held = [];
    private IReadOnlyList<GitStash> stashes = [];
    private GitPane pane;
    private Git? git;
    private GitStatus? status;
    private bool busy;

    /// <summary>Fetch, pull and push, for the header above this panel (shown with the changes).</summary>
    public Control Actions { get; }

    /// <summary>The dropdown in that header that chooses what the panel shows.</summary>
    public Button Switcher { get; } = new() { Classes = { "flat", "widget" } };

    public GitPanel()
    {
        Actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, Children = { fetch, pull, push } };
        Switcher.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Small,
            Children =
            {
                paneName,
                paneCount,
                new PathIcon { Data = FileLook.Icon("Icon.ChevronDown"), Width = Sizes.IconTiny, Height = Sizes.IconTiny, VerticalAlignment = VerticalAlignment.Center },
            },
        };
        paneCount.Bind(TextBlock.ForegroundProperty, paneCount.GetResourceObservable("MutedBrush"));
        Switcher.Click += (_, _) => ChoosePane();
        Avalonia.Automation.AutomationProperties.SetName(Switcher, "What the Git view shows");

        top.Children.Add(report);
        SetDock(top, Dock.Top);
        SetDock(bottom, Dock.Bottom);
        Children.Add(top);
        Children.Add(bottom);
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
        stashMessage.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Stash();
            }
        };
        commit.Click += (_, _) => Commit();
        stashAll.Click += (_, _) => Stash();
        fetch.Click += (_, _) => Do("Fetching…", repository => repository.FetchAsync());
        pull.Click += (_, _) => Do("Pulling…", repository => repository.PullAsync(), changesFiles: true);
        push.Click += (_, _) => Do("Pushing…", repository => repository.PushAsync(status!));
        Update(null, null, []);
    }

    /// <summary>Raised to open a change's diff, with whether it is the staged side.</summary>
    public event Action<GitChange, bool>? DiffRequested;

    /// <summary>Raised to open what a stash holds of one file.</summary>
    public event Action<GitStash, GitChange>? StashDiffRequested;

    /// <summary>Raised when the dropdown chose the other pane, so the header can follow.</summary>
    public event Action? PaneChanged;

    /// <summary>Set by the window: runs a Git operation, saving and refreshing around it.</summary>
    public Func<Func<Git, Task>, bool, Task<string?>> Operate { get; set; } = (_, _) => Task.FromResult<string?>(null);

    /// <summary>Set by the window: asks before something that cannot be taken back.</summary>
    public Func<string, Task<bool>> Confirm { get; set; } = _ => Task.FromResult(false);

    /// <summary>Whether the header's action buttons belong to what is shown.</summary>
    public bool ShowsActions => pane == GitPane.Changes && status is not null;

    public void Update(Git? repository, GitStatus? now, IReadOnlyList<GitStash> saved)
    {
        bool same = git?.Root == repository?.Root && status is not null && now is not null
            && status.Staged.SequenceEqual(now.Staged) && status.Unstaged.SequenceEqual(now.Unstaged)
            && stashes.SequenceEqual(saved);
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

    private void ChoosePane()
    {
        if (git is null)
        {
            return;
        }
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
        foreach ((GitPane which, string name, int count) in new[] { (GitPane.Changes, "Git", 0), (GitPane.Stashes, "Stash", stashes.Count) })
        {
            string shown = count > 0 ? $"{name}  {count}" : name;
            MenuItem item = new() { Header = new TextBlock { Text = which == pane ? $"✓ {shown}" : shown } };
            item.Click += (_, _) =>
            {
                pane = which;
                Show();
                Enable();
                PaneChanged?.Invoke();
            };
            menu.Items.Add(item);
        }
        menu.ShowAt(Switcher);
    }

    private int Changed() => status is null ? 0 : status.Staged.Concat(status.Unstaged).Select(change => change.Path).Distinct().Count();

    /// <summary>Builds what the chosen pane shows.</summary>
    private void Show()
    {
        bool repository = status is not null;
        top.IsVisible = bottom.IsVisible = repository;
        Switcher.IsVisible = repository;
        Actions.IsVisible = ShowsActions;
        paneName.Text = pane == GitPane.Changes ? "Git" : "Stash";
        int count = pane == GitPane.Changes ? 0 : stashes.Count;
        paneCount.Text = count > 0 ? count.ToString(System.Globalization.CultureInfo.CurrentCulture) : string.Empty;

        bottom.Children.Clear();
        if (pane == GitPane.Changes)
        {
            bottom.Children.Add(message);
            bottom.Children.Add(commit);
        }
        else
        {
            bottom.Children.Add(stashMessage);
            bottom.Children.Add(stashAll);
        }

        lists.Children.Clear();
        if (status is null)
        {
            lists.Children.Add(Note("This folder is not in a Git repository."));
        }
        else if (pane == GitPane.Changes)
        {
            Section("Staged Changes", status.Staged, staged: true);
            Section("Changes", status.Unstaged, staged: false);
            if (status.Staged.Count == 0 && status.Unstaged.Count == 0)
            {
                lists.Children.Add(Note("No changes."));
            }
        }
        else
        {
            ShowStashes();
        }
    }

    private void Section(string title, IReadOnlyList<GitChange> changes, bool staged)
    {
        if (changes.Count == 0)
        {
            return;
        }
        DockPanel header = new() { Margin = new Thickness(Gaps.Normal, Gaps.Tight, Gaps.Small, Gaps.Hair) };
        Button all = staged
            ? Small("Icon.Remove", "Unstage all", () => Do(null, repository => repository.UnstageAllAsync()))
            : Small("Icon.Add", "Stage all", () => Do(null, repository => repository.StageAllAsync()));
        SetDock(all, Dock.Right);
        header.Children.Add(all);
        header.Children.Add(Heading(title, changes.Count));
        lists.Children.Add(header);

        ListBox list = new() { SelectionMode = SelectionMode.Multiple, Background = Brushes.Transparent, Classes = { "changes" } };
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

    /// <summary>A change's status letter, its name and, set back, its folder: in a row that has docked its buttons first.</summary>
    private static void Cells(DockPanel row, GitChange change)
    {
        int slash = change.Path.LastIndexOf('/');
        TextBlock letter = new()
        {
            Text = change.Letter.ToString(),
            Foreground = GitLook.Of(change.Letter),
            FontWeight = FontWeight.Bold,
            Width = Sizes.Icon,
            Margin = new Thickness(0, 0, Gaps.Small, 0),
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        SetDock(letter, Dock.Left);
        row.Children.Add(letter);

        // The name keeps its room; the folder, set back, takes what is left and is cut first.
        TextBlock name = new() { Text = change.Path[(slash + 1)..], VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        SetDock(name, Dock.Left);
        row.Children.Add(name);
        if (slash > 0)
        {
            TextBlock folder = new()
            {
                Text = change.Path[..slash],
                FontSize = TextSizes.Small,
                Margin = new Thickness(Gaps.Small, 0, Gaps.Tight, 0),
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

    private void ShowStashes()
    {
        if (stashes.Count == 0)
        {
            EmptyState none = new();
            none.Say("No stashes. A stash puts your changes aside, so you can switch to other work and bring them back later.");
            lists.Children.Add(none);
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
        StackPanel entry = new() { Spacing = Gaps.Hair };

        PathIcon chevron = new()
        {
            Data = FileLook.Icon("Icon.ChevronDown"),
            Width = Sizes.IconTiny,
            Height = Sizes.IconTiny,
            Margin = new Thickness(0, 0, Gaps.Small, 0),
            RenderTransform = opened ? null : new RotateTransform(ClosedAngle),
        };
        TextBlock title = new() { Text = saved.Title, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        TextBlock when = new() { Text = saved.When, FontSize = TextSizes.Small, Margin = new Thickness(Gaps.Small, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        when.Bind(TextBlock.ForegroundProperty, when.GetResourceObservable("MutedBrush"));
        DockPanel line = new();
        SetDock(chevron, Dock.Left);
        SetDock(when, Dock.Right);
        line.Children.Add(chevron);
        line.Children.Add(when);
        line.Children.Add(title);
        Button head = new()
        {
            Classes = { "flat" },
            Content = line,
            MinHeight = Sizes.Row,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = Insets.Row,
            Margin = new Thickness(Gaps.Tight, 0),
        };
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
            TextBlock count = new() { Text = files.Count == 1 ? "1 file" : $"{files.Count} files", FontSize = TextSizes.Small };
            count.Bind(TextBlock.ForegroundProperty, count.GetResourceObservable("MutedBrush"));
            inside.Children.Add(count);
            foreach (GitChange change in files)
            {
                DockPanel row = new() { Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand), MinHeight = Sizes.Row };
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
        if (pane == GitPane.Stashes && open.Contains(saved.Commit))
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

    private async void Stash()
    {
        string text = stashMessage.Text?.Trim() ?? string.Empty;
        if (stashAll.IsEnabled && await Run("Stashing…", repository => repository.StashAsync(text), changesFiles: true))
        {
            stashMessage.Text = string.Empty;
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

    /// <summary>A list's heading: its title, and how many it holds, set back.</summary>
    private static TextBlock Heading(string title, int count)
    {
        TextBlock heading = new() { VerticalAlignment = VerticalAlignment.Center };
        heading.Inlines!.Add(new Avalonia.Controls.Documents.Run(title) { FontWeight = FontWeight.SemiBold });
        heading.Inlines.Add(new Avalonia.Controls.Documents.Run($"  {count}") { FontSize = TextSizes.Small });
        return heading;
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
        commit.IsEnabled = !busy && status?.Staged.Count > 0 && !string.IsNullOrWhiteSpace(message.Text);
        stashAll.IsEnabled = !busy && Changed() > 0;
        fetch.IsEnabled = pull.IsEnabled = push.IsEnabled = !busy;
        pull.Count = status?.Behind ?? 0;
        push.Count = status?.Ahead ?? 0;
    }
}
