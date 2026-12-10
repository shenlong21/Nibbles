using Nibbles.App.SourceControl;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>What the editor settings (size, wrapping) put on every open view of code.</summary>
internal sealed partial class MainWindow
{
    /// <summary>Gives every open view of code what the settings hold now: the size (another theme may bring its own) and
    /// whether long lines wrap.</summary>
    private void FollowEditorSettings()
    {
        double size = settings.EditorSize;
        foreach (EditorTab tab in tabBar.All.OfType<EditorTab>())
        {
            tab.Editor.FontSize = size;
            tab.Editor.SoftWrap = settings.WordWrap;
        }
        foreach (DiffTab diff in tabBar.All.OfType<DiffTab>())
        {
            diff.FontSize = size;
        }
        terminal.FontSize = size;
    }
}
