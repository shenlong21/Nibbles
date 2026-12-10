using Nibbles.Editor;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Terminals;

/// <summary>The terminals of the panel under the editors (a bottom tool window, which the window's ToolHost shows and
/// hides): a new terminal, a script or a selection run in one, a login to a server, and the terminals' text size. Terminals moved into the tab bar
/// stay the window's to place; their text size is set here too.</summary>
internal sealed class TerminalsController
{
    private readonly ITerminalsHost host;
    private readonly TerminalPanel panel;
    private readonly string runFolder = Path.Combine(Path.GetTempPath(), "nibbles-run", Guid.NewGuid().ToString("N"));

    public TerminalsController(ITerminalsHost host, TerminalPanel panel)
    {
        this.host = host;
        this.panel = panel;
        panel.DefaultShell = host.Shell;
        panel.Look = host.Look;
        panel.HideRequested += () => host.TogglePanel();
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

    /// <summary>Takes up the terminal settings that hold now: the shell a new terminal starts (an open one keeps its own),
    /// and the size, cursor and copy on selection of every terminal, in the panel and in the tab bar. The font is the
    /// theme resource's.</summary>
    public void FollowSettings()
    {
        TerminalLook look = host.Look;
        panel.DefaultShell = host.Shell;
        panel.Look = look;
        foreach (TerminalTab terminal in host.OpenTabs.OfType<TerminalTab>())
        {
            terminal.Handle.Follow(look);
        }
    }

    /// <summary>The editor's text size changed (a zoom, a theme): a terminal with no size of its own follows it.</summary>
    public double FontSize
    {
        set => FollowSettings();
    }

    /// <summary>The panel come into view by its button or its keys: at a terminal, a new one if there is none.</summary>
    public void Opened()
    {
        if (!panel.HasTabs)
        {
            panel.Open(host.Shell);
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
            New(host.Shell);
        }
        else if (panel.IsVisible && !focusedHere)
        {
            panel.FocusActive();
        }
        else
        {
            host.TogglePanel();
        }
    }

    public void New(ShellType type, string? folder = null)
    {
        host.ShowPanel();
        panel.Open(type, folder);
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
            host.ShowPanel();
            panel.Run(shell, script, tab.Path);
        });
    }

    /// <summary>Logs in to a server in a new terminal.</summary>
    public void OpenConnection(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable askPass)
    {
        host.ShowPanel();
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
