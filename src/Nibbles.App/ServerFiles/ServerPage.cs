using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Core.Remote;
using Nibbles.Core.State;

namespace Nibbles.App.ServerFiles;

/// <summary>A server's folders as a page in the editor area: the path as crumbs over the listing, each entry a row with its
/// <c>ls -la</c> columns, and in the listing's place what is to be said where there is none (connecting, a folder that
/// cannot be read, a dropped session). The page only shows and tells what was asked; <see cref="ServerFilesController"/>
/// lists, opens and logs in.</summary>
internal sealed class ServerPage : ITab
{
    private readonly PanelView view = new() { Focusable = true };
    private readonly PathCrumbs crumbs = new();
    private readonly ListBox list = new() { Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };
    private readonly EmptyState note = new();
    private readonly Banner banner = new();
    private string folder = RemotePath.Root;

    public ServerPage(Connection connection)
    {
        Connection = connection;
        Button refresh = ToolButtons.Of(IconKeys.Rerun, ServerFilesWords.RefreshTip, () => RefreshRequested?.Invoke(), Shortcuts.RefreshFolder);
        DockPanel.SetDock(refresh, Dock.Right);
        crumbs.Typing(() => folder, typed => FolderRequested?.Invoke(typed));
        view.AddBar(new ToolbarRow { Children = { crumbs, refresh } });
        view.Children.Add(banner);
        view.Children.Add(new Panel { Children = { list, note } });
        ListKeys.Act(list, new ListActs { Open = OpenChosen, Up = () => UpRequested?.Invoke() });
        list.ContextMenu = new ContextMenu
        {
            Items =
            {
                ListMenus.Item(ServerFilesWords.Open, OpenChosen),
                ListMenus.Item(ServerFilesWords.CopyPath, CopyChosen),
            },
        };
        // The keys of the page that are no window's: the editor has them where it stands.
        view.AddHandler(InputElement.KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        ShowCrumbs();
    }

    public Connection Connection { get; }

    /// <summary>The folders seen, which Back and Forward go through.</summary>
    public Trail<string> Trail { get; } = new(StringComparer.Ordinal);

    /// <summary>The folder shown, or asked for where it could not be read.</summary>
    public string Folder => folder;

    /// <summary>Asked to list a path: a crumb's, or one typed (<c>~</c> and relative paths are the controller's to read).</summary>
    public event Action<string>? FolderRequested;

    public event Action? UpRequested;

    public event Action? RefreshRequested;

    public event Action<RemoteEntry>? OpenRequested;

    public event Action<RemoteEntry>? CopyPathRequested;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => Connection.Name;

    public bool IsDirty => false;

    public bool Pinned { get; set; }

    public string Path => ServerFilesWords.Key(Connection, folder);

    public Avalonia.Media.Geometry Glyph => FileLook.Icon(IconKeys.Server);

    public IBrush Tint => FileLook.Plain;

    public Control View => view;

    /// <summary>The rows shown, in order.</summary>
    public IEnumerable<RemoteEntry> Entries => list.Items.OfType<ListBoxItem>().Select(item => item.Tag).OfType<RemoteEntry>();

    /// <summary>What the page says in the listing's place, or null while it lists.</summary>
    public string? Said => note.IsVisible ? (note.Children.OfType<TextBlock>().FirstOrDefault()?.Text) : null;

    /// <summary>Says the page is logging in.</summary>
    public void ShowConnecting(string words)
    {
        list.Items.Clear();
        note.IsVisible = true;
        note.Working(words);
    }

    /// <summary>Lists a folder: each entry a row, its <c>ls</c> columns first.</summary>
    public void ShowFolder(string path, IReadOnlyList<RemoteEntry> entries, IReadOnlyList<string> lines)
    {
        bool focused = view.IsKeyboardFocusWithin;
        SetFolder(path);
        list.Items.Clear();
        for (int at = 0; at < entries.Count; at++)
        {
            list.Items.Add(Row(entries[at], lines[at]));
        }
        note.IsVisible = entries.Count == 0;
        note.Say(ServerFilesWords.EmptyFolder);
        if (entries.Count > 0)
        {
            list.SelectedIndex = 0;
        }
        if (focused || entries.Count > 0 && !crumbs.IsTyping)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!crumbs.IsTyping)
                {
                    (list.SelectedItem as Control ?? list).Focus();
                }
            });
        }
    }

    /// <summary>Says why there is no listing (the server's own words, a dropped session), with a link to what may help; the
    /// crumbs keep the path asked for.</summary>
    public void ShowNote(string path, string words, string? link = null, Action? act = null)
    {
        // The list holds the keys, or nothing does (a typed path's field has just gone): either way the view takes them.
        bool focused = !crumbs.IsTyping && (view.IsKeyboardFocusWithin
            || view.IsEffectivelyVisible && TopLevel.GetTopLevel(view)?.FocusManager?.GetFocusedElement() is null);
        SetFolder(path);
        list.Items.Clear();
        note.IsVisible = true;
        note.Say(words, link, act);
        if (focused)
        {
            // The list held the keys and is empty now: the page's own view keeps them, so Backspace, Alt+Up and Ctrl+L still work.
            Dispatcher.UIThread.Post(() =>
            {
                if (!crumbs.IsTyping)
                {
                    view.Focus();
                }
            });
        }
    }

    /// <summary>Shows a notice over the listing with what can be done about it, or takes it away.</summary>
    public void ShowBanner(string? text, params (string Label, Action Do)[] choices) => banner.Show(text, BannerKind.Warning, choices);

    /// <summary>Puts the typed path's field in the crumbs' place (Ctrl+L).</summary>
    public void TypePath() => crumbs.BeginTyping();

    private void SetFolder(string path)
    {
        folder = path;
        ShowCrumbs();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Path)));
    }

    private void ShowCrumbs() => crumbs.Show(RemotePath.Parts(folder).Select(part =>
        new Crumb(part.Name, _ => FolderRequested?.Invoke(part.Path))));

    private ListBoxItem Row(RemoteEntry entry, string line)
    {
        (Geometry glyph, IBrush tint) = entry.OpensAsFolder ? FileLook.Folder(false) : FileLook.File(entry.Name);
        string? detail = entry.Kind == RemoteKind.Link ? (entry.LeadsToFolder ? ServerFilesWords.LinkToFolder : ServerFilesWords.LinkToFile) : null;
        ListBoxItem item = new()
        {
            Content = ListRow.Content(glyph, tint, entry.Name, detail, before: line),
            Tag = entry,
        };
        Tips.Text(item, entry.FullPath);
        return item;
    }

    private RemoteEntry? Chosen => (list.SelectedItem as ListBoxItem)?.Tag as RemoteEntry;

    private void OpenChosen()
    {
        if (Chosen is { } chosen)
        {
            OpenRequested?.Invoke(chosen);
        }
    }

    private void CopyChosen()
    {
        if (Chosen is { } chosen)
        {
            CopyPathRequested?.Invoke(chosen);
        }
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (KeyWords.Gesture(Shortcuts.TypePath).Matches(e))
        {
            e.Handled = true;
            TypePath();
        }
        else if (KeyWords.Gesture(Shortcuts.FolderUp).Matches(e)
            || e is { Key: Key.Back, KeyModifiers: KeyModifiers.None } && ReferenceEquals(e.Source, view))
        {
            // Backspace is the list's own where a row has the focus; here the view itself has it (no listing to hold it).
            e.Handled = true;
            UpRequested?.Invoke();
        }
    }
}
