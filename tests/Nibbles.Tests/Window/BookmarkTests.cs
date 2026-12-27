using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Bookmarks;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Bookmarks: set on a line from the keys, the menu and the palette; their ribbons in the gutter; carried by the text;
/// stepped through and gone to; the window that lists them; and kept with the folder.</summary>
public sealed class BookmarkTests
{
    private const RawInputModifiers Ctrl = RawInputModifiers.Control;
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    /// <summary>Ten lines, "line 1" to "line 10".</summary>
    private static readonly string Ten = string.Concat(Enumerable.Range(1, 10).Select(number => $"line {number}\n"));

    [Fact]
    public Task Toggle_sets_and_removes_from_keys_menu_and_palette() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 2);

        await Chord(rig, PhysicalKey.K);
        Assert.Equal([2], Lines(rig));
        await Chord(rig, PhysicalKey.K);
        Assert.Empty(Marks(rig));

        MenuItem item = MenuItemOf(rig.Window.BuildMenu().Items, "Toggle Bookmark")!;
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal([2], Lines(rig));

        await Choose(rig, "Toggle Bookmark");
        Assert.Empty(Marks(rig));
    });

    [Fact]
    public Task Toggle_is_greyed_in_an_untitled_file_saying_why() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        Commands(rig).First(action => action.Name == "New Untitled File").Run();
        await Headless.Until(() => !rig.Window.BookmarkWork.CanToggle, "an untitled file to be in front");

        MenuItem item = MenuItemOf(rig.Window.BuildMenu().Items, "Toggle Bookmark")!;
        Assert.False(item.IsEnabled);
        Assert.Equal("needs a saved file", ToolTip.GetTip(item));
        Assert.True(ToolTip.GetShowOnDisabled(item));

        // The palette leaves it out, and its keys say why in the status bar.
        await rig.Press(PhysicalKey.P, CtrlShift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("Toggle Bookmark");
        Assert.DoesNotContain(rig.Window.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text?.StartsWith("Toggle Bookmark", StringComparison.Ordinal) == true);
        await rig.Press(PhysicalKey.Escape);

        rig.Editor.Focus();
        await Chord(rig, PhysicalKey.K);
        Assert.Equal("Toggle Bookmark: needs a saved file", Said(rig));
        Assert.Empty(Marks(rig));
    });

    [Fact]
    public Task Gutter_shows_a_ribbon_and_a_digit() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 2);
        await Chord(rig, PhysicalKey.K);
        await GoToLine(rig, 5);
        await rig.Press(PhysicalKey.Digit3, CtrlShift);
        await Headless.Until(() => rig.Editor.Decorations.Bookmarks.Count == 2, "the gutter to be told");

        Assert.Equal([2, 5], rig.Editor.Decorations.Bookmarks);
        Assert.Equal('3', rig.Editor.Decorations.BookmarkMnemonics[5]);
        Assert.DoesNotContain(2, rig.Editor.Decorations.BookmarkMnemonics.Keys);

        // The strip draws the bookmarks' brush on those lines and on no other.
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("bookmarks-gutter");
        Assert.True(InStrip(rig, 2) > 20, "a ribbon on line 3 ");
        Assert.True(InStrip(rig, 5) is > 3 and < 80, "a digit on line 6, which is not a whole ribbon");
        Assert.Equal(0, InStrip(rig, 3));
    });

    [Fact]
    public Task Bookmark_rides_its_line_as_lines_are_typed_pasted_and_deleted_above() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 5);
        await Chord(rig, PhysicalKey.K);

        // Typed: a line broken at the top.
        rig.CaretTo(0);
        await rig.Press(PhysicalKey.Enter);
        Assert.Equal([6], Lines(rig));
        Assert.Equal([6], rig.Editor.Decorations.Bookmarks);

        // Pasted: three lines at once.
        rig.Editor.ApplyEdits([new TextEdit(0, 0, "p\nq\nr\n")]);
        Assert.Equal([9], Lines(rig));

        // Deleted: the first two lines.
        rig.Editor.ApplyEdits([new TextEdit(0, rig.Text.IndexOf("q\n", StringComparison.Ordinal) + 2, string.Empty)]);
        Assert.Equal([7], Lines(rig));
        Assert.Equal([7], rig.Editor.Decorations.Bookmarks);
    });

    [Fact]
    public Task Two_brought_onto_one_line_become_one_keeping_the_numbered() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 2);
        await rig.Press(PhysicalKey.Digit4, CtrlShift);
        await GoToLine(rig, 3);
        await Chord(rig, PhysicalKey.K);
        Assert.Equal([2, 3], Lines(rig));

        // The break between them goes: the plain one lands on the numbered one's line.
        int at = rig.Text.IndexOf("line 4", StringComparison.Ordinal);
        rig.Editor.ApplyEdits([new TextEdit(at - 1, 1, string.Empty)]);

        Bookmark only = Assert.Single(Marks(rig));
        Assert.Equal((2, 4), (only.Line, only.Digit));
    });

    [Fact]
    public Task Next_and_previous_go_through_files_in_order_and_wrap() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Lines("alpha"));
        File.WriteAllText(rig.PathOf("b.txt"), Lines("beta"));
        await GoToLine(rig, 8);
        await Chord(rig, PhysicalKey.K);
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Text.StartsWith("beta", StringComparison.Ordinal), "b.txt in front");
        await GoToLine(rig, 10);
        await Chord(rig, PhysicalKey.K);
        await GoToLine(rig, 0);
        await Chord(rig, PhysicalKey.K);

        // From the top of b.txt: its two in line order (the lines far apart, as Back passes over near ones), then wrapping round to a.txt's.
        rig.Window.OpenFile(rig.PathOf("a.txt"));
        await Headless.Until(() => rig.Text.StartsWith("alpha", StringComparison.Ordinal), "a.txt in front");
        await GoToLine(rig, 0);
        await Chord(rig, PhysicalKey.N);
        await Headless.Until(() => Here(rig) == ("alpha", 8), "the next bookmark, in a.txt");
        await Chord(rig, PhysicalKey.N);
        await Headless.Until(() => Here(rig) == ("beta", 0), "the next, opening b.txt");
        await Chord(rig, PhysicalKey.N);
        await Headless.Until(() => Here(rig) == ("beta", 10), "the one after");
        await Chord(rig, PhysicalKey.N);
        await Headless.Until(() => Here(rig) == ("alpha", 8), "the first again, past the last");
        await Chord(rig, PhysicalKey.P);
        await Headless.Until(() => Here(rig) == ("beta", 10), "the previous, wrapping back");
        await Chord(rig, PhysicalKey.P);
        await Headless.Until(() => Here(rig) == ("beta", 0), "the previous");

        // A jump, which Back returns from.
        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => Here(rig) == ("beta", 10), "Back to where the jump left from");
    });

    [Fact]
    public Task Next_is_greyed_with_none_saying_why() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);

        foreach (string name in new[] { "Next Bookmark", "Previous Bookmark" })
        {
            MenuItem item = MenuItemOf(rig.Window.BuildMenu().Items, name)!;
            Assert.False(item.IsEnabled);
            Assert.Equal("no bookmarks", ToolTip.GetTip(item));
        }
        await Chord(rig, PhysicalKey.N);
        Assert.Equal("Next Bookmark: no bookmarks", Said(rig));

        await Chord(rig, PhysicalKey.K);
        Assert.True(MenuItemOf(rig.Window.BuildMenu().Items, "Next Bookmark")!.IsEnabled);
    });

    [Fact]
    public Task Ctrl_Shift_digit_toggles_and_takes_the_digit() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 2);
        await rig.Press(PhysicalKey.Digit1, CtrlShift);
        Assert.Equal([(2, 1)], Digits(rig));

        // The digit moves to the caret's line, from the line that had it.
        await GoToLine(rig, 6);
        await rig.Press(PhysicalKey.Digit1, CtrlShift);
        Assert.Equal([(6, 1)], Digits(rig));

        // Again on its own line, it goes; the keys of 6 to 9 are their own digits' (not Enter, which 6 once was read as).
        await rig.Press(PhysicalKey.Digit1, CtrlShift);
        Assert.Empty(Marks(rig));
        await rig.Press(PhysicalKey.Digit9, CtrlShift);
        Assert.Equal([(6, 9)], Digits(rig));
        Assert.Equal(Ten, rig.Text);
    });

    [Fact]
    public Task Ctrl_digit_goes_to_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "alpha 1\nalpha 2\nalpha 3\n");
        File.WriteAllText(rig.PathOf("b.txt"), "beta 1\nbeta 2\n");
        await GoToLine(rig, 2);
        await rig.Press(PhysicalKey.Digit7, CtrlShift);
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Text.StartsWith("beta", StringComparison.Ordinal), "b.txt in front");

        await rig.Press(PhysicalKey.Digit7, Ctrl);
        await Headless.Until(() => Here(rig) == ("alpha", 2), "Ctrl+7 to open a.txt at its line");
    });

    [Fact]
    public Task Ctrl_0_stays_zoom_reset_and_bookmark_0_is_from_the_palette() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);

        Assert.Equal(["Reset Zoom"], Commands(rig).Where(action => action.Keys == "Ctrl+0").Select(action => action.Name));
        Assert.All(Commands(rig).Where(action => action.Name.EndsWith("Bookmark 0", StringComparison.Ordinal)), action => Assert.Null(action.Keys));

        await GoToLine(rig, 4);
        await Choose(rig, "Toggle Bookmark 0");
        Assert.Equal([(4, 0)], Digits(rig));
        await GoToLine(rig, 1);
        await Choose(rig, "Go to Bookmark 0");
        await Headless.Until(() => Here(rig) == ("line", 4), "the palette to go to bookmark 0");

        // Ctrl+0 is the zoom's, not a bookmark's.
        await GoToLine(rig, 1);
        await rig.Press(PhysicalKey.Digit0, Ctrl);
        // Keys are handled in the order they come: once a later one has run, Ctrl+0 has had its turn.
        await Chord(rig, PhysicalKey.K);
        await Headless.Until(() => Marks(rig).Any(mark => mark.Line == 1), "a later key to have run");
        Assert.Equal(1, rig.Editor.CaretPosition.Line);
        Assert.Null(Marks(rig).Single(mark => mark.Line == 1).Digit);
    });

    [Fact]
    public Task Go_to_a_digit_with_none_is_greyed_saying_why() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        AppAction go = Commands(rig).First(action => action.Name == "Go to Bookmark 5");

        Assert.False(go.Can());
        Assert.Equal("no bookmark 5", go.Why);
        await rig.Press(PhysicalKey.Digit5, Ctrl);
        Assert.Equal("Go to Bookmark 5: no bookmark 5", Said(rig));

        await GoToLine(rig, 3);
        await rig.Press(PhysicalKey.Digit5, CtrlShift);
        Assert.True(go.Can());
    });

    [Fact]
    public Task Window_stands_left_bottom_under_the_explorer_stripe() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        ToolHost tools = rig.Window.Tools;

        Assert.Equal(ToolSpot.LeftBottom, tools.SpotOfWindow(ToolWindowIds.Bookmarks));
        Assert.True(rig.Of(tools.ButtonOf(ToolWindowIds.Bookmarks)!).Top > rig.Of(tools.ButtonOf(ToolWindowIds.Explorer)!).Top);

        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => rig.Find<BookmarksView>() is { Bounds.Height: > 0 }, "the window to show");
        Assert.True(rig.Of(rig.Find<BookmarksView>()!).Top > rig.Of(rig.Find<ExplorerView>()!).Top, "under the Explorer, which stays");
        Assert.True(rig.Find<ExplorerView>() is { Bounds.Height: > 0 });
    });

    [Fact]
    public Task Rows_in_order_set_with_icon_place_and_code() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", "class A\n{\n    int one;\n    int two;\n}\n");
        File.WriteAllText(rig.PathOf("b.txt"), "beta\n");
        await GoToLine(rig, 3);
        await Chord(rig, PhysicalKey.K);
        await GoToLine(rig, 2);
        await rig.Press(PhysicalKey.Digit2, CtrlShift);
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Text == "beta\n", "b.txt in front");
        await Chord(rig, PhysicalKey.K);
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => View(rig).Rows.Count == 3, "three rows");

        // In the order set, each with the file's icon, its name and line (the digit before it), and the line's code.
        Assert.Equal(["a.cs:4", "2  a.cs:3", "b.txt:1"], View(rig).Rows.Select(row => row.Title));
        Assert.Equal(["int two;", "int one;", "beta"], View(rig).Rows.Select(row => row.Code));
        await Headless.Until(() => Items(rig).Count == 3, "the rows to be made");
        ListBoxItem first = Items(rig)[0];
        Assert.Equal(Sizes.Row, first.Bounds.Height);
        Assert.Contains(first.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "int two;" && text.Classes.Contains(StyleClasses.Code) && text.Classes.Contains(StyleClasses.Muted));
        Assert.Contains(first.GetVisualDescendants().OfType<PathIcon>(), icon => icon.Data == FileLook.File(rig.PathOf("a.cs")).Glyph);
        Assert.Contains(first.GetVisualDescendants().OfType<DockPanel>(), panel => ToolTip.GetTip(panel) as string == rig.PathOf("a.cs"));

        // A line's text follows its edit while the file is open.
        rig.Window.OpenFile(rig.PathOf("a.cs"));
        await Headless.Until(() => rig.Text.StartsWith("class", StringComparison.Ordinal), "a.cs in front");
        rig.Editor.ApplyEdits([new TextEdit(rig.Text.IndexOf("two", StringComparison.Ordinal), 3, "three")]);
        await Headless.Until(() => View(rig).Rows[0].Code == "int three;", "the row's code to follow the text");
    });

    [Fact]
    public Task Same_names_are_told_apart_by_folder() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "top\n");
        Directory.CreateDirectory(rig.PathOf("src"));
        Directory.CreateDirectory(rig.PathOf("docs"));
        File.WriteAllText(rig.PathOf(Path.Combine("src", "a.txt")), "in src\n");
        File.WriteAllText(rig.PathOf(Path.Combine("docs", "b.txt")), "in docs\n");
        await Chord(rig, PhysicalKey.K);
        foreach (string file in new[] { Path.Combine("src", "a.txt"), Path.Combine("docs", "b.txt") })
        {
            rig.Window.OpenFile(rig.PathOf(file));
            await Headless.Until(() => rig.Text.StartsWith("in ", StringComparison.Ordinal) && Active(rig) == rig.PathOf(file), "the file in front");
            await Chord(rig, PhysicalKey.K);
        }
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => View(rig).Rows.Count == 3, "three rows");

        Assert.Equal(
            [$"a.txt:1 ({Path.GetFileName(rig.PathOf(string.Empty).TrimEnd(Path.DirectorySeparatorChar))})", "a.txt:1 (src)", "b.txt:1"],
            rig.Window.BookmarkWork.List.All.Select(mark => ViewTitle(rig, mark)));
    });

    [Fact]
    public Task Enter_and_double_click_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "alpha 1\nalpha 2\nalpha 3\n");
        File.WriteAllText(rig.PathOf("b.txt"), "beta 1\nbeta 2\n");
        await GoToLine(rig, 2);
        await Chord(rig, PhysicalKey.K);
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => rig.Text.StartsWith("beta", StringComparison.Ordinal), "b.txt in front");
        await GoToLine(rig, 1);
        await Chord(rig, PhysicalKey.K);
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => Items(rig).Count == 2, "the rows");

        ListBox list = View(rig).List;
        list.SelectedIndex = 0;
        Items(rig)[list.SelectedIndex].Focus();
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => Here(rig) == ("alpha", 2), "Enter to go to the first");

        await rig.DoubleClick(Items(rig)[1]);
        await Headless.Until(() => Here(rig) == ("beta", 1), "a double click to go to the second");
    });

    [Fact]
    public Task Delete_and_the_menu_remove() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        foreach (int line in new[] { 1, 3, 5 })
        {
            await GoToLine(rig, line);
            await Chord(rig, PhysicalKey.K);
        }
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => Items(rig).Count == 3, "the rows");

        ListBox list = View(rig).List;
        list.SelectedIndex = 1;
        Items(rig)[list.SelectedIndex].Focus();
        await rig.Press(PhysicalKey.Delete);
        Assert.Equal([1, 5], Lines(rig));
        Assert.Equal([1, 5], rig.Editor.Decorations.Bookmarks);

        await rig.RightClick(Items(rig)[0]);
        await Headless.Until(() => MenuItemIn(rig, "Remove Bookmark") is not null, "the row's menu");
        Assert.NotNull(MenuItemIn(rig, "Go to Bookmark"));
        MenuItemIn(rig, "Remove Bookmark")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal([5], Lines(rig));
    });

    [Fact]
    public Task Empty_offers_toggle() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 4);
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => rig.Find<BookmarksView>() is { Bounds.Height: > 0 }, "the window to show");

        Assert.Contains(rig.Find<BookmarksView>()!.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text == "Bookmarks you set show here");
        Button link = rig.Find<BookmarksView>()!.GetVisualDescendants().OfType<Button>().First(button => button.IsEffectivelyVisible && Equals(button.Content, "Toggle Bookmark"));
        await rig.Click(link);

        Assert.Equal([4], Lines(rig));
        await Headless.Until(() => View(rig).Rows.Count == 1 && !rig.Find<BookmarksView>()!.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == "Bookmarks you set show here"), "the row to replace the words");
    });

    [Fact]
    public Task Window_pictures_wide_and_narrow() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("Program.cs", "using System;\n\nnamespace Demo;\n\ninternal static class Program\n{\n    private static void Main()\n    {\n        Console.WriteLine(\"A fairly long line of code that gives way first\");\n    }\n}\n");
        File.WriteAllText(rig.PathOf("README.md"), "# Demo\n\nSome words about it, which come second.\n");
        await GoToLine(rig, 6);
        await rig.Press(PhysicalKey.Digit1, CtrlShift);
        await GoToLine(rig, 8);
        await Chord(rig, PhysicalKey.K);
        rig.Window.OpenFile(rig.PathOf("README.md"));
        await Headless.Until(() => rig.Text.StartsWith("# Demo", StringComparison.Ordinal), "README.md in front");
        await GoToLine(rig, 2);
        await Chord(rig, PhysicalKey.K);
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => Items(rig).Count == 3, "the rows");

        rig.Window.Tools.SideWidth = 420;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("bookmarks-window-wide");
        rig.Window.Tools.SideWidth = 220;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("bookmarks-window-narrow");

        // As it narrows the code gives way before the place: the place (File.cs:5) stays whole, never cut to an ellipsis.
        Assert.All(Items(rig), row =>
        {
            TextBlock place = row.GetVisualDescendants().OfType<TextBlock>().First(text => text.Classes.Contains(StyleClasses.Strong));
            Size wanted = new(double.PositiveInfinity, double.PositiveInfinity);
            place.Measure(wanted);
            Assert.True(place.Bounds.Width >= place.DesiredSize.Width - 0.5, $"the place \"{place.Text}\" is cut");
        });
        Assert.All(Items(rig), row => Assert.True(rig.Of(row.GetVisualDescendants().OfType<TextBlock>().First(text => text.Classes.Contains(StyleClasses.Muted))).Right <= rig.Of(row).Right));
    });

    [Fact]
    public Task Kept_per_folder_and_back_on_carried_lines() => Headless.Run(async () =>
    {
        Settings settings = Settings.Load();
        string before = settings.OpenFolders;
        settings.OpenFolders = "Here";
        settings.Save();
        try
        {
            using Rig rig = await Rig.Open("a.txt", Ten);
            string other = Directory.CreateTempSubdirectory("nibbles-other-").FullName;
            File.WriteAllText(Path.Combine(other, "b.txt"), "beta\nbeta\n");
            await GoToLine(rig, 3);
            await rig.Press(PhysicalKey.Digit5, CtrlShift);
            await GoToLine(rig, 6);
            await Chord(rig, PhysicalKey.K);
            // The text moves them on.
            rig.Editor.ApplyEdits([new TextEdit(0, 0, "new\n")]);
            Assert.Equal([(4, 5), (7, null)], Kept(rig));

            await OpenFolder(rig, other);
            await Headless.Until(() => rig.Window.BookmarkWork.Kept.Count == 0, "the other folder to have none of the first's");
            rig.Window.OpenFile(Path.Combine(other, "b.txt"));
            await Headless.Until(() => rig.Text == "beta\nbeta\n", "b.txt in front");
            await GoToLine(rig, 1);
            await Chord(rig, PhysicalKey.K);
            Assert.Equal([(1, null)], Kept(rig));

            await OpenFolder(rig, Path.GetDirectoryName(rig.PathOf("a.txt"))!);
            await Headless.Until(() => Kept(rig).Length == 2, "the first folder's bookmarks to come back");
            Assert.Equal([(4, 5), (7, null)], Kept(rig));
            await Headless.Until(() => rig.Find<Passenger.Editor.CodeEditor>() is { } found && found.Document.Snapshot.ToString().StartsWith("new\n", StringComparison.Ordinal), "a.txt open again");
            Assert.Equal([4, 7], rig.Editor.Decorations.Bookmarks);

            // And it is the session's, as a start brings it back.
            await rig.Reopen(keepSession: true);
            Assert.Equal([(4, 5), (7, null)], Kept(rig));
            Directory.Delete(other, true);
        }
        finally
        {
            settings.OpenFolders = before;
            settings.Save();
        }
    });

    [Fact]
    public Task A_file_deleted_outside_keeps_its_bookmarks_until_the_folder_opens_again_or_it_is_gone_to() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        File.WriteAllText(rig.PathOf("c.txt"), "one\ntwo\n");
        File.WriteAllText(rig.PathOf("d.txt"), "one\ntwo\n");
        foreach (string name in new[] { "c.txt", "d.txt" })
        {
            rig.Window.OpenFile(rig.PathOf(name));
            await Headless.Until(() => Active(rig) == rig.PathOf(name), "the file in front");
            await Chord(rig, PhysicalKey.K);
        }
        Assert.Equal(2, Marks(rig).Count);

        // Gone behind Nibbles' back: nothing is dropped yet.
        File.Delete(rig.PathOf("c.txt"));
        File.Delete(rig.PathOf("d.txt"));
        Assert.Equal(2, Marks(rig).Count);

        // Going to one drops it, and says so.
        rig.Window.BookmarkWork.GoTo(Marks(rig).First(mark => mark.Path == rig.PathOf("c.txt")));
        Assert.Equal("c.txt is gone: its bookmarks are dropped", Said(rig));
        Assert.Equal([rig.PathOf("d.txt")], Marks(rig).Select(mark => mark.Path));

        // A folder opened again drops those still gone, and keeps those that came back (a branch switch).
        File.WriteAllText(rig.PathOf("d.txt"), "one\ntwo\n");
        rig.Window.BookmarkWork.Load(rig.Window.BookmarkWork.Kept);
        Assert.Equal([rig.PathOf("d.txt")], Marks(rig).Select(mark => mark.Path));
        File.Delete(rig.PathOf("d.txt"));
        rig.Window.BookmarkWork.Load(rig.Window.BookmarkWork.Kept);
        Assert.Empty(Marks(rig));
    });

    [Fact]
    public Task Cut_and_paste_in_explorer_carries() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        Directory.CreateDirectory(rig.PathOf("sub"));
        await Headless.Until(() => Row(rig, "sub") is { Bounds.Height: > 0 } && Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the tree");
        await GoToLine(rig, 4);
        await rig.Press(PhysicalKey.Digit2, CtrlShift);

        // Cut and paste is the Explorer's move into another folder.
        await ChooseRow(rig, "a.txt");
        await rig.Press(PhysicalKey.X, Ctrl);
        await ChooseRow(rig, "sub");
        await rig.Press(PhysicalKey.V, Ctrl);

        string moved = rig.PathOf(Path.Combine("sub", "a.txt"));
        await Headless.Until(() => File.Exists(moved), "the file to move");
        Assert.Equal([(moved, 4, 2)], Marks(rig).Select(mark => (mark.Path, mark.Line, mark.Digit ?? -1)));
        // Its editor was opened again, showing them.
        await Headless.Until(() => Active(rig) == moved && rig.Editor.Decorations.Bookmarks.Count == 1, "the editor open again with its bookmark");
    });

    [Fact]
    public Task Folder_rename_carries() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "top\n");
        Directory.CreateDirectory(rig.PathOf("dir"));
        Directory.CreateDirectory(rig.PathOf("dest"));
        File.WriteAllText(rig.PathOf(Path.Combine("dir", "f.txt")), "one\ntwo\nthree\n");
        File.WriteAllText(rig.PathOf(Path.Combine("dir", "g.txt")), "one\ntwo\nthree\n");
        foreach (string name in new[] { "f.txt", "g.txt" })
        {
            string file = rig.PathOf(Path.Combine("dir", name));
            rig.Window.OpenFile(file);
            await Headless.Until(() => Active(rig) == file, "the file in front");
            await GoToLine(rig, 1);
            await Chord(rig, PhysicalKey.K);
        }
        await Headless.Until(() => Row(rig, "dir") is { Bounds.Height: > 0 } && Row(rig, "dest") is { Bounds.Height: > 0 }, "the folders in the tree");

        await ChooseRow(rig, "dir");
        await rig.Press(PhysicalKey.X, Ctrl);
        await ChooseRow(rig, "dest");
        await rig.Press(PhysicalKey.V, Ctrl);

        string[] now = [rig.PathOf(Path.Combine("dest", "dir", "f.txt")), rig.PathOf(Path.Combine("dest", "dir", "g.txt"))];
        await Headless.Until(() => Directory.Exists(rig.PathOf(Path.Combine("dest", "dir"))), "the folder to move");
        Assert.Equal(now, Marks(rig).Select(mark => mark.Path));
        Assert.All(Marks(rig), mark => Assert.Equal(1, mark.Line));
    });

    [Fact]
    public Task Rename_in_explorer_carries() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the tree");
        await GoToLine(rig, 4);
        await rig.Press(PhysicalKey.Digit2, CtrlShift);

        // The Explorer's own Rename (F2), answered with a new name.
        rig.Window.NameAsker = (_, _) => Task.FromResult<string?>("b.txt");
        await ChooseRow(rig, "a.txt");
        await rig.Press(PhysicalKey.F2);

        string renamed = rig.PathOf("b.txt");
        await Headless.Until(() => File.Exists(renamed) && !File.Exists(rig.PathOf("a.txt")), "the file to be renamed");
        Assert.Equal([(renamed, 4, 2)], Marks(rig).Select(mark => (mark.Path, mark.Line, mark.Digit ?? -1)));
    });

    [Fact]
    public Task Delete_in_explorer_drops() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        File.WriteAllText(rig.PathOf("b.txt"), "one\ntwo\n");
        await Chord(rig, PhysicalKey.K);
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Until(() => Active(rig) == rig.PathOf("b.txt"), "b.txt in front");
        await Chord(rig, PhysicalKey.K);
        Assert.Equal(2, Marks(rig).Count);
        // The folder's watcher has read b.txt too before the tree is chosen from.
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 } && Row(rig, "b.txt") is { Bounds.Height: > 0 }, "the tree with both files");

        // The Explorer's own Delete, confirmed, with the file really taken away but not to the Recycle Bin.
        string? asked = null;
        rig.Window.DeleteAnswer = name =>
        {
            asked = name;
            return Task.FromResult(true);
        };
        rig.Window.Remover = File.Delete;
        await ChooseRow(rig, "a.txt");
        await rig.Press(PhysicalKey.Delete);

        await Headless.Until(() => asked is not null, "the confirmation to be asked");
        await Headless.Until(() => !File.Exists(rig.PathOf("a.txt")), "the file to be deleted");
        Assert.Equal("a.txt", asked);
        Assert.Equal([rig.PathOf("b.txt")], Marks(rig).Select(mark => mark.Path));
    });

    [Fact]
    public Task Delete_declined_keeps_the_bookmarks() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await Chord(rig, PhysicalKey.K);
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the tree");
        bool asked = false;
        rig.Window.DeleteAnswer = _ =>
        {
            asked = true;
            return Task.FromResult(false);
        };
        await ChooseRow(rig, "a.txt");
        await rig.Press(PhysicalKey.Delete);
        await Headless.Until(() => asked, "the confirmation to be asked");

        Assert.True(File.Exists(rig.PathOf("a.txt")));
        Assert.Single(Marks(rig));
    });

    [Fact]
    public Task Navigate_bookmarks_submenu_holds_four_with_their_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        MenuItem navigate = MenuItemOf(rig.Window.BuildMenu().Items, "Navigate")!;
        MenuItem bookmarks = navigate.Items.OfType<MenuItem>().Single(item => item.Items.OfType<MenuItem>().Any(inner => AutomationProperties.GetName(inner) == "Toggle Bookmark"));

        MenuItem[] items = [.. bookmarks.Items.OfType<MenuItem>()];

        Assert.Equal(["Toggle Bookmark", "Next Bookmark", "Previous Bookmark", "Show Bookmarks"], items.Select(AutomationProperties.GetName));
        // The keys at each item's end are the ones named once in Shortcuts.
        Assert.Equal(["Ctrl+K Ctrl+K", "Ctrl+K Ctrl+N", "Ctrl+K Ctrl+P", "Ctrl+K Ctrl+W"],
            [Shortcuts.ToggleBookmark, Shortcuts.NextBookmark, Shortcuts.PreviousBookmark, Shortcuts.ShowBookmarks]);
        Assert.Equal([Shortcuts.ToggleBookmark, Shortcuts.NextBookmark, Shortcuts.PreviousBookmark, Shortcuts.ShowBookmarks],
            items.Select(item => ((DockPanel)item.Header!).Children.OfType<TextBlock>().First().Text));
    });

    [Fact]
    public Task Ctrl_K_chords_run_them() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", Ten);
        await GoToLine(rig, 3);

        await Chord(rig, PhysicalKey.K);
        Assert.Equal([3], Lines(rig));
        await GoToLine(rig, 8);
        await Chord(rig, PhysicalKey.N);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 3, "Ctrl+K Ctrl+N");
        await GoToLine(rig, 8);
        await Chord(rig, PhysicalKey.P);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 3, "Ctrl+K Ctrl+P");
        await Chord(rig, PhysicalKey.W);
        await Headless.Until(() => rig.Find<BookmarksView>() is { Bounds.Height: > 0 }, "Ctrl+K Ctrl+W");
    });

    /// <summary>Twelve lines, "word 1" to "word 12".</summary>
    private static string Lines(string word) => string.Concat(Enumerable.Range(1, 12).Select(number => $"{word} {number}\n"));

    private static BookmarksView View(Rig rig) => rig.Find<BookmarksView>()!;

    private static List<ListBoxItem> Items(Rig rig) => [.. View(rig).List.GetVisualDescendants().OfType<ListBoxItem>().Where(item => item.IsEffectivelyVisible)];

    private static IReadOnlyList<Bookmark> Marks(Rig rig) => rig.Window.BookmarkWork.List.All;

    /// <summary>The lines (from zero) of the bookmarks, in the order set.</summary>
    private static int[] Lines(Rig rig) => [.. Marks(rig).Select(mark => mark.Line)];

    private static (int Line, int Digit)[] Digits(Rig rig) => [.. Marks(rig).Select(mark => (mark.Line, mark.Digit ?? -1))];

    private static (int Line, int? Digit)[] Kept(Rig rig) => [.. rig.Window.BookmarkWork.Kept.Select(kept => (kept.Line, kept.Digit))];

    private static IReadOnlyList<AppAction> Commands(Rig rig) => rig.Window.Commands;

    private static string? Said(Rig rig) => rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

    /// <summary>The file in front, and the line of the caret in it: the file's first word.</summary>
    private static (string File, int Line) Here(Rig rig) => (rig.Text.Split(' ', '\n')[0], rig.Editor.CaretPosition.Line);

    private static string Active(Rig rig) => ((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).OpenTabs.OfType<Nibbles.Editor.EditorTab>()
        .First(tab => tab.Editor == rig.Editor).Path;

    private static string ViewTitle(Rig rig, Bookmark mark) => View(rig).Rows.First(row => row.Mark == mark).Title;

    private static async Task GoToLine(Rig rig, int line)
    {
        rig.Editor.Focus();
        rig.CaretTo(rig.Text.Split('\n').Take(line).Sum(each => each.Length + 1));
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    /// <summary>Two keys, as a person presses them: Ctrl+K, then Ctrl and a second.</summary>
    private static async Task Chord(Rig rig, PhysicalKey second)
    {
        await rig.Press(PhysicalKey.K, Ctrl);
        await rig.Press(second, Ctrl);
    }

    /// <summary>Runs a command from the command palette, as a person without its keys would.</summary>
    private static async Task Choose(Rig rig, string command)
    {
        await rig.Press(PhysicalKey.P, CtrlShift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(command);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Editor.Focus();
    }

    private static async Task OpenFolder(Rig rig, string folder)
    {
        rig.Window.FolderPicker = () => Task.FromResult<string?>(folder);
        Commands(rig).First(action => action.Name == "Open Folder…").Run();
        await Headless.Until(() => Paths.Same(((ITabsHost)rig.Window).UntitledPlace, folder), "the folder to open");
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

    private static MenuItem? MenuItemIn(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == name);

    internal static TreeViewItem? Row(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.IsEffectivelyVisible && row.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text == name);

    /// <summary>Chooses a row of the Explorer's tree without opening it, and gives the tree the keys.</summary>
    internal static async Task ChooseRow(Rig rig, string name)
    {
        TreeView tree = rig.Find<TreeView>()!;
        // Its row may be made late, and an editor just opened may take the keys after it, so the row is chosen and focused again as often
        // as it takes until both hold.
        await Headless.Until(() =>
        {
            if (Row(rig, name) is not { } row)
            {
                return false;
            }
            if (!ReferenceEquals(tree.SelectedItem, row.DataContext))
            {
                tree.SelectedItem = row.DataContext;
            }
            if (!row.IsKeyboardFocusWithin)
            {
                row.Focus();
            }
            return row.IsKeyboardFocusWithin && ReferenceEquals(tree.SelectedItem, row.DataContext);
        }, $"{name} to be selected and focused");
    }

    /// <summary>How many pixels of the bookmark brush the gutter's strip has on a line (from zero) of the editor in front.</summary>
    private static int InStrip(Rig rig, int line)
    {
        rig.Window.TryFindResource(BrushKeys.Bookmark, rig.Window.ActualThemeVariant, out object? found);
        Color brush = ((ISolidColorBrush)found!).Color;
        Rect editor = rig.Of(rig.Editor);
        int offset = rig.Text.Split('\n').Take(line).Sum(each => each.Length + 1);
        double middle = rig.PointOf(offset).Y;
        using WriteableBitmap frame = rig.Window.CaptureRenderedFrame()!;
        using ILockedFramebuffer pixels = frame.Lock();
        int count = 0;
        for (int y = (int)(middle - (rig.Editor.LineHeight / 2)); y < (int)(middle + (rig.Editor.LineHeight / 2)); y++)
        {
            for (int x = (int)editor.Left; x < (int)editor.Left + 14; x++)
            {
                // Skia gives the bytes as red, green, blue, alpha.
                uint pixel = (uint)Marshal.ReadInt32(pixels.Address, (y * pixels.RowBytes) + (x * sizeof(uint)));
                int red = (int)(pixel & 0xFF);
                int green = (int)((pixel >> 8) & 0xFF);
                int blue = (int)((pixel >> 16) & 0xFF);
                if (Math.Abs(red - brush.R) <= 12 && Math.Abs(green - brush.G) <= 12 && Math.Abs(blue - brush.B) <= 12)
                {
                    count++;
                }
            }
        }
        return count;
    }
}
