using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Docking;
using Nibbles.App.History;
using Nibbles.App.SourceControl;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The Source Control window's two tabs, against a real repository.</summary>
public sealed class SourceControlTests
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    [Fact]
    public Task Commit_takes_the_ticked_files_new_ones_once_ticked() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        File.WriteAllText(rig.PathOf("new.txt"), "new\n");
        File.WriteAllText(rig.PathOf("other.txt"), "other\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Box(rig, "new.txt") is { Bounds.Height: > 0 }, "the changes to be listed");

        Assert.True(Box(rig, "a.txt")!.IsChecked);
        Assert.False(Box(rig, "new.txt")!.IsChecked);
        Assert.Null(Box(rig, "Changes")!.IsChecked);
        // The box is level with its row, not hung low as a form's 32 high one would be.
        Border drawn = Box(rig, "a.txt")!.GetVisualDescendants().OfType<Border>().First(border => border.Name == "NormalRectangle");
        Assert.Equal(rig.Of(Row(rig, "a.txt")!).Center.Y, rig.Of(drawn).Center.Y, 1.0);
        await rig.Click(Box(rig, "new.txt")!);
        Assert.True(Box(rig, "new.txt")!.IsChecked);

        TextBox message = Panel(rig)!.GetVisualDescendants().OfType<TextBox>().Single();
        message.Text = "second";
        rig.Shot("git-changes");
        message.Focus();
        await rig.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        await Headless.Until(() => Said(rig, "log", "-1", "--format=%s") == "second", "the commit");

        Assert.Equal("a.txt\nnew.txt", Said(rig, "show", "--name-only", "--format=", "HEAD"));
        Assert.Equal("?? other.txt", Said(rig, "status", "--porcelain"));
        await Headless.Until(() => Box(rig, "a.txt") is null, "the list to follow");
        Assert.Equal(string.Empty, message.Text);
    });

    [Fact]
    public Task With_something_staged_a_box_stages_and_Commit_takes_the_index() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        File.WriteAllText(rig.PathOf("new.txt"), "new\n");
        File.WriteAllText(rig.PathOf("other.txt"), "other\n");
        Said(rig, "add", "a.txt");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Box(rig, "Staged") is { Bounds.Height: > 0 }, "the staged group");
        Assert.True(Box(rig, "a.txt")!.IsChecked);
        Assert.False(Box(rig, "new.txt")!.IsChecked);

        await rig.Click(Box(rig, "new.txt")!);
        await Headless.Until(() => Box(rig, "new.txt")?.IsChecked == true, "the file to be staged");
        await rig.Click(Row(rig, "other.txt")!);
        await rig.Press(PhysicalKey.Space);
        await Headless.Until(() => Box(rig, "other.txt")?.IsChecked == true, "Space to stage it");

        TextBox message = Panel(rig)!.GetVisualDescendants().OfType<TextBox>().Single();
        message.Text = "all three";
        message.Focus();
        await rig.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        await Headless.Until(() => Said(rig, "log", "-1", "--format=%s") == "all three", "the commit");
        Assert.Equal("a.txt\nnew.txt\nother.txt", Said(rig, "show", "--name-only", "--format=", "HEAD"));
    });

    [Fact]
    public Task A_stash_opens_to_its_files_and_pops() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), "put away\n");
        Said(rig, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "stash", "push", "-m", "half done");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Tab(rig, "Stashes 1") is { Bounds.Height: > 0 }, "the stash to be counted");

        await rig.Click(Tab(rig, "Stashes 1")!);
        await Headless.Until(() => Row(rig, "half done") is { Bounds.Height: > 0 }, "the stash to be listed");
        await rig.Click(Row(rig, "half done")!);
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "its file");
        rig.Shot("git-stashes");

        Button pop = Panel(rig)!.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Pop") && button.IsEffectivelyVisible);
        await rig.Click(pop);
        await Headless.Until(() => rig.Text == "put away\n", "the change to come back");
        await Headless.Until(() => Said(rig, "stash", "list") == string.Empty, "the stash to be gone");
    });

    /// <summary>In a side too narrow for the tabs and the buttons beside them, the tabs give way: none is drawn under a button.</summary>
    [Theory]
    [InlineData(280)]
    [InlineData(217)]
    [InlineData(200)]
    [InlineData(160)]
    public Task The_tabs_give_way_to_the_buttons_in_a_narrow_side(double width) => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), "put away\n");
        Said(rig, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "stash", "push", "-m", "half done");
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Tab(rig, "Stashes 1") is { Bounds.Height: > 0 } && Box(rig, "a.txt") is not null, "the stash and the change");

        rig.Window.Tools.SideWidth = width;
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        rig.Shot($"git-tabs-{width}");

        PanelTabs tabs = Panel(rig)!.GetVisualDescendants().OfType<PanelTabs>().Single();
        Control bar = tabs.GetVisualParent<Control>()!;
        double buttons = bar.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && !tabs.Tabs.Contains(button)).Min(button => rig.Of(button).Left);
        Assert.True(rig.Of(tabs).Right <= buttons + 0.5, $"The tabs end at {rig.Of(tabs).Right}, past the first button at {buttons}");
        Assert.True(tabs.ClipToBounds, "What has no room is cut at the tabs' edge, not drawn under a button");
        ToggleButton stashes = tabs.Tabs[1];
        TextBlock name = stashes.GetVisualDescendants().OfType<TextBlock>().First();
        Assert.True(name.Bounds.Width >= 28, $"Stashes has {name.Bounds.Width} for its name: the ellipsis alone");
        // Its tip says the name where that is cut short; at the side's first width it is whole.
        Assert.Equal(width >= Sizes.SidePanel ? null : "Stashes 1", ToolTip.GetTip(stashes));

        // Whatever the width, the wheel brings the last tab under the pointer, a click opens it, and it stays in view.
        rig.Window.MouseWheel(rig.Of(tabs).Center, new Vector(0, -100));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Point at = new(Math.Min(rig.Of(tabs).Right, rig.Of(stashes).Right) - 8, rig.Of(tabs).Center.Y);
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Left);
        rig.Window.MouseUp(at, MouseButton.Left);
        await Headless.Until(() => Row(rig, "half done") is { Bounds.Height: > 0 }, "the stashes");
        rig.Shot($"git-tabs-{width}-stashes");
        Assert.Equal(1, tabs.Choice);
        Assert.True(rig.Of(stashes).Left >= rig.Of(tabs).Left - 0.5, "The open tab is in view from its start");
    });

    [Fact]
    public Task A_change_bar_offers_to_put_its_lines_back() => Headless.Run(async () =>
    {
        using Rig rig = await Committed("one\ntwo\nthree\nfour\nfive\n", "one\n2\nthree\nfour\nfive\nsix\n");
        await Headless.Until(() => rig.Editor.ChangeMarks.Count == 2, "the changes to be marked");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("git-change-bars");

        ChangeColumn column = ((ISourceControlHost)rig.Window).ActiveEditor!.Changes;
        Point at = rig.Editor.TranslatePoint(rig.Editor.GutterColumnPoint(column, 1), rig.Window)!.Value;
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Left);
        rig.Window.MouseUp(at, MouseButton.Left);
        await Headless.Until(() => Offered(rig, "Discard change") is not null, "the card");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("git-change-card");
        await ClickOffered(rig, "Discard change");

        await Headless.Until(() => rig.Text == "one\ntwo\nthree\nfour\nfive\nsix\n", "the line to be put back");
        await Headless.Until(() => rig.Editor.ChangeMarks.Count == 1, "its mark to go");
    });

    [Fact]
    public Task The_change_at_the_caret_is_put_back_by_its_keys_and_one_step_undoes_it() => Headless.Run(async () =>
    {
        using Rig rig = await Committed("one\ntwo\n", "one\n2\n");
        await Headless.Until(() => rig.Editor.ChangeMarks.Count == 1, "the change to be marked");
        rig.CaretTo(4);

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Alt);
        await Headless.Until(() => rig.Text == "one\ntwo\n", "the line to be put back");

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control);
        await Headless.Until(() => rig.Text == "one\n2\n", "the discard to be undone");
    });

    [Fact]
    public Task A_diff_puts_back_the_change_the_caret_is_in() => Headless.Run(async () =>
    {
        using Rig rig = await Committed("one\ntwo\nthree\n", "1\ntwo\n3\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        await rig.Click(Row(rig, "a.txt")!);
        await Headless.Until(() => Offered(rig, "Discard change") is not null, "the diff");

        // The diff opens on its first change, once Git has answered; its banner is there before that.
        await Headless.Until(() => Sides(rig) is [{ } shown] && shown.Text.StartsWith("one", StringComparison.Ordinal), "the lines");
        await ClickOffered(rig, "Discard change");

        await Headless.Until(() => File.ReadAllText(rig.PathOf("a.txt")) == "one\ntwo\n3\n", "that change alone to be put back");
    });

    [Fact]
    public Task A_diff_can_be_shown_in_two_columns_and_still_puts_a_change_back() => Headless.Run(async () =>
    {
        using Rig rig = await Committed("one\ntwo\nthree\nfour\n", "one\n2\nand a half\nthree\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        await rig.Click(Row(rig, "a.txt")!);
        await Headless.Until(() => Offered(rig, "Side by side") is not null && Sides(rig) is [{ } shown]
            && shown.Text.Contains("half", StringComparison.Ordinal), "the diff");

        await ClickOffered(rig, "Side by side");
        await Headless.Until(() => Offered(rig, "Inline") is not null && Sides(rig).Count == 2, "the two columns");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Equal("one\ntwo\n\nthree\nfour", Sides(rig)[0].Text);
        Assert.Equal("one\n2\nand a half\nthree\n", Sides(rig)[1].Text);
        rig.Shot("git-side-by-side");

        await ClickOffered(rig, "Discard change");
        await Headless.Until(() => File.ReadAllText(rig.PathOf("a.txt")) == "one\ntwo\nthree\n", "the change to be put back");

        await ClickOffered(rig, "Inline");
        await Headless.Until(() => Sides(rig).Count == 1, "the inline view again");
    });

    [Fact]
    public Task A_files_commits_are_listed_shown_and_restored() => Headless.Run(async () =>
    {
        using Rig rig = await Committed("two\n", "now\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        // Its stripe button is the fifth.
        await rig.Click(rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>().ElementAt(4));
        await Headless.Until(() => Tab(rig.Find<HistoryView>(), "Git") is { Bounds.Height: > 0 }, "the history window");
        await rig.Click(Tab(rig.Find<HistoryView>(), "Git")!);
        await Headless.Until(() => Commit(rig, "lines") is { Bounds.Height: > 0 } && Commit(rig, "first") is not null, "the commits");

        await rig.Click(Commit(rig, "lines")!);
        await Headless.Until(() => Offered(rig, "Side by side") is not null && Sides(rig) is [{ } shown]
            && shown.Text.Contains("two", StringComparison.Ordinal), "what the commit changed");
        Assert.Equal("one\ntwo", Sides(rig).Single().Text);
        rig.Shot("git-file-history");

        // The working change opens in its own tab, not in the commit's.
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        await rig.Click(Row(rig, "a.txt")!);
        await Headless.Until(() => Offered(rig, "Discard change") is not null, "the working change");

        await rig.Click(rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>().ElementAt(4));
        await Headless.Until(() => Commit(rig, "first") is { Bounds.Height: > 0 }, "the commits again");
        DockPanel row = Commit(rig, "first")!.GetVisualDescendants().OfType<DockPanel>().First(panel => panel.ContextMenu is not null);
        MenuItem restore = row.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(AutomationProperties.GetName(item), "Restore This Version"));
        restore.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Headless.UntilOrSay(() =>
        {
            // Windows refuses the save while another program (Git, a virus scanner) holds the file. Nibbles tries for half a second,
            // then says so and keeps the text: saved again here, as a person would.
            if (rig.Window.FrontTab is EditorTab { IsDirty: true, Problem: not null } refused)
            {
                refused.Save();
            }
            return File.ReadAllText(rig.PathOf("a.txt")) == "one\n";
        }, () =>
        {
            EditorTab? tab = rig.Window.FrontTab as EditorTab;
            return $"the first version to be back; the status bar says \"{rig.Window.StatusBar.Said}\", the file's tab "
                + (tab is null ? "is not in front" : $"holds \"{tab.Editor.Text}\", unsaved: {tab.IsDirty}, problem: \"{tab.Problem}\"")
                + $", the file \"{File.ReadAllText(rig.PathOf("a.txt"))}\"";
        });
    });

    private static ListBoxItem? Commit(Rig rig, string subject) => rig.Find<HistoryView>()?.GetVisualDescendants().OfType<ListBoxItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && item.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == subject));

    private static List<CodeEditor> Sides(Rig rig) =>
        [.. rig.Window.GetVisualDescendants().OfType<CodeEditor>().Where(editor => editor.IsEffectivelyVisible)];

    private static Button? Offered(Rig rig, string words) => Avalonia.Controls.TopLevel.GetTopLevel(rig.Window)!.GetVisualDescendants()
        .OfType<Button>().FirstOrDefault(button => Equals(button.Content, words) && button.IsEffectivelyVisible);

    /// <summary>Clicks a button that is offered, until it is heard: a diff read again makes its buttons anew, and where that comes
    /// between the press and the release the click is lost. A person clicks again.</summary>
    private static async Task ClickOffered(Rig rig, string words)
    {
        bool heard = false;
        await Headless.Until(() =>
        {
            if (!heard && Offered(rig, words) is { Bounds.Height: > 0 } button)
            {
                button.Click += (_, _) => heard = true;
                Rig.Press(rig.Window, rig.Of(button).Center);
            }
            return heard;
        }, $"the click on \"{words}\" to be heard");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
    }

    private static async Task<Rig> Committed(string committed, string now)
    {
        Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), committed);
        Said(rig, "commit", "-q", "-a", "-m", "lines");
        File.WriteAllText(rig.PathOf("a.txt"), now);
        await Headless.Until(() => rig.Text == now, "the editor to follow");
        return rig;
    }

    [Fact]
    public Task A_refresh_keeps_the_chosen_stash_chosen() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        foreach (string name in new[] { "older", "newer" })
        {
            File.WriteAllText(rig.PathOf("a.txt"), name + "\n");
            Said(rig, "stash", "push", "-m", name);
        }
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Tab(rig, "Stashes 2") is { Bounds.Height: > 0 }, "the stashes to be counted");
        await rig.Click(Tab(rig, "Stashes 2")!);
        await Headless.Until(() => Row(rig, "older") is { Bounds.Height: > 0 }, "the stashes to be listed");
        Row(rig, "older")!.IsSelected = true;
        ListBoxItem was = Row(rig, "older")!;

        // How long ago each was made is part of what is read, so a second later the list is made again.
        await Headless.Pass(TimeSpan.FromMilliseconds(1100));
        await rig.Click(rig.Window.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible
            && button.Content is PathIcon icon && icon.Data == Icons.Get(IconKeys.Rerun)));
        await Headless.Until(() => Row(rig, "older") is { } now && now != was, "the list to be made again");

        Assert.True(Row(rig, "older")!.IsSelected);
        Assert.False(Row(rig, "newer")!.IsSelected);
    });

    [Fact]
    public Task A_list_made_again_under_a_press_does_not_lose_the_click() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), "put away\n");
        Said(rig, "stash", "push", "-m", "half done");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Tab(rig, "Stashes 1") is { Bounds.Height: > 0 }, "the stash to be counted");
        await rig.Click(Tab(rig, "Stashes 1")!);
        await Headless.Until(() => Row(rig, "half done") is { Bounds.Height: > 0 }, "the stash to be listed");
        GitPanel panel = Panel(rig)!;
        Button pop = panel.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Pop") && button.IsEffectivelyVisible);
        Point at = rig.Of(pop).Center;

        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Left);
        // What a read does a second later, when how long ago the stash was made has changed.
        panel.Update(panel.Repository, panel.Status, [.. panel.Saved.Select(saved => saved with { When = "a while ago" })]);
        rig.Window.MouseUp(at, MouseButton.Left);

        await Headless.Until(() => Said(rig, "stash", "list") == string.Empty, "the stash to be popped");
    });

    [Fact]
    public Task Files_can_be_listed_under_their_folders() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        Directory.CreateDirectory(rig.PathOf(Path.Combine("src", "deep")));
        File.WriteAllText(rig.PathOf(Path.Combine("src", "deep", "in.txt")), "in\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Row(rig, "in.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        // Listed flat, the folder is said only beside the file's name, with the system's own separator: on Linux those are
        // the very words a folder's row has.
        Assert.Same(Row(rig, "in.txt"), Row(rig, Path.Combine("src", "deep")));

        Panel(rig)!.ByFolder = true;
        await Headless.Until(() => Row(rig, "src/deep") is { Bounds.Height: > 0 } folder && folder != Row(rig, "in.txt"), "the folder's row");
        rig.Shot("git-folders");
    });

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public Task The_git_view_has_one_split_Commit_button_whose_drop_down_commits_and_pushes(string appearance) => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        using Remote remote = Remote.Beside(rig);
        new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Box(rig, "a.txt") is { Bounds.Height: > 0 }, "the changes to be listed");

        Assert.Single(Panel(rig)!.GetVisualDescendants().OfType<SplitButton>());
        Assert.DoesNotContain(Panel(rig)!.GetVisualDescendants().OfType<Button>(), button => Equals(button.Content, "Commit and Push"));
        SplitButton commit = Panel(rig)!.GetVisualDescendants().OfType<SplitButton>().Single();
        Assert.False(commit.IsEnabled);

        Panel(rig)!.GetVisualDescendants().OfType<TextBox>().Single().Text = "pushed";
        await Headless.Until(() => commit.IsEnabled, "Commit to be possible");
        rig.Window.MouseDown(Middle(rig, commit, "PART_SecondaryButton"), MouseButton.Left);
        rig.Window.MouseUp(Middle(rig, commit, "PART_SecondaryButton"), MouseButton.Left);
        await Headless.Until(() => Choice(rig, "Commit and Push") is not null, "the drop-down");
        // The menu opens from the button's left edge, inside the Git panel and not leftward over the side stripe.
        double menuLeft = Choice(rig, "Commit and Push")!.TranslatePoint(default, rig.Window)!.Value.X;
        double panelLeft = Panel(rig)!.TranslatePoint(default, rig.Window)!.Value.X;
        Assert.True(menuLeft >= panelLeft, $"the drop-down starts at {menuLeft}, left of the panel at {panelLeft}");
        rig.Shot("commit-split-button-" + appearance.ToLowerInvariant());
        if (appearance == "Light")
        {
            rig.Shot("commit-split-button");
        }
        Choice(rig, "Commit and Push")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        await Headless.Until(() => Said(rig, "log", "-1", "--format=%s") == "pushed", "the commit");
        await Headless.Until(() => remote.Said("log", "-1", "--format=%s", "HEAD") == "pushed", "the push");
    });

    [Fact]
    public Task The_main_part_of_Commit_commits_without_pushing_and_the_command_with_no_message_gives_the_message_the_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        using Remote remote = Remote.Beside(rig);
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        // With no message the command takes no step but putting the keys in the message box.
        await Headless.Until(() => Box(rig, "a.txt") is { Bounds.Height: > 0 }, "the view");
        Panel(rig)!.CommitAndPush();
        TextBox message = Panel(rig)!.GetVisualDescendants().OfType<TextBox>().Single();
        await Headless.Until(() => message.IsFocused, "the message to take the keys");
        Assert.Equal("first", Said(rig, "log", "-1", "--format=%s"));

        message.Text = "local only";
        SplitButton commit = Panel(rig)!.GetVisualDescendants().OfType<SplitButton>().Single();
        await Headless.Until(() => commit.IsEnabled, "Commit to be possible");
        await rig.Click(Part(commit, "PART_PrimaryButton"));
        await Headless.Until(() => Said(rig, "log", "-1", "--format=%s") == "local only", "the commit");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.Equal(string.Empty, remote.Said("branch", "--list"));
    });

    [Fact]
    public Task A_failed_push_after_Commit_and_Push_says_so() => Headless.Run(async () =>
    {
        // No remote named origin: the commit is made, the push fails, and the view says why.
        using Rig rig = await Repository();
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Box(rig, "a.txt") is { Bounds.Height: > 0 }, "the changes to be listed");
        Panel(rig)!.GetVisualDescendants().OfType<TextBox>().Single().Text = "no remote";
        SplitButton commit = Panel(rig)!.GetVisualDescendants().OfType<SplitButton>().Single();
        await Headless.Until(() => commit.IsEnabled, "Commit to be possible");
        rig.Window.MouseDown(Middle(rig, commit, "PART_SecondaryButton"), MouseButton.Left);
        rig.Window.MouseUp(Middle(rig, commit, "PART_SecondaryButton"), MouseButton.Left);
        await Headless.Until(() => Choice(rig, "Commit and Push") is not null, "the drop-down");
        Choice(rig, "Commit and Push")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        await Headless.Until(() => Said(rig, "log", "-1", "--format=%s") == "no remote", "the commit");
        await Headless.Until(() => Panel(rig)!.GetVisualDescendants().OfType<SelectableTextBlock>().Any(text => text.IsEffectivelyVisible
            && !string.IsNullOrEmpty(text.Text) && text.Text.Contains("origin", StringComparison.OrdinalIgnoreCase)), "the failure to be said");
    });

    private static Button Part(SplitButton split, string name) => split.GetVisualDescendants().OfType<Button>().Single(button => button.Name == name);

    private static Point Middle(Rig rig, SplitButton split, string name) => rig.Of(Part(split, name)).Center;

    private static MenuItem? Choice(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == words);

    /// <summary>A bare repository to push to, named origin in the rig's repository.</summary>
    private sealed class Remote : IDisposable
    {
        private readonly string folder;

        private Remote(string folder) => this.folder = folder;

        public static Remote Beside(Rig rig)
        {
            string folder = Path.Combine(Path.GetTempPath(), "nibbles-remote-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            Run(folder, "init", "-q", "--bare");
            SourceControlTests.Said(rig, "remote", "add", "origin", folder);
            return new Remote(folder);
        }

        public string Said(params string[] arguments) => Run(folder, arguments);

        public void Dispose()
        {
            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
                Directory.Delete(folder, true);
            }
            catch (IOException)
            {
                // Left in the temp folder.
            }
        }

        private static string Run(string folder, params string[] arguments)
        {
            ProcessStartInfo start = new("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }
            using Process process = Process.Start(start)!;
            string said = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return said.Replace("\r\n", "\n").TrimEnd('\n');
        }
    }

    private static async Task<Rig> Repository()
    {
        Rig rig = await Rig.Open("a.txt", "one\n");
        Said(rig, "init", "-q");
        Said(rig, "config", "core.autocrlf", "false");
        Said(rig, "config", "user.name", "Test");
        Said(rig, "config", "user.email", "test@example.invalid");
        Said(rig, "config", "commit.gpgsign", "false");
        Said(rig, "add", "a.txt");
        Said(rig, "commit", "-q", "-m", "first");
        return rig;
    }

    private static GitPanel? Panel(Rig rig) => rig.Find<PanelView>() as GitPanel;

    private static ToggleButton? Tab(Rig rig, string title) => Tab(Panel(rig), title);

    private static ToggleButton? Tab(Control? view, string title) => view?.GetVisualDescendants().OfType<ToggleButton>()
        .FirstOrDefault(tab => tab.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == title));

    private static ListBoxItem? Row(Rig rig, string name) => Panel(rig)?.GetVisualDescendants().OfType<ListBoxItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && item.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == name));

    private static CheckBox? Box(Rig rig, string name) => Row(rig, name)?.GetVisualDescendants().OfType<CheckBox>().SingleOrDefault();

    /// <summary>What git says in the rig's folder, its last line end taken off.</summary>
    private static string Said(Rig rig, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = Path.GetDirectoryName(rig.PathOf("a.txt")), RedirectStandardOutput = true };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string said = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return said.Replace("\r\n", "\n").TrimEnd('\n');
    }
}
