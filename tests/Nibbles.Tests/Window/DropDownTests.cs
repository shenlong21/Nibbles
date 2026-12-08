using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The drop-downs of the project and the branch buttons.</summary>
public sealed class DropDownTests
{
    [Fact]
    public Task The_project_button_drops_what_can_be_opened() => Headless.Run(async () =>
    {
        // A folder open before, as the session keeps it.
        string before = Directory.CreateTempSubdirectory("nibbles-lately-").FullName;
        using Rig rig = await Rig.Open("a.txt", "a\n");

        rig.Window.Restore(new Session { Recent = [before] });

        await rig.Click(Named<Button>(rig, "ProjectButton"));
        await Headless.Until(() => Row(rig, "Open Folder…") is not null, "the project's drop-down");
        Assert.NotNull(Row(rig, "New Window"));
        rig.Shot("drop-project");

        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => Row(rig, "Open Folder…") is null, "Escape to close it");

        await rig.Click(Named<Button>(rig, "ProjectButton"));
        await Headless.Until(() => Row(rig, Path.GetFileName(before)) is not null, "the folder open before");
        await rig.Click(Row(rig, Path.GetFileName(before))!);
        // With a file open, it is asked where.
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "to be asked where");
        rig.Window.OwnedWindows[0].Close();
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 0, "the question to go");
        await rig.Press(PhysicalKey.W, RawInputModifiers.Control);
        await rig.Click(Named<Button>(rig, "ProjectButton"));
        await Headless.Until(() => Row(rig, Path.GetFileName(before)) is not null, "the folder open before");
        await rig.Click(Row(rig, Path.GetFileName(before))!);
        await Headless.Until(() => Named<TextBlock>(rig, "ProjectName").Text == Path.GetFileName(before), "that folder to open");
    });

    [Fact]
    public Task The_branch_button_offers_a_repository_where_there_is_none() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        await rig.Click(Named<Button>(rig, "BranchButton"));
        await Headless.Until(() => Row(rig, "Create Git Repository") is not null, "the offer to make a repository");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => Directory.Exists(rig.PathOf(".git")), "git init");
    });

    [Fact]
    public Task A_branch_is_asked_about_before_anything_is_done_with_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        Git(rig, "init", "-q", "-b", "main");
        Git(rig, "config", "user.name", "Test");
        Git(rig, "config", "user.email", "test@example.invalid");
        Git(rig, "config", "commit.gpgsign", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "commit", "-q", "-m", "first");
        Git(rig, "branch", "other");
        // The window reads the repository as the view of it is opened.
        await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Named<TextBlock>(rig, "BranchName").Text == "main", "the branch to be read");
        rig.Editor.Focus();

        await rig.Click(Named<Button>(rig, "BranchButton"));
        await Headless.Until(() => Row(rig, "other") is not null, "the branches");
        Assert.NotNull(Row(rig, "Fetch"));
        rig.Shot("drop-branch");

        await rig.Click(Row(rig, "other")!);
        await Headless.Until(() => Row(rig, "Switch to it") is not null, "what can be done with the branch");
        Assert.NotNull(Row(rig, "Merge into main"));
        rig.Shot("drop-branch-one");
        // Still on the branch it was: choosing one only asked.
        Assert.Equal("main", Named<TextBlock>(rig, "BranchName").Text);

        await rig.Click(Row(rig, "Switch to it")!);
        await Headless.Until(() => Named<TextBlock>(rig, "BranchName").Text == "other", "the switch");

        await rig.Click(Named<Button>(rig, "BranchButton"));
        await Headless.Until(() => Row(rig, "main") is not null, "the branches");
        await rig.Type("mai");
        await Headless.Until(() => Row(rig, "Fetch") is null, "typing to narrow the list");
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => Row(rig, "Delete…") is not null, "what can be done with main");
    });

    private static T Named<T>(Rig rig, string name) where T : Control =>
        rig.Window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    /// <summary>The row of the drop-down whose first words are these.</summary>
    private static ListBoxItem? Row(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<ListBoxItem>()
        .FirstOrDefault(row => row.IsEffectivelyVisible && row.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == words));

    private static void Git(Rig rig, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = Path.GetDirectoryName(rig.PathOf("a.txt")) };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.WaitForExit();
    }
}
