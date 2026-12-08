using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.Structure;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The Structure window over a file's own names.</summary>
public sealed class StructureTests
{
    private const string Text = "# Start\n\none\n\n## Middle\n\ntwo\n\n### Deep down\n\nthree\n\n# End\n";

    [Fact]
    public Task The_names_of_the_file_in_front_are_listed_and_follow_the_caret_the_text_and_the_tab() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", Text);

        await rig.Click(Stripe(rig, IconKeys.Structure));
        await Headless.Until(() => rig.Find<StructureView>() is { Symbols.Count: 4 }, "the headings");
        StructureView view = rig.Find<StructureView>()!;
        ListBox list = view.GetVisualDescendants().OfType<ListBox>().Single();

        rig.CaretTo(Text.IndexOf("two", StringComparison.Ordinal));
        await Headless.Until(() => list.SelectedIndex == 1, "the heading the caret is under");
        rig.Shot("structure");

        await rig.Click((Control)list.ContainerFromIndex(3)!);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 12, "to go to the last heading");
        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 6, "back where it was");

        rig.Editor.Document.SetText(Text + "\n# More\n", rig.Editor.Selections);
        await Headless.Until(() => view.Symbols.Count == 5, "the new heading");

        File.WriteAllText(rig.PathOf("b.md"), "# Other\n");
        rig.Window.OpenFile(rig.PathOf("b.md"));
        await Headless.Until(() => view.Symbols is [{ Name: "Other" }], "the other file's");
    });

    private static Button Stripe(Rig rig, string icon) => rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>()
        .Single(button => button.GetVisualDescendants().OfType<PathIcon>().Any(each => each.Data == Icons.Get(icon)));
}
