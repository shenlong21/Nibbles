using Avalonia.Input;
using Avalonia.Headless;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Back and Forward through jumps and files.</summary>
public sealed class NavigationTests
{
    private static readonly string Lines = string.Concat(Enumerable.Range(1, 40).Select(line => $"line {line}\n"));

    [Fact]
    public Task Back_returns_from_a_jump_and_forward_goes_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);

        await rig.Press(PhysicalKey.G, RawInputModifiers.Control);
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "to be asked the line");
        Avalonia.Controls.Window asked = rig.Window.OwnedWindows[0];
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        asked.KeyTextInput("30");
        asked.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Headless.Until(() => Line(rig) == 30, "line 30");

        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => Line(rig) == 1, "back where it was");
        await rig.Press(PhysicalKey.ArrowRight, RawInputModifiers.Alt);
        await Headless.Until(() => Line(rig) == 30, "forward again");
    });

    [Fact]
    public Task Back_returns_to_the_file_left() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);
        rig.CaretTo(rig.Text.IndexOf("line 12", StringComparison.Ordinal));
        File.WriteAllText(rig.PathOf("b.txt"), "other\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Text == "other\n", "the other file");

        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);

        await Headless.Until(() => rig.Text == Lines && Line(rig) == 12, "the first file where it was left");
    });

    private static int Line(Rig rig) => rig.Editor.CaretPosition.Line + 1;
}
