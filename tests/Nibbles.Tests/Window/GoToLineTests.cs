using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Go to Line: a popup under the title bar that takes <c>line</c>, <c>line:column</c> and <c>:column</c>, the caret
/// following what is typed.</summary>
public sealed class GoToLineTests
{
    private static readonly string Lines = string.Concat(Enumerable.Range(1, 40).Select(line => $"line {line} with some words\n"));

    [Fact]
    public Task The_caret_follows_what_is_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Open();

        await rig.Type("12");
        await Headless.Until(() => Line(rig) == 12, "line 12");
        await rig.Type(":6");
        await Headless.Until(() => Line(rig) == 12 && Column(rig) == 6, "line 12, column 6");

        rig.Shot("go-to-line");
    });

    [Fact]
    public Task A_column_alone_stays_on_the_line() => Headless.Run(async () =>
    {
        using Rig rig = await Open(caretAt: "line 7");

        await rig.Type(":5");

        await Headless.Until(() => Column(rig) == 5, "column 5");
        Assert.Equal(7, Line(rig));
    });

    [Fact]
    public Task A_number_past_the_end_goes_to_the_end() => Headless.Run(async () =>
    {
        using Rig rig = await Open();

        await rig.Type("99999");

        await Headless.Until(() => Line(rig) == rig.Editor.Document.Snapshot.LineCount, "the last line");
    });

    [Fact]
    public Task The_hint_says_the_line_and_the_count() => Headless.Run(async () =>
    {
        using Rig rig = await Open(caretAt: "line 7");

        Assert.Contains(rig.Window.GetVisualDescendants().OfType<TextBlock>(), block =>
            block.IsEffectivelyVisible && block.Text is { } text
            && text.StartsWith($"Line 7 of {rig.Editor.Document.Snapshot.LineCount}", StringComparison.Ordinal));
    });

    [Fact]
    public Task Escape_puts_the_caret_back_and_closes_the_popup() => Headless.Run(async () =>
    {
        using Rig rig = await Open(caretAt: "line 5");

        await rig.Type("30");
        await Headless.Until(() => Line(rig) == 30, "line 30");
        await rig.Press(PhysicalKey.Escape);

        await Headless.Until(() => Line(rig) == 5, "back at line 5");
        Assert.Null(Popup(rig));
    });

    [Fact]
    public Task Enter_keeps_the_place_and_back_returns_from_it() => Headless.Run(async () =>
    {
        using Rig rig = await Open(caretAt: "line 5");

        await rig.Type("30");
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => Popup(rig) is null, "the popup to close");
        Assert.Equal(30, Line(rig));

        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => Line(rig) == 5, "back at line 5");
    });

    private static async Task<Rig> Open(string? caretAt = null)
    {
        Rig rig = await Rig.Open("a.txt", Lines);
        if (caretAt is not null)
        {
            rig.CaretTo(rig.Text.IndexOf(caretAt, StringComparison.Ordinal));
        }
        rig.Window.ShowGoToLine();
        await Headless.Until(() => Popup(rig) is not null, "the popup");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return rig;
    }

    private static AskPopup? Popup(Rig rig) => rig.Find<AskPopup>();

    private static int Line(Rig rig) => rig.Editor.CaretPosition.Line + 1;

    private static int Column(Rig rig) => rig.Editor.CaretPosition.Column + 1;
}
