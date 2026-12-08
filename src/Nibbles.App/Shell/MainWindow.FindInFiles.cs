using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.App.FindInFiles;
using Nibbles.Core.Files;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as find in files sees it (<see cref="ISearchHost"/>).</summary>
internal sealed partial class MainWindow : ISearchHost
{
    double ISearchHost.FontSize => settings.FontSize;

    void ISearchHost.SaveAll() => tabBar.SaveAll();

    Window ISearchHost.Owner => this;

    EditorTab? ISearchHost.Editor(string path) => tabBar.All.OfType<EditorTab>().FirstOrDefault(tab => Paths.Same(tab.Path, path));

    void ISearchHost.Say(string text) => StatusBar.Said = text;

    void ISearchHost.ShowPopup(Control popup) => Popups.Show(popup);

    void ISearchHost.ClosePopup() => Popups.Close();

    void ISearchHost.OpenAt(string path, int line, int column, int length)
    {
        OpenFile(path);
        Dispatcher.UIThread.Post(() => Active?.Go(line, column, length));
    }
}
