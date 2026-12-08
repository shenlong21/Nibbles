using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Nibbles.Core.History;

namespace Nibbles.App.History;

/// <summary>The Local History window: the earlier versions of the file in front, the newest first, each with when and what
/// made it. A click or Enter compares one with the file now; its menu restores it. It does no work of its own: the
/// <see cref="HistoryController"/> fills it and hears what is chosen.</summary>
internal sealed class HistoryView : PanelView
{
    private readonly ListBox list = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly EmptyState empty = new();

    public HistoryView()
    {
        list.ItemTemplate = new FuncDataTemplate<FileVersion>((version, _) => version is null ? new Panel() : Row(version));
        ListKeys.Act(list, new ListActs { Click = Compare, Enter = Compare });
        Children.Add(new Panel { Children = { empty, list } });
    }

    /// <summary>Raised to compare a version with the file now.</summary>
    public event Action<FileVersion>? CompareRequested;

    /// <summary>Raised to put a version back.</summary>
    public event Action<FileVersion>? RestoreRequested;

    /// <summary>Lists versions; <paramref name="emptyText"/> is said where there are none.</summary>
    public void Show(IReadOnlyList<FileVersion> versions, string emptyText)
    {
        object? chosen = list.SelectedItem;
        list.ItemsSource = versions;
        list.SelectedItem = chosen is FileVersion was ? versions.FirstOrDefault(version => version == was) : null;
        empty.Say(emptyText);
        empty.IsVisible = versions.Count == 0;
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
