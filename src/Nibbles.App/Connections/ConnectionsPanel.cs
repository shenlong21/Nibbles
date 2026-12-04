using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Nibbles.Core.Remote;

namespace Nibbles.App.Connections;

/// <summary>The folder's saved servers: a click logs in.</summary>
internal sealed class ConnectionsPanel : DockPanel
{
    private readonly ListBox list = new() { Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };
    private readonly EmptyState note = new();

    public ConnectionsPanel()
    {
        ToolButton add = new(IconKeys.Add, "New connection");
        add.Click += (_, _) => EditRequested?.Invoke(null);
        Actions = add;
        note.Say("No connections are saved for this folder.", "New connection", () => EditRequested?.Invoke(null));

        SetDock(note, Dock.Top);
        Children.Add(note);
        Children.Add(list);
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && list.SelectedItem is ListBoxItem { Tag: Connection chosen })
            {
                e.Handled = true;
                ConnectRequested?.Invoke(chosen);
            }
        };
    }

    /// <summary>The button for the header above this panel.</summary>
    public Control Actions { get; }

    public event Action<Connection>? ConnectRequested;

    /// <summary>Raised to change a connection, or with null to make one.</summary>
    public event Action<Connection?>? EditRequested;

    public event Action<Connection>? DeleteRequested;

    public void Show(IReadOnlyList<Connection> connections)
    {
        note.IsVisible = connections.Count == 0;
        list.Items.Clear();
        foreach (Connection connection in connections.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            list.Items.Add(Row(connection));
        }
    }

    private ListBoxItem Row(Connection connection)
    {
        DockPanel row = new() { Background = Brushes.Transparent, Margin = Insets.Stacked };
        ToolButton delete = new(IconKeys.Clear, "Delete");
        delete.Click += (_, _) => DeleteRequested?.Invoke(connection);
        ToolButton edit = new(IconKeys.Edit, "Edit");
        edit.Click += (_, _) => EditRequested?.Invoke(connection);
        SetDock(delete, Dock.Right);
        SetDock(edit, Dock.Right);
        row.Children.Add(delete);
        row.Children.Add(edit);
        row.Children.Add(new StackPanel
        {
            Children =
            {
                new TextBlock { Text = connection.Name, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = connection.Address, Foreground = Brushes.Gray, FontSize = TextSizes.Small, TextTrimming = TextTrimming.CharacterEllipsis },
            },
        });

        ListBoxItem item = new() { Content = row, Tag = connection };
        ToolTip.SetTip(item, $"Log in to {connection.Address}");
        item.Tapped += (_, e) =>
        {
            if (!(e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not null))
            {
                ConnectRequested?.Invoke(connection);
            }
        };
        return item;
    }
}
