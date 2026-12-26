using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.FindInFiles;
using Nibbles.App.LanguageServers;
using Nibbles.App.Problems;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A key pressed at once after the letters, before the window has done anything else: it acts on the list for the
/// letters in the field, never on the one from before them. The rig's own keys let the window catch up between two, so these
/// are given to the field itself.</summary>
public sealed class FastKeysTests
{
    private static void TypeThen(TextBox field, string words, params Key[] keys)
    {
        field.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Source = field, Text = words });
        Assert.EndsWith(words, field.Text, StringComparison.Ordinal);
        foreach (Key key in keys)
        {
            field.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Source = field, Key = key });
        }
    }

    private static TextBox Field(Control within) => within.GetVisualDescendants().OfType<TextBox>().First();

    private static ListBox List(Control within) => within.GetVisualDescendants().OfType<ListBox>().First();

    /// <summary>A palette of three commands, which notes what is run and what is taken off.</summary>
    private static async Task<Palette> Commands(Rig rig, List<string> done)
    {
        Palette box = new(PopupTests.Layer(rig));
        box.Open("Commands", "Type a command", [.. new[] { "Close All", "Save", "Save As" }.Select(name =>
            new Choice(name, string.Empty, () => done.Add(name)) { Remove = () => done.Add("off " + name) })], searchNote: false);
        await Headless.Until(() => Field(box).IsFocused, "the field to have the keys");
        return box;
    }

    [Fact]
    public Task Enter_runs_the_first_match_of_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> done = [];

        TypeThen(Field(await Commands(rig, done)), "save", Key.Enter);

        Assert.Equal(["Save"], done);
    });

    [Fact]
    public Task Enter_runs_nothing_where_nothing_matches_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> done = [];
        Palette box = await Commands(rig, done);

        TypeThen(Field(box), "zzz", Key.Enter);

        Assert.Empty(done);
        box.Close();
    });

    [Fact]
    public Task Down_and_Delete_act_on_the_list_for_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> done = [];

        TypeThen(Field(await Commands(rig, done)), "save", Key.Down, Key.Enter);
        Assert.Equal(["Save As"], done);

        done.Clear();
        Palette box = await Commands(rig, done);
        TypeThen(Field(box), "save", Key.Delete);
        Assert.Equal(["off Save"], done);
        box.Close();
    });

    [Fact]
    public Task A_row_chosen_with_Down_stays_chosen_and_a_click_picks_the_row_under_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> done = [];
        Palette box = await Commands(rig, done);
        TypeThen(Field(box), "save", Key.Down);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        TypeThen(Field(box), string.Empty, Key.Enter);
        Assert.Equal(["Save As"], done);

        done.Clear();
        box = await Commands(rig, done);
        await Headless.Until(() => List(box).ContainerFromIndex(1) is { Bounds.Height: > 0 }, "the rows");
        await rig.Click(List(box).ContainerFromIndex(1)!);
        Assert.Equal(["Save"], done);
    });

    [Fact]
    public Task Usages_go_to_the_first_match_of_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        UsagesPopup popup = new("x", rig.PathOf(string.Empty), [Search.At(rig.PathOf("a.txt"), 1, "x = 1;", 0, 1), Search.At(rig.PathOf("b.txt"), 1, "y = x;", 4, 1)]);
        List<string> gone = [];
        popup.Chosen += line => gone.Add(Path.GetFileName(line.File));
        PopupTests.Layer(rig).Show(popup);
        await Headless.Until(() => popup.GetVisualDescendants().OfType<ListBoxItem>().Any(), "the usages");

        TypeThen(Field(popup), "b.txt", Key.Enter);

        Assert.Equal(["b.txt"], gone);
    });

    [Fact]
    public Task Find_in_Files_goes_nowhere_before_the_letters_just_typed_are_looked_for() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\n");
        FindInFilesPopup popup = new(rig.PathOf(string.Empty), () => new EditorLook(12, 1, false, true, true, false), () => { });
        List<SearchLine?> gone = [];
        popup.Done += gone.Add;
        PopupTests.Layer(rig).Show(popup);
        popup.Begin("cat");
        await Headless.Until(() => popup.Title.Found == "1 match in 1 file", "the match");
        Field(popup).CaretIndex = 3;
        Field(popup).ClearSelection();

        TypeThen(Field(popup), "s", Key.Enter);

        Assert.Empty(gone);
    });

    [Fact]
    public Task Problems_go_to_none_the_letters_just_typed_leave_out() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("broken.json", "{\n  \"name\": \"check\",\n  \"broken\": ,\n  \"after\": 1\n}\n");
        await rig.Press(PhysicalKey.M, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => rig.Find<ProblemsView>() is { } shown && List(shown).ItemCount > 0, "the problem");
        ProblemsView view = rig.Find<ProblemsView>()!;
        view.FocusList();
        Assert.NotNull(List(view).SelectedItem);
        List<ProblemRow> gone = [];
        view.ProblemChosen += gone.Add;

        TypeThen(Field(view), "zzz", Key.Enter);

        Assert.Empty(gone);
    });

    [Fact]
    public Task Up_and_the_page_keys_act_on_the_list_for_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> done = [];

        TypeThen(Field(await Commands(rig, done)), "save", Key.PageDown, Key.Enter);
        TypeThen(Field(await Commands(rig, done)), "save", Key.Down, Key.Up, Key.Enter);
        TypeThen(Field(await Commands(rig, done)), "save", Key.Down, Key.PageUp, Key.Enter);

        Assert.Equal(["Save As", "Save", "Save"], done);
    });

    [Fact]
    public Task Letters_over_a_selection_and_in_a_box_opened_again_are_the_ones_acted_on() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> done = [];
        TextBox field = Field(await Commands(rig, done));
        await rig.Type("save");
        field.SelectAll();
        TypeThen(field, "close", Key.Enter);
        Assert.Equal(["Close All"], done);

        done.Clear();
        Palette box = new(PopupTests.Layer(rig));
        Choice[] rows = [.. new[] { "one", "two", "three" }.Select(name => new Choice(name, string.Empty, () => done.Add(name)))];
        box.Open("Tabs", "Type", rows, searchNote: false);
        await rig.Type("three");
        box.Close();
        // The choice stepped to stays, though the field was cleared only now.
        box.Switch(rows, 1);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        box.PickChosen();
        Assert.Equal(["two"], done);
    });

    [Fact]
    public Task Settings_pages_follow_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await rig.Press(PhysicalKey.Comma, RawInputModifiers.Control);
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "Settings");
        OptionPages<Settings> pages = rig.Window.OwnedWindows[0].GetVisualDescendants().OfType<OptionPages<Settings>>().Single();
        int all = pages.Listed.Count;

        TypeThen(pages.SearchField, "Ligatures", Key.Down);

        Assert.InRange(pages.Listed.Count, 1, all - 1);
        Assert.Equal(pages.Listed[^1], pages.Page);
        rig.Window.OwnedWindows[0].Close();
    });

    [Fact]
    public Task Tab_in_Save_As_completes_the_letters_just_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("alpha.txt", "one\n");
        File.WriteAllText(rig.PathOf("beta.txt"), "two\n");
        Task<string?> asked = Dialogs.SavePathAsync(rig.Window, "Save As", string.Empty, _ => new SavePlace(null, string.Empty, false),
            typed => PathChoices.Of(rig.PathOf(string.Empty), typed));
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1 && Field(rig.Window.OwnedWindows[0]).IsFocused, "the dialog");
        TextBox field = Field(rig.Window.OwnedWindows[0]);

        TypeThen(field, "b", Key.Tab);

        Assert.Equal("beta.txt", field.Text);
        rig.Window.OwnedWindows[0].Close();
        Assert.Null(await asked);
    });
}
