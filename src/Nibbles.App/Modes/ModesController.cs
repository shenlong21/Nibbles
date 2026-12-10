using Nibbles.App.Preferences;
using Avalonia.Threading;
using Nibbles.Editor;
using Passenger.Editor;

namespace Nibbles.App.Modes;

/// <summary>What the editors' modes ask of the window.</summary>
internal interface IModesHost
{
    EditorTab? Active { get; }

    IEnumerable<EditorTab> Editors { get; }

    /// <summary>Shows in the status bar the modes the editor shown is in; empty for none.</summary>
    void ShowMode(string text);

    void Say(string text);

    void SaveAll();

    void Close(EditorTab tab);

    void Open(string path);

    void Reformat();
}

/// <summary>The ways an editor can behave other than as it first does: whitespace shown, Vim keys, column selection and
/// overwrite. It gives every editor the settings, says in the status bar which mode is on (a mode that does not show is a
/// fault the person cannot see), and does what Vim mode asks of the window (<c>:w</c>, <c>:q</c>, <c>:e</c>).</summary>
internal sealed class ModesController(IModesHost host, Settings settings)
{
    // What one file yanks, another puts.
    private readonly VimRegisters registers = new();

    public void Configure(EditorTab tab)
    {
        CodeEditor editor = tab.Editor;
        editor.ShowWhitespaces = settings.ShowWhitespace;
        editor.VimRegisters = registers;
        editor.UsesVim = settings.VimKeys;
        editor.ModesChanged += (_, _) => Show();
        editor.VimModeChanged += (_, _) => Show();
        editor.VimSaid += (_, said) => host.Say(said.Text.Shown);
        // Asked while the editor is still taking the key: closing its tab waits for that to end.
        editor.VimAsked += (_, asked) => Dispatcher.UIThread.Post(() => Do(tab, asked));
    }

    /// <summary>Gives every editor the whitespace and Vim choices that hold now, whoever changed them.</summary>
    public void FollowSettings()
    {
        foreach (EditorTab tab in host.Editors)
        {
            tab.Editor.ShowWhitespaces = settings.ShowWhitespace;
            tab.Editor.UsesVim = settings.VimKeys;
        }
        Show();
    }

    public void ToggleWhitespace()
    {
        // The editors follow where the change is heard (FollowSettings).
        settings.Change(Declared.ShowWhitespace, !settings.ShowWhitespace);
        host.Say(settings.ShowWhitespace ? "Whitespace shown" : "Whitespace hidden");
    }

    public void ToggleVim()
    {
        settings.Change(Declared.VimKeys, !settings.VimKeys);
        host.Say(settings.VimKeys ? "Vim keys on" : "Vim keys off");
    }

    /// <summary>Leaves column selection and overwrite, which the status bar's item does when clicked.</summary>
    public void Leave()
    {
        if (host.Active?.Editor is { } editor)
        {
            editor.ColumnMode = false;
            editor.Overwrite = false;
            editor.Focus();
        }
    }

    public void Show()
    {
        if (host.Active?.Editor is not { } editor)
        {
            host.ShowMode(string.Empty);
            return;
        }
        List<string> modes = [];
        if (editor.VimModeShown is { } mode)
        {
            modes.Add(editor.VimCommandLine ?? $"{Name(mode)} {editor.VimPending}".TrimEnd());
        }
        if (editor.ColumnMode)
        {
            modes.Add("Column selection");
        }
        if (editor.Overwrite)
        {
            modes.Add("Overwrite");
        }
        host.ShowMode(string.Join(" · ", modes));
    }

    private static string Name(VimMode mode) => mode switch
    {
        VimMode.Insert => "INSERT",
        VimMode.Replace => "REPLACE",
        VimMode.Normal => "NORMAL",
        VimMode.VisualLine => "VISUAL LINE",
        VimMode.VisualBlock => "VISUAL BLOCK",
        _ => mode.ToString().ToUpperInvariant(),
    };

    private void Do(EditorTab tab, VimRequest asked)
    {
        switch (asked.Kind)
        {
            case VimRequestKind.Save:
                tab.Save();
                break;
            case VimRequestKind.SaveAll:
                host.SaveAll();
                break;
            case VimRequestKind.SaveAndClose:
                tab.Save();
                host.Close(tab);
                break;
            case VimRequestKind.Close:
                host.Close(tab);
                break;
            case VimRequestKind.Open when asked.Path is { Length: > 0 } path:
                host.Open(path);
                break;
            case VimRequestKind.Reformat:
                host.Reformat();
                break;
            default:
                host.Say("Nibbles does not have that Vim command.");
                break;
        }
    }
}
