using Avalonia.Controls;
using Nibbles.App.FindInFiles;
using Nibbles.App.Results;
using Nibbles.Core.Files;
using Nibbles.Core.History;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as find in files sees it (<see cref="ISearchHost"/>).</summary>
internal sealed partial class MainWindow : ISearchHost
{
    double ISearchHost.FontSize => settings.EditorSize;

    bool ISearchHost.KeepsFound => Themes.Current.Layout.FindInWindow;

    void ISearchHost.SaveAll() => tabBar.SaveAll();

    Window ISearchHost.Owner => this;

    EditorTab? ISearchHost.Editor(string path) => tabBar.All.OfType<EditorTab>().FirstOrDefault(tab => Paths.Same(tab.Path, path));

    void ISearchHost.Say(string text) => StatusBar.Said = text;

    void ISearchHost.KeepFile(string path, VersionKind kind) => history.KeepFile(path, kind);

    void ISearchHost.Keep(Found found) => results.Add(found);

    void ISearchHost.ShowPopup(PopupBox popup) => Popups.Show(popup);

    void ISearchHost.ClosePopup() => Popups.Close();

    void ISearchHost.OpenAt(string path, int line, int column, int length) => JumpTo(path, line, column, length);
}
