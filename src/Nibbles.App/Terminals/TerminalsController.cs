using Avalonia.Threading;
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
        panel.Standing = () => host.Standing;
        // Behind the window's first drawing: what is on this computer is for the menu and the lists, opened later.
        Dispatcher.UIThread.Post(() => InstalledShells.Look(panel.Folder), DispatcherPriority.Background);
        panel.HideRequested += () =>
        {
            // Its last shell may end while it is away: a toggle would bring it back.
            if (host.PanelShown)
            {
                host.TogglePanel();
            }
        };
    }

    /// <summary>Raised when a terminal's login asks for its server's password on the clipboard.</summary>
    public event Action<Connection>? CopyRequested
    {
        add => panel.CopyRequested += value;
        remove => panel.CopyRequested -= value;
    }

    /// <summary>The open folder, which a new terminal starts in; null with none.</summary>
    public string? Folder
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
            NewChosen();
        }
        else if (host.PanelShown && !focusedHere)
        {
            panel.FocusActive();
        }
        else
        {
            host.TogglePanel();
        }
    }

    /// <summary>A new terminal in the shell Settings chose.</summary>
    public void NewChosen(string? folder = null)
    {
        host.ShowPanel();
        panel.Open(host.Shell, folder);
    }

    /// <summary>A new terminal in a shell picked by name (<see cref="TerminalShells"/>'s id).</summary>
    public void New(string id)
    {
        host.ShowPanel();
        panel.OpenNamed(id);
    }

    /// <summary>Saves, then runs the file, or the selected text where there is some. The arguments go to the whole file only;
    /// ones its shell refuses (a .sh renamed to .ps1 changes the rules) are said in the status bar and nothing runs.</summary>
    public void Run(EditorTab tab, string? selection, string? arguments = null)
    {
        if (Shells.ForScript(tab.Path) is not { } shell)
        {
            return;
        }
        string? passed = selection is null ? arguments : null;
        if (passed is not null && Shells.CheckArguments(shell, passed) is { } why)
        {
            host.Say(why);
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
            panel.Run(shell, script, tab.Path, passed);
        });
    }

    /// <summary>Logs in to a server in a new terminal.</summary>
    public void OpenConnection(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable askPass)
    {
        host.ShowPanel();
        panel.OpenConnection(server, ssh, arguments, variables, askPass);
    }

    /// <summary>A test's hook: the tab is made and its command recorded (its title, command and variables), and nothing is started.</summary>
    internal Action<string, LaunchCommand, Dictionary<string, string>>? Launching
    {
        get => panel.Launching;
        set => panel.Launching = value;
    }

    /// <summary>A test's hook: set over the variables of every shell the panel starts (<see cref="TerminalPanel.Variables"/>).</summary>
    internal IReadOnlyDictionary<string, string>? Variables
    {
        get => panel.Variables;
        set => panel.Variables = value;
    }

    /// <summary>A test's hook: how a script's command is made (<see cref="TerminalPanel.Running"/>).</summary>
    internal Func<ShellType, string, string?, string?, LaunchCommand?> Running
    {
        get => panel.Running;
        set => panel.Running = value;
    }

    /// <summary>A test's hook: the lines typed into a server's terminal are recorded, not written.</summary>
    internal Action<TerminalHandle, string>? Typed { get; set; }

    /// <summary>Whether a terminal is logged in: its <c>ssh</c> runs. A test may say otherwise.</summary>
    internal Func<TerminalHandle, bool> Alive { get; set; } = handle => handle.Session.IsRunning;

    /// <summary>How long a login may be quiet before it is taken to be ready, where the shell asks no bracketed paste.</summary>
    internal static readonly TimeSpan LoginQuiet = TimeSpan.FromMilliseconds(400);

    /// <summary>What waits for a server login to be ready (the session's ReadyAsync with the two waits here). A
    /// test replaces the wait alone, as it replaces the start (<see cref="Launching"/>): a launch it records has no login to hear.</summary>
    internal Func<TerminalHandle, Task<bool>> LoginReady { get; set; } = handle => handle.Session.ReadyAsync(LoginQuiet, LoginLimit);

    /// <summary>The longest wait for a login before the first line is typed anyway.</summary>
    internal static readonly TimeSpan LoginLimit = TimeSpan.FromSeconds(20);

    /// <summary>The terminal of a server (a connection's id) opened for the Server Explorer, in the panel or moved to the
    /// tab bar: a running one first, else an ended one, else null. A Connections terminal is never one.</summary>
    public TerminalHandle? ServerTerminal(Guid id)
    {
        List<TerminalHandle> found = [.. panel.Handles.Concat(host.OpenTabs.OfType<TerminalTab>().Select(tab => tab.Handle))
            .Where(handle => handle.ServerTerminalOf == id)];
        return found.FirstOrDefault(Alive) ?? found.FirstOrDefault();
    }

    /// <summary>Brings a terminal forward where it is: its tab in the panel (shown), or the editor's tab bar's.</summary>
    public void Bring(TerminalHandle handle)
    {
        if (host.OpenTabs.OfType<TerminalTab>().FirstOrDefault(tab => tab.Handle == handle) is { } tab)
        {
            host.Activate(tab);
        }
        else
        {
            host.ShowPanel();
            panel.Show(handle);
        }
        handle.Focus();
    }

    /// <summary>Types a line, with Enter, into a terminal: the one place a line is sent to one.</summary>
    public void Type(TerminalHandle handle, string line)
    {
        if (Typed is { } recorded)
        {
            recorded(handle, line);
            return;
        }
        handle.Session.TypeLine(line);
    }

    /// <summary>Logs in to a server in a new terminal for the Server Explorer (in the place of an ended one, <paramref name="replacing"/>),
    /// waits until the login is ready, and types <paramref name="firstLine"/>; false, typing nothing, where the login ended first.</summary>
    public async Task<bool> OpenServer(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable askPass, string firstLine, TerminalHandle? replacing = null)
    {
        host.ShowPanel();
        TerminalHandle handle = panel.OpenServer(server, ssh, arguments, variables, askPass, replacing);
        if (!(await LoginReady(handle) && Alive(handle)))
        {
            return false;
        }
        Type(handle, firstLine);
        return true;
    }

    /// <summary>Ends the shell of a terminal whose tab, in the tab bar, was closed.</summary>
    public void End(TerminalHandle handle) => panel.End(handle);

    /// <summary>Starts ending every terminal, the panel's and the tab bar's, without blocking; the task is done when the
    /// shells have gone and what running a selection wrote is cleared. It may be waited for on the window's thread.</summary>
    public async Task EndAsync()
    {
        await panel.EndAsync(host.OpenTabs.OfType<TerminalTab>().Select(tab => tab.Handle)).ConfigureAwait(false);
        ClearRunFolder();
    }

    private void ClearRunFolder()
    {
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
