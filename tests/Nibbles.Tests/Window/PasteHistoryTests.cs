using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Explorer;
using Nibbles.App.Problems;
using Nibbles.App.Shell;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Terminal;
using Nibbles.Ui;
using Passenger.Editor;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Paste from History: what the window copied and cut, and the Copy Path commands, is remembered for the window alone;
/// a popup lists it as first lines in the code font, and the one chosen is pasted as Paste pastes it and goes on the
/// clipboard.</summary>
public sealed class PasteHistoryTests
{
    private const RawInputModifiers Ctrl = RawInputModifiers.Control;
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    private static IReadOnlyList<Copied> Copies(Rig rig) => rig.Window.PasteWork.History.Items;

    private static async Task Copy(Rig rig, int from, int to)
    {
        rig.Editor.Focus();
        rig.Editor.Selections = SelectionSet.Single(new Selection(from, to));
        await rig.Press(PhysicalKey.C, Ctrl);
        string text = rig.Text[from..to];
        await Headless.Until(() => Copies(rig).Any(copy => copy.Text == text), "the copy to be remembered");
    }

    private static async Task Open(Rig rig)
    {
        await rig.Press(PhysicalKey.Insert, CtrlShift);
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Paste from History" } && RecentFilesTests.Drawn(rig, "Nothing copied yet"), "Paste from History to open with its rows");
    }

    private static async Task Close(Rig rig)
    {
        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => PopupTests.Open(rig) is null, "the popup to close");
    }

    private static async Task EmptyClipboard(Rig rig) => await rig.Window.Clipboard!.ClearAsync();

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
    public Task Copy_and_cut_are_remembered_newest_first_once() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\nthree\n");
        rig.Editor.Focus();

        // Ctrl+C on an empty selection copies the caret's line, held as whole lines.
        rig.CaretTo(5);
        await rig.Press(PhysicalKey.C, Ctrl);
        await Headless.Until(() => Copies(rig).Count == 1, "the line copy");
        Assert.Equal([new Copied("two\n", true)], Copies(rig));

        await Copy(rig, 0, 3);
        await Copy(rig, 0, 3);
        Assert.Equal([new Copied("one", false), new Copied("two\n", true)], Copies(rig));

        // A cut is a copy too, and an earlier text comes to the front again instead of being held twice.
        rig.CaretTo(5);
        await rig.Press(PhysicalKey.X, Ctrl);
        await Headless.Until(() => rig.Text == "one\nthree\n", "the line to be cut");
        Assert.Equal([new Copied("two\n", true), new Copied("one", false)], Copies(rig));
    });

    [Fact]
    public Task Copy_path_and_relative_path_are_remembered() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await Headless.Until(() => BookmarkTests.Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the tree");

        // The tab's Copy Path (a command too).
        rig.Window.Commands.First(action => action.Name == "Copy Path").Run();
        Assert.Equal([new Copied(rig.PathOf("a.txt"), false)], Copies(rig));

        // The Explorer's row menu: Copy Path and Copy Relative Path.
        await BookmarkTests.ChooseRow(rig, "a.txt");
        await rig.RightClick(BookmarkTests.Row(rig, "a.txt")!.GetVisualDescendants().OfType<TextBlock>().First());
        await Headless.Until(() => MenuItemIn(rig, "Copy Relative Path") is not null, "the row's menu");
        MenuItemIn(rig, "Copy Relative Path")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        Assert.Equal([new Copied("a.txt", false), new Copied(rig.PathOf("a.txt"), false)], Copies(rig));
    });

    private static MenuItem? MenuItemIn(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .FirstOrDefault(item => AutomationProperties.GetName(item) == name && item.IsEffectivelyVisible);

    [Fact]
    public Task A_diff_editors_copy_is_remembered() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\n");
        File.WriteAllText(rig.PathOf("b.txt"), "one\n2\n");

        ((IExplorerHost)rig.Window).CompareFiles(rig.PathOf("a.txt"), rig.PathOf("b.txt"));
        await Headless.Until(() => ((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).OpenTabs.Any(tab => tab is Nibbles.App.SourceControl.DiffTab), "the diff tab");
        await Headless.Until(() => rig.Find<CodeEditor>() is { IsReadOnly: true, Bounds.Height: > 0 } shown && shown.Text.Contains("two", StringComparison.Ordinal), "the diff's editor");

        CodeEditor diff = rig.Find<CodeEditor>()!;
        diff.Focus();
        diff.Selections = SelectionSet.Single(new Selection(0, 3));
        await rig.Press(PhysicalKey.C, Ctrl);

        await Headless.Until(() => Copies(rig).Count == 1, "the diff's copy to be remembered");
        Assert.Equal([new Copied("one", false)], Copies(rig));
    });

    [Fact]
    public Task A_terminals_copy_is_remembered() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await rig.Press(PhysicalKey.Backquote, Ctrl);
        await Headless.Until(() => rig.Find<TerminalView>() is { Bounds.Height: > 0, Session: not null }, "the terminal to show");
        TerminalView view = rig.Find<TerminalView>()!;
        view.Session!.Say("terminal-copy-text");
        await Headless.Until(() => view.Session!.Screen.ScreenText().Contains("terminal-copy-text", StringComparison.Ordinal), "the text on the screen");
        view.SelectAll();

        await view.CopyAsync();

        Assert.Contains(Copies(rig), copy => copy.Text.Contains("terminal-copy-text", StringComparison.Ordinal) && !copy.WholeLines);
    });

    [Fact]
    public Task Problems_copy_is_remembered() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");

        ((IProblemsHost)rig.Window).Copy("CS0000: a message");

        Assert.Equal([new Copied("CS0000: a message", false)], Copies(rig));
    });

    [Fact]
    public Task A_password_copy_is_never_remembered_nor_offered() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        // The owner's own clipboard is not touched by Windows' private put: the clipboard holds the text as it would after it.
        await Copy(rig, 0, 3);
        rig.Window.ConnectionWork.PutPrivately = _ => null;
        rig.Window.ConnectionWork.Hold("hunter2-secret");
        Assert.True(await ClipboardText.CopyAsync(rig.Window, "hunter2-secret"));
        Assert.Equal("hunter2-secret", await ClipboardText.ReadAsync(rig.Window));

        await Open(rig);

        Assert.Equal(["one"], RecentFilesTests.Names(rig));
        Assert.DoesNotContain(Copies(rig), copy => copy.Text.Contains("hunter2", StringComparison.Ordinal));
        await Close(rig);

        // Once it is cleared, the same text on the clipboard is any other program's.
        rig.Window.ConnectionWork.ClearCopiedSecret();
        Assert.True(await ClipboardText.CopyAsync(rig.Window, "hunter2-secret"));
        await Open(rig);
        Assert.Equal(["hunter2-secret", "one"], RecentFilesTests.Names(rig));
    });

    [Fact]
    public Task Nothing_is_written() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "needle-in-the-copy\n");
        await Copy(rig, 0, 18);
        rig.Window.Commands.First(action => action.Name == "Copy Path").Run();

        // The window saves its session as it closes; the copies are not in it, nor anywhere else the app writes.
        await rig.Reopen(keepSession: true);

        string session = File.ReadAllText(Nibbles.App.Windows.WindowsController.SessionFile);
        Assert.DoesNotContain("needle-in-the-copy", session, StringComparison.Ordinal);
        Assert.Empty(Copies(rig));
    });

    [Fact]
    public Task Ctrl_Shift_Insert_menu_and_palette_open_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await Copy(rig, 0, 3);

        await Open(rig);
        Assert.Equal("Paste from History", PopupTests.Open(rig)!.Title.Text);
        await Close(rig);

        MenuItem item = MenuItemOf(rig.Window.BuildMenu().Items, "Paste from History")!;
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Paste from History" }, "the menu item to open it");
        await Close(rig);

        await rig.Press(PhysicalKey.P, CtrlShift);
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Commands" }, "the palette");
        await rig.Type("Paste from History");
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => PopupTests.Open(rig) is { Title.Text: "Paste from History" }, "the palette to open it");
    });

    [Fact]
    public Task Rows_are_first_lines_in_the_code_font_newest_first() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "alpha\none\ntwo\nthree\n");
        await EmptyClipboard(rig);
        await Copy(rig, 0, 5);
        await Copy(rig, 6, 19);

        await Open(rig);

        Assert.Equal(["one", "alpha"], RecentFilesTests.Names(rig));
        PopupBox popup = PopupTests.Open(rig)!;
        TextBlock first = popup.GetVisualDescendants().OfType<TextBlock>().First(text => text.IsEffectivelyVisible && text.Text == "one");
        Assert.Contains(StyleClasses.Code, first.Classes);
        Assert.Contains(popup.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text == "+2 lines");
        rig.Shot("paste-history");
    });

    [Fact]
    public Task Another_programs_clipboard_text_comes_first() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await Copy(rig, 0, 3);
        Assert.True(await ClipboardText.CopyAsync(rig.Window, "from another program"));

        await Open(rig);

        Assert.Equal(["from another program", "one"], RecentFilesTests.Names(rig));
    });

    [Fact]
    public Task Our_own_clipboard_text_is_not_doubled() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await Copy(rig, 0, 3);

        await Open(rig);

        Assert.Equal(["one"], RecentFilesTests.Names(rig));
    });

    [Fact]
    public Task Typing_narrows_by_the_whole_text() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "first line\nhidden needle\nother\n");
        await EmptyClipboard(rig);
        await Copy(rig, 0, 24);
        await Copy(rig, 25, 30);

        await Open(rig);
        Assert.Equal(["other", "first line"], RecentFilesTests.Names(rig));
        await rig.Type("needle");

        await Headless.Until(() => RecentFilesTests.Names(rig) is ["first line"], "the list to narrow by the second line");
    });

    [Fact]
    public Task Empty_says_nothing_copied_yet() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await EmptyClipboard(rig);

        await Open(rig);

        await Headless.Until(() => PopupTests.Open(rig)!.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == "Nothing copied yet"), "the empty words");
        Assert.Empty(RecentFilesTests.Rows(rig));
        rig.Shot("paste-history-empty");
    });

    [Fact]
    public Task Chosen_is_pasted_at_every_caret() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\ny\nz\n");
        await EmptyClipboard(rig);
        await Copy(rig, 0, 1);
        rig.Editor.Selections = SelectionSet.Create([Selection.At(3), Selection.At(5)], 0);

        await Open(rig);
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => rig.Text == "x\nyx\nzx\n", "the copy to be pasted at both carets");
        Assert.True(rig.Editor.IsKeyboardFocusWithin, "the keys are back in the editor");
    });

    [Fact]
    public Task A_whole_line_copy_pastes_above_the_caret_line() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\nthree\n");
        await EmptyClipboard(rig);
        rig.CaretTo(5);
        await rig.Press(PhysicalKey.C, Ctrl);
        await Headless.Until(() => Copies(rig).Count == 1, "the line copy");
        rig.CaretTo(10);

        await Open(rig);
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => rig.Text == "one\ntwo\ntwo\nthree\n", "the line to be pasted above the caret's line");
    });

    [Fact]
    public Task Chosen_goes_on_the_clipboard() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\nthree\n");
        await EmptyClipboard(rig);
        rig.CaretTo(5);
        await rig.Press(PhysicalKey.C, Ctrl);
        await Copy(rig, 8, 13);
        rig.CaretTo(0);

        await Open(rig);
        await rig.Type("two");
        await Headless.Until(() => RecentFilesTests.Names(rig) is ["two"], "the list to narrow");
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => rig.Text == "two\none\ntwo\nthree\n", "the line copy to be pasted");

        // The copy chosen is on the clipboard, and a later Paste puts it in as a line again.
        await Headless.Until(() => ClipboardText.ReadAsync(rig.Window).Result == "two\n", "the clipboard to hold it");
        rig.CaretTo(0);
        await rig.Press(PhysicalKey.V, Ctrl);
        await Headless.Until(() => rig.Text == "two\ntwo\none\ntwo\nthree\n", "Paste to put the line in again");
        // It came to the front of the list.
        Assert.Equal(new Copied("two\n", true), Copies(rig)[0]);
    });

    [Fact]
    public Task Greyed_in_a_read_only_editor_saying_why() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await Copy(rig, 0, 3);
        AppAction action = rig.Window.Commands.First(each => each.Name == "Paste from History");
        Assert.True(action.Can());

        rig.Editor.IsReadOnly = true;

        Assert.False(action.Can());
        Assert.Equal("needs an editor that can be changed", action.Why);
        MenuItem item = MenuItemOf(rig.Window.BuildMenu().Items, "Paste from History")!;
        Assert.False(item.IsEnabled);
        await rig.Press(PhysicalKey.Insert, CtrlShift);
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said == "Paste from History: needs an editor that can be changed", "the status bar to say why");
        Assert.Null(PopupTests.Open(rig));
    });

    [Fact]
    public Task Pictures_in_Passenger_dark_and_light() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", "var one = 1;\nvar two = Method(\n    one,\n    2);\nreturn;\n");
        foreach (string appearance in new[] { "Dark", "Light" })
        {
            try
            {
                new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
                await EmptyClipboard(rig);
                rig.Window.PasteWork.History.Clear();
                await Copy(rig, 0, 12);
                await Copy(rig, 13, 47);
                await Copy(rig, 48, 55);

                await Open(rig);
                Assert.Equal(["return;", "var two = Method(", "var one = 1;"], RecentFilesTests.Names(rig));
                rig.Shot("paste-history-passenger-" + appearance.ToLowerInvariant());
                await Close(rig);
            }
            finally
            {
                new Settings().ApplyTheme(Application.Current!);
            }
        }
    });
}
