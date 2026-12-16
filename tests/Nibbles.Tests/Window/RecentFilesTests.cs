using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Shell;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Recent Files: the folder's files opened lately, open and closed alike, in a popup narrowed by typing; kept with the
/// folder and carried by what the Explorer does to them; a row taken off with Delete; each row with its file's icon.</summary>
public sealed class RecentFilesTests
{
    private const RawInputModifiers Ctrl = RawInputModifiers.Control;

    /// <summary>The choices of the popup open on the window, as shown.</summary>
    internal static List<Choice> Rows(Rig rig) => PopupTests.Open(rig) is { } popup
        ? [.. popup.GetVisualDescendants().OfType<ListBoxItem>().Where(item => item.IsEffectivelyVisible).Select(item => item.DataContext).OfType<Choice>()]
        : [];

    internal static string[] Names(Rig rig) => [.. Rows(rig).Select(choice => choice.Name)];

    /// <summary>Opens files as a person does, each in front in turn.</summary>
    private static async Task OpenAll(Rig rig, params string[] names)
    {
        foreach (string name in names)
        {
            string path = rig.PathOf(name);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, name + "\n");
            }
            rig.Window.OpenFile(path);
            await Headless.Until(() => FrontName(rig) == Path.GetFileName(name), $"{name} in front");
        }
    }

    /// <summary>The name of the file in front, as its editor is the one on show.</summary>
    private static string? FrontName(Rig rig)
    {
        Passenger.Editor.CodeEditor? shown = rig.Find<Passenger.Editor.CodeEditor>();
        EditorTab? tab = ((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).OpenTabs.OfType<EditorTab>().FirstOrDefault(open => open.Editor == shown);
        return tab is null ? null : Path.GetFileName(tab.Path);
    }

    private static string[] Listed(Rig rig) => [.. rig.Window.RecentWork.Kept.Select(Path.GetFileName)!];

    private static async Task Open(Rig rig)
    {
        await rig.Press(PhysicalKey.E, Ctrl);
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Recent Files" } && Drawn(rig, "No recent files"), "Recent Files to open with its rows");
    }

    /// <summary>Whether the open popup shows its rows, or the words it says when it has none.</summary>
    internal static bool Drawn(Rig rig, string empty) => Rows(rig).Count > 0
        || PopupTests.Open(rig)!.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == empty);

    private static async Task Close(Rig rig)
    {
        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => PopupTests.Open(rig) is null, "the popup to close");
    }

    private static async Task Rename(Rig rig, string name, string to)
    {
        rig.Window.NameAsker = (_, _) => Task.FromResult<string?>(to);
        await BookmarkTests.ChooseRow(rig, name);
        await rig.Press(PhysicalKey.F2);
    }

    /// <summary>A command run from the palette, as a person without its keys would.</summary>
    private static async Task FromPalette(Rig rig, string command)
    {
        await rig.Press(PhysicalKey.P, Ctrl | RawInputModifiers.Shift);
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Commands" }, "the palette");
        await rig.Type(command);
        await rig.Press(PhysicalKey.Enter);
    }

    private static MenuItem? MenuItemOf(IEnumerable<object?> items, string name)
    {
        foreach (MenuItem item in items.OfType<MenuItem>())
        {
            if (AutomationProperties.GetName(item) == name)
            {
                return item;
            }
            if (MenuItemOf(item.Items.Cast<object?>(), name) is { } inner)
            {
                return inner;
            }
        }
        return null;
    }

    [Fact]
    public Task Ctrl_E_menu_and_palette_open_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt");

        await Open(rig);
        Assert.Equal("Recent Files", PopupTests.Open(rig)!.Title.Text);
        await Close(rig);

        MenuItem item = MenuItemOf(rig.Window.BuildMenu().Items, "Recent Files")!;
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Recent Files" }, "the menu item to open it");
        await Close(rig);

        await FromPalette(rig, "Recent Files");
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Recent Files" }, "the palette to open it");
    });

    [Fact]
    public Task Latest_first_open_and_closed_without_the_front() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt", "d.txt");

        await Open(rig);
        Assert.Equal(["c.txt", "b.txt", "a.txt"], Names(rig));
        await Close(rig);

        // A closed file stays listed, and the one now in front is left out.
        rig.Window.Commands.First(action => action.Name == "Close Tab").Run();
        await Headless.Until(() => Listed(rig)[0] != "d.txt", "a tab to come to the front");
        await Open(rig);
        string[] shown = Names(rig);
        Assert.Equal(3, shown.Length);
        Assert.Equal("d.txt", shown[0]);
        Assert.DoesNotContain(Listed(rig)[0], shown);
    });

    [Fact]
    public Task Typing_narrows_by_name() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("front.txt", "x\n");
        await OpenAll(rig, "alpha.txt", "beta.txt", "gamma.txt", "front.txt");

        await Open(rig);
        Assert.Equal(["gamma.txt", "beta.txt", "alpha.txt"], Names(rig));
        await rig.Type("bet");
        await Headless.Until(() => Names(rig) is ["beta.txt"], "the list to narrow");
    });

    [Fact]
    public Task Empty_says_no_recent_files() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        await Open(rig);

        await Headless.Until(() => PopupTests.Open(rig)!.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == "No recent files"), "the empty words");
        Assert.Empty(Rows(rig));
        rig.Shot("recent-files-empty");
    });

    [Fact]
    public Task Chosen_opens_in_the_editor() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt");

        await Open(rig);
        await rig.Type("a.t");
        await Headless.Until(() => Names(rig) is ["a.txt"], "the list to narrow");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => PopupTests.Open(rig) is null, "the popup to close");
        await Headless.Until(() => FrontName(rig) == "a.txt" && rig.Text == "a\n", "a.txt in front");
        Assert.Equal("a.txt", Listed(rig)[0]);
    });

    [Fact]
    public Task Kept_per_folder_across_a_restart() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt", "a.txt");
        Assert.Equal(["a.txt", "c.txt", "b.txt"], Listed(rig));

        // A new window, started from what the old one saved: the order is the list's, not the tabs'.
        await rig.Reopen(keepSession: true);
        await Headless.Until(() => rig.Window.RecentWork.Kept.Count == 3, "the list to come back");
        await Open(rig);
        Assert.Equal(["a.txt", "c.txt", "b.txt"], Listed(rig));
        Assert.Equal(["c.txt", "b.txt"], Names(rig));
    });

    [Fact]
    public Task A_gone_file_is_left_out() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt", "d.txt");
        File.Delete(rig.PathOf("b.txt"));

        await Open(rig);

        Assert.Equal(["c.txt", "a.txt"], Names(rig));
        await Close(rig);

        // And across a restart.
        await rig.Reopen(keepSession: true);
        await Headless.Until(() => rig.Window.RecentWork.Kept.Count > 0, "the list to come back");
        Assert.DoesNotContain("b.txt", Listed(rig));
    });

    [Fact]
    public Task At_most_25_files_are_kept() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("f0.txt", "0\n");
        await OpenAll(rig, [.. Enumerable.Range(1, 27).Select(number => $"f{number}.txt")]);

        Assert.Equal(25, rig.Window.RecentWork.Kept.Count);
        Assert.Equal("f27.txt", Listed(rig)[0]);
        Assert.DoesNotContain("f0.txt", Listed(rig));
    });

    [Fact]
    public Task Rename_in_explorer_keeps_its_place() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt");
        await Headless.Until(() => BookmarkTests.Row(rig, "b.txt") is { Bounds.Height: > 0 }, "the tree");

        await Rename(rig, "b.txt", "bb.txt");

        await Headless.Until(() => File.Exists(rig.PathOf("bb.txt")) && !File.Exists(rig.PathOf("b.txt")), "the file to be renamed");
        await Headless.Until(() => Listed(rig).Contains("bb.txt"), "the list to follow");
        Assert.Equal(["c.txt", "bb.txt", "a.txt"], Listed(rig));
    });

    [Fact]
    public Task Cut_and_paste_in_explorer_moves_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt");
        Directory.CreateDirectory(rig.PathOf("sub"));
        await Headless.Until(() => BookmarkTests.Row(rig, "sub") is { Bounds.Height: > 0 } && BookmarkTests.Row(rig, "b.txt") is { Bounds.Height: > 0 }, "the tree");

        await BookmarkTests.ChooseRow(rig, "b.txt");
        await rig.Press(PhysicalKey.X, Ctrl);
        await BookmarkTests.ChooseRow(rig, "sub");
        await rig.Press(PhysicalKey.V, Ctrl);

        string moved = rig.PathOf(Path.Combine("sub", "b.txt"));
        await Headless.Until(() => File.Exists(moved), "the file to move");
        await Headless.Until(() => rig.Window.RecentWork.Kept.Contains(moved), "the list to follow");
        Assert.Equal([rig.PathOf("c.txt"), moved, rig.PathOf("a.txt")], rig.Window.RecentWork.Kept);
    });

    [Fact]
    public Task Folder_rename_carries() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("dir"));
        File.WriteAllText(rig.PathOf(Path.Combine("dir", "f.txt")), "f\n");
        File.WriteAllText(rig.PathOf(Path.Combine("dir", "g.txt")), "g\n");
        await OpenAll(rig, Path.Combine("dir", "f.txt"), Path.Combine("dir", "g.txt"), "a.txt");
        await Headless.Until(() => BookmarkTests.Row(rig, "dir") is { Bounds.Height: > 0 }, "the folder in the tree");

        await Rename(rig, "dir", "renamed");

        await Headless.Until(() => Directory.Exists(rig.PathOf("renamed")), "the folder to be renamed");
        await Headless.Until(() => rig.Window.RecentWork.Kept.All(path => path.Contains("renamed", StringComparison.Ordinal) || path.EndsWith("a.txt", StringComparison.Ordinal)), "the list to follow");
        Assert.Equal([rig.PathOf("a.txt"), rig.PathOf(Path.Combine("renamed", "g.txt")), rig.PathOf(Path.Combine("renamed", "f.txt"))], rig.Window.RecentWork.Kept);
    });

    [Fact]
    public Task Delete_in_explorer_drops() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt");
        await Headless.Until(() => BookmarkTests.Row(rig, "a.txt") is { Bounds.Height: > 0 } && BookmarkTests.Row(rig, "b.txt") is { Bounds.Height: > 0 }, "the tree with the files");
        rig.Window.DeleteAnswer = _ => Task.FromResult(true);
        rig.Window.Remover = File.Delete;

        await BookmarkTests.ChooseRow(rig, "b.txt");
        await rig.Press(PhysicalKey.Delete);

        await Headless.Until(() => !File.Exists(rig.PathOf("b.txt")), "the file to be deleted");
        await Headless.Until(() => !Listed(rig).Contains("b.txt"), "the list to drop it");
        Assert.Equal(["c.txt", "a.txt"], Listed(rig));
    });

    [Fact]
    public Task Delete_takes_the_row_off() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.txt", "c.txt", "d.txt");

        await Open(rig);
        Assert.Equal(["c.txt", "b.txt", "a.txt"], Names(rig));
        await rig.Press(PhysicalKey.Delete);

        // Gone from the box at once, the next row chosen in its place.
        Assert.Equal(["b.txt", "a.txt"], Names(rig));
        Assert.DoesNotContain("c.txt", Listed(rig));
        await Close(rig);
        await Open(rig);
        Assert.Equal(["b.txt", "a.txt"], Names(rig));
        await Close(rig);

        // And from Go to File's first rows.
        await rig.Press(PhysicalKey.P, Ctrl);
        await Headless.Until(() => Names(rig).Length == 4, "Go to File's rows");
        // The files lately in front first (less the one in front now, and c.txt), then the rest by name.
        Assert.Equal(["b.txt", "a.txt", "c.txt", "d.txt"], Names(rig));
    });

    [Fact]
    public Task Delete_with_text_after_the_caret_edits_the_field() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("ab.txt", "a\n");
        await OpenAll(rig, "ab-two.txt", "other.txt");
        await OpenAll(rig, "ab.txt");

        await Open(rig);
        await rig.Type("ab");
        TextBox field = PopupTests.Open(rig)!.GetVisualDescendants().OfType<TextBox>().First();
        field.CaretIndex = 0;
        int before = rig.Window.RecentWork.Kept.Count;

        await rig.Press(PhysicalKey.Delete);

        Assert.Equal("b", field.Text);
        Assert.Equal(before, rig.Window.RecentWork.Kept.Count);
    });

    [Fact]
    public Task Rows_show_the_files_icon_here_and_in_Go_to_File() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await OpenAll(rig, "b.cs", "c.json", "d.txt");

        await Open(rig);
        List<Choice> rows = Rows(rig);
        Assert.Equal(3, rows.Count);
        Assert.All(rows, row => Assert.NotNull(row.Icon));
        Assert.Equal(FileLook.File(rig.PathOf("c.json")).Glyph, rows.First(row => row.Name == "c.json").Icon!.Value.Glyph);
        Assert.Equal(FileLook.File(rig.PathOf("b.cs")).Glyph, rows.First(row => row.Name == "b.cs").Icon!.Value.Glyph);
        Assert.Equal(3, PopupTests.Open(rig)!.GetVisualDescendants().OfType<PathIcon>().Count(icon => icon.IsEffectivelyVisible));
        Assert.Equal(FileLook.File(rig.PathOf("c.json")).Tint, rows.First(row => row.Name == "c.json").Icon!.Value.Tint);
        rig.Shot("recent-files");
        await Close(rig);

        await rig.Press(PhysicalKey.P, Ctrl);
        await Headless.Until(() => Names(rig).Length == 4, "Go to File's rows");
        Assert.All(Rows(rig), row => Assert.NotNull(row.Icon));
        Assert.Equal(["c.json", "b.cs", "a.txt", "d.txt"], Names(rig));
        Assert.Equal(FileLook.File(rig.PathOf("b.cs")).Glyph, Rows(rig)[1].Icon!.Value.Glyph);
    });

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task The_popup_is_seen_in_Passenger_dark_and_light_with_and_without_files(string appearance) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        try
        {
            new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
            Directory.CreateDirectory(rig.PathOf("src"));
            File.WriteAllText(rig.PathOf(Path.Combine("src", "Program.cs")), "class P;\n");
            await OpenAll(rig, Path.Combine("src", "Program.cs"), "notes.md", "data.json", "front.txt");

            await Open(rig);
            Assert.Equal(["data.json", "notes.md", "Program.cs", "a.txt"], Names(rig));
            rig.Shot("recent-files-passenger-" + appearance.ToLowerInvariant());
            await Close(rig);

            rig.Window.RecentWork.List.Clear();
            await Open(rig);
            await Headless.Until(() => PopupTests.Open(rig)!.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == "No recent files"), "the empty words");
            rig.Shot("recent-files-empty-passenger-" + appearance.ToLowerInvariant());
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });
}
