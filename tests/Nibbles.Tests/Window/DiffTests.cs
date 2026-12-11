using Avalonia.VisualTree;
using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;
using Passenger.Editor;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The inline diff: the file as it is, edited in place, with the removed lines shown but not editable.</summary>
public sealed class DiffTests
{
    private static readonly DiffLine[] Diff =
    [
        new(DiffKind.Same, "$a = 1", 1, 1),
        new(DiffKind.Removed, "$b = 2", 2, null),
        new(DiffKind.Added, "$b = 3", null, 2),
        new(DiffKind.Same, "$c = 4", 3, 3),
    ];

    [Fact]
    public Task ARemovedLineCannotBeEditedAndTheOthersAreSaved() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "$a = 1\n$b = 3\n$c = 4\n");
        DiffTab tab = new(rig.PathOf("a.ps1"), new GitChange("a.ps1", 'M'), staged: false, Look(1.4));
        Avalonia.Controls.Window window = new() { Width = 520, Height = 220, Content = tab.View };
        window.Show();
        tab.Show(Diff, "No changes.");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Rig.Shot(window, "diff");
        CodeEditor editor = (CodeEditor)((Avalonia.Controls.Panel)tab.View).Children[^1];
        string shown = editor.Text;

        // At the start of the removed line.
        editor.ApplyEdits([new TextEdit(shown.IndexOf("$b = 2", StringComparison.Ordinal), 0, "x")]);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Equal(shown, editor.Text);

        // At the end of the added one.
        editor.ApplyEdits([new TextEdit(editor.Text.IndexOf("$b = 3", StringComparison.Ordinal) + 6, 0, "0")]);
        tab.Save();

        Assert.Equal("$a = 1\n$b = 30\n$c = 4\n", File.ReadAllText(rig.PathOf("a.ps1")));
        window.Close();
    });

    [Fact]
    public Task The_diff_in_either_view_follows_the_editors_look() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "$a = 1\n$b = 3\n$c = 4\n");
        DiffTab tab = new(rig.PathOf("a.ps1"), new GitChange("a.ps1", 'M'), staged: false, Look(1.4));
        Avalonia.Controls.Window window = new() { Width = 520, Height = 220, Content = tab.View };
        window.Show();
        tab.Show(Diff, "No changes.");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        CodeEditor editor = (CodeEditor)((Avalonia.Controls.Panel)tab.View).Children[^1];
        Assert.Equal(1.4, editor.LineSpacing);

        tab.Look = Look(2.0) with { Size = 17, Ligatures = true, WheelZoom = false };
        Assert.Equal((2.0, 17d, true, false), (editor.LineSpacing, editor.FontSize, editor.Ligatures, editor.ZoomsWithWheel));

        // The two columns are made from the look that holds then, and follow it after.
        tab.SideBySide = true;
        CodeEditor[] sides = [.. ((Avalonia.Controls.Panel)tab.View).Children[^1].GetVisualDescendants().OfType<CodeEditor>()];
        Assert.Equal(2, sides.Length);
        Assert.All(sides, side => Assert.Equal((2.0, 17d), (side.LineSpacing, side.FontSize)));
        tab.Look = Look(1.2);
        Assert.All(sides, side => Assert.Equal(1.2, side.LineSpacing));
        window.Close();
    });

    [Fact]
    public Task Two_files_compared_show_both_sides_and_cannot_be_edited() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "$a = 1\n$b = 3\n$c = 4\n");
        File.WriteAllText(rig.PathOf("b.ps1"), "$a = 1\n$b = 2\n$c = 4\n");
        DiffTab tab = new(rig.PathOf("b.ps1"), rig.PathOf("a.ps1"), Look(1.4));
        Avalonia.Controls.Window window = new() { Width = 520, Height = 220, Content = tab.View };
        window.Show();
        tab.Show(Nibbles.App.History.VersionDiff.Of(File.ReadAllText(rig.PathOf("b.ps1")), File.ReadAllText(rig.PathOf("a.ps1"))), "The two files are the same.");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(window, "compare-diff");
        CodeEditor editor = (CodeEditor)((Avalonia.Controls.Panel)tab.View).Children[^1];

        Assert.Equal("b.ps1 ↔ a.ps1", tab.Title);
        Assert.False(tab.CanEdit);
        Assert.True(editor.IsReadOnly);
        // Both sides are in the text: the removed line of the first file and the added one of the second.
        Assert.Equal("$a = 1\n$b = 2\n$b = 3\n$c = 4", editor.Text);
        string before = File.ReadAllText(rig.PathOf("a.ps1"));
        tab.Save();
        Assert.Equal(before, File.ReadAllText(rig.PathOf("a.ps1")));
        window.Close();
    });

    private static EditorLook Look(double spacing) => new(13, spacing, false, true, true, false);
}
