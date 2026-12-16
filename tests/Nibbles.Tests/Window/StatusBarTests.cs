using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Nibbles.App.Problems;
using Nibbles.Core.Text;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The status bar's problems and indentation, said in marks and short words as Passenger's.</summary>
public sealed class StatusBarTests
{
    private const string Broken = "{\n  \"name\": \"check\",\n  \"broken\": ,\n  \"after\": 1\n}\n";
    private const string Whole = "{\n  \"name\": \"check\"\n}\n";

    [Fact]
    public Task A_file_without_problems_shows_a_tick_and_no_words() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("whole.json", Whole);

        StatusItem item = await Shown(rig);
        Assert.Equal(Icon(IconKeys.Check), Marks(item));
        Assert.True(string.IsNullOrEmpty(item.Text));
        Assert.Equal("No problems found in whole.json (Ctrl+Shift+M)", ToolTip.GetTip(item));
        PathIcon tick = item.GetVisualDescendants().OfType<PathIcon>().Single(icon => icon.IsEffectivelyVisible);
        rig.Window.TryFindResource(BrushKeys.Passed, rig.Window.ActualThemeVariant, out object? passed);
        Assert.Equal(((ISolidColorBrush)passed!).Color, ((ISolidColorBrush)tick.Foreground!).Color);
        rig.Shot("status-bar-tick");
    });

    [Fact]
    public Task A_file_with_a_mistake_shows_the_error_and_its_count_and_a_click_opens_problems() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("broken.json", Broken);

        StatusItem item = await Shown(rig);
        await Headless.Until(() => Counts(item).SequenceEqual(["1"]), "the error's count");
        Assert.True(string.IsNullOrEmpty(item.Text));
        Assert.StartsWith("1 error in broken.json: show them", (string)ToolTip.GetTip(item)!, StringComparison.Ordinal);
        rig.Shot("status-bar-error");

        // Problems open on Open Files; the click brings it back to the current file's.
        await rig.Press(PhysicalKey.M, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => rig.Find<ProblemsView>() is { Bounds.Height: > 0 }, "Problems to show");
        PanelTabs tabs = rig.Find<ProblemsView>()!.GetVisualDescendants().OfType<PanelTabs>().Single();
        await rig.Click(tabs.Tabs[1]);
        await Headless.Until(() => tabs.Tabs[1].IsChecked == true && tabs.Tabs[0].IsChecked != true, "Open Files to be chosen");

        await rig.Click(item);

        await Headless.Until(() => tabs.Tabs[0].IsChecked == true && tabs.Tabs[1].IsChecked != true, "the click to open Problems on Current File");
    });

    [Fact]
    public Task Errors_and_warnings_show_each_icon_with_its_count_and_the_words_go_in_the_tip() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("whole.json", Whole);
        StatusItem item = await Shown(rig);

        ProblemsController.Say(item, new ProblemCounts(2, 1, 5), "a.cs");

        Assert.Equal(Icon(IconKeys.Error, IconKeys.Problems), Marks(item));
        Assert.Equal(["2", "1"], Counts(item));
        Assert.StartsWith("2 errors, 1 warning in a.cs: show them", (string)ToolTip.GetTip(item)!, StringComparison.Ordinal);
        rig.Shot("status-bar-counts");

        ProblemsController.Say(item, new ProblemCounts(0, 3, 0), "a.cs");
        Assert.Equal(["3"], Counts(item));
    });

    [Fact]
    public Task A_file_nothing_checks_shows_no_mark() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        StatusItem item = Problems(rig);

        Assert.False(item.IsVisible);
    });

    [Fact]
    public Task An_editorconfig_that_sets_the_indentation_is_named() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        File.WriteAllText(rig.PathOf(".editorconfig"), "root = true\n[*]\nindent_style = space\nindent_size = 4\n");
        File.WriteAllText(rig.PathOf("b.txt"), "b\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));

        await Headless.Until(() => Indent(rig).Text == "4 spaces, from .editorconfig", "the indentation's source");
        Assert.Equal($"Indentation from {rig.PathOf(".editorconfig")}: click to change", ToolTip.GetTip(Indent(rig)));
        rig.Shot("status-bar-editorconfig");
    });

    [Fact]
    public Task Without_an_editorconfig_the_indentation_says_only_its_size() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n    b\n");

        await Headless.Until(() => Indent(rig).Text == "4 spaces", "the indentation");
        Assert.Equal("Indentation: click to change", ToolTip.GetTip(Indent(rig)));
    });

    [Fact]
    public Task A_working_item_shows_a_ring_before_its_words_and_hides_with_none_left() => Headless.Run(async () =>
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Avalonia.Application.Current!);
        StatusBar bar = new();
        StatusItem item = bar.Add("Server session");
        Avalonia.Controls.Window window = new() { Content = new DockPanel { Children = { bar } }, Width = 400, Height = 100 };
        window.Show();
        try
        {
            Assert.False(item.IsVisible);

            item.Working = true;
            item.Text = "Connecting to me@host…";
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            WorkingRing ring = item.GetVisualDescendants().OfType<WorkingRing>().Single();
            TextBlock words = item.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Connecting to me@host…");
            Assert.True(item.IsVisible);
            Assert.True(ring.IsEffectivelyVisible);
            Assert.True(ring.TranslatePoint(default, window)!.Value.X < words.TranslatePoint(default, window)!.Value.X);
            Rig.Shot(window, "status-bar-working");

            item.Working = false;
            item.Text = "Connected to me@host";
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            Assert.False(ring.IsEffectivelyVisible);
            Assert.True(item.IsVisible);

            item.Text = null;
            Assert.False(item.IsVisible);
            item.Working = true;
            Assert.True(item.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    // The window names these two items, so that no test reads one by its place in the bar.
    private static StatusItem Problems(Rig rig) => Named(rig, "ProblemsStatus");

    private static StatusItem Indent(Rig rig) => Named(rig, "IndentStatus");

    private static StatusItem Named(Rig rig, string name) =>
        rig.Window.GetVisualDescendants().OfType<StatusItem>().Single(item => item.Name == name);

    private static List<string?> Icon(params string[] keys) => [.. keys.Select(key => Icons.Get(key).ToString())];

    private static async Task<StatusItem> Shown(Rig rig)
    {
        StatusItem item = Problems(rig);
        await Headless.Until(() => item.IsVisible, "the problems item to show");
        return item;
    }

    private static List<string?> Marks(StatusItem item) => [.. item.GetVisualDescendants().OfType<PathIcon>()
        .Where(icon => icon.IsEffectivelyVisible).Select(icon => icon.Data?.ToString())];

    private static List<string?> Counts(StatusItem item) => [.. item.GetVisualDescendants().OfType<TextBlock>()
        .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text)).Select(text => text.Text)];
}
