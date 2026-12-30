using Avalonia.Input;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A real shell marks its commands (which ran, which failed, and stepping between them) and its colours reach the screen.</summary>
public sealed class TerminalCommandTests
{
    /// <summary>A script's coloured line is coloured: the shell's colour reaches the screen's cells.</summary>
    [Fact]
    public Task A_coloured_line_from_the_shell_is_coloured_on_the_screen() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0 }, "the terminal to show");
        TerminalView view = rig.Find<TerminalView>()!;
        TerminalScreen screen = view.Session!.Screen;
        await Headless.Until(() => screen.Command is not null, "the first prompt to be marked");

        view.Session.Write(OperatingSystem.IsWindows()
            ? "Write-Host ('qz' + 'yellow') -ForegroundColor Yellow\r"
            : "printf '\\033[33m%s\\033[0m\\n' qzyellow\r");
        TerminalLine? Said() => screen.Lines.Concat(screen.Scrollback).FirstOrDefault(line => line.Text().StartsWith("qzyellow", StringComparison.Ordinal));
        await Headless.Until(() => Said() is not null, "the coloured line to be printed");

        Assert.NotEqual(CellStyle.Default, Said()!.Cells[0].Style.Fore);
    });

    /// <summary>A script run with F5 keeps its colours, as the same line typed at the prompt does.</summary>
    [Fact]
    public Task A_script_run_keeps_its_colours() => Headless.Run(async () =>
    {
        bool windows = OperatingSystem.IsWindows();
        using Rig rig = await Rig.Open(windows ? "colours.ps1" : "colours.sh", windows
            ? "Write-Host ('qz' + 'green') -ForegroundColor Green\n"
            : "printf '\\033[32m%s\\033[0m\\n' qzgreen\n");
        await rig.Press(PhysicalKey.F5);
        await Headless.Until(() => rig.Find<TerminalView>()?.Session is not null, "the script's terminal to start");
        TerminalScreen screen = rig.Find<TerminalView>()!.Session!.Screen;
        TerminalLine? Said() => screen.Lines.Concat(screen.Scrollback).FirstOrDefault(line => line.Text().StartsWith("qzgreen", StringComparison.Ordinal));
        await Headless.Until(() => Said() is not null, "the coloured line to be printed");

        Assert.NotEqual(CellStyle.Default, Said()!.Cells[0].Style.Fore);
    });

    [Fact]
    public Task The_default_shell_says_which_command_failed_and_the_view_steps_back_to_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0 }, "the terminal to show");
        TerminalView view = rig.Find<TerminalView>()!;
        TerminalScreen screen = view.Session!.Screen;
        await Headless.Until(() => screen.Command is not null, "the first prompt to be marked");

        // The terminal these keys open is PowerShell on Windows and the person's own shell elsewhere (bash on CI): each is
        // given a program that ends with 3, and then more lines than fit.
        view.Session.Write(OperatingSystem.IsWindows() ? "cmd /c exit 3\r" : "sh -c 'exit 3'\r");
        await Headless.Until(() => screen.Commands.Any(command => command.Status == 3), "the failure to be told");
        view.Session.Write(OperatingSystem.IsWindows() ? "1..40\r" : "seq 40\r");
        await Headless.Until(() => screen.Commands.Count(command => command.Status is not null) == 2, "the second command to end");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        long end = view.TopLine;

        view.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        await rig.Press(PhysicalKey.ArrowUp, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.ArrowUp, RawInputModifiers.Control);

        Assert.True(view.TopLine < end);
        Assert.Equal(screen.Commands.First(command => command.Status == 3).Prompt, view.TopLine);
        rig.Shot("terminal-commands");
    });

    [Fact]
    public Task F5_runs_the_script_in_front() => Headless.Run(async () =>
    {
        // A script of the system's own shell: PowerShell on Windows, Bash elsewhere.
        using Rig rig = await Rig.Open(OperatingSystem.IsWindows() ? "hello.ps1" : "hello.sh", "echo from-f5\n");

        await rig.Press(PhysicalKey.F5);

        await Headless.Until(() => rig.Find<TerminalView>() is { Session: not null, Bounds.Height: > 0 }, "the run to show");
    });

    [Fact]
    public Task Bash_says_which_command_failed() => Headless.Run(async () =>
    {
        if (Shells.Find(ShellType.GitBash, folder: null) is null)
        {
            return;
        }
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(OperatingSystem.IsWindows() ? "New Git Bash" : "New Bash");
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0 }, "the terminal to show");
        TerminalScreen screen = rig.Find<TerminalView>()!.Session!.Screen;
        await Headless.Until(() => screen.Command is not null, "the first prompt to be marked");

        rig.Find<TerminalView>()!.Session!.Write("false\r");

        await Headless.Until(() => screen.Commands.Any(command => command.Status == 1), "the failure to be told");
    });
}
