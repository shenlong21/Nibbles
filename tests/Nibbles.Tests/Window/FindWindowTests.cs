using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Results;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What Find in Files found, kept in the Find window.</summary>
public sealed class FindWindowTests
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    [Fact]
    public Task A_search_is_kept_gone_through_run_again_and_closed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\ndog\ncat two\n");
        Directory.CreateDirectory(rig.PathOf("sub"));
        File.WriteAllText(rig.PathOf(Path.Combine("sub", "b.txt")), "a cat\n");

        await rig.Press(PhysicalKey.F, CtrlShift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("cat");
        await Headless.Until(() => Said(rig, "3 matches in 2 files"), "the popup to find them");
        await rig.Press(PhysicalKey.Enter, RawInputModifiers.Control);

        await Headless.Until(() => rig.Find<ResultsView>() is not null && List(rig).ItemCount == 5, "two files over three lines");
        rig.Shot("find-window");
        // The first found line is chosen, with the keys in the list.
        await rig.Press(PhysicalKey.ArrowDown);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 2, "to go to the second match");

        File.WriteAllText(rig.PathOf(Path.Combine("sub", "b.txt")), "a cat\ncat again\n");
        await rig.Click(Buttons(rig).Single(button => button.GetVisualDescendants().OfType<PathIcon>()
            .Any(icon => icon.Data == Nibbles.Ui.Icons.Get(Nibbles.Ui.IconKeys.Rerun))));
        await Headless.Until(() => List(rig).ItemCount == 6, "the new line");

        await rig.Click(Buttons(rig).Single(button => button.Classes.Contains(Nibbles.Ui.StyleClasses.TabClose)));
        await Headless.Until(() => List(rig).ItemCount == 0, "nothing kept");
    });

    /// <summary>With more searches kept than the bar has room for, each tab still shows some of its name and says the whole in
    /// its tip, the open one is in view, and the wheel and the keys reach the others.</summary>
    [Theory]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(20)]
    public Task Many_searches_keep_their_names_and_the_open_one_in_view(int count) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\ndog\ncat two\n");
        await rig.Press(PhysicalKey.F, CtrlShift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("cat");
        await Headless.Until(() => Said(rig, "2 matches in 1 file"), "the popup to find them");
        await rig.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<ResultsView>() is not null && List(rig).ItemCount > 0, "the Find window");

        ResultsView view = rig.Find<ResultsView>()!;
        PanelTabs tabs = view.Tabs;
        Assert.Null(ToolTip.GetTip(tabs.Tabs[0]));
        for (int i = 1; i < count; i++)
        {
            tabs.Add($"a search with rather a long name, number {i}", () => { });
        }
        ToggleButton last = tabs.Tabs[^1];
        tabs.Open(last);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot($"find-tabs-{count}");

        Assert.All(tabs.Tabs.Skip(1), tab => Assert.True(Name(tab).Bounds.Width >= 28, $"{Name(tab).Text} has {Name(tab).Bounds.Width} for its name"));
        Assert.Equal(Name(last).Text, ToolTip.GetTip(last));
        Assert.True(InView(rig, tabs, last), "The open tab is in view");
        double buttons = Buttons(rig).Where(button => !tabs.IsVisualAncestorOf(button)).Min(button => rig.Of(button).Left);
        Assert.True(tabs.ClipToBounds && rig.Of(tabs).Right <= buttons + 0.5, $"The tabs end at {rig.Of(tabs).Right}, past the first button at {buttons}");

        rig.Window.MouseWheel(rig.Of(tabs).Center, new Vector(0, 100));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(InView(rig, tabs, tabs.Tabs[0]), "The wheel reaches the first");
        last.Focus(NavigationMethod.Tab);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(InView(rig, tabs, last), "The keys bring the one they are on into view");
    });

    private static bool InView(Rig rig, PanelTabs tabs, ToggleButton tab) =>
        rig.Of(tab).Left >= rig.Of(tabs).Left - 0.5 && rig.Of(tab).Right <= rig.Of(tabs).Right + 0.5;

    private static TextBlock Name(ToggleButton tab) => tab.GetVisualDescendants().OfType<TextBlock>().First();

    private static ListBox List(Rig rig) => rig.Find<ResultsView>()!.GetVisualDescendants().OfType<ListBox>().Single();

    private static IEnumerable<Button> Buttons(Rig rig) => rig.Find<ResultsView>()!.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible);

    private static bool Said(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == words);
}
