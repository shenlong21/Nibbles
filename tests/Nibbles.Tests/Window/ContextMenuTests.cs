using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The right-click menus of the editor, a tab and a changed file.</summary>
public sealed class ContextMenuTests
{
    [Fact]
    public Task A_right_click_in_the_editor_offers_its_commands_and_runs_them() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one two\n");
        await rig.Press(PhysicalKey.A, RawInputModifiers.Control);
        await RightClick(rig, rig.PointOf(1));

        await Headless.Until(() => Item(rig, "Cut") is not null, "the editor's menu");
        Assert.False(Item(rig, "Go to Definition")!.IsEnabled);
        Assert.False(Item(rig, "Run Script or Selection")!.IsEnabled);
        rig.Shot("menu-editor");
        // A click in the selection keeps it, so Cut takes it.
        await rig.Click(Item(rig, "Cut")!);
        await Headless.Until(() => rig.Text.Length == 0, "the selection to be cut");
    });

    [Fact]
    public Task The_menu_key_opens_the_editors_menu_once() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one two\n");
        await rig.Press(PhysicalKey.F10, RawInputModifiers.Shift);

        await Headless.Until(() => Item(rig, "Paste") is not null, "the editor's menu");
        Assert.Single(rig.Window.GetVisualDescendants().OfType<ContextMenu>());
        rig.Window.RequestedThemeVariant = ThemeVariant.Dark;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("menu-editor-keys");
    });

    [Fact]
    public Task A_tabs_menu_acts_on_the_tab_it_was_asked_on() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        foreach (string name in new[] { "b.txt", "c.txt" })
        {
            File.WriteAllText(rig.PathOf(name), name);
            rig.Window.OpenFile(rig.PathOf(name));
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        // The middle tab, while the last is in front.
        await RightClick(rig, rig.Of(Tabs(rig)[1]).Center);
        await Headless.Until(() => Item(rig, "Close Tabs to the Right") is not null, "the tab's menu");
        rig.Shot("menu-tab");
        await rig.Click(Item(rig, "Close Tabs to the Right")!);
        await Headless.Until(() => Tabs(rig).Count == 2, "the tab after it to close");

        await RightClick(rig, rig.Of(Tabs(rig)[1]).Center);
        await Headless.Until(() => Item(rig, "Close Other Tabs") is not null, "the tab's menu");
        Assert.False(Item(rig, "Close Tabs to the Right")!.IsEnabled);
        await rig.Click(Item(rig, "Close Other Tabs")!);
        await Headless.Until(() => Tabs(rig).Count == 1, "the other tab to close");
        Assert.Equal("b.txt", Tabs(rig)[0].GetVisualDescendants().OfType<TextBlock>().First().Text);
    });

    [Fact]
    public Task A_changed_files_menu_discards_its_changes_once_agreed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        Git(rig, "init", "-q");
        Git(rig, "config", "core.autocrlf", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "first");
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Row(rig) is { Bounds.Height: > 0 }, "the change to be listed");

        await RightClick(rig, rig.Of(Row(rig)!).Center);
        await Headless.Until(() => Item(rig, "Discard Changes…") is not null, "the file's menu");
        Assert.False(Item(rig, "Add to .gitignore")!.IsEnabled);
        rig.Shot("menu-git");
        await rig.Click(Item(rig, "Discard Changes…")!);
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "to be asked first");
        Assert.Equal("changed\n", File.ReadAllText(rig.PathOf("a.txt")));

        Avalonia.Controls.Window asked = rig.Window.OwnedWindows[0];
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(asked, "menu-git-discard");
        Button discard = asked.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Discard"));
        Point at = discard.TranslatePoint(new Point(discard.Bounds.Width / 2, discard.Bounds.Height / 2), asked)!.Value;
        asked.MouseMove(at);
        asked.MouseDown(at, MouseButton.Left);
        asked.MouseUp(at, MouseButton.Left);
        await Headless.Until(() => Read(rig.PathOf("a.txt")) == "one\n", "the file to be put back");
        await Headless.Until(() => rig.Text == "one\n", "the editor to follow");
    });

    /// <summary>The file's text, or null while Git is still writing it.</summary>
    private static string? Read(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static async Task RightClick(Rig rig, Point at)
    {
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Right);
        rig.Window.MouseUp(at, MouseButton.Right);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    private static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .SingleOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == name);

    private static ListBoxItem? Row(Rig rig) => rig.Find<PanelView>() is GitPanel panel
        ? panel.GetVisualDescendants().OfType<ListBoxItem>().FirstOrDefault(item => item.IsEffectivelyVisible && item.Tag is ChangeNode { File: not null })
        : null;

    private static List<TabHeader> Tabs(Rig rig) => [.. rig.Window.GetVisualDescendants().OfType<TabHeader>()];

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
