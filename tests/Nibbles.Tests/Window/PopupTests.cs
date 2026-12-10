using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Nibbles.App.FindInFiles;
using Nibbles.App.LanguageServers;
using Nibbles.App.Results;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Theming;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Every popup over the window has a title row over its field: its name, what it found, its link (R1).</summary>
public sealed class PopupTests
{
    /// <summary>The popup open on the window, if one is.</summary>
    internal static PopupBox? Open(Rig rig) =>
        rig.Window.GetVisualDescendants().OfType<PopupLayer>().Single().Open as PopupBox;

    internal static PopupLayer Layer(Rig rig) => rig.Window.GetVisualDescendants().OfType<PopupLayer>().Single();

    /// <summary>The popup's title is its first row, above its first field.</summary>
    private static void AssertTitled(Rig rig, string name)
    {
        PopupBox popup = Open(rig) ?? throw new Xunit.Sdk.XunitException("no popup is open");
        Assert.Equal(name, popup.Title.Text);
        TextBox field = popup.GetVisualDescendants().OfType<TextBox>().First();
        Assert.True(rig.Of(popup.Title).Bottom <= rig.Of(field).Top + 1, "the title stands over the field");
    }

    [Fact]
    public Task The_palette_lists_have_a_title_over_their_field() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        File.WriteAllText(rig.PathOf("b.txt"), "two\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<ListBoxItem>().Count(item => item.DataContext is EditorTab) >= 2, "both tabs");

        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Open(rig) is not null, "the palette");
        AssertTitled(rig, "Commands");
        rig.Shot("popup-commands");
        await rig.Press(PhysicalKey.Escape);

        await rig.Press(PhysicalKey.P, RawInputModifiers.Control);
        await Headless.Until(() => Open(rig) is not null, "Go to File");
        AssertTitled(rig, "Go to File");
        await rig.Press(PhysicalKey.Escape);

        await rig.Press(PhysicalKey.Tab, RawInputModifiers.Control);
        await Headless.Until(() => Open(rig) is not null, "the switcher");
        AssertTitled(rig, "Switch Tab");
        await rig.Press(PhysicalKey.Escape);

        await rig.Click(rig.Window.ProjectButton);
        await Headless.Until(() => Open(rig) is not null, "the project list");
        AssertTitled(rig, "Recent Folders");
        await rig.Press(PhysicalKey.Escape);

        await rig.Click(rig.Window.BranchButton);
        await Headless.Until(() => Open(rig) is not null, "the branch list");
        AssertTitled(rig, "Version Control");
        rig.Shot("popup-branches");
        await rig.Press(PhysicalKey.Escape);

        await rig.Click(rig.Window.AllTabs);
        await Headless.Until(() => Open(rig) is not null, "the tab list");
        AssertTitled(rig, "Open Tabs");
    });

    [Fact]
    public Task Find_in_Files_counts_in_its_title_and_keeps_its_link_at_the_right() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\ncat two\n");
        File.WriteAllText(rig.PathOf("b.txt"), "a cat\n");

        await rig.Press(PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Open(rig) is not null, "Find in Files");
        PopupBox popup = Open(rig)!;
        AssertTitled(rig, "Find in Files");
        Assert.Equal("Find in Files", AutomationProperties.GetName(popup));
        Button link = popup.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, ResultsController.OpenInFindWindow));
        Assert.False(link.IsEnabled, "greyed before anything is found");
        Assert.EndsWith("): nothing found yet", ToolTip.GetTip(link) as string);
        Assert.True(string.IsNullOrEmpty(popup.Title.Found));

        await rig.Type("cat");
        await Headless.Until(() => popup.Title.Found == "3 matches in 2 files", "the matches counted in the title");
        Assert.True(link.IsEnabled);
        TextBlock name = popup.Title.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == "Find in Files");
        TextBlock found = popup.Title.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == "3 matches in 2 files");
        Assert.True(rig.Of(found).Left >= rig.Of(name).Right, "what it found stands after the name");
        Assert.True(rig.Of(link).Right > rig.Of(found).Right, "the link stands at the end");
        rig.Shot("popup-find-in-files");
    });

    [Fact]
    public Task Usages_say_what_they_are_of_how_many_and_keep_them_in_the_Find_window() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        UsagesPopup popup = new("DaysBetween", rig.PathOf(string.Empty),
        [
            Search.At(rig.PathOf("a.txt"), 1, "int days = DaysBetween(a);", 11, 11),
            Search.At(rig.PathOf("b.txt"), 4, "return DaysBetween(b, c);", 7, 11),
            Search.At(rig.PathOf("b.txt"), 9, "// DaysBetween again", 3, 11),
        ]);
        bool kept = false;
        popup.Kept += () => kept = true;
        Layer(rig).Show(popup);
        await Headless.Until(() => Open(rig) == popup && popup.GetVisualDescendants().OfType<ListBoxItem>().Any(), "the popup and its rows");

        AssertTitled(rig, "Usages of DaysBetween");
        Assert.Equal("Usages of DaysBetween", AutomationProperties.GetName(popup));
        Assert.Equal("3 usages", popup.Title.Found);
        Button link = popup.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, ResultsController.OpenInFindWindow));
        Assert.True(link.IsEnabled);
        rig.Shot("popup-usages");

        await rig.Click(link);
        Assert.True(kept);
    });

    [Fact]
    public Task A_usage_row_leads_with_the_files_icon_and_place_then_the_code_with_the_match_bold() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        UsagesPopup popup = new("DaysBetween", rig.PathOf(string.Empty), [Search.At(rig.PathOf("a.txt"), 7, "int days = DaysBetween(a);", 11, 11)]);
        Layer(rig).Show(popup);
        await Headless.Until(() => popup.GetVisualDescendants().OfType<ListBoxItem>().Any(), "the row");

        ListBoxItem row = popup.GetVisualDescendants().OfType<ListBoxItem>().Single();
        PathIcon icon = row.GetVisualDescendants().OfType<PathIcon>().First();
        TextBlock place = row.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == "a.txt:7");
        TextBlock code = row.GetVisualDescendants().OfType<TextBlock>().First(text => text.Inlines?.Any(run => run is Avalonia.Controls.Documents.Run { FontWeight: Avalonia.Media.FontWeight.Bold }) == true);
        Assert.True(rig.Of(icon).Right <= rig.Of(place).Left + 1, "the icon, then the place");
        Assert.True(rig.Of(place).Right <= rig.Of(code).Left + 1, "the place, then the code");
        Assert.DoesNotContain(row.GetVisualDescendants().OfType<TextBlock>(), text => text.Text is "Read" or "Declaration" or "Write");
    });

    [Fact]
    public Task Usages_open_under_the_caret() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\nthree\n");
        rig.CaretTo(5);
        rig.Window.LanguageServers.Present("one", [Search.At(rig.PathOf("a.txt"), 1, "one", 0, 3)]);
        await Headless.Until(() => Open(rig) is UsagesPopup { Bounds.Height: > 0 }, "the usages popup");

        Rect popup = rig.Of(Open(rig)!);
        Point caret = rig.Editor.TranslatePoint(rig.Editor.PointOf(5), rig.Window)!.Value;
        Assert.True(popup.Top >= caret.Y + rig.Editor.LineHeight - 1, $"under the caret's row, not the window's top: popup {popup.Top}, caret {caret.Y}");
        Assert.True(Math.Abs(popup.Left - caret.X) < 2, $"at the caret's column: popup {popup.Left}, caret {caret.X}");
    });

    [Fact]
    public Task A_link_draws_in_the_accent_wherever_it_stands() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        EmptyState empty = new();
        empty.Say("Nothing here.", "Do something", () => { });
        PopupBox box = new("Link", PopupFrame.Wide) { Body = empty };
        Layer(rig).Show(box);
        await Headless.Until(() => Open(rig) == box, "the popup");
        Layer(rig).Show(new FindInFilesPopup(rig.PathOf(string.Empty), () => new EditorLook(12, 1, false, true, true, false), () => { }));
        await Headless.Until(() => Open(rig) is FindInFilesPopup, "Find in Files");

        rig.Window.TryFindResource(BrushKeys.Accent, rig.Window.ActualThemeVariant, out object? accent);
        Color expected = ((ISolidColorBrush)accent!).Color;
        List<Button> links = [.. rig.Window.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains(StyleClasses.Link))];
        Assert.NotEmpty(links);
        Assert.All(links, link => Assert.Equal(expected, ((ISolidColorBrush)link.Foreground!).Color));

        Layer(rig).Show(box);
        await Headless.Until(() => Open(rig) == box, "the first popup");
        Button emptyLink = box.GetVisualDescendants().OfType<Button>().Single(button => button.Classes.Contains(StyleClasses.Link));
        Assert.Equal(expected, ((ISolidColorBrush)emptyLink.Foreground!).Color);
    });

    [Fact]
    public Task Go_to_Symbol_and_the_repository_branches_are_titled() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# First\n\n## Second\n");
        rig.Window.LanguageServers.GoToSymbol();
        await Headless.Until(() => Open(rig) is { Bounds.Height: > 0 }, "Go to Symbol");
        AssertTitled(rig, "Go to Symbol");
        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => Open(rig) is null, "the popup to close");

        StatusChangesTests.Git(rig, "init", "-q", "-b", "main");
        StatusChangesTests.Git(rig, "config", "user.name", "Test");
        StatusChangesTests.Git(rig, "config", "user.email", "test@example.invalid");
        StatusChangesTests.Git(rig, "config", "commit.gpgsign", "false");
        StatusChangesTests.Git(rig, "add", "a.md");
        StatusChangesTests.Git(rig, "commit", "-q", "-m", "first");
        await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "BranchName").Text == "main", "the branch to be read");
        rig.Editor.Focus();

        await rig.Click(rig.Window.BranchButton);
        await Headless.Until(() => Open(rig) is { Bounds.Height: > 0 } && Open(rig)!.Title.Text == "Branches", "the branch list titled Branches");
        AssertTitled(rig, "Branches");
    });

    /// <summary>Pictures of the popups in both variants, kept to be looked at beside Passenger's.</summary>
    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public Task The_popups_are_drawn_in_both_variants(string variant) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\ncat two\n");
        rig.Window.RequestedThemeVariant = variant == "dark" ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Open(rig) is not null, "the palette");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot($"popup-commands-{variant}");
        await rig.Press(PhysicalKey.Escape);

        await rig.Press(PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Open(rig) is FindInFilesPopup, "Find in Files");
        await rig.Type("cat");
        await Headless.Until(() => Open(rig)!.Title.Found == "2 matches in 1 file", "the matches");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot($"popup-find-in-files-{variant}");
        await rig.Press(PhysicalKey.Escape);

        UsagesPopup usages = new("cat", rig.PathOf(string.Empty), [Search.At(rig.PathOf("a.txt"), 1, "cat one", 0, 3), Search.At(rig.PathOf("a.txt"), 2, "cat two", 0, 3)]);
        Layer(rig).Show(usages);
        usages.Begin();
        await Headless.Until(() => Open(rig) == usages && usages.GetVisualDescendants().OfType<ListBoxItem>().Any(), "the usages");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot($"popup-usages-{variant}");
    });
}
