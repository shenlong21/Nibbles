using Avalonia.Controls;
using Avalonia.Media;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.Core.Remote;

namespace Nibbles.App.Connections;

/// <summary>The folder's saved servers, filtered by name or address: a click logs in. Editing and deleting are the row's
/// buttons, its menu, and the keys every list has for them.</summary>
internal sealed class ConnectionsPanel : PanelView
{
    private readonly TextBox filter = SearchBox.Of("Filter connections");
    private readonly Border filterBar;
    private readonly ListBox list = new() { Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };
    private readonly EmptyState note = new();
    private IReadOnlyList<Connection> all = [];

    private const string Add = "New connection";

    private readonly Button add = ToolButtons.Of(IconKeys.Add, Add);
    private readonly MenuItem editItem;
    private readonly MenuItem deleteItem;

    /// <summary>Why nothing can be added, changed or deleted; null where it can.</summary>
    private string? unchangeable;

    public ConnectionsPanel()
    {
        add.Click += (_, _) => EditRequested?.Invoke(null);
        Actions = add;

        filterBar = AddBar(filter);
        filter.TextChanged += (_, _) => List();
        Children.Add(new Panel { Children = { list, note } });
        // One click, or Enter, logs in.
        ListKeys.Act(list, new ListActs { Enter = ConnectChosen, Click = ConnectChosen, Edit = EditChosen, Remove = DeleteChosen });
        editItem = ListMenus.Edit("Edit…", EditChosen);
        deleteItem = ListMenus.Remove("Delete", DeleteChosen);
        list.ContextMenu = new ContextMenu
        {
            Items = { ListMenus.Item(ServerFilesWords.ExploreFiles, ExploreChosen), editItem, deleteItem },
        };
        Show([]);
    }

    /// <summary>Whether no folder is open: the list is then that window's own, and its words name no folder.</summary>
    public bool NoFolder
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                List();
            }
        }
    }

    /// <summary>Greys what adds, changes or deletes a connection, each saying why.</summary>
    public void Fix(string why)
    {
        unchangeable = why;
        Grey(add, Add);
        foreach (MenuItem item in new[] { editItem, deleteItem })
        {
            item.IsEnabled = false;
            ToolTip.SetShowOnDisabled(item, true);
            Tips.Text(item, why);
        }
        List();
    }

    private void Grey(Button button, string name)
    {
        button.IsEnabled = false;
        ToolTip.SetShowOnDisabled(button, true);
        Tips.Greyed(button, name, null, unchangeable!);
    }

    private Connection? Chosen => (list.SelectedItem as ListBoxItem)?.Tag as Connection;

    private void ConnectChosen()
    {
        if (Chosen is { } chosen)
        {
            ConnectRequested?.Invoke(chosen);
        }
    }

    private void ExploreChosen()
    {
        if (Chosen is { } chosen)
        {
            ExploreRequested?.Invoke(chosen);
        }
    }

    private void EditChosen()
    {
        if (Chosen is { } chosen)
        {
            EditRequested?.Invoke(chosen);
        }
    }

    private void DeleteChosen()
    {
        if (Chosen is { } chosen)
        {
            DeleteRequested?.Invoke(chosen);
        }
    }

    /// <summary>The button for the header above this panel.</summary>
    public Control Actions { get; }

    public event Action<Connection>? ConnectRequested;

    /// <summary>Raised to list the server's files in a page.</summary>
    public event Action<Connection>? ExploreRequested;

    /// <summary>Raised to change a connection, or with null to make one.</summary>
    public event Action<Connection?>? EditRequested;

    public event Action<Connection>? DeleteRequested;

    public void Show(IReadOnlyList<Connection> connections)
    {
        all = [.. connections.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)];
        filterBar.IsVisible = all.Count > 0;
        List();
    }

    private void List()
    {
        string words = filter.Text?.Trim() ?? string.Empty;
        list.Items.Clear();
        foreach (Connection connection in all.Where(c => c.Name.Contains(words, StringComparison.CurrentCultureIgnoreCase)
            || c.Address.Contains(words, StringComparison.CurrentCultureIgnoreCase)))
        {
            list.Items.Add(Row(connection));
        }
        note.IsVisible = list.Items.Count == 0;
        if (all.Count == 0)
        {
            note.Say(NoFolder ? NoFolderWords.NoConnections : "No connections are saved for this folder.", unchangeable is null ? Add : null, () => EditRequested?.Invoke(null));
        }
        else
        {
            note.Say("No connection matches.");
        }
    }

    private ListBoxItem Row(Connection connection)
    {
        Button edit = ToolButtons.Small(IconKeys.Edit, "Edit", () => EditRequested?.Invoke(connection));
        Button delete = ToolButtons.Small(IconKeys.Clear, "Delete", () => DeleteRequested?.Invoke(connection));
        if (unchangeable is not null)
        {
            Grey(edit, "Edit");
            Grey(delete, "Delete");
        }
        ListBoxItem item = new()
        {
            Content = ListRow.Content(FileLook.Icon(IconKeys.Server), null, connection.Name, connection.Address, actions: [edit, delete]),
            Tag = connection,
        };
        Tips.Text(item, $"Log in to {connection.Address}");
        return item;
    }
}
