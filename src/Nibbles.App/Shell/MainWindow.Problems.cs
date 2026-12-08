using Avalonia.Input.Platform;
using Avalonia.Threading;
using Nibbles.App.Docking;
using Nibbles.App.Problems;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as Problems sees it (<see cref="IProblemsHost"/>).</summary>
internal sealed partial class MainWindow : IProblemsHost
{
    string IProblemsHost.Folder => Folder;

    IEnumerable<EditorTab> IProblemsHost.OpenEditors => tabBar.All.OfType<EditorTab>();

    EditorTab? IProblemsHost.Current => Active;

    void IProblemsHost.OpenAt(string path, int line, int column, int length)
    {
        OpenFile(path);
        Dispatcher.UIThread.Post(() => Active?.Go(line, column, length));
    }

    void IProblemsHost.ShowPanel(bool shown)
    {
        if (shown)
        {
            tools.Show(ToolWindowIds.Problems);
        }
        else if (tools.IsShown(ToolWindowIds.Problems))
        {
            tools.Toggle(ToolWindowIds.Problems);
        }
    }

    void IProblemsHost.Copy(string text) => _ = Clipboard?.SetTextAsync(text);

    void IProblemsHost.Say(string text) => StatusBar.Said = text;
}
