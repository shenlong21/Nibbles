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
        Padding = Insets.Chip;
        MinHeight = 0;
        Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Tight,
            Children = { new PathIcon { Data = FileLook.Icon(icon), Width = Sizes.IconSmall, Height = Sizes.IconSmall }, count },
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

/// <summary>The source control view: commit, fetch, pull, push, and the staged and unstaged changes.</summary>
internal sealed class GitPanel : DockPanel
{
    private readonly TextBox message = new()
    {
        PlaceholderText = "Message (Ctrl+Enter to commit)",
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = Sizes.TextAreaLeast,
        MaxHeight = Sizes.TextAreaMost,
    };

    private readonly Button commit = new() { Content = "Commit", Classes = { "accent" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
    private readonly ToolButton fetch = new("Icon.Rerun", "Fetch");
    private readonly ToolButton pull = new("Icon.ArrowDown", "Pull");
    private readonly ToolButton push = new("Icon.ArrowUp", "Push");
    private readonly ToolButton stash = new("Icon.Package", "Stash all changes (the message below names it)");
    private readonly ToolButton pop = new("Icon.Rollback", "Pop the latest stash");
    private readonly SelectableTextBlock report = new() { TextWrapping = TextWrapping.Wrap, FontSize = TextSizes.Caption, IsVisible = false };
    private readonly StackPanel lists = new() { Spacing = Gaps.Hair };
    private readonly StackPanel top = new() { Spacing = Gaps.Small, Margin = new Thickness(Gaps.Small, 0, Gaps.Small, Gaps.Small) };
    private readonly StackPanel bottom = new() { Spacing = Gaps.Small, Margin = Insets.Small };
    private IReadOnlyList<GitStash> stashes = [];
    private Git? git;
    private GitStatus? status;
    private bool busy;

    /// <summary>Fetch, pull, push, stash and pop, for the header above this panel.</summary>
    public Control Actions { get; }

    public GitPanel()
    {
        // The message and its button below the changes; the actions go in the side panel's header.
        Actions = new StackPanel { Orientation = Orientation.Horizontal, Children = { fetch, pull, push, stash, pop } };
        top.Children.Add(report);
        bottom.Children.Add(message);
        bottom.Children.Add(commit);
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
        commit.Click += (_, _) => Commit();
        fetch.Click += (_, _) => Do("Fetching…", repository => repository.FetchAsync());
        pull.Click += (_, _) => Do("Pulling…", repository => repository.PullAsync(), changesFiles: true);
        push.Click += (_, _) => Do("Pushing…", repository => repository.PushAsync(status!));
        stash.Click += (_, _) => Stash();
        pop.Click += (_, _) => Do("Popping…", repository => repository.PopAsync(stashes[0]), changesFiles: true);
        Update(null, null, []);
    }

    /// <summary>Raised to open a change's diff, with whether it is the staged side.</summary>
    public event Action<GitChange, bool>? DiffRequested;

    /// <summary>Set by the window: runs a Git operation, saving and refreshing around it.</summary>
    public Func<Func<Git, Task>, bool, Task<string?>> Operate { get; set; } = (_, _) => Task.FromResult<string?>(null);

    /// <summary>Set by the window: asks before something that cannot be taken back.</summary>
    public Func<string, Task<bool>> Confirm { get; set; } = _ => Task.FromResult(false);

    public void Update(Git? repository, GitStatus? now, IReadOnlyList<GitStash> saved)
    {
        bool same = git?.Root == repository?.Root && status is not null && now is not null
            && status.Staged.SequenceEqual(now.Staged) && status.Unstaged.SequenceEqual(now.Unstaged)
            && stashes.SequenceEqual(saved);
        stashes = saved;
        git = repository;
        status = now;
        top.IsVisible = bottom.IsVisible = Actions.IsVisible = now is not null;
        if (now is null)
        {
            lists.Children.Clear();
            lists.Children.Add(Note("This folder is not in a Git repository."));
        }
        else if (!same)
        {
            lists.Children.Clear();
            Section("Staged Changes", now.Staged, staged: true);
            Section("Changes", now.Unstaged, staged: false);
            if (now.Staged.Count == 0 && now.Unstaged.Count == 0)
            {
                lists.Children.Add(Note("No changes."));
            }
            Stashes();
        }
        Enable();
    }

    private void Section(string title, IReadOnlyList<GitChange> changes, bool staged)
    {
        if (changes.Count == 0)
        {
            return;
        }
        DockPanel header = new() { Margin = new Thickness(Gaps.Normal, Gaps.Tight, Gaps.Small, Gaps.Hair) };
        Button all = staged
            ? Small("－", "Unstage all", () => Do(null, repository => repository.UnstageAllAsync()))
            : Small("＋", "Stage all", () => Do(null, repository => repository.StageAllAsync()));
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

    /// <summary>A change's row: its status letter, name and folder, and the button that moves it, or every selected
    /// row with it.</summary>
    private ListBoxItem Row(ListBox list, GitChange change, bool staged)
    {
        int slash = change.Path.LastIndexOf('/');
        DockPanel row = new() { Background = Brushes.Transparent };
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

        ListBoxItem item = new() { Content = row, Tag = change };
        Button move = Small(staged ? "－" : "＋", staged ? "Unstage" : "Stage", () =>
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

    private void Stashes()
    {
        if (stashes.Count == 0)
        {
            return;
        }
        TextBlock heading = Heading("Stashes", stashes.Count);
        heading.Margin = new Thickness(Gaps.Normal, Gaps.Normal, Gaps.Small, Gaps.Hair);
        lists.Children.Add(heading);
        foreach (GitStash saved in stashes)
        {
            DockPanel row = new();
            Button drop = Small("✕", "Delete this stash", () => Drop(saved));
            Button take = Small("↩", "Pop this stash", () => Do("Popping…", repository => repository.PopAsync(saved), changesFiles: true));
            SetDock(drop, Dock.Right);
            SetDock(take, Dock.Right);
            row.Children.Add(drop);
            row.Children.Add(take);
            TextBlock name = new() { Text = saved.Title, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Gaps.Normal, Gaps.Tight) };
            ToolTip.SetTip(name, $"{saved.Name}: {saved.Message}");
            row.Children.Add(name);
            lists.Children.Add(row);
        }
    }

    private async void Drop(GitStash saved)
    {
        if (await Confirm($"Delete the stash \"{saved.Message}\"? Its changes will be lost."))
        {
            Do(null, repository => repository.DropAsync(saved));
        }
    }

    private async void Stash()
    {
        string text = message.Text?.Trim() ?? string.Empty;
        if (await Run("Stashing…", repository => repository.StashAsync(text), changesFiles: true))
        {
            message.Text = string.Empty;
        }
    }

    /// <summary>A list's heading: its title, and how many it holds, set back.</summary>
    private static TextBlock Heading(string title, int count)
    {
        TextBlock heading = new() { VerticalAlignment = VerticalAlignment.Center };
        heading.Inlines!.Add(new Avalonia.Controls.Documents.Run(title) { FontWeight = FontWeight.SemiBold });
        heading.Inlines.Add(new Avalonia.Controls.Documents.Run($"  {count}") { FontSize = TextSizes.Small });
        return heading;
    }

    private static Button Small(string text, string tip, Action action)
    {
        Button button = new() { Classes = { "flat" }, Content = text, Padding = Insets.Chip, MinHeight = 0, Margin = new Thickness(0, Gaps.Hair, Gaps.Small, Gaps.Hair) };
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
        Enable();
        string? failed = await Operate(operation, changesFiles);
        busy = false;
        report.Text = failed;
        report.IsVisible = failed is not null;
        Enable();
        return failed is null;
    }

    private void Enable()
    {
        commit.IsEnabled = !busy && status?.Staged.Count > 0 && !string.IsNullOrWhiteSpace(message.Text);
        fetch.IsEnabled = pull.IsEnabled = push.IsEnabled = !busy;
        stash.IsEnabled = !busy && status is { } now && now.Staged.Count + now.Unstaged.Count > 0;
        pop.IsEnabled = !busy && stashes.Count > 0;
        pull.Count = status?.Behind ?? 0;
        push.Count = status?.Ahead ?? 0;
    }
}
