using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Results;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What Find in Files found, kept in the Find window.</summary>
public sealed class FindWindowTests
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    [Fact]
    public Task A_search_is_kept_gone_through_run_again_and_closed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\ndog\ncat two\n");
        Directory.CreateDirectory(rig.PathOf("sub"));
        File.WriteAllText(rig.PathOf(Path.Combine("sub", "b.txt")), "a cat\n");

        await rig.Press(PhysicalKey.F, CtrlShift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("cat");
        await Headless.Until(() => Said(rig, "3 matches in 2 files"), "the popup to find them");
        await rig.Press(PhysicalKey.Enter, RawInputModifiers.Control);

        await Headless.Until(() => rig.Find<ResultsView>() is not null && List(rig).ItemCount == 5, "two files over three lines");
        rig.Shot("find-window");
        // The first found line is chosen, with the keys in the list.
        await rig.Press(PhysicalKey.ArrowDown);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 2, "to go to the second match");

        File.WriteAllText(rig.PathOf(Path.Combine("sub", "b.txt")), "a cat\ncat again\n");
        await rig.Click(Buttons(rig).Single(button => button.GetVisualDescendants().OfType<PathIcon>()
            .Any(icon => icon.Data == Nibbles.Ui.Icons.Get(Nibbles.Ui.IconKeys.Rerun))));
        await Headless.Until(() => List(rig).ItemCount == 6, "the new line");

        await rig.Click(Buttons(rig).Single(button => button.Classes.Contains(Nibbles.Ui.StyleClasses.TabClose)));
        await Headless.Until(() => List(rig).ItemCount == 0, "nothing kept");
    });

    private static ListBox List(Rig rig) => rig.Find<ResultsView>()!.GetVisualDescendants().OfType<ListBox>().Single();

    private static IEnumerable<Button> Buttons(Rig rig) => rig.Find<ResultsView>()!.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible);

    private static bool Said(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == words);
}
