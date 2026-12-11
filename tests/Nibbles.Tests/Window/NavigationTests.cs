using Avalonia.Input;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Back and Forward through jumps and files, Last Edit Location, Next and Previous Usage, Method Up and Down.</summary>
public sealed class NavigationTests
{
    private static readonly string Lines = string.Concat(Enumerable.Range(1, 40).Select(line => $"line {line}\n"));

    [Fact]
    public Task Back_returns_from_a_jump_and_forward_goes_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);

        rig.Window.ShowGoToLine();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("30");
        await rig.Press(PhysicalKey.Enter);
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

    [Fact]
    public Task Last_edit_location_goes_back_across_files_one_edit_at_a_time() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);
        rig.CaretTo(rig.Text.IndexOf("line 10", StringComparison.Ordinal));
        await rig.Type("A");
        await Open(rig, "b.txt", "other\n");
        rig.CaretTo(0);
        await rig.Type("B");
        await Open(rig, "c.txt", "third\n");

        rig.Window.GoToLastEdit();
        await Headless.Until(() => rig.Text == "Bother\n", "the file edited last");
        rig.Window.GoToLastEdit();
        await Headless.Until(() => rig.Text.Contains("Aline 10", StringComparison.Ordinal) && Line(rig) == 10, "the edit before it");
    });

    [Fact]
    public Task Last_edit_location_counts_an_edit_made_in_an_untitled_tab_while_it_is_open() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);
        rig.CaretTo(0);
        await rig.Type("A");
        await rig.Press(PhysicalKey.N, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("scratch");
        await Open(rig, "b.txt", "other\n");

        rig.Window.GoToLastEdit();
        await Headless.Until(() => rig.Text == "scratch", "the untitled tab edited last");
        rig.Window.GoToLastEdit();
        await Headless.Until(() => rig.Text.StartsWith("Aline 1", StringComparison.Ordinal), "the edit before it, in the file");
    });

    [Fact]
    public Task Last_edit_location_is_where_the_text_changed_though_the_caret_stayed_elsewhere() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);
        rig.CaretTo(0);
        int start = rig.Text.IndexOf("line 20", StringComparison.Ordinal);
        // A change made from afar (a replace, a refactoring): the caret has not moved when the text is told of it.
        rig.Editor.Document.Edit([new Passenger.Text.TextEdit(start, 0, "Z")], Passenger.Text.SelectionSet.Single(0), Passenger.Text.SelectionSet.Single(0));
        await Open(rig, "b.txt", "other\n");

        rig.Window.GoToLastEdit();

        await Headless.Until(() => rig.Text.Contains("Zline 20", StringComparison.Ordinal) && Line(rig) == 20, "the place of the change");
    });

    [Fact]
    public Task Reading_a_file_is_not_an_edit() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);
        await Open(rig, "b.txt", "other\n");

        rig.Window.GoToLastEdit();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Equal("other\n", rig.Text);
    });

    [Fact]
    public Task Next_and_previous_usage_step_through_the_words_matches_with_no_server() => Headless.Run(async () =>
    {
        const string text = "foo food foo bar foo\n";
        using Rig rig = await Rig.Open("a.txt", text);
        rig.CaretTo(0);

        rig.Window.GoToNextUsage();
        await Headless.Until(() => Caret(rig) == 9, "the second foo");
        Assert.Equal(3, rig.Editor.UsageHighlights.Count);

        rig.Window.GoToNextUsage();
        await Headless.Until(() => Caret(rig) == 17, "the third foo");
        rig.Window.GoToNextUsage();
        await Headless.Until(() => Caret(rig) == 0, "round to the first");
        rig.Window.GoToPreviousUsage();
        await Headless.Until(() => Caret(rig) == 17, "back to the third");
        Assert.Equal(3, rig.Editor.UsageHighlights.Count);
    });

    [Fact]
    public Task Method_down_and_up_go_between_a_markdown_files_headings() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# One\ntext\n## Two\ntext\n### Three\ntext\n");
        rig.CaretTo(0);

        rig.Window.GoToMethodDown();
        await Headless.Until(() => Line(rig) == 3, "the second heading");
        rig.Window.GoToMethodDown();
        await Headless.Until(() => Line(rig) == 5, "the third heading");
        rig.Window.GoToMethodDown();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Equal(5, Line(rig));

        rig.Window.GoToMethodUp();
        await Headless.Until(() => Line(rig) == 3, "back to the second");
    });

    [Fact]
    public Task Method_down_does_nothing_in_a_file_with_no_symbols() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines);
        rig.CaretTo(rig.Text.IndexOf("line 5", StringComparison.Ordinal));

        rig.Window.GoToMethodDown();
        rig.Window.GoToMethodUp();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Equal(5, Line(rig));
    });

    private static async Task Open(Rig rig, string name, string text)
    {
        File.WriteAllText(rig.PathOf(name), text);
        rig.Window.OpenFile(rig.PathOf(name));
        await Headless.Until(() => rig.Text == text, $"{name} to show");
        rig.Editor.Focus();
    }

    private static int Line(Rig rig) => rig.Editor.CaretPosition.Line + 1;

    private static int Caret(Rig rig) => rig.Editor.Selections.Primary.Caret;
}
