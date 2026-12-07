using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What a person does in the editor and sees, through the real window. They say what must still hold when the
/// editor under them changes.</summary>
public sealed class EditorTests
{
    private const string Broken = "{\n  \"name\": \"check\",\n  \"broken\": ,\n  \"after\": 1\n}\n";

    [Fact]
    public Task TheCardStaysWhileThePointerGoesToItAndGoesWhenItLeaves() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("broken.json", Broken);
        Point word = rig.PointOf(Broken.IndexOf(": ,", StringComparison.Ordinal) + 2);

        await rig.PointAt(word);
        await Headless.Until(() => rig.Card is not null, "the problem's card");
        Rect card = rig.Card!.Value;
        rig.Shot("hover-card");
        Assert.True(card.Top >= word.Y, "The card covers the word it is about.");

        // Slowly down onto it, as a hand does, and resting there.
        for (double y = word.Y; y < card.Center.Y; y += 3)
        {
            await rig.PointAt(new Point(Math.Max(word.X, card.Left + 4), y));
        }
        await rig.PointAt(card.Center);
        await Headless.Pass(Timing.HoverLeave * 3);
        Assert.True(rig.Card is not null, "The card went while the pointer was on it.");

        await rig.PointAt(new Point(rig.Window.Width - 40, rig.Window.Height / 2));
        await Headless.Until(() => rig.Card is null, "the card to go");
    });

    [Fact]
    public Task ThePanelDraggedUpStopsShortOfTheEditor() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await rig.Press(PhysicalKey.M, RawInputModifiers.Control | RawInputModifiers.Shift);
        Control splitter = rig.Window.FindControl<Control>("BottomSplitter")!;
        await Headless.Until(() => splitter.IsEffectivelyVisible && splitter.Bounds.Height > 0, "the bottom panel");

        Point from = rig.Of(splitter).Center;
        await rig.Drag(from, new Point(from.X, 0));

        rig.Shot("panel-dragged-up");
        Control editor = rig.Window.FindControl<Control>("EditorArea")!;
        Assert.True(editor.Bounds.Height >= Sizes.EditorLeast, $"The editor was left {editor.Bounds.Height:F0} high.");
    });

    [Fact]
    public Task WhatIsTypedIsSavedByItselfAndUndone() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");

        await rig.Type("two ");
        await Headless.Until(() => File.ReadAllText(rig.PathOf("a.txt")).StartsWith("two one", StringComparison.Ordinal), "the autosave");

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal("one\n", rig.Text.ReplaceLineEndings("\n"));
    });

    [Fact]
    public Task QuickInformationShowsTheProblemAtTheCaretAndEscapePutsItAway() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("broken.json", Broken);
        rig.CaretTo(Broken.IndexOf(": ,", StringComparison.Ordinal) + 2);

        // The problems are read a moment after the file opens, so the keys are pressed until they have been.
        await Headless.Until(() =>
        {
            rig.Window.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.Control);
            return rig.Card is not null;
        }, "the card at the caret");
        await rig.Press(PhysicalKey.Escape);

        Assert.True(rig.Card is null, "Escape left the card.");
    });

    [Fact]
    public Task FindSelectsTheNextMatch() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "alpha\nbeta\ngamma\nbeta\n");

        await rig.Press(PhysicalKey.F, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("gam");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => rig.Selected == "gam", "the match to be selected");
    });

    [Fact]
    public Task ANewLineKeepsTheIndent() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "if ($x) {\n    one\n}\n");
        rig.CaretTo(rig.Text.IndexOf("one", StringComparison.Ordinal) + 3);

        await rig.Press(PhysicalKey.Enter);
        await rig.Type("two");

        Assert.Contains("\n    two", rig.Text.ReplaceLineEndings("\n"));
    });

    [Fact]
    public Task AFileChangedOutsideIsReadAgain() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");

        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");

        await Headless.Until(() => rig.Text.StartsWith("changed", StringComparison.Ordinal), "the new text");
    });

    [Fact]
    public Task ScrolledIntoABlockItsFirstLineStaysAtTheTop() => Headless.Run(async () =>
    {
        string script = "function Get-Thing {\n" + string.Concat(Enumerable.Repeat("    $x = 1\n", 200)) + "}\n";
        using Rig rig = await Rig.Open("a.ps1", script);
        Assert.False(rig.HasStickyLines, "Nothing is scrolled past yet.");

        await rig.Wheel(20);

        await Headless.Until(() => rig.HasStickyLines, "the function's line to stay");
        rig.Shot("sticky-lines");
    });
}
