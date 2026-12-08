using Nibbles.App.Modes;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the editors' modes see it (<see cref="IModesHost"/>), and the text's size.</summary>
internal sealed partial class MainWindow : IModesHost
{
    private ModesController modes = null!;

    EditorTab? IModesHost.Active => Active;

    IEnumerable<EditorTab> IModesHost.Editors => tabBar.All.OfType<EditorTab>();

    void IModesHost.ShowMode(string text) => modeStatus.Text = text;

    void IModesHost.Say(string text) => StatusBar.Said = text;

    void IModesHost.SaveAll() => tabBar.SaveAll();

    void IModesHost.Close(EditorTab tab) => tabBar.Close(tab);

    void IModesHost.Open(string path)
    {
        string full = Path.GetFullPath(path, Folder);
        if (File.Exists(full))
        {
            OpenFile(full);
        }
        else
        {
            StatusBar.Said = $"There is no file {path}.";
        }
    }

    void IModesHost.Reformat()
    {
        if (actions.FormatDocument.Can())
        {
            actions.FormatDocument.Run();
        }
    }

    /// <summary>Makes the text larger or smaller by a step; no step is back to the theme's size, or the one Nibbles began
    /// with.</summary>
    private void Zoom(int steps)
    {
        if (steps == 0)
        {
            settings.FontSize = TextSizes.EditorFirst;
            settings.FontSizeChosen = false;
            ApplyFontSize();
            settings.Save();
        }
        else
        {
            SetFontSize(Math.Clamp(settings.EditorSize + steps, TextSizes.EditorLeast, TextSizes.EditorMost));
        }
        StatusBar.Said = $"Text size {settings.EditorSize}";
    }
}
