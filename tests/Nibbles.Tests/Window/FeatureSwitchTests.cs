using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.Core.Features;
using Nibbles.Core.Preferences;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What a person has once a feature is off: the animations, each with its own switch and all with one, and a
/// feature with a command and a tool window.</summary>
public sealed class FeatureSwitchTests
{
    private const string Nested = "function a() {\n  if (x) {\n    y();\n  }\n}\n";

    [Theory]
    [InlineData(nameof(Settings.Animations))]
    [InlineData(nameof(Settings.SidePanelAnimation))]
    public Task With_its_animation_off_a_side_panel_is_there_or_gone_at_once(string member) => Off(member, async rig =>
    {
        ToolHost tools = rig.Window.Tools;
        double width = tools.SideWidth;
        double left = rig.Of(rig.Editor).Left;

        tools.Toggle(ToolWindowIds.Explorer);
        Assert.Null(rig.Find<PanelView>());
        tools.Toggle(ToolWindowIds.Explorer);
        Assert.NotNull(rig.Find<PanelView>());
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
        Assert.Equal(width, tools.SideWidth);
        Assert.Equal(left, rig.Of(rig.Editor).Left);
    });

    [Theory]
    [InlineData(nameof(Settings.Animations))]
    [InlineData(nameof(Settings.FolderAnimation))]
    public Task With_its_animation_off_a_folder_is_open_or_shut_at_once(string member) => Off(member, async rig =>
    {
        Directory.CreateDirectory(rig.PathOf("folder"));
        File.WriteAllText(rig.PathOf(Path.Combine("folder", "one.txt")), "1\n");
        await Headless.Until(() => Folder(rig) is not null, "the folder to be listed");
        TreeFold fold = Folder(rig)!.GetVisualDescendants().OfType<TreeFold>().First();
        ExplorerNode node = (ExplorerNode)Folder(rig)!.DataContext!;

        node.IsExpanded = true;
        await Headless.Until(() => fold.Bounds.Height > 0, "the rows to be laid out");
        Assert.Equal(Sizes.Row, fold.Bounds.Height);
        node.IsExpanded = false;
        Assert.False(fold.IsVisible);
    });

    [Theory]
    [InlineData(nameof(Settings.Animations))]
    [InlineData(nameof(Settings.CodeFoldAnimation))]
    public Task With_its_animation_off_code_folds_at_once(string member) => Off(member, async rig =>
    {
        await Headless.Until(() => rig.Editor.FoldRegions.Count > 0, "the folds to be found");
        rig.Window.Commands.Single(action => action.Name == "Fold Recursively").Run();
        Assert.Contains(rig.Editor.FoldRegions, region => region.Folded);
        Assert.False(rig.Editor.FoldSliding);
    });

    [Fact]
    public Task Turning_the_animations_off_ends_the_one_that_runs_and_on_again_brings_them_back() => Headless.Run(async () =>
    {
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.js", Nested);
        Settings settings = rig.Window.Held;
        try
        {
            rig.Window.Tools.Toggle(ToolWindowIds.Explorer);
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
            Assert.NotNull(rig.Find<PanelView>());

            await Headless.Until(() => rig.Editor.FoldRegions.Count > 0, "the folds to be found");
            rig.Window.Commands.Single(action => action.Name == "Fold Recursively").Run();

            settings.Change(Declared.Animations, false);
            await Headless.Until(() => rig.Find<PanelView>() is null, "the slide to end though no time has passed");
            Assert.False(rig.Editor.FoldSliding);

            settings.Change(Declared.Animations, true);
            rig.Window.Tools.Toggle(ToolWindowIds.Explorer);
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
            Assert.True(rig.Of(rig.Editor).Left < rig.Window.Tools.SideWidth, "the Explorer is there at once with the animations on again");
        }
        finally
        {
            settings.Reset(Declared.Animations);
        }
    });

    [Fact]
    public Task The_working_ring_turns_only_with_the_animations_on() => Headless.Run(() =>
    {
        try
        {
            WorkingRing already = new();
            StackPanel rings = new() { Children = { already } };
            Avalonia.Controls.Window window = new() { Content = rings };
            window.Show();
            Assert.Single(already.Styles);

            FeatureSwitches.PutInForce(new Settings { Animations = false });
            Assert.Empty(already.Styles);
            WorkingRing late = new();
            rings.Children.Add(late);
            Assert.Empty(late.Styles);

            FeatureSwitches.PutInForce(new Settings());
            Assert.Single(already.Styles);
            Assert.Single(late.Styles);
            window.Close();
        }
        finally
        {
            FeatureSwitches.PutInForce(new Settings());
        }
        return Task.CompletedTask;
    });

    [Fact]
    public Task The_animations_page_greys_each_one_while_they_are_all_off() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = new(new Settings { Animations = false }, Pages.Animations);
        window.Show();
        await Headless.Until(() => window.Body.Page == Pages.Animations, "the Animations page");
        Assert.Equal(["Animations", "Side panels", "Folders", "Folded code"], window.Body.Shown);
        Assert.False(window.Body.RowOf(Declared.Animations)!.IsOff);
        OptionRow part = window.Body.RowOf(Declared.FolderAnimation)!;
        Assert.True(part.IsOff);
        Assert.Contains(SettingsWords.Whys.AnimationsOff, part.Why.Text);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(window, "settings-animations-off");
        window.Close();
    });

    [Fact]
    public Task A_tool_window_whose_feature_is_off_has_no_button_and_cannot_be_shown() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        Feature trial = new("Trial");
        tools.Add(new ToolWindow("trial", "Trial", IconKeys.Bookmark, ToolPlace.Side) { Feature = trial, View = new PanelView() });
        tools.Show("trial");
        Assert.True(tools.IsShown("trial"));

        trial.Turn(false);
        tools.FollowFeatures();
        Assert.False(tools.IsShown("trial"), "the window stays though its feature is off");
        Assert.Null(tools.ButtonOf("trial"));
        tools.Show("trial");
        tools.Place("trial", true);
        Assert.False(tools.IsShown("trial"), "something other than its button still brings it");

        trial.Turn(true);
        tools.FollowFeatures();
        Assert.NotNull(tools.ButtonOf("trial"));
        tools.Show("trial");
        Assert.True(tools.IsShown("trial"));
    });

    [Fact]
    public Task A_command_whose_feature_is_off_is_in_no_menu_hears_no_keys_and_does_nothing() => Headless.Run(() =>
    {
        Feature trial = new("Trial");
        int ran = 0;
        AppAction action = new("Trial", "Ctrl+J", () => ran++) { Feature = trial };
        KeyEventArgs press = new() { Key = Key.J, KeyModifiers = KeyModifiers.Control };
        action.Run();
        Assert.True(action.Matches(press));
        Assert.True(MainWindow.Entry(action).IsVisible);
        Button button = ActionButtons.Of(IconKeys.Bookmark, action);
        Avalonia.Controls.Window window = new() { Content = button };
        window.Show();
        Assert.True(button.IsVisible);

        trial.Turn(false);
        Assert.False(button.IsVisible, "its button stays, and does nothing");
        Assert.False(action.Can(), "a list of what can run now still has it");
        action.Run();
        Assert.Equal(1, ran);
        Assert.False(action.Offered);
        Assert.False(action.Matches(press));
        Assert.False(MainWindow.Entry(action).IsVisible);
        trial.Turn(true);
        Assert.True(button.IsVisible);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task A_button_given_while_it_can_shows_only_while_its_command_can_run() => Headless.Run(() =>
    {
        Feature trial = new("Trial");
        bool script = false;
        AppAction action = new("Trial", null, () => { }) { Feature = trial, Can = () => script };
        Button button = ActionButtons.Give(new Button(), IconKeys.Bookmark, action, whileItCan: true);
        Avalonia.Controls.Window window = new() { Content = button };
        window.Show();
        Assert.False(button.IsVisible, "it is there though its command cannot run");

        script = true;
        ActionButtons.ShowWhileItCan(button, action);
        Assert.True(button.IsVisible);

        trial.Turn(false);
        Assert.False(button.IsVisible, "its button stays with its feature off");
        script = false;
        trial.Turn(true);
        Assert.False(button.IsVisible, "turning the feature on brings it though its command cannot run");

        trial.Turn(false);
        script = true;
        trial.Turn(true);
        Assert.True(button.IsVisible);
        window.Close();
        return Task.CompletedTask;
    });

    /// <summary>A window with one switch turned off as a person turns it, and time standing still: what is not there at once
    /// never comes.</summary>
    private static Task Off(string member, Func<Rig, Task> test) => Headless.Run(async () =>
    {
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.js", Nested);
        Settings settings = rig.Window.Held;
        ToggleSetting<Settings> toggle = FeatureSwitches.Of(AppFeatures.All.Single(feature => feature.Name == member));
        try
        {
            settings.Change(toggle, false);
            await test(rig);
        }
        finally
        {
            settings.Reset(toggle);
        }
    });

    private static TreeViewItem? Folder(Rig rig) => rig.Window.GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.DataContext is ExplorerNode { IsFolder: true } && row.IsEffectivelyVisible);
}
