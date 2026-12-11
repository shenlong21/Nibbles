using Nibbles.App.Preferences;
using Avalonia.Controls;
using Nibbles.App.Explorer;
using Nibbles.Core.Files;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the explorer sees it (<see cref="IExplorerHost"/>).</summary>
internal sealed partial class MainWindow : IExplorerHost
{
    Window IExplorerHost.Owner => this;

    EditorTab? IExplorerHost.ActiveEditor => Active;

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

    IEnumerable<ITab> IExplorerHost.OpenTabs => tabBar.All;

    void IExplorerHost.OpenFile(string path) => OpenFile(path);

    void IExplorerHost.CompareFiles(string left, string right) => scm.CompareFiles(left, right);

    void IExplorerHost.PickFile(string title, Action<string> then) => PickFile(title, then);

    void IExplorerHost.CloseEditor(EditorTab tab) => tabBar.Remove(tab);

    bool IExplorerHost.CanLeave() => tabBar.CanLeave();

    void IExplorerHost.Try(Action work) => Try(work);

    void IExplorerHost.Say(string text) => StatusBar.Said = text;

    void IExplorerHost.CopyText(string text) => CopyText(text);

    void IExplorerHost.ShowInFileManager(string path) => ShowInFileManager(path);

    void IExplorerHost.TerminalHere(string folder) => TerminalHere(folder);

    void IExplorerHost.FindIn(string folder) => search.Start(null, folder);

    bool IExplorerHost.CanIgnore(string path) => scm.CanIgnore(path);

    void IExplorerHost.Ignore(string path) => scm.Ignore(path);

    async Task<bool> IExplorerHost.ConfirmDeleteAsync(string name)
    {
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
