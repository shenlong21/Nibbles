using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.App.Terminals;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;
using Nibbles.Ui;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The terminal follows its settings (R12): the shell a new terminal starts, its font, its size (its own, or the
/// editor's), the shape of its cursor and copying a selection.</summary>
public sealed class TerminalSettingsTests
{
    private static Settings SettingsOf(Rig rig) => rig.Window.Held;

    private static async Task<TerminalView> Terminal(Rig rig, bool another = false)
    {
        await rig.Press(PhysicalKey.Backquote, another ? RawInputModifiers.Control | RawInputModifiers.Shift : RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0 }, "the terminal to show");
        return rig.Find<TerminalView>()!;
    }

    [Fact]
    public Task A_new_terminal_starts_the_chosen_shell_and_an_open_one_keeps_its_own() => Headless.Run(async () =>
    {
        if (Shells.Find(ShellType.GitBash, folder: null) is null)
        {
            return;
        }
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Settings settings = SettingsOf(rig);
        // The settings are kept between tests: start from the default shell, and leave it so.
        settings.Reset(Declared.TerminalShell);
        try
        {
            await Terminal(rig);
            TerminalPanel panel = rig.Find<TerminalPanel>()!;
            string first = TerminalShells.System(folder: null).Name;
            Assert.Equal(first, panel.Current!.Title);

            settings.Change(Declared.TerminalShell, nameof(ShellType.GitBash));
            await Terminal(rig, another: true);

            Assert.Equal(Shells.Name(ShellType.GitBash), panel.Current!.Title);
            Assert.Equal(2, panel.Handles.Count());
            Assert.Contains(panel.Handles, handle => handle.Title == first);
        }
        finally
        {
            settings.Reset(Declared.TerminalShell);
        }
    });

    [Fact]
    public Task The_New_Terminal_command_that_carries_the_key_opens_the_chosen_shell() => Headless.Run(async () =>
    {
        if (Shells.Find(ShellType.GitBash, folder: null) is null)
        {
            return;
        }
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Settings settings = SettingsOf(rig);
        settings.Change(Declared.TerminalShell, nameof(ShellType.GitBash));
        try
        {
            await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await rig.Type("New Terminal");
            await rig.Press(PhysicalKey.Enter);
            await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0 }, "the terminal to show");

            Assert.Equal(Shells.Name(ShellType.GitBash), rig.Find<TerminalPanel>()!.Current!.Title);
        }
        finally
        {
            // The settings are kept between tests: the next one starts from the default shell.
            settings.Reset(Declared.TerminalShell);
        }
    });

    [Fact]
    public Task A_kept_shell_that_is_gone_stays_in_the_settings_file_after_the_systems_opened() => Headless.Run(async () =>
    {
        // One that no system of this kind has.
        string absent = OperatingSystem.IsWindows() ? TerminalShells.Zsh : TerminalShells.CommandPrompt;
        using Rig rig = await Rig.Open("a.txt", "a\n");
        rig.Window.TerminalWork.Launching = (_, _, _) => { };
        Settings settings = SettingsOf(rig);
        settings.Change(Declared.TerminalShell, absent);
        try
        {
            await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
            await Headless.Until(() => rig.Find<TerminalPanel>()?.Current is not null, "a terminal to open");

            Assert.Equal(TerminalShells.System(folder: null).Name, rig.Find<TerminalPanel>()!.Current!.Title);
            Assert.Equal(absent, Settings.Load().TerminalShell);
        }
        finally
        {
            settings.Reset(Declared.TerminalShell);
        }
    });

    [Fact]
    public Task The_terminal_font_is_its_own_else_the_code_font() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Settings settings = SettingsOf(rig);
        TerminalView view = await Terminal(rig);
        Assert.Equal(Resource(rig, ResourceKeys.CodeFont).Name, view.FontFamily.Name);

        settings.Change(Declared.TerminalFont, "Consolas");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.StartsWith("Consolas", view.FontFamily.Name, StringComparison.Ordinal);
        Assert.Equal(Resource(rig, ResourceKeys.TerminalFont).Name, view.FontFamily.Name);

        settings.Change(Declared.TerminalFont, null);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Equal(Resource(rig, ResourceKeys.CodeFont).Name, view.FontFamily.Name);
    });

    [Fact]
    public Task The_terminal_size_is_its_own_or_follows_the_editors() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Settings settings = SettingsOf(rig);
        TerminalView view = await Terminal(rig);
        Assert.Equal(settings.EditorSize, view.FontSize);

        settings.Change(Declared.TerminalFontSize, 20);
        Assert.Equal(20, view.FontSize);
        Assert.Equal(settings.EditorSize, rig.Editor.FontSize);

        // The editor's zoom leaves a terminal with a size of its own alone.
        settings.Change(Declared.FontSize, 17);
        Assert.Equal(20, view.FontSize);

        settings.Reset(Declared.TerminalFontSize);
        Assert.Equal(17, view.FontSize);
        settings.Reset(Declared.FontSize);
    });

    [Fact]
    public Task The_cursor_takes_the_chosen_shape_and_a_picture_shows_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Settings settings = SettingsOf(rig);
        TerminalView view = await Terminal(rig);
        Assert.Equal(CursorShape.Block, view.CursorStyle);

        settings.Change(Declared.TerminalCursor, nameof(CursorShape.Bar));
        settings.Change(Declared.TerminalFontSize, 18);
        Assert.Equal(CursorShape.Bar, view.CursorStyle);
        await Terminal(rig, another: true);
        Assert.All(rig.Find<TerminalPanel>()!.Handles, handle => Assert.Equal(CursorShape.Bar, handle.View.CursorStyle));

        settings.Change(Declared.TerminalCursor, nameof(CursorShape.Underline));
        Assert.Equal(CursorShape.Underline, view.CursorStyle);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("terminal-size-and-cursor");
        settings.Reset(Declared.TerminalFontSize);
        settings.Reset(Declared.TerminalCursor);
    });

    [Fact]
    public Task A_selection_is_copied_only_while_copy_on_selection_is_on() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Settings settings = SettingsOf(rig);
        TerminalView view = await Terminal(rig);
        Assert.False(view.CopyOnSelection);
        view.Session!.Say("copy-me please\r\n");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        await ClipboardText.CopyAsync(rig.Window, "before");

        settings.Change(Declared.TerminalCopyOnSelection, true);
        Assert.True(view.CopyOnSelection);
        await Drag(rig, view);

        await Headless.Until(() => ClipboardText.ReadAsync(rig.Window).Result?.Contains("copy-me", StringComparison.Ordinal) == true, "the selection to be copied");

        settings.Change(Declared.TerminalCopyOnSelection, false);
        Assert.False(view.CopyOnSelection);
        await ClipboardText.CopyAsync(rig.Window, "after");
        await Drag(rig, view);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Equal("after", await ClipboardText.ReadAsync(rig.Window));
        settings.Reset(Declared.TerminalCopyOnSelection);
    });

    private static FontFamily Resource(Rig rig, string key) => (FontFamily)Application.Current!.Resources[key]!;

    /// <summary>Drags over the line the shell has said, from its start to its end.</summary>
    private static async Task Drag(Rig rig, TerminalView view)
    {
        TerminalScreen screen = view.Session!.Screen;
        int row = Array.FindIndex(screen.Lines, row => row.Text().Contains("copy-me", StringComparison.Ordinal));
        // A quick shell's prompt may stand before the words on their line.
        int column = screen.Lines[row].Text().IndexOf("copy-me", StringComparison.Ordinal);
        long line = screen.ScreenTop + row;
        Point from = view.TranslatePoint(view.PointOf(line, column), rig.Window)!.Value;
        Point to = view.TranslatePoint(view.PointOf(line, column + 14), rig.Window)!.Value;
        await rig.Drag(from, to);
    }
}
