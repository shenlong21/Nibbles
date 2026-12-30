using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Nibbles.App.SourceControl;
using Nibbles.Core.History;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.History;

/// <summary>The History window, of the file in front, in two tabs. Local: the versions Nibbles kept, the newest first, each
/// with when and what made it; a click or Enter compares one with the file now, its menu restores it. Git: the commits that
/// changed it; a click or Enter shows what one changed, its menu compares or restores that version. It does no work of its own: the
/// <see cref="HistoryController"/> fills it and hears what is chosen.</summary>
internal sealed class HistoryView : PanelView
{
    private readonly ListBox list = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly ListBox commits = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent, IsVisible = false };
    private readonly EmptyState empty = new();
    private readonly EmptyState noCommits = new() { IsVisible = false };
    private readonly PanelTabs tabs = new();
    private readonly PanelNotice notice = new();
    private readonly Border said;

    public HistoryView()
    {
        list.ItemTemplate = new FuncDataTemplate<FileVersion>((version, _) => version is null ? new Panel() : Row(version));
        ListKeys.Act(list, new ListActs { Click = Compare, Enter = Compare });
        commits.ItemTemplate = new FuncDataTemplate<GitCommit>((commit, _) => commit is null ? new Panel() : Row(commit));
        ListKeys.Act(commits, new ListActs { Click = Changes, Enter = Changes });
        tabs.Add("Local");
        tabs.Add("Git");
        tabs.Choice = 0;
        tabs.Chosen += _ =>
        {
            ShowTab();
            TabChosen?.Invoke();
        };
        AddBar(tabs);
        said = AddBar(notice);
        said.IsVisible = false;
        Children.Add(new Panel { Children = { empty, list, noCommits, commits } });
    }

    /// <summary>Raised when the person opens the other tab.</summary>
    public event Action? TabChosen;

    /// <summary>Raised to show what a commit changed.</summary>
    public event Action<GitCommit>? CommitRequested;

    /// <summary>Raised to compare the file as a commit left it with the file now.</summary>
    public event Action<GitCommit>? CommitCompareRequested;

    /// <summary>Raised to put the file back as a commit left it.</summary>
    public event Action<GitCommit>? CommitRestoreRequested;

    public event Action<GitCommit>? CopyHashRequested;

    /// <summary>Whether the Git tab is the open one.</summary>
    public bool ShowsCommits => tabs.Choice == 1;

    public void ShowCommitsTab()
    {
        tabs.Choice = 1;
        ShowTab();
    }

    public void ShowVersionsTab()
    {
        tabs.Choice = 0;
        ShowTab();
    }

    /// <summary>Whether commits are listed.</summary>
    public bool HasCommits => commits.ItemCount > 0;

    /// <summary>Lists commits; <paramref name="emptyText"/> is said where there are none, with <paramref name="linkText"/>
    /// under it to run <paramref name="action"/>, if given.</summary>
    public void ShowCommits(IReadOnlyList<GitCommit> found, string emptyText, string? linkText = null, Action? action = null)
    {
        Fill(commits, found, (was, now) => was.Hash == now.Hash);
        noCommits.Say(emptyText, linkText, action);
        ShowTab();
    }

    /// <summary>Says over the commits listed why they could not be read again, with Try Again where
    /// <paramref name="again"/> is given; null takes it away.</summary>
    public void Unread(string? why, Action? again = null)
    {
        notice.Show(why, BrushKeys.Text, again is null ? null : Buttons.Link(GitWords.TryAgain, again));
        ShowTab();
    }

    /// <summary>Raised to compare a version with the file now.</summary>
    public event Action<FileVersion>? CompareRequested;

    /// <summary>Raised to put a version back.</summary>
    public event Action<FileVersion>? RestoreRequested;

    /// <summary>Lists versions; <paramref name="emptyText"/> is said where there are none, with <paramref name="linkText"/>
    /// under it to run <paramref name="action"/>, if given.</summary>
    public void Show(IReadOnlyList<FileVersion> versions, string emptyText, string? linkText = null, Action? action = null)
    {
        Fill(list, versions, (was, now) => was == now);
        empty.Say(emptyText, linkText, action);
        ShowTab();
    }

    /// <summary>Gives a list its rows, keeping the chosen one. Rows that have not changed are left as they are: a row
    /// replaced between a press and its release loses the click.</summary>
    private static void Fill<T>(ListBox into, IReadOnlyList<T> rows, Func<T, T, bool> same)
        where T : class
    {
        if (into.ItemsSource is IReadOnlyList<T> shown && shown.SequenceEqual(rows))
        {
            return;
        }
        T? chosen = into.SelectedItem as T;
        into.ItemsSource = rows;
        into.SelectedItem = chosen is null ? null : rows.FirstOrDefault(row => same(chosen, row));
    }

    private void ShowTab()
    {
        bool git = ShowsCommits;
        // A list with no rows does not lie over the words that stand for them: their link could not be clicked.
        list.IsVisible = !git && list.ItemCount > 0;
        empty.IsVisible = !git && list.ItemCount == 0;
        commits.IsVisible = git && commits.ItemCount > 0;
        said.IsVisible = git && notice.IsVisible;
        noCommits.IsVisible = git && commits.ItemCount == 0;
    }

    /// <summary>When a version was kept: its time today, else its day too.</summary>
    public static string When(FileVersion version)
    {
        DateTime time = version.Time.LocalDateTime;
        return time.Date == DateTime.Today ? time.ToString("t", CultureInfo.CurrentCulture)
            : time.ToString("d MMM", CultureInfo.CurrentCulture) + ", " + time.ToString("t", CultureInfo.CurrentCulture);
    }

    private static string What(VersionKind kind) => kind switch
    {
        VersionKind.Opened => "As opened",
        VersionKind.Saved => "Saved",
        VersionKind.ChangedOutside => "Changed outside",
        VersionKind.Restored => "Restored",
        VersionKind.Replaced => "Replaced in files",
        _ => "Before discard",
    };

    private void Compare()
    {
        if (list.SelectedItem is FileVersion version)
        {
            CompareRequested?.Invoke(version);
        }
    }

    private void Changes()
    {
        if (commits.SelectedItem is GitCommit commit)
        {
            CommitRequested?.Invoke(commit);
        }
    }

    private DockPanel Row(GitCommit commit)
    {
        DockPanel row = ListRow.Content(Icons.Get(IconKeys.Branch), null, commit.Subject, $"{commit.Author}, {commit.When}");
        Tips.Text(row, $"{commit.ShortHash}  {commit.Author}, {commit.When}\n{commit.Subject}");
        row.ContextMenu = new ContextMenu
        {
            Items =
            {
                ListMenus.Item("Show Changes", () => CommitRequested?.Invoke(commit)),
                ListMenus.Item("Compare with Current", () => CommitCompareRequested?.Invoke(commit)),
                ListMenus.Item("Restore This Version", () => CommitRestoreRequested?.Invoke(commit)),
                new Separator(),
                ListMenus.Item("Copy Commit Hash", () => CopyHashRequested?.Invoke(commit)),
            },
        };
        return row;
    }

    private DockPanel Row(FileVersion version)
    {
        DockPanel row = ListRow.Content(Icons.Get(IconKeys.History), null, When(version), What(version.Kind));
        row.ContextMenu = new ContextMenu
        {
            Items =
            {
                ListMenus.Item("Compare with Current", () => CompareRequested?.Invoke(version)),
                ListMenus.Item("Restore This Version", () => RestoreRequested?.Invoke(version)),
            },
        };
        return row;
    }
}
