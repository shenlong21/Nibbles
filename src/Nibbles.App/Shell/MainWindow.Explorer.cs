using Nibbles.App.Preferences;
using Avalonia.Controls;
using Nibbles.App.Explorer;
using Nibbles.App.ServerFiles;
using Nibbles.Core.Files;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the explorer sees it (<see cref="IExplorerHost"/>).</summary>
internal sealed partial class MainWindow : IExplorerHost
{
    Window IExplorerHost.Owner => this;

    EditorTab? IExplorerHost.ActiveEditor => ActiveLocal;

    bool IExplorerHost.FollowsEditor
    {
        get => settings.AlwaysSelectOpenedFile;
        set
        {
            // Following is taken up where the change is heard (SettingChanged).
            settings.Change(Declared.AlwaysSelectOpenedFile, value);
        }
    }

    bool IExplorerHost.OpensOnOneClick => settings.OpenOnOneClick;

    void IExplorerHost.ShowSettings(string page, Nibbles.Core.Preferences.Setting<Settings> row) => ShowSettings(page, row);

    IEnumerable<ITab> IExplorerHost.OpenTabs => LocalTabs;

    void IExplorerHost.OpenFile(string path) => OpenFile(path);

    void IExplorerHost.CompareFiles(string left, string right) => scm.CompareFiles(left, right);

    void IExplorerHost.PickFile(string title, Action<string> then) => PickFile(title, then);

    void IExplorerHost.CloseEditor(EditorTab tab) => tabBar.Remove(tab);

    bool IExplorerHost.CanLeave() => tabBar.CanLeave();

    void IExplorerHost.Try(Action work) => Try(work);

    void IExplorerHost.Say(string text) => StatusBar.Said = text;

    /// <summary>A file or folder was moved or renamed: what the bookmarks, the recent files and the scripts' arguments hold under
    /// it goes with it.</summary>
    void IExplorerHost.Moved(string from, string to)
    {
        bookmarks.Moved(from, to);
        recentFiles.Moved(from, to);
        scriptArguments.Moved(from, to);
    }

    IDisposable IExplorerHost.Reopening() => recentFiles.Carrying();

    /// <summary>A file or folder was deleted: what the bookmarks, the recent files and the scripts' arguments hold under it is
    /// dropped.</summary>
    void IExplorerHost.Removed(string path)
    {
        bookmarks.Removed(path);
        recentFiles.Removed(path);
        scriptArguments.Removed(path);
    }

    bool IExplorerHost.CanTake(DragItems items) => server.CanTake(items);

    void IExplorerHost.Take(DragItems items, string folder)
    {
        if (items.Own is ServerDrag drag)
        {
            server.Download(drag, folder);
        }
    }

    void IExplorerHost.CopyText(string text) => CopyText(text);

    void IExplorerHost.ShowInFileManager(string path) => ShowInFileManager(path);

    void IExplorerHost.TerminalHere(string folder) => TerminalHere(folder);

    void IExplorerHost.FindIn(string folder) => search.Start(null, folder);

    bool IExplorerHost.CanIgnore(string path) => scm.CanIgnore(path);

    void IExplorerHost.Ignore(string path) => scm.Ignore(path);

    /// <summary>Answers for the person where a dialog would ask for a name; a test gives another way to answer.</summary>
    internal Func<string, string, Task<string?>>? NameAsker { get; set; }

    /// <summary>Answers whether to delete; a test gives another way to answer.</summary>
    internal Func<string, Task<bool>>? DeleteAnswer { get; set; }

    /// <summary>Takes a file away; a test puts it nowhere near the Recycle Bin.</summary>
    internal Action<string>? Remover { get; set; }

    async Task<string?> IExplorerHost.AskNameAsync(string title, string current) =>
        NameAsker is { } answer ? await answer(title, current) : await Dialogs.AskAsync(this, title, current);

    void IExplorerHost.Remove(string path)
    {
        if (Remover is { } own)
        {
            own(path);
        }
        else
        {
            Trash.Remove(path);
        }
    }

    async Task<bool> IExplorerHost.ConfirmDeleteAsync(string name)
    {
        if (DeleteAnswer is { } answer)
        {
            return await answer(name);
        }
        if (!Trash.Keeps)
        {
            return await Dialogs.ConfirmAsync(this, "Delete", $"Delete {name}? It cannot be taken back.", "Delete");
        }
        if (settings.DeleteUnasked)
        {
            return true;
        }
        CheckBox never = Dialogs.NeverAgain();
        bool agreed = await Dialogs.ConfirmAsync(this, "Delete", $"Move {name} to the Recycle Bin?", "Delete", never: never);
        if (agreed && never.IsChecked == true)
        {
            settings.Change(Declared.DeleteUnasked, true);
        }
        return agreed;
    }
}
