using Nibbles.App.SourceControl;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>What the editor settings (size, spacing, ligatures, line numbers, wheel zoom, wrapping) put on every open view of
/// code.</summary>
internal sealed partial class MainWindow
{
    /// <summary>The settings the window holds, for a test to change.</summary>
    internal Settings Held => settings;

    /// <summary>What the settings say an editor looks like now.</summary>
    private EditorLook Look() => new(settings.EditorSize, settings.LineSpacing, settings.Ligatures, settings.LineNumbers, settings.WheelZoom, settings.WordWrap);

    /// <summary>Gives every open view of code what the settings hold now: the size (another theme may bring its own), the
    /// spacing of lines, ligatures, line numbers, wheel zoom and whether long lines wrap. A new editor is given the same where
    /// its tab is made.</summary>
    private void FollowEditorSettings()
    {
        EditorLook look = Look();
        foreach (EditorTab tab in tabBar.All.OfType<EditorTab>())
        {
            CodeEditors.Apply(tab.Editor, look);
        }
        foreach (DiffTab diff in tabBar.All.OfType<DiffTab>())
        {
            diff.FontSize = look.Size;
        }
        terminal.FontSize = look.Size;
    }
}
