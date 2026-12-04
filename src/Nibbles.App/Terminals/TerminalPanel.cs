using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Terminals;

/// <summary>The terminal tabs under the editor.</summary>
internal sealed class TerminalPanel : DockPanel
{
    private readonly List<Tab> tabs = [];
    private readonly StackPanel headers = new() { Orientation = Orientation.Horizontal };
    private readonly Panel views = new();
    private Tab? active;
    private readonly CopyButton copy = new() { Margin = new Thickness(Gaps.Hair, Gaps.Tight), IsVisible = false };
    private double fontSize = 14;

    public TerminalPanel()
    {
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.TerminalBackground).ToBinding();

        Button add = Flat("＋", "New terminal (Ctrl+Shift+`)");
        add.Click += (_, _) => Open(ShellType.PowerShell);
        Button choose = Flat(null, "New terminal of another shell");
        choose.Content = new PathIcon { Data = FileLook.Icon(IconKeys.ChevronDown), Width = Sizes.IconTiny, Height = Sizes.IconTiny };
        MenuFlyout menu = new();
        foreach (ShellType type in Enum.GetValues<ShellType>())
        {
            MenuItem item = new() { Header = Shells.Name(type) };
            item.Click += (_, _) => Open(type);
            menu.Items.Add(item);
        }
        choose.Flyout = menu;
        Button hide = Flat(null, "Hide (Ctrl+`)");
        hide.Content = new PathIcon { Data = FileLook.Icon(IconKeys.Minimize), Width = Sizes.IconTiny, Height = Sizes.IconTiny };
        hide.Click += (_, _) => HideRequested?.Invoke();

        copy.Click += (_, _) =>
        {
            if (active?.Handle.Server is { } server)
            {
                CopyRequested?.Invoke(server);
            }
        };
        DockPanel bar = new() { Height = Sizes.Header };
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

    /// <summary>Raised to move a terminal to the editor's tab bar.</summary>
    public event Action<TerminalHandle>? MoveRequested;

    /// <summary>Raised as a tab is dragged, and with null when it is let go or lost.</summary>
    public event Action<TerminalHandle, PointerEventArgs?, bool>? Dragged;

    /// <summary>The folder new terminals start in.</summary>
    public string Folder { get; set; } = string.Empty;

    public bool HasTabs => tabs.Count > 0;

    /// <summary>The terminal showing, if any.</summary>
    public TerminalHandle? Current => active?.Handle;

    public double TerminalFontSize
    {
        get => fontSize;
        set
        {
            fontSize = value;
            foreach (Tab tab in tabs)
            {
                tab.Handle.View.FontSize = value;
            }
        }
    }

    /// <summary>Opens a terminal that logs in to a server; <paramref name="helper"/> answers ssh while it lives.</summary>
    public void OpenConnection(Connection server, string ssh, IReadOnlyList<string> arguments,
        Dictionary<string, string> variables, IDisposable helper)
    {
        TerminalHandle handle = new(server.Name, null, fontSize) { Server = server, Helper = helper, CloseOnExit = true };
        Add(handle, tabs.Count);
        Start(handle, new LaunchCommand(ssh, arguments), variables);
    }

    public void Open(ShellType type)
    {
        TerminalHandle handle = new(Shells.Name(type), null, fontSize) { CloseOnExit = true };
        Add(handle, tabs.Count);
        Start(handle, Shells.Open(type));
    }

    /// <summary>Runs a script in a tab of its own, which the next run of the same file takes over.</summary>
    public void Run(ShellType type, string script, string source)
    {
        Tab? before = tabs.FirstOrDefault(tab => string.Equals(tab.Handle.RunKey, source, StringComparison.OrdinalIgnoreCase));
        TerminalHandle handle = new($"Run: {Path.GetFileName(source)}", source, fontSize);
        Add(handle, before is null ? tabs.Count : tabs.IndexOf(before));
        if (before is not null)
        {
            // Closed once the new tab is there: closing the last tab would hide the panel.
            Close(before);
        }
        Start(handle, Shells.Run(type, script));
    }

    /// <summary>Takes in a terminal that was shown elsewhere.</summary>
    public void Adopt(TerminalHandle handle)
    {
        handle.View.FontSize = fontSize;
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

    /// <summary>Ends every shell, waiting a moment for them to go, as the window closes.</summary>
    public void Shutdown(IEnumerable<TerminalHandle> elsewhere)
    {
        Task[] ending = [.. tabs.Select(tab => tab.Handle).Concat(elsewhere).Select(handle => handle.EndAsync())];
        tabs.Clear();
        Task.WaitAll(ending, TimeSpan.FromSeconds(3));
    }

    private static Button Flat(string? text, string tip)
    {
        Button button = new() { Classes = { StyleClasses.Flat }, Content = text, Margin = new Thickness(Gaps.Hair, Gaps.Tight) };
        ToolTip.SetTip(button, tip);
        return button;
    }

    private Tab Add(TerminalHandle handle, int at)
    {
        Button select = new() { Classes = { StyleClasses.Flat, StyleClasses.TerminalTab }, Content = handle.Title };
        Button close = Flat(null, "Close terminal");
        close.Content = new PathIcon { Data = FileLook.Icon(IconKeys.Close), Width = Sizes.IconTiny, Height = Sizes.IconTiny };
        close.Padding = Insets.Chip;
        Border header = new()
        {
            Margin = new Thickness(Gaps.Tight, Gaps.Hair, 0, 0),
            BorderThickness = Hairlines.Underline,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { select, close } },
        };
        ToolTip.SetTip(header, "Drag into the editor area to show it as a tab there");

        Tab tab = new(handle, header);
        select.Click += (_, _) => Show(tab);
        close.Click += (_, _) => Close(tab);
        handle.CloseRequested = () => Close(tab);
        header.ContextMenu = Menu(handle, tab);
        // Dragged by its name, not by its close button.
        Draggable.Attach(header,
            e => e.Source is Visual source && source.FindAncestorOfType<Button>(true) is not { Content: PathIcon },
            e => Dragged?.Invoke(handle, e, false),
            e => Dragged?.Invoke(handle, e, true));
        tabs.Insert(at, tab);
        headers.Children.Insert(at, header);
        handle.View.IsVisible = false;
        views.Children.Add(handle.View);
        Show(tab);
        return tab;
    }

    private ContextMenu Menu(TerminalHandle handle, Tab tab)
    {
        MenuItem move = new() { Header = "Move to Editor Area" };
        move.Click += (_, _) => MoveRequested?.Invoke(handle);
        MenuItem close = new() { Header = "Close" };
        close.Click += (_, _) => Close(tab);
        return new ContextMenu { Items = { move, close } };
    }

    private async void Start(TerminalHandle handle, LaunchCommand? command, Dictionary<string, string>? extra = null)
    {
        if (command is null)
        {
            handle.Session.Say($"{handle.Title} was not found on this computer.\r\n");
            return;
        }
        try
        {
            // Keeps Git Bash in the folder it is started in.
            Dictionary<string, string> variables = new(extra ?? []) { ["CHERE_INVOKING"] = "1" };
            await handle.Session.StartAsync(Folder, command.Program, command.Arguments, variables);
        }
        catch (Exception failed)
        {
            handle.Session.Say($"Could not start {handle.Title}: {failed.Message}\r\n");
        }
    }

    private void Show(Tab tab)
    {
        active = tab;
        copy.IsVisible = tab.Handle.Server?.Secret is not null;
        copy.Label = tab.Handle.Server?.UsesKey == true ? "Copy passphrase" : "Copy password";
        foreach (Tab other in tabs)
        {
            other.Handle.View.IsVisible = other == tab;
            other.Header[!Border.BorderBrushProperty] = other == tab
                ? other.Header.GetResourceObservable(BrushKeys.Accent).ToBinding()
                : other.Header.GetResourceObservable(BrushKeys.TerminalBackground).ToBinding();
        }
        FocusActive();
    }

    private async void Close(Tab tab)
    {
        if (Remove(tab))
        {
            await tab.Handle.EndAsync();
        }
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
        headers.Children.Remove(tab.Header);
        views.Children.Remove(tab.Handle.View);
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
        return true;
    }

    private sealed record Tab(TerminalHandle Handle, Border Header);
}
