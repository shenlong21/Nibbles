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
    public Task Close_tabs_to_the_left_closes_those_before_keeps_pinned_ones_and_asks_for_an_unsaved_untitled_one() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        // The first tab is pinned, the second an untitled file with something typed in it.
        await RightClick(rig, rig.Of(Tabs(rig)[0]).Center);
        await Headless.Until(() => Item(rig, "Pin Tab") is not null, "the tab's menu");
        await rig.Click(Item(rig, "Pin Tab")!);
        await rig.Press(PhysicalKey.N, RawInputModifiers.Control);
        await Headless.Until(() => Tabs(rig).Count == 2, "the untitled tab");
        await rig.Type("typed");
        foreach (string name in new[] { "b.txt", "c.txt", "d.txt" })
        {
            File.WriteAllText(rig.PathOf(name), name);
            rig.Window.OpenFile(rig.PathOf(name));
        }
        await Headless.Until(() => Tabs(rig).Count == 5, "the files to open");

        // Asked on the fourth tab, c: those before it are a (pinned), the untitled one and b.
        await RightClick(rig, rig.Of(Tabs(rig)[3]).Center);
        await Headless.Until(() => Item(rig, "Close Tabs to the Left") is not null, "the tab's menu");
        Assert.True(Item(rig, "Close Tabs to the Left")!.IsEnabled);
        rig.Shot("menu-tab-left");
        await rig.Click(Item(rig, "Close Tabs to the Left")!);

        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "the unsaved untitled file to be asked about");
        Assert.Equal(4, Tabs(rig).Count);
        Assert.DoesNotContain("b.txt", Titles(rig));
        Assert.Contains("a.txt", Titles(rig));
        Assert.Contains("c.txt", Titles(rig));
        Assert.Contains("d.txt", Titles(rig));
        rig.Window.OwnedWindows[0].Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        // With nothing left before it that can close, the command is greyed.
        await RightClick(rig, rig.Of(Tabs(rig)[0]).Center);
        await Headless.Until(() => Item(rig, "Close Tabs to the Left") is not null, "the first tab's menu");
        Assert.False(Item(rig, "Close Tabs to the Left")!.IsEnabled);
    });

    [Fact]
    public Task The_palettes_Compare_Files_compares_the_two_files_chosen_in_the_Explorer() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        File.WriteAllText(rig.PathOf("b.txt"), "two\n");
        ((ISourceControlHost)rig.Window).Refresh();
        TreeView tree = rig.Find<TreeView>()!;
        await Headless.Until(() => TreeRow(rig, "b.txt") is not null && TreeRow(rig, "a.txt") is not null, "the files in the tree");
        tree.SelectedItem = TreeRow(rig, "a.txt")!.DataContext;
        tree.SelectedItems.Add(TreeRow(rig, "b.txt")!.DataContext);
        Assert.Equal(2, tree.SelectedItems.Count);
        await Palette(rig, "Compare Files");

        await Headless.Until(() => ((ISourceControlHost)rig.Window).OpenTabs.OfType<DiffTab>().Count() == 1, "the diff tab");
        Assert.Equal("a.txt ↔ b.txt", ((ISourceControlHost)rig.Window).OpenTabs.OfType<DiffTab>().Single().Title);
    });

    [Fact]
    public Task A_comparison_of_two_files_stays_when_the_repository_is_read_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        Git(rig, "init", "-q");
        Git(rig, "config", "core.autocrlf", "false");
        Git(rig, "config", "user.name", "Test");
        Git(rig, "config", "user.email", "test@example.invalid");
        Git(rig, "config", "commit.gpgsign", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "commit", "-q", "-m", "first");
        File.WriteAllText(rig.PathOf("b.txt"), "two\n");
        ISourceControlHost host = (ISourceControlHost)rig.Window;
        host.Refresh();
        TreeView tree = rig.Find<TreeView>()!;
        await Headless.Until(() => TreeRow(rig, "b.txt") is not null && TreeRow(rig, "a.txt") is not null, "the files in the tree");
        tree.SelectedItem = TreeRow(rig, "a.txt")!.DataContext;
        tree.SelectedItems.Add(TreeRow(rig, "b.txt")!.DataContext);
        await Palette(rig, "Compare Files");
        await Headless.Until(() => host.OpenTabs.OfType<DiffTab>().Count() == 1, "the diff tab");
        DiffTab diff = host.OpenTabs.OfType<DiffTab>().Single();
        Assert.False(Emptied(diff), "the comparison starts with the two files' lines");

        // A file saved, as a status read is asked for: the comparison is not read as a change of the repository.
        File.WriteAllText(rig.PathOf("c.txt"), "three\n");
        host.Refresh();
        await Headless.Until(() => !rig.Window.ReadingRepository, "the repository's read, diffs included, to end");

        Assert.Single(host.OpenTabs.OfType<DiffTab>());
        Assert.False(Emptied(diff), "the comparison was read again as a change of the repository and emptied");
    });

    /// <summary>Whether a diff tab says it holds nothing.</summary>
    private static bool Emptied(DiffTab diff) => ((Panel)diff.View).Children.OfType<Passenger.Editor.CodeEditor>().Single().Document.Snapshot.ToString() == "No changes left here.";

    [Fact]
    public Task A_popup_a_palette_command_opens_stays_open_and_takes_the_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", string.Concat(Enumerable.Range(1, 30).Select(line => $"line {line}\n")));
        File.WriteAllText(rig.PathOf("b.txt"), "two\n");
        ((ISourceControlHost)rig.Window).Refresh();

        // Go to Line, a popup on the layer the palette has just closed.
        await Palette(rig, "Go to Line");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.True(rig.Find<AskPopup>() is { IsEffectivelyVisible: true }, "Go to Line from the palette shows its popup");
        await rig.Type("7");
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 6, "the caret on line 7 as it is typed");
        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => rig.Find<AskPopup>() is not { IsEffectivelyVisible: true }, "the popup to go with Escape");

        // Go to File, the file list in the same layer.
        await Palette(rig, "Go to File");
        await Headless.Until(() => Words(rig, "Go to File"), "the file list from the palette");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.True(Words(rig, "Go to File"), "the file list stays open");
        await rig.Type("b.txt");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => ((ISourceControlHost)rig.Window).OpenTabs.Any(tab => tab.Title == "b.txt"), "b.txt opened from the list");

        // Compare Files with one file chosen asks for the second from the same list.
        await Palette(rig, "Compare Files");
        await Headless.Until(() => Words(rig, "Compare b.txt With"), "the list asking for the second file");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.True(Words(rig, "Compare b.txt With"), "the list asking for the second file stays open");
        await rig.Type("a.txt");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => ((ISourceControlHost)rig.Window).OpenTabs.OfType<DiffTab>().Count() == 1, "the diff tab");
    });

    private static bool Words(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<TextBlock>()
        .Any(text => text.IsEffectivelyVisible && text.Text == words);

    [Fact]
    public Task The_palettes_Commit_and_Push_commits_the_message_and_pushes_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        Git(rig, "init", "-q");
        Git(rig, "config", "core.autocrlf", "false");
        Git(rig, "config", "user.name", "Test");
        Git(rig, "config", "user.email", "test@example.invalid");
        Git(rig, "config", "commit.gpgsign", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "commit", "-q", "-m", "first");
        string remote = Directory.CreateTempSubdirectory("nibbles-remote-").FullName;
        try
        {
            ProcessStartInfo init = new("git") { WorkingDirectory = remote };
            init.ArgumentList.Add("init");
            init.ArgumentList.Add("-q");
            init.ArgumentList.Add("--bare");
            using (Process made = Process.Start(init)!)
            {
                made.WaitForExit();
            }
            Git(rig, "remote", "add", "origin", remote);
            File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
            await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
            await Headless.Until(() => Row(rig) is { Bounds.Height: > 0 }, "the change to be listed");
            ((GitPanel)rig.Find<PanelView>()!).GetVisualDescendants().OfType<TextBox>().Single().Text = "sent from the palette";

            await Palette(rig, "Commit and Push");

            await Headless.Until(() => Said(remote, "log", "-1", "--format=%s", "HEAD") == "sent from the palette", "the commit to reach the remote");
        }
        finally
        {
            try
            {
                Directory.Delete(remote, true);
            }
            catch (UnauthorizedAccessException)
            {
                // Git's objects are read-only on Windows: left for the system's temp cleaning.
            }
        }
    });

    [Fact]
    public Task The_menus_new_commands_are_shown_where_their_kind_is() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", Nested);
        foreach (Avalonia.Styling.ThemeVariant variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
        {
            rig.Window.RequestedThemeVariant = variant;
            foreach ((string menu, string[] shown, string[] sub) in new (string, string[], string[])[]
            {
                ("Edit", ["Paste as Plain Text", "Find in Selection", "Find Word at Caret", "Lines"], ["New Line Below", "Delete to Line End"]),
                ("Navigate", ["Last Edit Location", "Next Usage", "Previous Usage", "Method Down", "Method Up"], []),
                ("Code", ["Folding"], ["Fold Recursively", "Fold to Level 3", "Fold to Definitions", "Fold Doc Comments"]),
                ("Git", ["Commit and Push…"], []),
            })
            {
                await rig.Click(rig.Window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "MenuButton"));
                await Headless.Until(() => Item(rig, menu) is not null, "the window menu");
                Item(rig, menu)!.IsSubMenuOpen = true;
                await Headless.Until(() => shown.All(name => Item(rig, name) is not null), $"the {menu} menu's items");
                if (sub.Length > 0)
                {
                    Item(rig, shown[^1])!.IsSubMenuOpen = true;
                    await Headless.Until(() => sub.All(name => Item(rig, name) is not null), $"the {menu} submenu's items");
                }
                rig.Shot($"menu-{menu.ToLowerInvariant()}-{variant.Key.ToString()!.ToLowerInvariant()}");
                await rig.Press(PhysicalKey.Escape);
                await rig.Press(PhysicalKey.Escape);
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
            }
        }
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

    private static TreeViewItem? TreeRow(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.IsEffectivelyVisible && row.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text == name);

    private const string Nested = "function a() {\n  if (x) {\n    y();\n  }\n}\n";

    /// <summary>The words each tab shows.</summary>
    private static List<string?> Titles(Rig rig) => [.. Tabs(rig).Select(tab => tab.GetVisualDescendants().OfType<TextBlock>().First().Text)];

    /// <summary>Picks from the command palette, as a person without the command's keys would.</summary>
    private static async Task Palette(Rig rig, string command)
    {
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(command);
        await rig.Press(PhysicalKey.Enter);
    }

    private static string Said(string folder, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string said = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return said;
    }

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
