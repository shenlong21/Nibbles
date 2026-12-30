using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;

namespace Nibbles.App.Terminals;

/// <summary>The terminal tabs under the editor.</summary>
internal sealed class TerminalPanel : BottomView
{
    private readonly List<Tab> tabs = [];

    /// <summary>The shells of closed tabs that have not gone yet: ending the panel waits for them too.</summary>
    private readonly List<Task> closing = [];
    private readonly PanelTabs headers = new();
    private readonly Panel views = new();
    private Tab? active;
    private readonly CopyButton copy = new() { Margin = new Thickness(Gaps.Hair, Gaps.Tight), IsVisible = false };
    private TerminalLook look = new(TextSizes.EditorFirst, CursorShape.Block, false);

    public TerminalPanel()
    {
        headers.Chosen += header =>
        {
            if (tabs.FirstOrDefault(tab => tab.Header == header) is { } chosen)
            {
                Show(chosen);
            }
        };

        Button add = Bar(ToolButtons.Of(IconKeys.Add, "New terminal", () => Open(DefaultShell), Shortcuts.NewTerminal));
        Button choose = Bar(ToolButtons.Glyph(IconKeys.ChevronDown, "New terminal of another shell"));
        ShellsButton = choose;
        choose.Click += (_, _) =>
        {
            ShowShells();
            InstalledShells.Look(Folder);
        };
        DetachedFromVisualTree += (_, _) => InstalledShells.Changed -= ShowShellsAgain;
        copy.Click += (_, _) =>
        {
            if (active?.Handle.Server is { } server)
            {
                CopyRequested?.Invoke(server);
            }
        };
        // The bar's own buttons keep their room; the terminals' headers give way, scrolled, before the buttons that add one.
        ScrollViewer shown = new()
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = headers,
        };
        AddBar("Terminal", new ShrinkingRow { Children = { shown, add, choose } }, Shortcuts.Terminal, copy);
        // The terminals stand on their own ground under the bar, their text under its title.
        Border ground = new() { Padding = Insets.TerminalText, Child = views };
        ground.Bind(Border.BackgroundProperty, ground.GetResourceObservable(BrushKeys.TerminalBackground));
        Children.Add(ground);
    }

    /// <summary>Raised by the Copy password button of a connection's terminal.</summary>
    public event Action<Connection>? CopyRequested;

    /// <summary>Raised to move a terminal to the editor's tab bar.</summary>
    public event Action<TerminalHandle>? MoveRequested;

    /// <summary>Raised as a tab is dragged, and with null when it is let go or lost.</summary>
    public event Action<TerminalHandle, PointerEventArgs?, bool>? Dragged;

    /// <summary>A test's hook: given the tab's title, its command and variables, nothing is started.</summary>
    internal Action<string, LaunchCommand, Dictionary<string, string>>? Launching { get; set; }

    /// <summary>The button of the list of shells, and the list it last opened: the tests read them.</summary>
    internal Button ShellsButton { get; }

    internal MenuFlyout? ShellList { get; private set; }

    /// <summary>A test's hook: set over the variables of every shell started here (a scratch HOME).</summary>
    internal IReadOnlyDictionary<string, string>? Variables { get; set; }

    /// <summary>A test's hook: how a script's command is made (<see cref="Shells.Run"/>), so a shell can be said to be missing.</summary>
    internal Func<ShellType, string, string?, string?, LaunchCommand?> Running { get; set; } = Shells.Run;

    /// <summary>The open folder, which new terminals start in; null with none.</summary>
    public string? Folder { get; set; }

    /// <summary>Where a new terminal starts with no folder open.</summary>
    public Func<string> Standing { get; set; } = () => string.Empty;

    public bool HasTabs => tabs.Count > 0;

    /// <summary>Every terminal of the panel.</summary>
    public IEnumerable<TerminalHandle> Handles => tabs.Select(tab => tab.Handle);

    /// <summary>The terminal showing, if any.</summary>
    public TerminalHandle? Current => active?.Handle;

    /// <summary>The kept shell (<see cref="TerminalShells"/>'s id), which the + button opens.</summary>
    public string DefaultShell { get; set; } = TerminalShells.SystemId;

    /// <summary>What every terminal of the panel takes: set, it goes to the open ones too.</summary>
    public TerminalLook Look
    {
        get => look;
        set
        {
            look = value;
            foreach (Tab tab in tabs)
            {
                tab.Handle.Follow(value);
            }
        }
    }

    /// <summary>Opens a terminal that logs in to a server; <paramref name="helper"/> answers ssh while it lives.</summary>
    public void OpenConnection(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable helper)
    {
        TerminalHandle handle = new(server.Name, null, look) { Server = server, Helper = helper, CloseOnExit = true };
        Add(handle, tabs.Count);
        Start(handle, new LaunchCommand(ssh, arguments), variables);
    }

    /// <summary>Opens the terminal of a server, as <see cref="OpenConnection"/> does but found again by the connection's id,
    /// in the place of <paramref name="replacing"/> (an ended one of the panel) where one is given.</summary>
    public TerminalHandle OpenServer(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable helper, TerminalHandle? replacing = null)
    {
        TerminalHandle handle = new(server.Name, null, look)
        {
            Server = server,
            Helper = helper,
            CloseOnExit = true,
            ServerTerminalOf = server.Id,
        };
        Tab? before = replacing is null ? null : tabs.FirstOrDefault(tab => tab.Handle == replacing);
        Add(handle, before is null ? tabs.Count : tabs.IndexOf(before));
        if (before is not null)
        {
            // Closed once the new tab is there: closing the last tab would hide the panel.
            Close(before);
        }
        Start(handle, new LaunchCommand(ssh, arguments), variables);
        return handle;
    }

    /// <summary>Shows a terminal of the panel; false where it is not one of its.</summary>
    public bool Show(TerminalHandle handle)
    {
        if (tabs.FirstOrDefault(tab => tab.Handle == handle) is not { } tab)
        {
            return false;
        }
        Show(tab);
        return true;
    }

    /// <summary>Opens the shell a kept id stands for, else the system's, in <paramref name="folder"/> or else the open folder.</summary>
    public void Open(string kept, string? folder = null)
    {
        TerminalShell shell = TerminalShells.Chosen(kept, Folder);
        Open(shell.Name, shell, folder);
    }

    /// <summary>Opens the shell picked by its id; its tab says so where it is no longer on this computer.</summary>
    public void OpenNamed(string id)
    {
        TerminalShell? shell = TerminalShells.Find(id, Folder);
        Open(shell?.Name ?? TerminalShells.Name(id), shell, null);
    }

    /// <summary>Runs a script in a tab of its own, which the next run of the same file takes over. The arguments are ones
    /// <see cref="Shells.CheckArguments"/> takes.</summary>
    public void Run(ShellType type, string script, string source, string? arguments = null)
    {
        Tab? before = tabs.FirstOrDefault(tab => string.Equals(tab.Handle.RunKey, source, Paths.Comparison));
        TerminalHandle handle = new($"Run: {Path.GetFileName(source)}", source, look);
        Add(handle, before is null ? tabs.Count : tabs.IndexOf(before));
        if (before is not null)
        {
            // Closed once the new tab is there: closing the last tab would hide the panel.
            Close(before);
        }
        Start(handle, Running(type, script, arguments, Folder),
            missing: $"{Shells.Name(type)} was not found on this computer, so {Path.GetFileName(source)} was not run.");
    }

    /// <summary>Takes in a terminal that was shown elsewhere.</summary>
    public void Adopt(TerminalHandle handle)
    {
        handle.Follow(look);
        Add(handle, tabs.Count);
    }

    /// <summary>Lets a terminal go to be shown elsewhere; its shell keeps running.</summary>
    public void Detach(TerminalHandle handle)
    {
        if (tabs.FirstOrDefault(tab => tab.Handle == handle) is { } tab)
        {
            Remove(tab);
        }
    }

    public void FocusActive() => active?.Handle.Focus();

    /// <summary>Starts ending every shell, the panel's and those <paramref name="elsewhere"/>, and takes the panel's tabs.
    /// Nothing here blocks; the task is done when the shells have gone, and may be waited for on the window's thread.</summary>
    public Task EndAsync(IEnumerable<TerminalHandle> elsewhere)
    {
        Task[] ending = [.. tabs.Select(tab => tab.Handle).Concat(elsewhere).Select(handle => handle.EndAsync()), .. closing];
        tabs.Clear();
        return Task.WhenAll(ending);
    }

    /// <summary>A button of the panel's bar, a hair from the next.</summary>
    private static Button Bar(Button button)
    {
        button.Margin = new Thickness(Gaps.Hair, 0);
        return button;
    }

    private void Open(string title, TerminalShell? shell, string? folder)
    {
        TerminalHandle handle = new(title, null, look) { CloseOnExit = true };
        Add(handle, tabs.Count);
        Start(handle, shell is null ? null : new LaunchCommand(shell.Program, shell.Arguments), folder: folder);
    }

    /// <summary>Opens the list of the shells found on this computer, made anew each time (a flyout does not show what is
    /// added to it as it opens). While it is open, an answer that differs shows it anew.</summary>
    private void ShowShells()
    {
        MenuFlyout list = new();
        if (!InstalledShells.Searched)
        {
            list.Items.Add(ListMenus.Item(TerminalsWords.LookingForShells, () => { }, enabled: false));
        }
        foreach (TerminalShell shell in InstalledShells.Shells)
        {
            list.Items.Add(ListMenus.Item(shell.Name, () => OpenNamed(shell.Id)));
        }
        list.Closed += (_, _) => InstalledShells.Changed -= ShowShellsAgain;
        ShellList = list;
        list.ShowAt(ShellsButton);
        InstalledShells.Changed += ShowShellsAgain;
    }

    private void ShowShellsAgain()
    {
        if (ShellList is { IsOpen: true } open)
        {
            open.Hide();
            ShowShells();
        }
    }

    private Tab Add(TerminalHandle handle, int at)
    {
        Tab? made = null;
        at = Math.Min(at, tabs.Count);
        ToggleButton header = headers.Add(handle.Title, () => Close(made!), "Close terminal", at);
        Tips.Text(header, "Drag into the editor area to show it as a tab there");

        Tab tab = made = new(handle, header);
        handle.CloseRequested = () => Close(tab);
        header.ContextMenu = Menu(handle, tab);
        // Dragged by its name, not by its close button.
        Draggable.Attach(header,
            e => e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not { Content: PathIcon },
            e => Dragged?.Invoke(handle, e, false),
            e => Dragged?.Invoke(handle, e, true));
        tabs.Insert(at, tab);
        handle.Surface.IsVisible = false;
        views.Children.Add(handle.Surface);
        Show(tab);
        return tab;
    }

    private ContextMenu Menu(TerminalHandle handle, Tab tab)
    {
        return new ContextMenu { Items = { ListMenus.Item("Move to Editor Area", () => MoveRequested?.Invoke(handle)), ListMenus.Item("Close", () => Close(tab)) } };
    }

    private async void Start(TerminalHandle handle, LaunchCommand? command, Dictionary<string, string>? extra = null, string? folder = null,
        string? missing = null)
    {
        if (command is null)
        {
            handle.Session.Say($"{missing ?? $"{handle.Title} was not found on this computer."}\r\n");
            return;
        }
        Dictionary<string, string> given = new(extra ?? []);
        foreach ((string name, string value) in (command.Variables ?? new Dictionary<string, string>()).Concat(Variables ?? new Dictionary<string, string>()))
        {
            given[name] = value;
        }
        if (Launching is { } recorded)
        {
            // A test's: the command is recorded and nothing is started.
            recorded(handle.Title, command, given);
            return;
        }
        try
        {
            // Keeps Git Bash in the folder it is started in.
            Dictionary<string, string> variables = new(given) { ["CHERE_INVOKING"] = "1" };
            IReadOnlyList<string> arguments = ShellMarks.Give(command.Program, command.Arguments, variables);
            await handle.Session.StartAsync(folder ?? Folder ?? Standing(), command.Program, arguments, variables);
        }
        catch (Exception failed)
        {
            handle.Session.Say($"Could not start {handle.Title}: {failed.Message}\r\n");
        }
    }

    private void Show(Tab tab)
    {
        active = tab;
        copy.IsVisible = tab.Handle.Server?.HasSavedSecret == true;
        copy.Label = tab.Handle.Server?.UsesKey == true ? "Copy passphrase" : "Copy password";
        headers.Open(tab.Header);
        foreach (Tab other in tabs)
        {
            other.Handle.Surface.IsVisible = other == tab;
        }
        FocusActive();
    }

    private void Close(Tab tab)
    {
        if (Remove(tab))
        {
            End(tab.Handle);
        }
    }

    /// <summary>Ends a shell whose tab was closed, without waiting; ending the panel waits for it.</summary>
    public void End(TerminalHandle handle)
    {
        Task gone = handle.EndAsync();
        closing.RemoveAll(ended => ended.IsCompleted);
        closing.Add(gone);
        Passenger.Core.UnawaitedWork.Observe(gone);
    }

    /// <summary>Takes a tab out of the panel, leaving its terminal running; false if it was not there.</summary>
    private bool Remove(Tab tab)
    {
        int index = tabs.IndexOf(tab);
        if (index < 0)
        {
            return false;
        }
        tabs.RemoveAt(index);
        headers.Remove(tab.Header);
        views.Children.Remove(tab.Handle.Surface);
        if (active == tab)
        {
            active = null;
            copy.IsVisible = false;
            if (tabs.Count > 0)
            {
                Show(tabs[Math.Min(index, tabs.Count - 1)]);
            }
            else
            {
                RequestHide();
            }
        }
        return true;
    }

    private sealed record Tab(TerminalHandle Handle, ToggleButton Header);
}
