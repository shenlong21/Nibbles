using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>The source control view: commit, fetch, pull, push, and the staged and unstaged changes.</summary>
internal sealed class GitPanel : DockPanel
{
    private readonly TextBox message = new()
    {
        PlaceholderText = "Message (Ctrl+Enter to commit)",
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = 54,
        MaxHeight = 140,
    };

    private readonly Button commit = new() { Content = "Commit", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
    private readonly Button fetch = new() { Content = "Fetch" };
    private readonly Button pull = new() { Content = "Pull" };
    private readonly Button push = new() { Content = "Push" };
    private readonly SelectableTextBlock report = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12, IsVisible = false };
    private readonly StackPanel lists = new() { Spacing = 2 };
    private readonly StackPanel top = new() { Spacing = 6, Margin = new Thickness(6, 0, 6, 6) };
    private Git? git;
    private GitStatus? status;
    private bool busy;

    public GitPanel()
    {
        top.Children.Add(message);
        top.Children.Add(commit);
        top.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { fetch, pull, push } });
        top.Children.Add(report);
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
        fetch.Click += (_, _) => Do("Fetching…", repository => repository.FetchAsync());
        pull.Click += (_, _) => Do("Pulling…", repository => repository.PullAsync(), changesFiles: true);
        push.Click += (_, _) => Do("Pushing…", repository => repository.PushAsync(status!));
        Update(null, null);
    }

    /// <summary>Raised to open a change's diff, with whether it is the staged side.</summary>
    public event Action<GitChange, bool>? DiffRequested;

    /// <summary>Set by the window: runs a Git operation, saving and refreshing around it.</summary>
    public Func<Func<Git, Task>, bool, Task<string?>> Operate { get; set; } = (_, _) => Task.FromResult<string?>(null);

    public void Update(Git? repository, GitStatus? now)
    {
        bool same = git?.Root == repository?.Root && status is not null && now is not null
            && status.Staged.SequenceEqual(now.Staged) && status.Unstaged.SequenceEqual(now.Unstaged);
        git = repository;
        status = now;
        top.IsVisible = now is not null;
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
        }
        Enable();
    }

    private void Section(string title, IReadOnlyList<GitChange> changes, bool staged)
    {
        if (changes.Count == 0)
        {
            return;
        }
        DockPanel header = new() { Margin = new Thickness(8, 4, 6, 2) };
        if (!staged)
        {
            Button all = Small("＋", "Stage all changes", () => Do(null, repository => repository.StageAllAsync()));
            SetDock(all, Dock.Right);
            header.Children.Add(all);
        }
        header.Children.Add(new TextBlock { Text = $"{title}  {changes.Count}", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        lists.Children.Add(header);

        foreach (GitChange change in changes)
        {
            int slash = change.Path.LastIndexOf('/');
            DockPanel row = new() { Background = Brushes.Transparent };
            Button move = staged
                ? Small("－", "Unstage", () => Do(null, repository => repository.UnstageAsync(change)))
                : Small("＋", "Stage", () => Do(null, repository => repository.StageAsync(change)));
            TextBlock letter = new()
            {
                Text = change.Letter.ToString(),
                Foreground = GitLook.Of(change.Letter),
                FontWeight = FontWeight.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0),
            };
            SetDock(move, Dock.Right);
            SetDock(letter, Dock.Right);
            row.Children.Add(move);
            row.Children.Add(letter);

            TextBlock name = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            name.Inlines!.Add(new Avalonia.Controls.Documents.Run(change.Path[(slash + 1)..]));
            if (slash > 0)
            {
                name.Inlines.Add(new Avalonia.Controls.Documents.Run($"  {change.Path[..slash]}") { Foreground = Brushes.Gray, FontSize = 11 });
            }
            Button open = new()
            {
                Classes = { "flat" },
                Padding = new Thickness(8, 3),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Content = name,
            };
            ToolTip.SetTip(open, change.OldPath is null ? change.Path : $"{change.OldPath} → {change.Path}");
            open.Click += (_, _) => DiffRequested?.Invoke(change, staged);
            row.Children.Add(open);
            lists.Children.Add(row);
        }
    }

    private static Button Small(string text, string tip, Action action)
    {
        Button button = new() { Classes = { "flat" }, Content = text, Padding = new Thickness(7, 1), Margin = new Thickness(0, 1, 6, 1) };
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => action();
        return button;
    }

    private static TextBlock Note(string text) =>
        new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10), Foreground = Brushes.Gray };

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
        pull.Content = status?.Behind > 0 ? $"Pull ↓{status.Behind}" : "Pull";
        push.Content = status?.Ahead > 0 ? $"Push ↑{status.Ahead}" : "Push";
    }
}
