using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.App.FindInFiles;

namespace Nibbles.App.Shell;

/// <summary>The window as find in files sees it (<see cref="ISearchHost"/>).</summary>
internal sealed partial class MainWindow : ISearchHost
{
    double ISearchHost.FontSize => settings.FontSize;

    void ISearchHost.SaveAll() => tabBar.SaveAll();

    void ISearchHost.ShowPopup(Control popup)
    {
        CommandBox.Close();
        Popups.Show(popup);
    }

    void ISearchHost.ClosePopup() => Popups.Close();

    void ISearchHost.OpenAt(string path, int line, int column, int length)
    {
        OpenFile(path);
        Dispatcher.UIThread.Post(() => Active?.Go(line, column, length));
    }
}
