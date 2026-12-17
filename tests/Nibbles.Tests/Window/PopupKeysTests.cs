using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.LanguageServers;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The keys in an open popup (R2): Tab and Shift+Tab stay inside it, Enter chooses and Escape gives up wherever
/// they are in it.</summary>
public sealed class PopupKeysTests
{
    private static IInputElement? Focused(Rig rig) => TopLevel.GetTopLevel(rig.Window)!.FocusManager!.GetFocusedElement();

    private static bool Within(PopupBox popup, IInputElement? focused) => focused is Visual visual && popup.IsVisualAncestorOf(visual);

    /// <summary>Presses Tab (or Shift+Tab) round a popup as many times as it has stops and a few more; the keys are in it
    /// every time, and each stop is seen.</summary>
    private static async Task<List<IInputElement>> Round(Rig rig, PopupBox popup, RawInputModifiers modifiers, int times)
    {
        List<IInputElement> seen = [];
        for (int press = 0; press < times; press++)
        {
            await rig.Press(PhysicalKey.Tab, modifiers);
            IInputElement? now = Focused(rig);
            Assert.True(Within(popup, now), $"the keys left the popup at press {press + 1}: {now}");
            seen.Add(now!);
        }
        return seen;
    }

    [Fact]
    public Task Tab_goes_round_the_commands_and_the_field_keeps_its_caret() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => PopupTests.Open(rig) is not null, "the palette");
        PopupBox popup = PopupTests.Open(rig)!;
        TextBox field = popup.GetVisualDescendants().OfType<TextBox>().First();
        await Headless.Until(() => Focused(rig) == field, "the field to have the keys");
        await rig.Type("sav");
        field.CaretIndex = 1;

        List<IInputElement> forward = await Round(rig, popup, RawInputModifiers.None, 4);
        Assert.Contains(field, forward);
        Assert.Contains(forward, stop => stop is not TextBox);
        Assert.Same(field, Focused(rig));
        Assert.Equal(1, field.CaretIndex);

        await Round(rig, popup, RawInputModifiers.Shift, 4);
        Assert.Same(field, Focused(rig));
    });

    [Fact]
    public Task Escape_from_the_list_closes_the_commands_and_gives_the_keys_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => PopupTests.Open(rig) is not null, "the palette");
        PopupBox popup = PopupTests.Open(rig)!;
        await rig.Press(PhysicalKey.Tab);
        Assert.IsAssignableFrom<ListBoxItem>(Focused(rig) as Control ?? throw new Xunit.Sdk.XunitException("no focus"));

        await rig.Press(PhysicalKey.Escape);

        await Headless.Until(() => PopupTests.Open(rig) is null, "the palette to close");
        await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the keys back in the editor");
    });

    [Fact]
    public Task Tab_goes_round_Find_in_Files_options_and_Enter_on_an_option_chooses() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\n");
        File.WriteAllText(rig.PathOf("b.txt"), "a cat\n");
        await rig.Press(PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => PopupTests.Open(rig) is not null, "Find in Files");
        PopupBox popup = PopupTests.Open(rig)!;
        await rig.Type("cat");
        await Headless.Until(() => popup.Title.Found == "2 matches in 2 files", "the matches");
        List<ToggleButton> options = [.. popup.GetVisualDescendants().OfType<ToggleButton>()];
        Assert.Equal(3, options.Count);

        List<IInputElement> seen = await Round(rig, popup, RawInputModifiers.None, 8);
        Assert.All(options, option => Assert.Contains(option, seen));
        Assert.Contains(seen, stop => stop is ListBoxItem);
        Assert.Contains(seen, stop => stop is Button { Content: "Open in Find Window" });

        options[0].Focus(NavigationMethod.Tab);
        await Headless.Until(() => Focused(rig) == options[0], "the option to have the keys");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => PopupTests.Open(rig) is null, "Enter to have chosen");
        Assert.NotEqual(true, options[0].IsChecked);
    });

    [Fact]
    public Task Escape_from_an_option_closes_Find_in_Files() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\n");
        await rig.Press(PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => PopupTests.Open(rig) is not null, "Find in Files");
        PopupBox popup = PopupTests.Open(rig)!;
        ToggleButton option = popup.GetVisualDescendants().OfType<ToggleButton>().First();
        option.Focus(NavigationMethod.Tab);
        await Headless.Until(() => Focused(rig) == option, "the option to have the keys");

        await rig.Press(PhysicalKey.Escape);

        await Headless.Until(() => PopupTests.Open(rig) is null, "the popup to close");
        await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the keys back in the editor");
    });

    [Fact]
    public Task Usages_keep_Tab_inside_choose_on_Enter_and_keep_on_Find_Usages_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        File.WriteAllText(rig.PathOf("b.txt"), "other\n");
        SearchLine[] lines =
        [
            Search.At(rig.PathOf("a.txt"), 1, "x = 1;", 0, 1),
            Search.At(rig.PathOf("b.txt"), 1, "y = x;", 4, 1),
        ];
        rig.Window.LanguageServers.Present("x", lines);
        await Headless.Until(() => PopupTests.Open(rig) is UsagesPopup, "the usages popup");
        UsagesPopup popup = (UsagesPopup)PopupTests.Open(rig)!;

        List<IInputElement> seen = await Round(rig, popup, RawInputModifiers.None, 6);
        Assert.Contains(seen, stop => stop is Button);
        Assert.Contains(seen, stop => stop is ListBoxItem);
        Assert.Contains(seen, stop => stop is TextBox);

        popup.GetVisualDescendants().OfType<ListBox>().Single().Focus();
        await rig.Press(PhysicalKey.ArrowDown);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => PopupTests.Open(rig) is null && rig.Text == "other\n", "Enter to go to the second usage");

        // The window hears Find Usages' keys and keeps what the popup shows in the Find window.
        rig.Window.LanguageServers.Present("x", lines);
        await Headless.Until(() => PopupTests.Open(rig) is UsagesPopup, "the usages popup again");
        await rig.Press(PhysicalKey.F12, RawInputModifiers.Shift);
        await Headless.Until(() => PopupTests.Open(rig) is null, "the popup to close on keep");
        await Headless.Until(() => ServerListTests.Rows(rig) >= 2, $"the usages to be kept in the Find window (rows {ServerListTests.Rows(rig)})");
    });

    /// <summary>A palette of three rows, the first two with a removal that is noted in <paramref name="removed"/>.</summary>
    private static async Task<(Palette Box, TextBox Field, ListBox List)> Removable(Rig rig, List<string> removed, string? empty = null)
    {
        Palette box = new(PopupTests.Layer(rig));
        Choice[] rows =
        [
            new("alpha.cs", "src", () => { }) { Remove = () => removed.Add("alpha"), Icon = FileLook.File("alpha.cs") },
            new("beta.cs", "src", () => { }) { Remove = () => removed.Add("beta"), Icon = FileLook.File("beta.cs") },
            new("gamma.cs", "src", () => { }),
        ];
        box.Open("Recent Files", "Search files", empty is null ? rows : [], searchNote: false, empty: empty);
        TextBox field = box.GetVisualDescendants().OfType<TextBox>().First();
        await Headless.Until(() => Focused(rig) == field, "the field to have the keys");
        return (box, field, box.GetVisualDescendants().OfType<ListBox>().Single());
    }

    [Fact]
    public Task Delete_takes_the_chosen_row_off_where_nothing_is_after_the_caret() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> removed = [];
        (Palette box, _, ListBox list) = await Removable(rig, removed);

        await rig.Press(PhysicalKey.Delete);

        Assert.Equal(["alpha"], removed);
        Assert.Equal(["beta.cs", "gamma.cs"], list.Items.Cast<Choice>().Select(choice => choice.Name));
        Assert.Equal(0, list.SelectedIndex);
        box.Close();
    });

    [Fact]
    public Task Delete_edits_the_field_while_text_is_after_its_caret_or_selected() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> removed = [];
        (Palette box, TextBox field, ListBox list) = await Removable(rig, removed);
        await rig.Type("alp");
        field.CaretIndex = 1;

        await rig.Press(PhysicalKey.Delete);

        Assert.Equal("ap", field.Text);
        Assert.Empty(removed);

        field.SelectAll();
        await rig.Press(PhysicalKey.Delete);
        Assert.Empty(removed);
        Assert.Equal(3, list.ItemCount);
        box.Close();
    });

    [Fact]
    public Task Delete_on_a_row_with_no_removal_leaves_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        List<string> removed = [];
        (Palette box, _, ListBox list) = await Removable(rig, removed);
        list.SelectedIndex = 2;

        await rig.Press(PhysicalKey.Delete);

        Assert.Empty(removed);
        Assert.Equal(3, list.ItemCount);
        box.Close();
    });

    [Fact]
    public Task A_box_with_nothing_says_why_and_an_icon_row_is_drawn() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        (Palette box, _, ListBox list) = await Removable(rig, [], empty: "No recent files");
        Assert.Contains(box.GetVisualDescendants().OfType<TextBlock>(), words => words.Text == "No recent files" && words.IsEffectivelyVisible);
        Assert.False(list.IsEffectivelyVisible);
        box.Close();

        (Palette full, _, ListBox rows) = await Removable(rig, []);
        await Headless.Until(() => rows.GetVisualDescendants().OfType<PathIcon>().Count() >= 2, "the file icons");
        rig.Shot("palette-icon-rows");
        full.Close();
    });

    /// <summary>A list that goes up, with a count of how many times; Backspace too where it has no removal.</summary>
    private static async Task<(int Ups, int Removes)> UpKeys(PhysicalKey key, RawInputModifiers modifiers, bool removable)
    {
        int ups = 0;
        int removes = 0;
        ListBox list = new() { ItemsSource = new[] { "a", "b" }, SelectedIndex = 0 };
        ListKeys.Act(list, new ListActs { Up = () => ups++, Remove = removable ? () => removes++ : null });
        Avalonia.Controls.Window window = new() { Content = list, Width = 200, Height = 120 };
        window.Show();
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            list.ContainerFromIndex(0)!.Focus();
            await Headless.Until(() => list.IsKeyboardFocusWithin, "the list to have the keys");
            window.KeyPressQwerty(key, modifiers);
            window.KeyReleaseQwerty(key, modifiers);
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
        }
        finally
        {
            window.Close();
        }
        return (ups, removes);
    }

    [Fact]
    public async Task Backspace_and_Alt_Up_go_up_in_a_list_with_no_removal() => await Headless.Run(async () =>
    {
        Assert.Equal((1, 0), await UpKeys(PhysicalKey.Backspace, RawInputModifiers.None, removable: false));
        Assert.Equal((1, 0), await UpKeys(PhysicalKey.ArrowUp, RawInputModifiers.Alt, removable: false));
    });

    /// <summary>Backspace goes up before it removes: a list with both (the Server Explorer's page) goes up on Backspace and
    /// removes on Delete only, and Alt+Up still goes up.</summary>
    [Fact]
    public async Task Backspace_goes_up_before_it_removes() => await Headless.Run(async () =>
    {
        Assert.Equal((1, 0), await UpKeys(PhysicalKey.Backspace, RawInputModifiers.None, removable: true));
        Assert.Equal((1, 0), await UpKeys(PhysicalKey.ArrowUp, RawInputModifiers.Alt, removable: true));
        Assert.Equal((0, 1), await UpKeys(PhysicalKey.Delete, RawInputModifiers.None, removable: true));
    });

    [Fact]
    public async Task Up_takes_no_other_modifier() => await Headless.Run(async () =>
    {
        Assert.Equal((0, 0), await UpKeys(PhysicalKey.ArrowUp, RawInputModifiers.Alt | RawInputModifiers.Shift, removable: false));
        Assert.Equal((0, 0), await UpKeys(PhysicalKey.ArrowUp, RawInputModifiers.Control, removable: false));
        Assert.Equal((0, 0), await UpKeys(PhysicalKey.Backspace, RawInputModifiers.Shift, removable: false));
        Assert.Equal((0, 0), await UpKeys(PhysicalKey.ArrowUp, RawInputModifiers.None, removable: false));
    });

    [Fact]
    public Task Ctrl_Tab_still_steps_the_tab_switcher() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        File.WriteAllText(rig.PathOf("b.txt"), "two\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        File.WriteAllText(rig.PathOf("c.txt"), "three\n");
        rig.Window.OpenFile(rig.PathOf("c.txt"));
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<ListBoxItem>().Count(item => item.DataContext is EditorTab) >= 3, "the three tabs");

        await rig.Press(PhysicalKey.Tab, RawInputModifiers.Control);
        await Headless.Until(() => PopupTests.Open(rig) is Palette { Switching: true }, "the switcher");
        ListBox list = PopupTests.Open(rig)!.GetVisualDescendants().OfType<ListBox>().Single();
        int first = list.SelectedIndex;

        await rig.Press(PhysicalKey.Tab, RawInputModifiers.Control);

        Assert.True(PopupTests.Open(rig) is Palette { Switching: true });
        Assert.NotEqual(first, list.SelectedIndex);
        await rig.Press(PhysicalKey.Escape);
    });

    /// <summary>Cut, Copy and Paste keys with the command key (Ctrl, or Cmd on macOS) run their acts, and V alone does not.</summary>
    [Fact]
    public Task Cut_copy_and_paste_keys_run_their_acts_with_the_command_key() => Headless.Run(async () =>
    {
        List<string> done = [];
        ListBox list = new() { ItemsSource = new[] { "a" }, SelectedIndex = 0 };
        ListKeys.Act(list, new ListActs { Cut = () => done.Add("cut"), Copy = () => done.Add("copy"), Paste = () => done.Add("paste") });
        Avalonia.Controls.Window window = new() { Width = 300, Height = 200, Content = list };
        window.Show();
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            list.ContainerFromIndex(0)!.Focus();
            await Headless.Until(() => list.IsKeyboardFocusWithin, "the list to have the keys");
            RawInputModifiers command = OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control;

            foreach (PhysicalKey key in new[] { PhysicalKey.X, PhysicalKey.C, PhysicalKey.V })
            {
                window.KeyPressQwerty(key, command);
                window.KeyReleaseQwerty(key, command);
            }
            window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.V, RawInputModifiers.None);
            await Headless.Pass(TimeSpan.FromMilliseconds(20));

            Assert.Equal(["cut", "copy", "paste"], done);
        }
        finally
        {
            window.Close();
        }
    });
}
