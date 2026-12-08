using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Find in the terminal, over what a real shell's terminal holds.</summary>
public sealed class TerminalFindTests
{
    [Fact]
    public Task Control_F_finds_in_the_terminal_and_steps_through_the_matches() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0 }, "the terminal to show");
        TerminalView view = rig.Find<TerminalView>()!;
        await Headless.Until(() => view.Session!.Screen.ScreenText().Trim().Length > 0, "the shell to say something");
        await Headless.Pass(TimeSpan.FromSeconds(1));
        view.Session!.Say("\r\nZebra one\r\nzebra two\r\n");
        view.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        await rig.Press(PhysicalKey.F, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        await rig.Type("zebra");
        await Headless.Until(() => Said(rig, "2 of 2"), "both matches, the latest shown");
        rig.Shot("terminal-find");
        await rig.Press(PhysicalKey.Enter);
        Assert.True(Said(rig, "1 of 2"));

        await rig.Press(PhysicalKey.Escape);
        Assert.Equal(0, view.MatchCount);
    });

    private static bool Said(Rig rig, string words) =>
        rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == words && text.IsEffectivelyVisible);
}
