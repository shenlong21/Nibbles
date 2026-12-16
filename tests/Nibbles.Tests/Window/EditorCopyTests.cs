using Avalonia.Input;
using Nibbles.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>An editor tells the window what it copied (<see cref="EditorCopy.CopiedEvent"/>), for Copy and Cut alike.</summary>
public sealed class EditorCopyTests
{
    private static List<(string Text, bool WholeLines)> Hear(Rig rig)
    {
        List<(string, bool)> heard = [];
        rig.Window.AddHandler(EditorCopy.CopiedEvent, (_, e) => heard.Add((e.Text, e.WholeLines)));
        return heard;
    }

    [Fact]
    public Task Copy_and_cut_raise_the_event_with_whole_lines_for_an_empty_selection() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\nthree\n");
        List<(string Text, bool WholeLines)> heard = Hear(rig);
        rig.CaretTo(5);

        await rig.Press(PhysicalKey.C, RawInputModifiers.Control);
        await Headless.Until(() => heard.Count == 1, "Copy to be heard");
        Assert.Equal(("two\n", true), heard[0]);

        rig.Editor.Selections = Passenger.Text.SelectionSet.Single(new Passenger.Text.Selection(0, 3));
        await rig.Press(PhysicalKey.C, RawInputModifiers.Control);
        await Headless.Until(() => heard.Count == 2, "a selected copy to be heard");
        Assert.Equal(("one", false), heard[1]);

        rig.CaretTo(5);
        await rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await Headless.Until(() => heard.Count == 3, "Cut to be heard");
        Assert.Equal(("two\n", true), heard[2]);
        Assert.Equal("one\nthree\n", rig.Text);
    });
}
