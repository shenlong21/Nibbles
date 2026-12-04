using Avalonia.Threading;
using Nibbles.App.FindInFiles;

namespace Nibbles.App.Shell;

/// <summary>The window as find in files sees it (<see cref="ISearchHost"/>).</summary>
internal sealed partial class MainWindow : ISearchHost
{
    void ISearchHost.SaveAll() => tabBar.SaveAll();

    void ISearchHost.OpenAt(string path, int line, int column, int length)
    {
        OpenFile(path);
        Dispatcher.UIThread.Post(() => Active?.Go(line, column, length));
    }
}
