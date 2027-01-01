using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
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
        // Where there is no JSON server a notice says so over the editor, and moves the word down from under the pointer.
        await Headless.Until(() => rig.Window.FrontTab is EditorTab { Language.State: not LspState.Starting }, "the language server to be looked for");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Point word = rig.PointOf(Broken.IndexOf(": ,", StringComparison.Ordinal) + 2);

        await rig.PointAt(word);
        await Headless.Until(() => rig.Card is not null, "the problem's card");
        Rect card = rig.Card!.Value;
        rig.Shot("hover-card");
        Assert.True(card.Top >= word.Y, "The card covers the word it is about.");

        // Down onto it, off the word on the way, and resting there. The way is not waited on: the card goes a moment after the
        // pointer leaves the word, which a slow machine's steps would outlast.
        double across = Math.Max(word.X, card.Left + 4);
        for (double y = word.Y; y < card.Top + 3; y += 3)
        {
            rig.Window.MouseMove(new Point(across, y));
        }
        for (double y = card.Top + 3; y < card.Center.Y; y += 3)
        {
            await rig.PointAt(new Point(across, y));
        }
        await rig.PointAt(card.Center);
        await Headless.Pass(Timing.HoverLeave * 3);
        Assert.True(rig.Card is not null, "The card went while the pointer was on it.");

        long left = Stopwatch.GetTimestamp();
        await rig.PointAt(new Point(rig.Window.Width - 40, rig.Window.Height / 2));
        await Headless.Until(() => rig.Card is null, "the card to go");
        // Measured here, where a slow machine only makes it longer: the same time is given on the way from the word to the card.
        Assert.True(Stopwatch.GetElapsedTime(left) >= TimeSpan.FromMilliseconds(200), "The card went before a hand could have reached it.");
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

    [Fact]
    public Task AWrappedLineCarriesItsIndentOn() => Headless.Run(async () =>
    {
        string line = "        " + string.Concat(Enumerable.Repeat("word ", 80));
        using Rig rig = await Rig.Open("a.ps1", line + "\n");

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Alt);

        await Headless.Until(() => rig.Editor.PointOf(line.Length).Y > rig.Editor.PointOf(0).Y, "the line to wrap");
        int wrapped = Enumerable.Range(1, line.Length).First(offset => rig.Editor.PointOf(offset).Y > rig.Editor.PointOf(0).Y);
        rig.Shot("wrapped-indent");
        Assert.True(rig.Editor.PointOf(wrapped).X >= rig.Editor.PointOf(8).X, "A wrapped row starts left of its line's code.");
        // Wrapping is kept for the next window: put back.
        await rig.Press(PhysicalKey.Z, RawInputModifiers.Alt);
    });

    [Fact]
    public Task ACompletionListNarrowsAsItIsTypedAndEnterTakesTheChosenOne() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "\n");
        CompletionList list = new(rig.Editor, rig.Layer);
        await rig.Type("Ge");
        list.Open([new Word("Get-Item"), new Word("Get-ChildItem"), new Word("Set-Item")], 0, asked: true);

        await rig.Type("t-C");
        rig.Shot("completion");
        await rig.Press(PhysicalKey.Enter);

        Assert.Equal("Get-ChildItem", rig.Text.ReplaceLineEndings("\n").TrimEnd('\n'));
        Assert.False(list.IsOpen, "The list stayed after its choice was taken.");
    });

    /// <summary>The folds are read again a moment after typing stops, and the editor then says it scrolled though nothing
    /// moved.</summary>
    [Fact]
    public Task TheListAndTheCardStayAsTheFoldsAreReadAgainAndGoAsTheTextScrolls() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "Get\n" + string.Concat(Enumerable.Repeat("line\n", 200)));
        CompletionList list = new(rig.Editor, rig.Layer);
        HoverHost hover = new(rig.Editor, rig.Layer);
        list.Open([new Word("Get-Item")], 0, asked: true);
        hover.ShowInfo(new HoverInfo(0, 3, [], "What it does", Plain: true));
        int told = 0;
        rig.Editor.ScrollChanged += (_, _) => told++;

        rig.Editor.SetFoldRegions(new List<Passenger.Editor.FoldRegion>());

        Assert.True(told > 0, "The editor no longer says it scrolled as its folds are set: this test holds nothing.");
        Assert.True(list.IsOpen, "The list went though nothing moved.");
        Assert.True(rig.Card is not null, "The card went though nothing moved.");

        rig.Editor.ScrollTo(new Vector(0, rig.Editor.LineHeight * 3));

        Assert.False(list.IsOpen, "The list stayed where its word had been.");
        Assert.True(rig.Card is null, "The card stayed where its words had been.");
    });

    [Fact]
    public Task ReplaceAllIsOneStepToUndo() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat cat\ncat\n");

        await rig.Press(PhysicalKey.H, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("cat");
        await rig.Click("Replace all", with: "dog");
        Assert.Equal("dog dog\ndog\n", rig.Text.ReplaceLineEndings("\n"));

        rig.Editor.Focus();
        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control);

        Assert.Equal("cat cat\ncat\n", rig.Text.ReplaceLineEndings("\n"));
    });

    private sealed class Word(string text) : ICompletion
    {
        public string Filter => text;

        public Control Row() => new TextBlock { Text = text };

        public Control? Card() => null;

        public void Take(Passenger.Editor.CodeEditor editor, int start, int caret) =>
            editor.ApplyEdits([new Passenger.Text.TextEdit(start, caret - start, text)], Passenger.Text.SelectionSet.Single(start + text.Length));
    }
}
