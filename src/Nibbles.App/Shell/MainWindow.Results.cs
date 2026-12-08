using Nibbles.App.Docking;
using Nibbles.App.Results;

namespace Nibbles.App.Shell;

/// <summary>The window as the Find window sees it (<see cref="IResultsHost"/>).</summary>
internal sealed partial class MainWindow : IResultsHost
{
    private readonly ResultsController results;

    void IResultsHost.OpenAt(string path, int line, int column, int length) => JumpTo(path, line, column, length);

    void IResultsHost.ShowPanel(bool shown)
    {
        if (shown)
        {
            tools.Show(ToolWindowIds.Find);
        }
        else if (tools.IsShown(ToolWindowIds.Find))
        {
            tools.Toggle(ToolWindowIds.Find);
        }
    }

    void IResultsHost.Say(string text) => StatusBar.Said = text;
}
