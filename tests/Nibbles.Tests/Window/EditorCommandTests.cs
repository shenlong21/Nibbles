using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The editor's own commands as the window offers them, and the ways an editor can be shown or behave.</summary>
public sealed class EditorCommandTests
{
    [Fact]
    public Task The_line_commands_keys_reach_the_editor() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "one\ntwo\n");

        await rig.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Assert.Equal("two\none\n", rig.Text);
        await rig.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt | RawInputModifiers.Shift);
        Assert.Equal("two\none\none\n", rig.Text);
        await rig.Press(PhysicalKey.K, RawInputModifiers.Control | RawInputModifiers.Shift);
        Assert.Equal("two\none\n", rig.Text);
        rig.CaretTo(0);
        await rig.Press(PhysicalKey.Slash, RawInputModifiers.Control);
        Assert.StartsWith("#", rig.Text);
    });

    [Theory]
    [InlineData("a.js", "// x")]
    [InlineData("a.yml", "# x")]
    [InlineData("a.ini", "; x")]
    [InlineData("a.xml", "<!--x-->")]
    [InlineData("a.txt", "x")]
    public Task A_comment_is_written_with_the_files_own_sign(string name, string commented) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open(name, "x\n");

        await rig.Press(PhysicalKey.Slash, RawInputModifiers.Control);
        Assert.Equal(commented + "\n", rig.Text);
    });

    [Fact]
    public Task Zoom_makes_the_text_larger_and_puts_it_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\n");
        await rig.Press(PhysicalKey.Digit0, RawInputModifiers.Control);
        double first = rig.Editor.FontSize;

        await rig.Press(PhysicalKey.Equal, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.Equal, RawInputModifiers.Control);
        Assert.Equal(first + 2, rig.Editor.FontSize);
        await rig.Press(PhysicalKey.Minus, RawInputModifiers.Control);
        Assert.Equal(first + 1, rig.Editor.FontSize);
        await rig.Press(PhysicalKey.Digit0, RawInputModifiers.Control);
        Assert.Equal(first, rig.Editor.FontSize);
    });

    [Fact]
    public Task Column_selection_says_so_and_a_click_leaves_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\n");

        await rig.Press(PhysicalKey.Insert, RawInputModifiers.Alt | RawInputModifiers.Shift);
        Assert.True(rig.Editor.ColumnMode);
        StatusItem mode = Mode(rig, "Column selection");
        await rig.Click(mode);
        Assert.False(rig.Editor.ColumnMode);
        Assert.False(mode.IsVisible);
    });

    [Fact]
    public Task Vim_keys_move_edit_and_save_and_say_which_mode_they_are_in() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\n");
        await Choose(rig, "Vim Keys");
        try
        {
            Mode(rig, "NORMAL");
            await rig.Press(PhysicalKey.J);
            await rig.Press(PhysicalKey.D);
            await rig.Press(PhysicalKey.D);
            await Headless.Until(() => rig.Text != "one\ntwo\n", "dd to delete a line");
            rig.Shot("vim-normal");
            await rig.Press(PhysicalKey.I);
            Mode(rig, "INSERT");
            await rig.Type("new ");
            await rig.Press(PhysicalKey.Escape);
            // The colon as a US keyboard sends it: the key with the character it makes.
            rig.Window.KeyPress(Key.OemSemicolon, RawInputModifiers.Shift, PhysicalKey.Semicolon, ":");
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
            await rig.Type("w");
            Mode(rig, ":w");
            rig.Shot("vim-command");
            await rig.Press(PhysicalKey.Enter);
            await Headless.Until(() => File.ReadAllText(rig.PathOf("a.txt")).Contains("new "), ":w to save");
        }
        finally
        {
            await Choose(rig, "Vim Keys");
        }
        Assert.False(rig.Editor.UsesVim);
    });

    [Fact]
    public Task Whitespace_is_shown_when_chosen() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a b\tc\n    d\n");
        await Choose(rig, "Show Whitespace");
        try
        {
            Assert.True(rig.Editor.ShowWhitespaces);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            rig.Shot("whitespace");
        }
        finally
        {
            await Choose(rig, "Show Whitespace");
        }
    });

    /// <summary>Runs a command from the command palette, as a person without its keys would.</summary>
    private static async Task Choose(Rig rig, string command)
    {
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(command);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Editor.Focus();
    }

    private static StatusItem Mode(Rig rig, string words)
    {
        StatusItem? item = rig.Window.GetVisualDescendants().OfType<StatusItem>().FirstOrDefault(i => i.IsVisible && (i.Text?.Contains(words) ?? false));
        Assert.True(item is not null, $"the status bar to say {words}");
        return item!;
    }
}
