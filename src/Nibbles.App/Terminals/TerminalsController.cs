using Avalonia.Controls;
using Nibbles.App.Editors;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Terminals;

/// <summary>The terminal panel under the editors: showing and hiding it at the height it was left at, a new terminal, a
/// script or a selection run in one, a login to a server, and the terminals' text size. Terminals moved into the tab bar
/// stay the window's to place; their text size is set here too.</summary>
internal sealed class TerminalsController
{
    private readonly ITerminalsHost host;
    private readonly TerminalPanel panel;
    private readonly Control splitter;
    private readonly Button strip;
    private readonly RowDefinition gap;
    private readonly RowDefinition row;
    private readonly string runFolder = Path.Combine(Path.GetTempPath(), "nibbles-run", Guid.NewGuid().ToString("N"));
    private GridLength height = new(Sizes.PanelFirst);

    public TerminalsController(ITerminalsHost host, TerminalPanel panel, Control splitter, Button strip, RowDefinition gap, RowDefinition row)
    {
        this.host = host;
        this.panel = panel;
        this.splitter = splitter;
        this.strip = strip;
        this.gap = gap;
        this.row = row;
        panel.TerminalFontSize = host.FontSize;
        panel.HideRequested += () => Show(false);
    }

    /// <summary>Raised when a terminal's login asks for its server's password on the clipboard.</summary>
    public event Action<Connection>? CopyRequested
    {
        add => panel.CopyRequested += value;
        remove => panel.CopyRequested -= value;
    }

    /// <summary>The folder a new terminal starts in.</summary>
    public string Folder
    {
        set => panel.Folder = value;
    }

    public bool IsShown => panel.IsVisible;

    /// <summary>The panel's height: as it is while shown, as it will come back while hidden.</summary>
    public double Height
    {
        get => panel.IsVisible ? row.Height.Value : height.Value;
        set => height = new GridLength(Math.Clamp(value, Sizes.PanelLeast, Sizes.PanelMost));
    }

    /// <summary>The text size of every terminal, in the panel and in the tab bar.</summary>
    public double FontSize
    {
        set
        {
            panel.TerminalFontSize = value;
            foreach (TerminalTab terminal in host.OpenTabs.OfType<TerminalTab>())
            {
                terminal.Handle.View.FontSize = value;
            }
        }
    }

    public void Show(bool shown)
    {
        if (!shown && panel.IsVisible)
        {
            height = row.Height;
        }
        if (shown != panel.IsVisible)
        {
            row.Height = shown ? height : new GridLength(0);
            row.MinHeight = shown ? Sizes.PanelLeast : 0;
            gap.Height = new GridLength(shown ? Gaps.Tight : 0);
        }
        panel.IsVisible = shown;
        splitter.IsVisible = shown;
        strip.Classes.Set(StyleClasses.Active, shown);
    }

    /// <summary>Shows the panel, at a terminal (a new one if there is none), or hides it and gives the keys back.</summary>
    public void Toggle()
    {
        bool show = !panel.IsVisible;
        Show(show);
        if (!show)
        {
            host.FocusEditor();
        }
        else if (!panel.HasTabs)
        {
            panel.Open(ShellType.PowerShell);
        }
        else
        {
            panel.FocusActive();
        }
    }

    /// <summary>The terminal's key (Ctrl+`): a new terminal with Shift; going to the panel where it shows but has not the
    /// keys, as VS Code does; else showing or hiding it.</summary>
    public void Key(bool shift, bool focusedHere)
    {
        if (shift)
        {
            New(ShellType.PowerShell);
        }
        else if (panel.IsVisible && !focusedHere)
        {
            panel.FocusActive();
        }
        else
        {
            Toggle();
        }
    }

    public void New(ShellType type)
    {
        Show(true);
        panel.Open(type);
    }

    /// <summary>Saves, then runs the file, or the selected text where there is some.</summary>
    public void Run(EditorTab tab, string? selection)
    {
        if (Shells.ForScript(tab.Path) is not { } shell)
        {
            return;
        }
        tab.Save();
        if (tab.Dirty)
        {
            // The problem bar says why; running the old file would mislead.
            return;
        }
        host.Try(() =>
        {
            string script = selection is null ? tab.Path : Shells.WriteSelection(shell, runFolder, selection);
            Show(true);
            panel.Run(shell, script, tab.Path);
        });
    }

    /// <summary>Logs in to a server in a new terminal.</summary>
    public void OpenConnection(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable askPass)
    {
        Show(true);
        panel.OpenConnection(server, ssh, arguments, variables, askPass);
    }

    /// <summary>Ends every terminal, the panel's and the tab bar's, and clears what running a selection wrote.</summary>
    public void Shutdown()
    {
        panel.Shutdown(host.OpenTabs.OfType<TerminalTab>().Select(tab => tab.Handle));
        try
        {
            if (Directory.Exists(runFolder))
            {
                Directory.Delete(runFolder, true);
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Left in the temporary folder, which Windows clears.
        }
    }
}
