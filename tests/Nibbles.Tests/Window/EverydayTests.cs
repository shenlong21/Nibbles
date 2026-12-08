using System.Text;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Small everyday things: stepping through problems, switching between tabs, pinning one, and what the status bar
/// changes of a file.</summary>
public sealed class EverydayTests
{
    [Fact]
    public Task F8_goes_to_the_next_problem_and_round_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.json", "{\n  \"a\": 1,\n  oops\n}\n");
        await Headless.Until(() => Said(rig, "Line 3"), "the mistake to be found");
        rig.CaretTo(0);

        await rig.Press(PhysicalKey.F8);

        await Headless.Until(() => rig.Editor.CaretPosition.Line == 2, "the caret at the mistake");
        await rig.Press(PhysicalKey.F8);
        Assert.Equal(2, rig.Editor.CaretPosition.Line);
    });

    [Fact]
    public Task Ctrl_Tab_goes_back_to_the_tab_used_before() => Headless.Run(async () =>
    {
        using Rig rig = await Three();
        // In front now: c, then b, then a.
        rig.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("switcher");
        rig.Window.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.Control);
        rig.Window.KeyReleaseQwerty(PhysicalKey.ControlLeft, RawInputModifiers.None);

        await Headless.Until(() => rig.Text == "b.txt", "the tab before");

        // Twice with Ctrl held: past c, the one before, to a.
        rig.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);
        rig.Window.KeyReleaseQwerty(PhysicalKey.ControlLeft, RawInputModifiers.None);
        await Headless.Until(() => rig.Text == "a", "the tab two back");
    });

    [Fact]
    public Task A_pinned_tab_stands_first_and_closing_the_others_leaves_it() => Headless.Run(async () =>
    {
        using Rig rig = await Three();

        await Command(rig, "Pin Tab");
        await Headless.Until(() => Name(Tabs(rig)[0]) == "c.txt", "the pinned tab first");
        rig.Shot("pinned");
        await rig.Click(Tabs(rig)[1]);
        await Command(rig, "Close All Tabs");

        await Headless.Until(() => Tabs(rig).Count == 1, "the rest to close");
        Assert.Equal("c.txt", Name(Tabs(rig)[0]));
    });

    [Fact]
    public Task The_list_of_all_tabs_is_narrowed_by_typing() => Headless.Run(async () =>
    {
        using Rig rig = await Three();
        Button all = rig.Window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "AllTabs");

        await rig.Click(all);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("all-tabs");
        await rig.Type("b.t");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => rig.Text == "b.txt", "the tab typed for");
    });

    [Fact]
    public Task Indentation_is_converted_from_the_status_bar() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n    b\n        c\n");

        await rig.Click(Status(rig, "4 spaces"));
        await Headless.Until(() => Item(rig, "Convert Indentation to Tabs") is not null, "the indentation menu");
        rig.Shot("menu-indentation");
        await rig.Click(Item(rig, "Convert Indentation to Tabs")!);

        await Headless.Until(() => rig.Text == "a\n\tb\n\t\tc\n", "tabs");
        Status(rig, "Tabs");
    });

    [Fact]
    public Task A_file_is_saved_in_another_encoding() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "é\n");

        await rig.Click(Status(rig, "UTF-8"));
        await Headless.Until(() => Item(rig, "Save as") is not null, "the encoding menu");
        await rig.Click(Item(rig, "Save as")!);
        await Headless.Until(() => Item(rig, "Windows-1252") is not null, "the encodings");
        await rig.Click(Item(rig, "Windows-1252")!);

        await Headless.Until(() => File.ReadAllBytes(rig.PathOf("a.txt")).SequenceEqual<byte>([0xE9, (byte)'\n']), "one byte for é");
        Status(rig, "Windows-1252");
    });

    private static async Task<Rig> Three()
    {
        Rig rig = await Rig.Open("a.txt", "a");
        foreach (string name in new[] { "b.txt", "c.txt" })
        {
            File.WriteAllText(rig.PathOf(name), name, new UTF8Encoding(false));
            rig.Window.OpenFile(rig.PathOf(name));
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
        }
        rig.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return rig;
    }

    private static async Task Command(Rig rig, string name)
    {
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(name);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    private static List<TabHeader> Tabs(Rig rig) => [.. rig.Window.GetVisualDescendants().OfType<TabHeader>()
        .Where(tab => tab.IsEffectivelyVisible)
        .OrderBy(tab => rig.Of(tab).X)];

    private static string? Name(TabHeader tab) => tab.GetVisualDescendants().OfType<TextBlock>().First().Text;

    private static bool Said(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<TextBlock>()
        .Any(text => text.IsEffectivelyVisible && text.Text?.Contains(words) == true);

    private static StatusItem Status(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<StatusItem>()
        .Single(item => item.IsVisible && item.Text == words);

    private static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .SingleOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == name);
}
