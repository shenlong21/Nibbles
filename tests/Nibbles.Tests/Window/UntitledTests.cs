using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>An untitled file: opened by Ctrl+N or a double click on the tab bar's room, asked about when it holds text and
/// is closed, and kept where the person says.</summary>
public sealed class UntitledTests
{
    private static ListBox Strip(Rig rig) => rig.Window.GetVisualDescendants().OfType<ListBox>().First(list => list.Name == "Tabs");

    private static List<EditorTab> Untitled(Rig rig) => [.. Strip(rig).Items.OfType<EditorTab>().Where(tab => tab.IsUntitled)];

    private static async Task NewUntitled(Rig rig)
    {
        await rig.Press(PhysicalKey.N, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    private static async Task<Avalonia.Controls.Window> Dialog(Rig rig)
    {
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "a dialog");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return rig.Window.OwnedWindows[0];
    }

    private static async Task Answer(Rig rig, Avalonia.Controls.Window dialog, string words)
    {
        Button button = dialog.GetVisualDescendants().OfType<Button>().Single(found => Equals(found.Content, words));
        Point at = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), dialog)!.Value;
        dialog.MouseMove(at);
        dialog.MouseDown(at, MouseButton.Left);
        dialog.MouseUp(at, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public Task Ctrl_N_opens_a_numbered_empty_file_to_type_in() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);

        EditorTab first = Assert.Single(Untitled(rig));
        Assert.Equal("Untitled-1", first.Name);
        Assert.Same(first, Strip(rig).SelectedItem);
        await Headless.Until(() => rig.Editor == first.Editor, "the new file's editor in front");
        await rig.Type("scratch words");
        Assert.Equal("scratch words", rig.Text);

        await NewUntitled(rig);
        Assert.Equal(["Untitled-1", "Untitled-2"], Untitled(rig).Select(tab => tab.Name));
        rig.Shot("untitled-two");
    });

    [Fact]
    public Task A_double_click_on_the_bars_room_opens_one_and_one_on_a_tab_does_not() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        Control strip = rig.Window.GetVisualDescendants().OfType<Border>().First(border => border.Name == "TabStrip");
        Rect bar = rig.Of(strip);

        TabHeader header = rig.Window.GetVisualDescendants().OfType<TabHeader>().First();
        await DoubleClick(rig, rig.Of(header).Center);
        Assert.Empty(Untitled(rig));

        await DoubleClick(rig, new Point(bar.Right - 200, bar.Center.Y));
        Assert.Single(Untitled(rig));
    });

    private static async Task DoubleClick(Rig rig, Point at)
    {
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Left);
        rig.Window.MouseUp(at, MouseButton.Left);
        rig.Window.MouseDown(at, MouseButton.Left);
        rig.Window.MouseUp(at, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public Task An_empty_one_closes_without_a_question_and_its_number_is_used_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);
        await rig.Press(PhysicalKey.W, RawInputModifiers.Control);

        await Headless.Until(() => Untitled(rig).Count == 0, "the empty file to close");
        Assert.Empty(rig.Window.OwnedWindows);

        await NewUntitled(rig);
        Assert.Equal("Untitled-1", Assert.Single(Untitled(rig)).Name);
    });

    [Fact]
    public Task One_with_text_asks_and_Cancel_keeps_it_and_Dont_Save_lets_it_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);
        await rig.Type("mine");
        string scratch = Untitled(rig)[0].Path;

        await rig.Press(PhysicalKey.W, RawInputModifiers.Control);
        Avalonia.Controls.Window asked = await Dialog(rig);
        rig.Shot("untitled-close-question");
        await Answer(rig, asked, "Cancel");
        Assert.Single(Untitled(rig));

        await rig.Press(PhysicalKey.W, RawInputModifiers.Control);
        asked = await Dialog(rig);
        await Answer(rig, asked, "Don't Save");
        await Headless.Until(() => Untitled(rig).Count == 0, "the file to go");
        Assert.False(File.Exists(scratch));
    });

    [Fact]
    public Task Save_keeps_it_where_the_person_says_in_its_place_and_the_scratch_file_goes() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);
        await rig.Type("echo hello");
        EditorTab untitled = Untitled(rig)[0];
        string scratch = untitled.Path;
        string chosen = rig.PathOf("hello.sh");
        rig.Window.SavePicker = suggested =>
        {
            Assert.Equal("Untitled-1", suggested);
            return Task.FromResult<string?>(chosen);
        };

        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => File.Exists(chosen), "the file to be written");
        Assert.Equal("echo hello", File.ReadAllText(chosen));
        await Headless.Until(() => Untitled(rig).Count == 0, "the untitled tab to be replaced");
        Assert.False(File.Exists(scratch));
        EditorTab saved = Assert.IsType<EditorTab>(Strip(rig).SelectedItem);
        Assert.Equal("hello.sh", saved.Name);
        Assert.Equal(1, Strip(rig).Items.OfType<EditorTab>().ToList().IndexOf(saved));
    });

    [Fact]
    public Task Closing_the_window_asks_nothing_and_the_text_is_there_when_the_folder_is_opened_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);
        await rig.Type("mine");
        await NewUntitled(rig);
        string scratch = Untitled(rig)[0].Path;
        Assert.StartsWith(Nibbles.Core.State.DataFolder.Root, scratch);

        await rig.Reopen();

        Assert.Empty(rig.Window.OwnedWindows);
        EditorTab back = Assert.Single(Untitled(rig));
        Assert.Equal("Untitled-1", back.Name);
        Assert.Equal("mine", back.Editor.Text);
        Assert.Equal(scratch, back.Path);
    });

    [Fact]
    public Task Save_asks_for_a_typed_place_that_starts_in_the_folder_and_Enter_keeps_the_file() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);
        await rig.Type("echo hello");

        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        Avalonia.Controls.Window dialog = await Dialog(rig);
        TextBox box = dialog.GetVisualDescendants().OfType<TextBox>().Single();
        Assert.StartsWith(rig.PathOf(string.Empty), box.Text);
        Rig.Shot(dialog, "untitled-save-as");

        dialog.KeyTextInput("run.sh");
        dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

        string chosen = rig.PathOf("run.sh");
        await Headless.Until(() => File.Exists(chosen), "the file to be written");
        Assert.Equal("echo hello", File.ReadAllText(chosen));
        await Headless.Until(() => Untitled(rig).Count == 0, "the untitled tab to be replaced");
    });

    [Fact]
    public Task The_Save_As_box_lists_what_is_after_a_separator_and_Tab_completes_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        Directory.CreateDirectory(rig.PathOf("scripts"));
        File.WriteAllText(rig.PathOf(Path.Combine("scripts", "deploy.sh")), "");
        await NewUntitled(rig);
        await rig.Type("echo hi");

        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        Avalonia.Controls.Window dialog = await Dialog(rig);
        ListBox list = dialog.GetVisualDescendants().OfType<ListBox>().Single();
        Assert.True(list.IsVisible);
        Assert.Equal(["scripts" + Path.DirectorySeparatorChar, "a.txt"], list.Items.OfType<TextBlock>().Select(item => item.Text));
        Rig.Shot(dialog, "untitled-save-as-list");

        dialog.KeyTextInput("scr");
        dialog.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        TextBox box = dialog.GetVisualDescendants().OfType<TextBox>().Single();
        Assert.EndsWith("scripts" + Path.DirectorySeparatorChar, box.Text);
        Assert.Equal(["deploy.sh"], list.Items.OfType<TextBlock>().Select(item => item.Text));

        dialog.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.EndsWith("deploy.sh", box.Text);
        dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        string chosen = rig.PathOf(Path.Combine("scripts", "deploy.sh"));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        // It is there already, so the first Enter asks and the second replaces.
        dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Headless.Until(() => File.ReadAllText(chosen) == "echo hi", "the file to be replaced");
    });

    [Fact]
    public Task Save_given_up_leaves_it_open() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept\n");
        await NewUntitled(rig);
        await rig.Type("mine");
        rig.Window.SavePicker = _ => Task.FromResult<string?>(null);

        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Equal("Untitled-1", Assert.Single(Untitled(rig)).Name);
        Assert.Equal("mine", rig.Text);
    });
}
