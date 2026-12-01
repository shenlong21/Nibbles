using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Nibbles.Core;
using Nibbles.Terminal;

namespace Nibbles.App;

/// <summary>The terminal tabs under the editor.</summary>
internal sealed class TerminalPanel : DockPanel
{
    private readonly List<Tab> tabs = [];
    private readonly StackPanel headers = new() { Orientation = Orientation.Horizontal };
    private readonly Panel views = new();
    private Tab? active;
    private readonly Button copy = new() { Classes = { "flat" }, FontSize = 12, Margin = new Thickness(2, 3), IsVisible = false };
    private double fontSize = 14;

    public TerminalPanel()
    {
        this[!BackgroundProperty] = this.GetResourceObservable("Terminal.Background").ToBinding();

        Button add = Flat("＋", "New terminal (Ctrl+Shift+`)");
        add.Click += (_, _) => Open(ShellType.PowerShell);
        Button choose = Flat(null, "New terminal of another shell");
        choose.Content = new PathIcon { Data = FileLook.Icon("Icon.ChevronDown"), Width = 9, Height = 9 };
        MenuFlyout menu = new();
        foreach (ShellType type in Enum.GetValues<ShellType>())
        {
            MenuItem item = new() { Header = Shells.Name(type) };
            item.Click += (_, _) => Open(type);
            menu.Items.Add(item);
        }
        choose.Flyout = menu;
        Button hide = Flat(null, "Hide (Ctrl+`)");
        hide.Content = new PathIcon { Data = FileLook.Icon("Icon.Minimize"), Width = 11, Height = 11 };
        hide.Click += (_, _) => HideRequested?.Invoke();

        copy.Click += (_, _) =>
        {
            if (active?.Server is { } server)
            {
                CopyRequested?.Invoke(server);
            }
        };
        DockPanel bar = new() { Height = 32 };
        SetDock(hide, Dock.Right);
        bar.Children.Add(hide);
        SetDock(copy, Dock.Right);
        bar.Children.Add(copy);
        bar.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { headers, add, choose } },
        });
        SetDock(bar, Dock.Top);
        Children.Add(bar);
        Children.Add(views);
    }

    public event Action? HideRequested;

    /// <summary>Raised by the Copy password button of a connection's terminal.</summary>
    public event Action<Connection>? CopyRequested;

    /// <summary>Opens a terminal that logs in to a server; <paramref name="helper"/> answers ssh while it lives.</summary>
    public void OpenConnection(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable helper)
    {
        Tab tab = Add(server.Name, runKey: null, at: tabs.Count);
        tab.Server = server;
        tab.Helper = helper;
        Show(tab);
        Start(tab, server.Name, new LaunchCommand(ssh, arguments), closeOnExit: true, variables);
    }

    /// <summary>The folder new terminals start in.</summary>
    public string Folder { get; set; } = string.Empty;

    public bool HasTabs => tabs.Count > 0;

    public double TerminalFontSize
    {
        get => fontSize;
        set
        {
            fontSize = value;
            foreach (Tab tab in tabs)
            {
                tab.View.FontSize = value;
            }
        }
    }

    public void Open(ShellType type)
    {
        Tab tab = Add(Shells.Name(type), runKey: null, at: tabs.Count);
        Start(tab, Shells.Name(type), Shells.Open(type), closeOnExit: true);
    }

    /// <summary>Runs a script in a tab of its own, which the next run of the same file takes over.</summary>
    public void Run(ShellType type, string script, string source)
    {
        Tab? before = tabs.FirstOrDefault(tab => string.Equals(tab.RunKey, source, StringComparison.OrdinalIgnoreCase));
        Tab run = Add($"Run: {Path.GetFileName(source)}", source, before is null ? tabs.Count : tabs.IndexOf(before));
        if (before is not null)
        {
            // Closed once the new tab is there: closing the last tab would hide the panel.
            Close(before);
        }
        Start(run, Shells.Name(type), Shells.Run(type, script), closeOnExit: false);
    }

    public void FocusActive() => Dispatcher.UIThread.Post(() => active?.View.Focus());

    /// <summary>Ends every shell, waiting a moment for them to go, as the window closes.</summary>
    public void Shutdown()
    {
        tabs.ForEach(tab => tab.Helper?.Dispose());
        Task[] ending = [.. tabs.Select(tab => tab.Session.DisposeAsync().AsTask())];
        tabs.Clear();
        Task.WaitAll(ending, TimeSpan.FromSeconds(3));
    }

    private static Button Flat(string? text, string tip)
    {
        Button button = new() { Classes = { "flat" }, Content = text, Margin = new Thickness(2, 3) };
        ToolTip.SetTip(button, tip);
        return button;
    }

    private Tab Add(string title, string? runKey, int at)
    {
        TerminalSession session = new();
        TerminalView view = new() { Session = session, FontSize = fontSize, CursorBlinking = true, IsVisible = false };
        view[!TerminalView.FontFamilyProperty] = view.GetResourceObservable("CodeFont").ToBinding();

        Button select = new() { Classes = { "flat", "terminalTab" }, Content = title };
        Button close = Flat(null, "Close terminal");
        close.Content = new PathIcon { Data = FileLook.Icon("Icon.Close"), Width = 8, Height = 8 };
        close.Padding = new Thickness(6, 2);
        Border header = new()
        {
            Margin = new Thickness(4, 2, 0, 0),
            BorderThickness = new Thickness(0, 0, 0, 2),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { select, close } },
        };

        Tab tab = new(session, view, header, runKey);
        select.Click += (_, _) => Show(tab);
        close.Click += (_, _) => Close(tab);
        tabs.Insert(at, tab);
        headers.Children.Insert(at, header);
        views.Children.Add(view);
        Show(tab);
        return tab;
    }

    private async void Start(Tab tab, string name, LaunchCommand? command, bool closeOnExit,
        Dictionary<string, string>? extra = null)
    {
        if (command is null)
        {
            tab.Session.Say($"{name} was not found on this computer.\r\n");
            return;
        }
        tab.Session.Exited += (_, code) =>
        {
            // A shell the user left goes with its tab; a failure or a run stays to be read.
            if (closeOnExit && code == 0)
            {
                Close(tab);
            }
            else
            {
                tab.Session.Say($"\r\n[process exited with code {code}]\r\n");
            }
        };
        try
        {
            // Keeps Git Bash in the folder it is started in.
            Dictionary<string, string> variables = new(extra ?? []) { ["CHERE_INVOKING"] = "1" };
            await tab.Session.StartAsync(Folder, command.Program, command.Arguments, variables);
        }
        catch (Exception failed)
        {
            tab.Session.Say($"Could not start {name}: {failed.Message}\r\n");
        }
    }

    private void Show(Tab tab)
    {
        active = tab;
        copy.IsVisible = tab.Server?.Secret is not null;
        copy.Content = tab.Server?.UsesKey == true ? "Copy passphrase" : "Copy password";
        foreach (Tab other in tabs)
        {
            other.View.IsVisible = other == tab;
            other.Header[!Border.BorderBrushProperty] = other == tab
                ? other.Header.GetResourceObservable("AccentBrush").ToBinding()
                : other.Header.GetResourceObservable("Terminal.Background").ToBinding();
        }
        FocusActive();
    }

    private async void Close(Tab tab)
    {
        int index = tabs.IndexOf(tab);
        if (index < 0)
        {
            return;
        }
        tabs.RemoveAt(index);
        tab.Helper?.Dispose();
        headers.Children.Remove(tab.Header);
        views.Children.Remove(tab.View);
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
                HideRequested?.Invoke();
            }
        }
        await tab.Session.DisposeAsync();
    }

    private sealed record Tab(TerminalSession Session, TerminalView View, Border Header, string? RunKey)
    {
        /// <summary>The server this terminal is logged in to, if it is one's.</summary>
        public Connection? Server { get; set; }

        public IDisposable? Helper { get; set; }
    }
}
