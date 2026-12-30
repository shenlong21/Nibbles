using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.Terminals;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The terminal's panel shown and put away: by its key, by its last shell ending, and by its terminal moving to the
/// tab bar. A panel that is away keeps its own IsVisible, so whether it shows is the ToolHost's to say.</summary>
public sealed class TerminalPanelTests
{
    private static TerminalPanel PanelOf(Rig rig) => (TerminalPanel)rig.Window.Tools[ToolWindowIds.Terminal].View!;

    private static async Task<Rig> Opened()
    {
        Rig rig = await Rig.Open("a.txt", "a\n");
        // Nothing is started: these are about the panel, not the shell.
        rig.Window.TerminalWork.Launching = (_, _, _) => { };
        rig.Editor.Focus();
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<TerminalView>() is { IsKeyboardFocusWithin: true, Bounds.Height: > 0 }, "the terminal to have the keys");
        return rig;
    }

    [Fact]
    public Task Its_key_shows_and_hides_it_every_time() => Headless.Run(async () =>
    {
        using Rig rig = await Opened();
        for (int time = 0; time < 3; time++)
        {
            await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
            Assert.Null(rig.Find<TerminalPanel>());
            await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the editor to have the keys");

            await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
            await Headless.Until(() => rig.Find<TerminalView>() is { IsKeyboardFocusWithin: true }, "the terminal to come back with the keys");
        }
        Assert.Single(PanelOf(rig).Handles);
    });

    [Fact]
    public Task Its_key_goes_to_it_where_it_shows_without_the_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Opened();
        rig.Editor.Focus();

        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);

        await Headless.Until(() => rig.Find<TerminalView>() is { IsKeyboardFocusWithin: true }, "the terminal to have the keys");
    });

    [Fact]
    public Task A_last_shell_that_ends_while_it_is_away_leaves_it_away() => Headless.Run(async () =>
    {
        using Rig rig = await Opened();
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);

        PanelOf(rig).Current!.CloseRequested!();
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        Assert.Null(rig.Find<TerminalPanel>());
        Assert.Empty(PanelOf(rig).Handles);
    });

    /// <summary>A real shell of the panel, running, and its process.</summary>
    private static async Task<Process> Shell(Rig rig)
    {
        rig.Window.TerminalWork.New(OperatingSystem.IsWindows() ? TerminalShells.PowerShell : TerminalShells.GitBash);
        await Headless.Until(() => PanelOf(rig).Current is { Session: { IsRunning: true, ProcessId: not null } }, "the shell to start");
        return Process.GetProcessById(PanelOf(rig).Current!.Session.ProcessId!.Value);
    }

    [Fact]
    public Task Closing_the_window_ends_its_shell_without_waiting_out_the_limit() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Process shell = await Shell(rig);

        Stopwatch taken = Stopwatch.StartNew();
        rig.Window.Close();
        taken.Stop();

        // The limit is 3 seconds: a close that takes it was waiting on a task that needed the thread it was waiting on.
        Assert.True(taken.Elapsed < TimeSpan.FromSeconds(2.5), $"Closing took {taken.Elapsed}: the window's thread was held.");
        await Headless.Until(() => shell.HasExited, "the shell to end");
    });

    [Fact]
    public Task Ending_the_terminals_can_be_awaited_and_takes_the_shells_of_closed_tabs_too() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Process closed = await Shell(rig);
        TerminalHandle first = PanelOf(rig).Current!;
        using Process open = await Shell(rig);
        first.CloseRequested!();

        Task ending = rig.Window.TerminalWork.EndAsync();

        Assert.Empty(PanelOf(rig).Handles);
        await Headless.Until(() => ending.IsCompletedSuccessfully, "the shells to be ended");
        await Headless.Until(() => closed.HasExited && open.HasExited, "both shells to end");
    });

    [Fact]
    public Task A_terminal_dragged_from_the_tab_bar_returns_only_at_the_editors_foot_while_the_panel_is_away() => Headless.Run(async () =>
    {
        using Rig rig = await Opened();
        // The top of the panel as it shows, which is over the band at the foot once it is away.
        Point old = rig.Of(PanelOf(rig)).TopLeft + new Point(200, 10);
        ToggleButton header = PanelOf(rig).GetVisualDescendants().OfType<ToggleButton>().First(button => button.ContextMenu is not null);
        await rig.Drag(rig.Of(header).TopLeft + new Point(12, rig.Of(header).Height / 2), rig.MiddleOfText);
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<ListBoxItem>().Any(item => item.DataContext is TerminalTab), "the terminal's tab");
        ListBoxItem tab = rig.Window.GetVisualDescendants().OfType<ListBoxItem>().First(item => item.DataContext is TerminalTab);

        await rig.Drag(rig.Of(tab).Center, old);

        Assert.Null(rig.Find<TerminalPanel>());
        Assert.Empty(PanelOf(rig).Handles);
    });
}
