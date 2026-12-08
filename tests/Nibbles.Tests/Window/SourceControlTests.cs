using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.SourceControl;
using Nibbles.Ui;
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

    [Fact]
    public Task Files_can_be_listed_under_their_folders() => Headless.Run(async () =>
    {
        using Rig rig = await Repository();
        Directory.CreateDirectory(rig.PathOf(Path.Combine("src", "deep")));
        File.WriteAllText(rig.PathOf(Path.Combine("src", "deep", "in.txt")), "in\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Row(rig, "in.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        Assert.Null(Row(rig, "src/deep"));

        Panel(rig)!.ByFolder = true;
        await Headless.Until(() => Row(rig, "src/deep") is { Bounds.Height: > 0 }, "the folder's row");
        rig.Shot("git-folders");
    });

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

    private static ToggleButton? Tab(Rig rig, string title) => Panel(rig)?.GetVisualDescendants().OfType<ToggleButton>()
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
