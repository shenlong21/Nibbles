using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The title bar's Back and Forward arrows and its magnifier, as Passenger's.</summary>
public sealed class TitleBarTests
{
    [Fact]
    public Task Back_and_forward_stand_after_the_branch_button_and_the_magnifier_before_settings() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        ShrinkingRow left = Of(rig, "BranchButton").GetVisualParent<ShrinkingRow>()!;
        List<Control> order = [.. left.Children];
        Assert.Equal(order.IndexOf(Of(rig, "BranchButton")) + 1, order.IndexOf(Of(rig, "BackButton")));
        Assert.Equal(order.IndexOf(Of(rig, "BackButton")) + 1, order.IndexOf(Of(rig, "ForwardButton")));

        ShrinkingRow right = Of(rig, "SettingsButton").GetVisualParent<ShrinkingRow>()!;
        Assert.Equal(right.Children.IndexOf(Of(rig, "SettingsButton")) - 1, right.Children.IndexOf(Of(rig, "SearchButton")));
        Assert.True(rig.Of(Of(rig, "SearchButton")).Left > rig.Of(Of(rig, "BranchButton")).Right);
        rig.Shot("titlebar-arrows-none");
    });

    [Fact]
    public Task The_arrows_are_greyed_until_there_is_somewhere_to_go_and_their_clicks_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Button back = Of(rig, "BackButton");
        Button forward = Of(rig, "ForwardButton");
        Assert.False(back.IsEnabled);
        Assert.False(forward.IsEnabled);

        File.WriteAllText(rig.PathOf("b.txt"), "b\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Text == "b\n", "the other file");
        Assert.True(back.IsEnabled);
        Assert.False(forward.IsEnabled);
        rig.Shot("titlebar-arrows-back");

        await rig.Click(back);
        await Headless.Until(() => rig.Text == "a\n", "back in the first file");
        Assert.True(forward.IsEnabled);
        Assert.False(back.IsEnabled);
        rig.Shot("titlebar-arrows-forward");

        await rig.Click(forward);
        await Headless.Until(() => rig.Text == "b\n", "forward again");
        Assert.True(back.IsEnabled);
    });

    [Fact]
    public Task The_tips_name_each_button_and_its_keys_and_a_greyed_one_still_shows_its_tip() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        Assert.Equal("Back (Alt+Left)", ToolTip.GetTip(Of(rig, "BackButton")));
        Assert.Equal("Forward (Alt+Right)", ToolTip.GetTip(Of(rig, "ForwardButton")));
        Assert.Equal("Find in Files (Ctrl+Shift+F)", ToolTip.GetTip(Of(rig, "SearchButton")));
        Assert.False(Of(rig, "BackButton").IsEnabled);
        Assert.True(ToolTip.GetShowOnDisabled(Of(rig, "BackButton")));
    });

    [Fact]
    public Task The_magnifier_opens_find_in_files() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        await rig.Click(Of(rig, "SearchButton"));

        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<Nibbles.App.FindInFiles.FindInFilesPopup>().Any(), "Find in Files to open");
    });

    [Fact]
    public Task A_narrow_window_drops_the_arrows_whole() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(1, Of(rig, "BackButton").Opacity);

        rig.Window.MinWidth = 0;
        rig.Window.Width = 380;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        rig.Shot("titlebar-arrows-narrow");
        Assert.Equal(0, Of(rig, "BackButton").Opacity);
        Assert.Equal(0, Of(rig, "ForwardButton").Opacity);
        Assert.Equal(1, Of(rig, "SettingsButton").Opacity);
    });

    private static Button Of(Rig rig, string name) => rig.Window.FindControl<Button>(name)!;
}
