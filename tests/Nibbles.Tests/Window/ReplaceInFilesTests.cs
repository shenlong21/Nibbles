using Nibbles.Core.History;
using Nibbles.Core.State;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Replace in Files: asked first, the open file changed in its editor and the others on disk.</summary>
public sealed class ReplaceInFilesTests
{
    [Fact]
    public Task Every_match_is_replaced_once_agreed_and_the_open_file_can_be_undone() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\ncat two\n");
        File.WriteAllText(rig.PathOf("b.txt"), "a cat\r\n");

        await rig.Press(PhysicalKey.H, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("cat");
        TextBox with = Box(rig, "Replace with");
        with.Focus();
        await rig.Type("dog");
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "3 matches in 2 files"), "the matches");
        rig.Shot("replace-in-files");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "to be asked first");
        Avalonia.Controls.Window asked = rig.Window.OwnedWindows[0];
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(asked, "replace-in-files-asked");
        Assert.Equal("a cat\r\n", File.ReadAllText(rig.PathOf("b.txt")));
        Button all = asked.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Replace All"));
        Point at = all.TranslatePoint(new Point(all.Bounds.Width / 2, all.Bounds.Height / 2), asked)!.Value;
        asked.MouseMove(at);
        asked.MouseDown(at, MouseButton.Left);
        asked.MouseUp(at, MouseButton.Left);

        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "Nothing found"), "the search run again");
        Assert.Equal("a dog\r\n", File.ReadAllText(rig.PathOf("b.txt")));
        Assert.Equal("dog one\ndog two\n", File.ReadAllText(rig.PathOf("a.txt")));

        // Local History has what a file on disk held before, which nothing can undo.
        FileHistory history = new(DataFolder.Of("history"));
        Assert.Equal([VersionKind.Replaced, VersionKind.Opened], history.Of(rig.PathOf("b.txt")).Select(version => version.Kind));

        await rig.Press(PhysicalKey.Escape);
        rig.Editor.Focus();
        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal("cat one\ncat two\n", rig.Text);
    });

    private static TextBox Box(Rig rig, string placeholder) =>
        rig.Window.GetVisualDescendants().OfType<TextBox>().First(box => box.PlaceholderText == placeholder && box.IsEffectivelyVisible);
}
