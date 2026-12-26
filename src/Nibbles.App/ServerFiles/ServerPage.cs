using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.State;

namespace Nibbles.App.ServerFiles;

/// <summary>Rows of a server's page being dragged: the connection they are on, so that only a page of the same server takes
/// them (a move is a rename on one server), and the rows.</summary>
/// <param name="ConnectionId">The connection whose page the rows were dragged from.</param>
/// <param name="Entries">The rows dragged, as the page listed them.</param>
internal sealed record ServerDrag(Guid ConnectionId, IReadOnlyList<RemoteEntry> Entries);

/// <summary>A server's folders as a page in the editor area: the path as crumbs over the listing, each entry a row with its
/// <c>ls -la</c> columns, and in the listing's place what is to be said where there is none (connecting, a folder that
/// cannot be read, a dropped session). The page only shows and tells what was asked; <see cref="ServerFilesController"/>
/// lists, opens and logs in.</summary>
internal sealed class ServerPage : ITab
{
    private readonly PanelView view = new() { Focusable = true };
    private readonly PathCrumbs crumbs = new();
    private readonly ListBox list = new() { Background = Brushes.Transparent, Classes = { StyleClasses.Rows }, SelectionMode = SelectionMode.Multiple };
    private readonly EmptyState note = new();
    private readonly Banner banner = new();
    private string folder = RemotePath.Root;

    public ServerPage(Connection connection)
    {
        Connection = connection;
        Button refresh = ToolButtons.Of(IconKeys.Rerun, ServerFilesWords.RefreshTip, () => RefreshRequested?.Invoke(), Shortcuts.RefreshFolder);
        Button newFolder = ToolButtons.Of(IconKeys.NewFolder, ServerFilesWords.NewFolderTip, () => NewRequested?.Invoke(true));
        Button newFile = ToolButtons.Of(IconKeys.NewFile, ServerFilesWords.NewFileTip, () => NewRequested?.Invoke(false));
        Button upload = ToolButtons.Of(IconKeys.Upload, ServerFilesWords.UploadTip, () => UploadRequested?.Invoke(false));
        Button terminal = ToolButtons.Of(IconKeys.Terminal, ServerFilesWords.TerminalTip(connection.Name), () => TerminalRequested?.Invoke());
        DockPanel.SetDock(refresh, Dock.Right);
        DockPanel.SetDock(upload, Dock.Right);
        DockPanel.SetDock(newFolder, Dock.Right);
        DockPanel.SetDock(newFile, Dock.Right);
        DockPanel.SetDock(terminal, Dock.Right);
        crumbs.Typing(() => folder, typed => FolderRequested?.Invoke(typed));
        view.AddBar(new ToolbarRow { Children = { crumbs, refresh, upload, newFolder, newFile, terminal } });
        view.Children.Add(banner);
        // The listing and what stands in its place are one place for a drop: an empty folder takes files too.
        Panel body = new() { Children = { list, note } };
        view.Children.Add(body);
        ListKeys.Act(list, new ListActs
        {
            Open = OpenChosen,
            Up = () => UpRequested?.Invoke(),
            Edit = RenameChosen,
            Remove = DeleteChosen,
            Cut = CutChosen,
            Paste = () => PasteRequested?.Invoke(),
        });
        // Filled as it opens, for the rows chosen and what there is to paste.
        ContextMenu menu = new();
        menu.Opening += (_, _) => FillMenu(menu);
        list.ContextMenu = menu;
        DragAndDrop.Source(list, _ => Chosen.Count == 0 ? null : new DragItems([], new ServerDrag(Connection.Id, Chosen)));
        DragAndDrop.Target(body, WhatDropDoes, Dropped);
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

    /// <summary>Asked to make a file (false) or a folder (true) in the folder shown.</summary>
    public event Action<bool>? NewRequested;

    public event Action<RemoteEntry>? RenameRequested;

    public event Action<IReadOnlyList<RemoteEntry>>? DeleteRequested;

    public event Action<IReadOnlyList<RemoteEntry>>? CutRequested;

    public event Action? PasteRequested;

    /// <summary>Asked to copy the paths of the rows chosen (the folder shown where none is), as they are (false) or as
    /// <c>user@host:/path</c> (true).</summary>
    public event Action<IReadOnlyList<RemoteEntry>, bool>? CopyPathRequested;

    /// <summary>Rows of this page dropped on a folder row of it: the rows and the folder.</summary>
    public event Action<IReadOnlyList<RemoteEntry>, RemoteEntry>? DroppedRows;

    /// <summary>Asked to upload files (false) or a folder (true) of this computer, chosen through the system's picker.</summary>
    public event Action<bool>? UploadRequested;

    /// <summary>Asked to download the rows chosen into a folder of this computer, chosen through the system's picker.</summary>
    public event Action<IReadOnlyList<RemoteEntry>>? DownloadRequested;

    /// <summary>Files or folders of this computer dropped on the page: their paths, and the folder row they were dropped on
    /// (null where it was the page, so the folder shown takes them).</summary>
    public event Action<IReadOnlyList<string>, RemoteEntry?>? DroppedFiles;

    /// <summary>Asked for the server's terminal, in the folder shown (the header's Terminal).</summary>
    public event Action? TerminalRequested;

    /// <summary>Asked to run a script of this page in the server's terminal; true where it is not executable for this login and
    /// its run bit is to be added first (Make Executable and Run).</summary>
    public event Action<RemoteEntry, bool>? RunRequested;

    /// <summary>Asked to set the arguments a script runs with.</summary>
    public event Action<RemoteEntry>? ArgumentsRequested;

    /// <summary>Asked to add the run bits (true) or take them away (false) of the files given: the files that would change.</summary>
    public event Action<IReadOnlyList<RemoteEntry>, bool>? ModeRequested;

    /// <summary>The numbers this page's login runs as, from the server's <c>passwd</c> and <c>group</c> (null where they do not
    /// list it): what Run is offered by. The controller sets it with each listing.</summary>
    public LoginIds? Login { get; set; }

    /// <summary>What says why Paste is not offered, or null where it is: the controller knows what was cut.</summary>
    public Func<string?> PasteWhy { get; set; } = static () => ServerFilesWords.NothingCut;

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

    /// <summary>What the notice over the listing says, or null where there is none.</summary>
    public string? Notice => banner.IsVisible ? banner.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(words => !words.GetVisualAncestors().OfType<Button>().Any())?.Text : null;

    /// <summary>What the page says in the listing's place, or null while it lists.</summary>
    public string? Said => note.IsVisible ? (note.Children.OfType<TextBlock>().FirstOrDefault()?.Text) : null;

    /// <summary>Says the page is logging in.</summary>
    public void ShowConnecting(string words)
    {
        list.Items.Clear();
        note.IsVisible = true;
        note.Working(words);
    }

    /// <summary>The names of the rows chosen, in the order they are listed.</summary>
    public IReadOnlyList<string> ChosenNames => [.. Chosen.Select(entry => entry.Name)];

    /// <summary>Lists a folder: each entry a row, its <c>ls</c> columns first. The rows named in <paramref name="keep"/> that
    /// are still there are chosen again (the first row where none is, or where nothing was asked to be kept).</summary>
    public void ShowFolder(string path, IReadOnlyList<RemoteEntry> entries, IReadOnlyList<IReadOnlyList<string>> columns, IReadOnlyCollection<string>? keep = null)
    {
        bool focused = view.IsKeyboardFocusWithin;
        bool same = path == folder;
        SetFolder(path);
        list.Items.Clear();
        for (int at = 0; at < entries.Count; at++)
        {
            list.Items.Add(Row(entries[at], columns[at]));
        }
        note.IsVisible = entries.Count == 0;
        note.Say(ServerFilesWords.EmptyFolder);
        if (entries.Count > 0)
        {
            list.SelectedItems?.Clear();
            ListBoxItem[] kept = keep is null || !same ? [] : [.. list.Items.OfType<ListBoxItem>().Where(item => item.Tag is RemoteEntry entry && keep.Contains(entry.Name))];
            if (kept.Length == 0)
            {
                list.SelectedIndex = 0;
            }
            foreach (ListBoxItem item in kept)
            {
                list.SelectedItems?.Add(item);
            }
        }
        if (focused || entries.Count > 0 && !crumbs.IsTyping)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!crumbs.IsTyping)
                {
                    (list.SelectedItem as Control ?? view).Focus();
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

    private ListBoxItem Row(RemoteEntry entry, IReadOnlyList<string> columns)
    {
        (Geometry glyph, IBrush tint) = entry.OpensAsFolder ? FileLook.Folder(false) : FileLook.File(entry.Name);
        string? detail = entry.Kind == RemoteKind.Link ? (entry.LeadsToFolder ? ServerFilesWords.LinkToFolder : ServerFilesWords.LinkToFile) : null;
        ListBoxItem item = new()
        {
            Content = ListRow.Content(glyph, tint, entry.Name, detail, before: new RowColumns(columns, RemoteListing.GoOrder)),
            Tag = entry,
            DataContext = entry,
        };
        // The columns too: a narrow page leaves some out.
        Tips.Text(item, $"{entry.FullPath}\n{string.Concat(columns)}");
        return item;
    }

    /// <summary>The rows chosen, in the order they are listed.</summary>
    private IReadOnlyList<RemoteEntry> Chosen => [.. list.Items.OfType<ListBoxItem>().Where(item => item.IsSelected).Select(item => item.Tag).OfType<RemoteEntry>()];

    private void OpenChosen()
    {
        if (Chosen is [var only])
        {
            OpenRequested?.Invoke(only);
        }
    }

    private void RenameChosen()
    {
        if (Chosen is [var only])
        {
            RenameRequested?.Invoke(only);
        }
    }

    private void DeleteChosen()
    {
        if (Chosen is { Count: > 0 } rows)
        {
            DeleteRequested?.Invoke(rows);
        }
    }

    private void CutChosen()
    {
        if (Chosen is { Count: > 0 } rows)
        {
            CutRequested?.Invoke(rows);
        }
    }

    /// <summary>The right-click menu, in the Explorer's order, for the rows chosen as it opens; an item that cannot run is
    /// greyed and says why in its tip.</summary>
    private void FillMenu(ContextMenu menu)
    {
        IReadOnlyList<RemoteEntry> rows = Chosen;
        string? pasteWhy = PasteWhy();
        menu.Items.Clear();
        List<Control> top = [ListMenus.Item(ServerFilesWords.Open, OpenChosen, enabled: rows.Count == 1, why: rows.Count == 0 ? ServerFilesWords.NothingChosen : ServerFilesWords.OneRowOnly)];
        top.AddRange(RunItems(rows));
        foreach (Control item in top.Concat(new Control[]
        {
            new Separator(),
            ListMenus.Item(ServerFilesWords.NewFile, () => NewRequested?.Invoke(false)),
            ListMenus.Item(ServerFilesWords.NewFolder, () => NewRequested?.Invoke(true)),
            ListMenus.Item(ServerFilesWords.UploadFiles, () => UploadRequested?.Invoke(false)),
            ListMenus.Item(ServerFilesWords.UploadFolder, () => UploadRequested?.Invoke(true)),
            ListMenus.Item(ServerFilesWords.DownloadItem, () => DownloadRequested?.Invoke(rows), enabled: rows.Count > 0, why: ServerFilesWords.NothingChosen),
            new Separator(),
            ListMenus.Item(ServerFilesWords.Cut, CutChosen, Shortcuts.Cut, rows.Count > 0, ServerFilesWords.NothingChosen),
            ListMenus.Item(ServerFilesWords.Paste, () => PasteRequested?.Invoke(), Shortcuts.Paste, pasteWhy is null, pasteWhy),
            new Separator(),
            ListMenus.Item(ServerFilesWords.CopyPath, () => CopyPathRequested?.Invoke(rows, false)),
            ListMenus.Item(ServerFilesWords.CopyAsScp, () => CopyPathRequested?.Invoke(rows, true)),
            new Separator(),
        }).Concat(ModeItems(rows)).Concat(new Control[]
        {
            ListMenus.Item(ServerFilesWords.RenameItem, RenameChosen, ListKeys.EditKeys, rows.Count == 1, rows.Count == 0 ? ServerFilesWords.NothingChosen : ServerFilesWords.OneRowOnly),
            ListMenus.Item(ServerFilesWords.DeleteItem, DeleteChosen, ListKeys.RemoveKeys, rows.Count > 0, ServerFilesWords.NothingChosen),
        }))
        {
            menu.Items.Add(item);
        }
    }

    /// <summary>Whether a row is a shell script this page may offer to run: a regular file that <see cref="Languages"/> says
    /// runs on a server.</summary>
    private static bool IsScript(RemoteEntry entry) => entry.Kind == RemoteKind.File && Languages.Of(entry.Name)?.RunsOnServer == true;

    /// <summary>Run (where this login may run the script) or Make Executable and Run (where it may not), and Set Arguments… (while scripts' arguments are on),
    /// for a shell script among the rows chosen; greyed where several rows are chosen, and on a link, which is neither run nor
    /// given a mode.</summary>
    private IEnumerable<Control> RunItems(IReadOnlyList<RemoteEntry> rows)
    {
        RemoteEntry? script = rows.FirstOrDefault(IsScript);
        RemoteEntry? link = script is null ? rows.FirstOrDefault(row => row.Kind == RemoteKind.Link && Languages.Of(row.Name)?.RunsOnServer == true) : null;
        if (script is null && link is null)
        {
            yield break;
        }
        bool one = rows.Count == 1;
        string? why = link is not null ? ServerFilesWords.LinkNotRun : ServerFilesWords.OneRowOnly;
        bool enabled = one && link is null;
        bool may = script is not null && RemoteRun.MayRun(script, Login);
        RemoteEntry target = script ?? link!;
        yield return may || script is null
            ? ListMenus.Item(ServerFilesWords.Run, () => RunRequested?.Invoke(target, false), enabled: enabled, why: why)
            : ListMenus.Item(ServerFilesWords.MakeExecutableAndRun, () => RunRequested?.Invoke(target, true), enabled: enabled, why: why);
        if (AppFeatures.ScriptArguments.IsOn)
        {
            yield return ListMenus.Item(ServerFilesWords.SetArguments, () => ArgumentsRequested?.Invoke(target), enabled: enabled, why: why);
        }
    }

    /// <summary>Make Executable where a chosen file lacks a run bit it could take, Remove Executable where one has a run bit
    /// (both for a mix, each acting on the files it changes); where neither applies, Make Executable greyed with the reason.
    /// Folders and links are left alone.</summary>
    private IEnumerable<Control> ModeItems(IReadOnlyList<RemoteEntry> rows)
    {
        RemoteEntry[] files = [.. rows.Where(row => row.Kind == RemoteKind.File)];
        RemoteEntry[] adds = [.. files.Where(file => RemoteRun.WithRun(file.Mode) != file.Mode)];
        RemoteEntry[] removes = [.. files.Where(file => RemoteRun.IsExecutable(file.Mode))];
        if (adds.Length > 0)
        {
            yield return ListMenus.Item(ServerFilesWords.MakeExecutable, () => ModeRequested?.Invoke(adds, true));
        }
        if (removes.Length > 0)
        {
            yield return ListMenus.Item(ServerFilesWords.RemoveExecutable, () => ModeRequested?.Invoke(removes, false));
        }
        if (adds.Length == 0 && removes.Length == 0)
        {
            yield return ListMenus.Item(ServerFilesWords.MakeExecutable, () => { }, enabled: false,
                why: rows.Count == 0 ? ServerFilesWords.NothingChosen : files.Length == 0 ? ServerFilesWords.OnlyFilesHaveModes : ServerFilesWords.NoOneMayRead);
        }
        yield return new Separator();
    }

    /// <summary>What a drag would do over a place: files of this computer (the Explorer's rows, or the system's file manager's)
    /// are uploaded, to the folder row they are over (which is marked) or else the folder shown (no row marked, over a file's
    /// row too); rows of this page move into a folder row they are not themselves and that is not under them; anything else is
    /// not taken here.</summary>
    private DropTake WhatDropDoes(DropPlace place, DragItems items)
    {
        if (items.Own is null)
        {
            if (items.LocalPaths.Count == 0)
            {
                return DropTake.None;
            }
            return place.Item is RemoteEntry { OpensAsFolder: true } ? DragDropEffects.Copy : DropTake.Anywhere(DragDropEffects.Copy);
        }
        if (items.Own is not ServerDrag { } drag || drag.ConnectionId != Connection.Id || place.Item is not RemoteEntry { OpensAsFolder: true } target)
        {
            return DropTake.None;
        }
        return drag.Entries.Any(row => RemotePath.Within(target.FullPath, row.FullPath)) ? DropTake.None : DragDropEffects.Move;
    }

    private void Dropped(DropPlace place, DragItems items)
    {
        if (items.Own is null)
        {
            DroppedFiles?.Invoke(items.LocalPaths, place.Item is RemoteEntry { OpensAsFolder: true } row ? row : null);
        }
        else if (items.Own is ServerDrag drag && place.Item is RemoteEntry target)
        {
            DroppedRows?.Invoke(drag.Entries, target);
        }
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (KeyWords.Gesture(Shortcuts.TypePath).Matches(e))
        {
            e.Handled = true;
            TypePath();
        }
        else if (KeyWords.Gesture(Shortcuts.Paste).Matches(e) && ReferenceEquals(e.Source, view))
        {
            // An empty folder has no row to hold the keys, and it is where a paste is most wanted.
            e.Handled = true;
            PasteRequested?.Invoke();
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
