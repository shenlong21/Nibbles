using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What an .editorconfig asks of indentation and of a save.</summary>
public sealed class SaveRulesTests
{
    private const string Rules = "root = true\n[*]\ntrim_trailing_whitespace = true\ninsert_final_newline = true\nindent_style = space\nindent_size = 2\n";

    [Fact]
    public Task A_save_does_what_the_editorconfig_asks_and_leaves_the_caret() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one  \ntwo");
        File.WriteAllText(rig.PathOf(".editorconfig"), Rules);

        // The caret at the very end, as while typing: neither it nor its line may be moved by the save.
        rig.CaretTo(rig.Text.Length);
        await rig.Type("  ");
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        Assert.Equal("one\ntwo  \n", File.ReadAllText(rig.PathOf("a.txt")));
        Assert.Equal(1, rig.Editor.CaretPosition.Line);
        Assert.Equal(5, rig.Editor.CaretPosition.Column);
    });

    [Fact]
    public Task The_indentation_follows_the_editorconfig() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        File.WriteAllText(rig.PathOf(".editorconfig"), Rules);

        EditorTab tab = rig.Window.GetVisualDescendants().OfType<ListBoxItem>().Select(item => item.DataContext).OfType<EditorTab>().First();
        tab.ReadConventions();

        Assert.Equal(2, tab.Indent.Size);
        Assert.False(tab.Indent.UseTabs);
    });

    [Fact]
    public Task Without_one_a_save_leaves_the_text_as_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one  \ntwo");

        rig.CaretTo(rig.Text.Length);
        await rig.Type("!");
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        Assert.Equal("one  \ntwo!", File.ReadAllText(rig.PathOf("a.txt")));
    });
}
