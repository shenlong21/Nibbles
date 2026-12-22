using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The editor's own commands as the window offers them, and the ways an editor can be shown or behave.</summary>
public sealed class EditorCommandTests
{
    [Fact]
    public Task The_line_commands_keys_reach_the_editor() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "one\ntwo\n");

        await rig.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Assert.Equal("two\none\n", rig.Text);
        await rig.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt | RawInputModifiers.Shift);
        Assert.Equal("two\none\none\n", rig.Text);
        await rig.Press(PhysicalKey.K, RawInputModifiers.Control | RawInputModifiers.Shift);
        Assert.Equal("two\none\n", rig.Text);
        rig.CaretTo(0);
        await rig.Press(PhysicalKey.Slash, RawInputModifiers.Control);
        Assert.StartsWith("#", rig.Text);
    });

    [Theory]
    [InlineData("a.js", "// x")]
    [InlineData("a.yml", "# x")]
    [InlineData("a.ini", "; x")]
    [InlineData("a.xml", "<!--x-->")]
    [InlineData("a.txt", "x")]
    public Task A_comment_is_written_with_the_files_own_sign(string name, string commented) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open(name, "x\n");

        await rig.Press(PhysicalKey.Slash, RawInputModifiers.Control);
        Assert.Equal(commented + "\n", rig.Text);
    });

    [Fact]
    public Task Zoom_makes_the_text_larger_and_puts_it_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\n");
        await rig.Press(PhysicalKey.Digit0, RawInputModifiers.Control);
        double first = rig.Editor.FontSize;

        await rig.Press(PhysicalKey.Equal, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.Equal, RawInputModifiers.Control);
        Assert.Equal(first + 2, rig.Editor.FontSize);
        await rig.Press(PhysicalKey.Minus, RawInputModifiers.Control);
        Assert.Equal(first + 1, rig.Editor.FontSize);
        await rig.Press(PhysicalKey.Digit0, RawInputModifiers.Control);
        Assert.Equal(first, rig.Editor.FontSize);
    });

    [Fact]
    public Task Column_selection_says_so_and_a_click_leaves_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\n");

        await rig.Press(PhysicalKey.Insert, RawInputModifiers.Alt | RawInputModifiers.Shift);
        Assert.True(rig.Editor.ColumnMode);
        StatusItem mode = Mode(rig, "Column selection");
        await rig.Click(mode);
        Assert.False(rig.Editor.ColumnMode);
        Assert.False(mode.IsVisible);
    });

    [Fact]
    public Task Vim_keys_move_edit_and_save_and_say_which_mode_they_are_in() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\n");
        await Choose(rig, "Vim Keys");
        try
        {
            Mode(rig, "NORMAL");
            await rig.Press(PhysicalKey.J);
            await rig.Press(PhysicalKey.D);
            await rig.Press(PhysicalKey.D);
            await Headless.Until(() => rig.Text != "one\ntwo\n", "dd to delete a line");
            rig.Shot("vim-normal");
            await rig.Press(PhysicalKey.I);
            Mode(rig, "INSERT");
            await rig.Type("new ");
            await rig.Press(PhysicalKey.Escape);
            // The colon as a US keyboard sends it: the key with the character it makes.
            rig.Window.KeyPress(Key.OemSemicolon, RawInputModifiers.Shift, PhysicalKey.Semicolon, ":");
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
            await rig.Type("w");
            Mode(rig, ":w");
            rig.Shot("vim-command");
            await rig.Press(PhysicalKey.Enter);
            await Headless.Until(() => File.ReadAllText(rig.PathOf("a.txt")).Contains("new "), ":w to save");
        }
        finally
        {
            await Choose(rig, "Vim Keys");
        }
        Assert.False(rig.Editor.UsesVim);
    });

    [Fact]
    public Task Whitespace_is_shown_when_chosen() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a b\tc\n    d\n");
        await Choose(rig, "Show Whitespace");
        try
        {
            Assert.True(rig.Editor.ShowWhitespaces);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            rig.Shot("whitespace");
        }
        finally
        {
            await Choose(rig, "Show Whitespace");
        }
    });

    private const string Nested = "function a() {\n  if (x) {\n    y();\n  }\n  if (z) {\n    w();\n  }\n}\n";

    private const RawInputModifiers Ctrl = RawInputModifiers.Control;

    [Fact]
    public Task Fold_to_level_two_closes_the_second_depth_and_opens_the_first() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", Nested);
        await Chord(rig, PhysicalKey.Digit1);
        Assert.Equal([0, 1, 4], FoldedStarts(rig));

        await Chord(rig, PhysicalKey.Digit2);
        Assert.Equal([1, 4], FoldedStarts(rig));
        rig.Shot("fold-level-two");

        // Past the deepest, nothing is closed.
        await Chord(rig, PhysicalKey.Digit5);
        Assert.Empty(FoldedStarts(rig));
    });

    [Fact]
    public Task Fold_and_unfold_recursively_take_the_block_at_the_caret_and_those_inside_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", Nested);
        // On the first inner block: Fold All would close the outer block and the second inner one too.
        rig.CaretTo(Nested.IndexOf("if (x)", StringComparison.Ordinal) + 1);

        await Choose(rig, "Fold Recursively");
        Assert.Equal([1], FoldedStarts(rig));
        await Choose(rig, "Unfold Recursively");
        Assert.Empty(FoldedStarts(rig));

        // On the outer block, it and everything inside it close.
        rig.CaretTo(Nested.IndexOf("function", StringComparison.Ordinal));
        await Choose(rig, "Fold Recursively");
        Assert.Equal([0, 1, 4], FoldedStarts(rig));
        await Choose(rig, "Unfold Recursively");
        Assert.Empty(FoldedStarts(rig));
    });

    [Fact]
    public Task Fold_doc_comments_closes_a_comment_block_over_a_function_with_no_server_and_leaves_the_body() => Headless.Run(async () =>
    {
        const string text = "## Does a thing.\n## And another.\nfunction Get-A {\n    $a = 1\n    $b = 2\n}\n";
        using Rig rig = await Rig.Open("a.ps1", text);

        await Choose(rig, "Fold Doc Comments");
        await Headless.Until(() => FoldedStarts(rig).Contains(0), "the doc comment to fold");
        Assert.DoesNotContain(2, FoldedStarts(rig));
    });

    [Fact]
    public Task Folding_and_unfolding_a_block_animates_across_frames_before_settling() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", Nested);
        rig.CaretTo(Nested.IndexOf("if (x)", StringComparison.Ordinal) + 1);
        Assert.Equal(Timing.Slide, rig.Editor.FoldSlideTime!());

        // So long that the test only ever sees the middle: the lines are folded at once, and frames go on being drawn.
        rig.Editor.FoldSlideTime = () => TimeSpan.FromHours(1);
        await Choose(rig, "Fold Recursively");
        Assert.Equal([1], FoldedStarts(rig));
        Assert.True(rig.Editor.FoldSliding);
        long begun = rig.Editor.Frames;
        await Headless.Until(() => rig.Editor.Frames > begun + 1, "the lines to slide");
        rig.Shot("code-fold-sliding");

        // Folds changed another way meanwhile end it: its rows are no longer those that stand.
        await Choose(rig, "Unfold All");
        await Headless.Until(() => !rig.Editor.FoldSliding, "the slide to end as every fold opens");
        await Choose(rig, "Fold Recursively");

        // As long as it takes: it ends, and once it has, no more frames are asked for.
        rig.Editor.FoldSlideTime = () => Timing.Slide;
        await Choose(rig, "Unfold Recursively");
        Assert.Empty(FoldedStarts(rig));
        await Headless.Until(() => !rig.Editor.FoldSliding, "the lines to stand");
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
        long settled = rig.Editor.Frames;
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        Assert.Equal(settled, rig.Editor.Frames);
    });

    /// <summary>One block shut inside leaves as many hidden ranges as before, two leave fewer.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public Task A_fold_round_code_already_folded_slides_shut_and_open(int inside) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", Nested + "after();\n");
        await Headless.Until(() => rig.Editor.FoldRegions.Count > 2, "the folds to be found");
        rig.Editor.FoldSlideTime = () => TimeSpan.Zero;
        if (inside == 1)
        {
            rig.CaretTo(Nested.IndexOf("if (x)", StringComparison.Ordinal) + 1);
            await Choose(rig, "Fold Recursively");
            Assert.Equal([1], FoldedStarts(rig));
        }
        else
        {
            await Chord(rig, PhysicalKey.Digit2);
            Assert.Equal([1, 4], FoldedStarts(rig));
        }
        int[] within = FoldedStarts(rig);
        rig.CaretTo(0);

        // As a click on the outer block's chevron does: those inside it stay as they were.
        rig.Editor.FoldSlideTime = () => TimeSpan.FromHours(1);
        Assert.True(rig.Editor.TryExecute(EditorActions.Fold));
        Assert.Equal([0, .. within], FoldedStarts(rig));
        Assert.True(rig.Editor.FoldSliding, "the outer block shut at once");

        rig.Editor.FoldSlideTime = () => TimeSpan.Zero;
        await Headless.Until(() => !rig.Editor.FoldSliding, "the lines to stand");
        rig.Editor.FoldSlideTime = () => TimeSpan.FromSeconds(3);
        Assert.True(rig.Editor.TryExecute(EditorActions.Unfold));
        Assert.Equal(within, FoldedStarts(rig));
        Assert.True(rig.Editor.FoldSliding, "the outer block opened at once");
        await Headless.Pass(TimeSpan.FromMilliseconds(400));
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
        rig.Shot($"code-fold-nested-sliding-{inside}");
        rig.Editor.FoldSlideTime = () => TimeSpan.Zero;
        await Headless.Until(() => !rig.Editor.FoldSliding, "the lines to stand");
        rig.Shot($"code-fold-nested-open-{inside}");
    });

    [Fact]
    public Task Ctrl_Enter_and_Ctrl_Shift_Enter_open_an_indented_line_below_and_above() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", "function a() {\n  one two\n}\n");
        int middle = rig.Text.IndexOf("one", StringComparison.Ordinal) + 1;
        rig.CaretTo(middle);

        await rig.Press(PhysicalKey.Enter, Ctrl);
        Assert.Equal("function a() {\n  one two\n  \n}\n", rig.Text);
        Assert.Equal(rig.Text.IndexOf("\n}", StringComparison.Ordinal), rig.Editor.CaretOffset);

        rig.CaretTo(middle);
        await rig.Press(PhysicalKey.Enter, Ctrl | RawInputModifiers.Shift);
        Assert.Equal("function a() {\n  \n  one two\n  \n}\n", rig.Text);
        Assert.Equal(rig.Text.IndexOf("\n  one", StringComparison.Ordinal), rig.Editor.CaretOffset);
    });

    [Fact]
    public Task Delete_to_line_end_and_start_take_the_rest_of_the_line_in_one_undo_step_and_never_the_break() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one two\nthree\n");
        rig.CaretTo(3);

        await Choose(rig, "Delete to Line End");
        Assert.Equal("one\nthree\n", rig.Text);
        await Choose(rig, "Delete to Line End");
        Assert.Equal("one\nthree\n", rig.Text);
        await rig.Press(PhysicalKey.Z, Ctrl);
        Assert.Equal("one two\nthree\n", rig.Text);

        rig.CaretTo(4);
        await Choose(rig, "Delete to Line Start");
        Assert.Equal("two\nthree\n", rig.Text);
        await rig.Press(PhysicalKey.Z, Ctrl);
        Assert.Equal("one two\nthree\n", rig.Text);
    });

    [Fact]
    public Task Find_word_at_caret_chooses_the_next_whole_word_and_back_with_the_bar_shut() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "foo food foo\n");
        rig.CaretTo(1);

        await rig.Press(PhysicalKey.F3, Ctrl);
        Assert.Equal("foo", rig.Selected);
        Assert.Equal(9, rig.Editor.Selections.Primary.Start);
        Assert.True(rig.Find<FindBar>() is not { IsVisible: true }, "the find bar to stay shut");

        await rig.Press(PhysicalKey.F3, Ctrl | RawInputModifiers.Shift);
        Assert.Equal("foo", rig.Selected);
        Assert.Equal(0, rig.Editor.Selections.Primary.Start);
        Assert.True(rig.Find<FindBar>() is not { IsVisible: true }, "the find bar to stay shut");
    });

    [Fact]
    public Task Ctrl_K_Ctrl_Q_goes_back_to_the_last_edit_and_the_status_bar_says_it_waits() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\nthree\nfour\nfive\nsix\nseven\neight\nnine\nten\neleven\ntwelve\nthirteen\nfourteen\n");
        rig.CaretTo(0);
        await rig.Type("x");
        rig.CaretTo(rig.Text.Length);
        Assert.Equal(rig.Text.Length, rig.Editor.CaretOffset);

        await rig.Press(PhysicalKey.K, Ctrl);
        Assert.Contains("Waiting for the second key", Said(rig));
        await rig.Press(PhysicalKey.Q, Ctrl);
        Assert.DoesNotContain("Waiting", Said(rig));
        Assert.Equal(0, rig.Editor.CaretPosition.Line);
        Assert.True(rig.Editor.CaretOffset <= 1, "the caret back where the text was changed");
    });

    [Fact]
    public Task Escape_or_another_key_ends_the_wait_for_a_second_key() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", Nested);

        await rig.Press(PhysicalKey.K, Ctrl);
        Assert.Contains("Waiting", Said(rig));
        await rig.Press(PhysicalKey.Escape);
        Assert.DoesNotContain("Waiting", Said(rig));
        // The wait is over: the second key alone is nothing.
        await rig.Press(PhysicalKey.Digit1, Ctrl);
        Assert.Empty(FoldedStarts(rig));

        await rig.Press(PhysicalKey.K, Ctrl);
        await rig.Press(PhysicalKey.A);
        Assert.DoesNotContain("Waiting", Said(rig));
        await rig.Press(PhysicalKey.Digit1, Ctrl);
        Assert.Empty(FoldedStarts(rig));
    });

    [Fact]
    public Task Ctrl_K_Ctrl_O_is_Open_Folder_and_Ctrl_K_alone_waits_for_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Assert.Equal("Ctrl+K Ctrl+O", Nibbles.App.Shortcuts.OpenFolder);

        int asked = 0;
        rig.Window.FolderPicker = () =>
        {
            asked++;
            return Task.FromResult<string?>(null);
        };

        await rig.Press(PhysicalKey.K, Ctrl);
        Assert.Contains("(Ctrl+K) was pressed", Said(rig));
        await rig.Press(PhysicalKey.Escape);
        Assert.Equal("a.txt", Said(rig));
        Assert.Equal(0, asked);

        // The two keys ask for a folder, and the wait is over.
        await Chord(rig, PhysicalKey.O);
        await Headless.Until(() => asked == 1, "Ctrl+K Ctrl+O to ask for a folder");
        Assert.DoesNotContain("Waiting", Said(rig));
    });

    [Fact]
    public Task The_keys_and_the_status_bar_item_open_the_go_to_line_popup() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\nb\nc\n");

        await rig.Press(PhysicalKey.G, Ctrl);
        await Headless.Until(() => rig.Find<AskPopup>() is not null, "Ctrl+G to open the popup");
        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => rig.Find<AskPopup>() is null, "the popup to close");

        await rig.Click(Mode(rig, "1:1"));
        await Headless.Until(() => rig.Find<AskPopup>() is not null, "the caret item to open the popup");
    });

    private static string? Said(Rig rig) => rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

    /// <summary>Two keys, as a person presses them: Ctrl+K, then Ctrl and a second.</summary>
    private static async Task Chord(Rig rig, PhysicalKey second)
    {
        await rig.Press(PhysicalKey.K, Ctrl);
        await rig.Press(second, Ctrl);
    }

    /// <summary>The line (from zero) each closed fold starts on; a fold starts where its first line ends.</summary>
    private static int[] FoldedStarts(Rig rig) => [.. rig.Editor.FoldRegions.Where(region => region.Folded)
        .Select(region => rig.Text.Take(region.Start).Count(letter => letter == '\n')).Order()];

    /// <summary>Runs a command from the command palette, as a person without its keys would.</summary>
    private static async Task Choose(Rig rig, string command)
    {
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(command);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Editor.Focus();
    }

    private static StatusItem Mode(Rig rig, string words)
    {
        StatusItem? item = rig.Window.GetVisualDescendants().OfType<StatusItem>().FirstOrDefault(i => i.IsVisible && (i.Text?.Contains(words) ?? false));
        Assert.True(item is not null, $"the status bar to say {words}");
        return item!;
    }
}
