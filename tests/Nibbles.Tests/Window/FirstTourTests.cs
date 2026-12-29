using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Theming;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Editor;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What the tour of the window found out of line (docs/features/2026-12-26-editor-ux.md), each held here.</summary>
public sealed class FirstTourTests
{
    private const RawInputModifiers Ctrl = RawInputModifiers.Control;
    private const RawInputModifiers CtrlShift = Ctrl | RawInputModifiers.Shift;

    [Fact]
    public Task A_submenu_opens_beside_its_menu_and_covers_none_of_its_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.js", "1\n");
        await rig.Click(rig.Window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "MenuButton"));
        await Headless.Until(() => Item(rig, "Edit") is not null, "the window menu");
        await rig.Click(Item(rig, "Edit")!);
        await Headless.Until(() => Item(rig, "Lines") is { Bounds.Width: > 0 }, "the Edit menu");
        await rig.Click(Item(rig, "Lines")!);
        await Headless.Until(() => Item(rig, "Join Lines") is { Bounds.Width: > 0 }, "the Lines menu");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("tour-submenu");

        TextBlock keys = Item(rig, "Find in Files")!.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Ctrl+Shift+F");
        double left = rig.Of(Item(rig, "Join Lines")!).Left;
        Assert.True(left >= rig.Of(keys).Right, $"The submenu starts at {left}, over the keys that end at {rig.Of(keys).Right}");
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task A_diffs_line_numbers_stand_level_with_their_lines(bool sideBySide) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "1\n2\n");
        DiffTab tab = new(rig.PathOf("a.ps1"), new GitChange("a.ps1", 'M'), staged: false, new EditorLook(14, 1.6, false, true, true, false));
        Avalonia.Controls.Window window = new() { Width = 700, Height = 220, Content = tab.View };
        window.Show();
        tab.Show([new(DiffKind.Same, "1", 1, 1), new(DiffKind.Removed, "3", 2, null), new(DiffKind.Added, "2", null, 2)], "No changes.");
        tab.SideBySide = sideBySide;
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Rig.Shot(window, sideBySide ? "tour-diff-sides" : "tour-diff");

        CodeEditor editor = window.GetVisualDescendants().OfType<CodeEditor>().First(shown => shown.IsEffectivelyVisible);
        int at = editor.Text.Split('\n').TakeWhile(line => line != "1").Sum(line => line.Length + 1);
        Point code = editor.TranslatePoint(editor.PointOf(at), window)!.Value;
        Point origin = editor.TranslatePoint(default, window)!.Value;
        (int Top, int Bottom) words = Ink(window, new Rect(code.X, code.Y, 9, editor.LineHeight));
        (int Top, int Bottom) number = Ink(window, new Rect(origin.X, code.Y, code.X - origin.X - 4, editor.LineHeight));
        Assert.InRange(number.Top - words.Top, -1, 1);
        Assert.InRange(number.Bottom - words.Bottom, -1, 1);
        window.Close();
    });

    [Fact]
    public Task A_sticky_lines_number_stands_level_with_its_text() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "function Get-Thing {\n" + string.Concat(Enumerable.Repeat("    $x = 1\n", 200)) + "}\n");
        await rig.Wheel(20);
        await Headless.Until(() => rig.HasStickyLines, "the function's line to stay");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("tour-sticky");

        TextBlock[] texts = [.. rig.Find<StickyLines>()!.GetVisualDescendants().OfType<TextBlock>()];
        Assert.Equal(2, texts.Length);
        Assert.Equal(rig.Of(texts[0]).Center.Y, rig.Of(texts[1]).Center.Y, 0.6);
    });

    /// <summary>Twice, as a test run makes the application again each time: the second is followed as the first was.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public Task File_icons_and_Git_letters_take_the_colours_of_the_variant_in_force(int time) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", $"{time}\n");
        Application app = Application.Current!;
        try
        {
            foreach (ThemeVariant variant in new[] { ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Light })
            {
                app.RequestedThemeVariant = variant;
                await Headless.Pass(TimeSpan.FromMilliseconds(50));
                app.TryGetResource(BrushKeys.File("blue"), variant, out object? blue);
                app.TryGetResource(BrushKeys.GitModified, variant, out object? modified);
                Assert.Equal(((ISolidColorBrush)blue!).Color, ((ISolidColorBrush)FileLook.File("readme.md").Tint).Color);
                Assert.Equal(((ISolidColorBrush)modified!).Color, ((ISolidColorBrush)GitLook.Of('M')).Color);
            }
        }
        finally
        {
            new Settings().ApplyTheme(app);
        }
    });

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public Task The_hint_in_an_empty_field_is_drawn_in_the_quieter_words_colour_unfaded(string appearance) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", "1\n");
        try
        {
            new Settings { Appearance = appearance }.ApplyTheme(Application.Current!);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            rig.Shot($"tour-hint-{appearance.ToLowerInvariant()}");
            TextBlock hint = Words(rig, "Filter files")!;
            rig.Window.TryFindResource(BrushKeys.Muted, rig.Window.ActualThemeVariant, out object? muted);
            Assert.Equal((((ISolidColorBrush)muted!).Color, 1d, 1d), (((ISolidColorBrush)hint.Foreground!).Color, hint.Opacity, hint.Foreground.Opacity));
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    [Fact]
    public Task The_open_tabs_mark_is_as_wide_as_what_the_tab_holds() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", "1\n");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        TabHeader tab = rig.Find<TabHeader>()!;
        Rect mark = rig.Of(tab.Children.OfType<Border>().Single());
        Rect held = rig.Of(tab.Children.OfType<StackPanel>().Single());
        Assert.Equal(held.Left, mark.Left, 0.5);
        Assert.Equal(held.Right, mark.Right, 0.5);
    });

    [Fact]
    public Task The_sideways_scrollbar_covers_no_line() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", string.Concat(Enumerable.Repeat(new string('M', 900) + "\n", 100)));
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("tour-scrollbar");
        ScrollBar bar = rig.Editor.GetVisualDescendants().OfType<ScrollBar>().Single(one => one.Orientation == Avalonia.Layout.Orientation.Horizontal && one.IsEffectivelyVisible);
        Rect at = rig.Of(bar);
        // Right of the thumb, which is short and at the start, nothing is drawn; the row above the bar is.
        Assert.Null(InkOrNone(rig.Window, new Rect(at.Center.X, at.Top + 1, (at.Width / 2) - 4, at.Height - 2)));
        Assert.NotNull(InkOrNone(rig.Window, new Rect(at.Center.X, at.Top - rig.Editor.LineHeight, (at.Width / 2) - 4, rig.Editor.LineHeight)));

        // At the end the last line stands whole above it.
        await rig.Press(PhysicalKey.End, Ctrl);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(rig.Editor.TranslatePoint(rig.Editor.PointOf(rig.Editor.Text.Length), rig.Window)!.Value.Y + rig.Editor.LineHeight <= at.Top + 0.5);
    });

    [Fact]
    public Task The_stashes_tab_and_the_offer_of_a_repository_are_whole() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        await Headless.Until(() => Words(rig, "Version control") is { Bounds.Width: > 0 }, "the branch button");
        await rig.Click(Words(rig, "Version control")!);
        await Headless.Until(() => Words(rig, "Create Git Repository") is { Bounds.Width: > 0 }, "the offer");
        rig.Shot("tour-create-repository");
        Assert.False(Cut(Words(rig, "Create Git Repository")!));
        await rig.Press(PhysicalKey.Escape);

        Git(rig, "init", "-q");
        Git(rig, "config", "core.autocrlf", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "first");
        File.WriteAllText(rig.PathOf("a.txt"), "put away\n");
        Git(rig, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "stash", "push", "-q", "-m", "half done");
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Words(rig, "Stashes 1") is { Bounds.Width: > 0 }, "the stash");
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        rig.Shot("tour-stashes");
        Assert.Equal(Sizes.SidePanel, rig.Window.Tools.SideWidth);
        Assert.False(Cut(Words(rig, "Stashes 1")!));
        Assert.Single(rig.Window.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Refresh");
    });

    [Fact]
    public Task The_status_bar_says_how_much_is_selected_and_how_many_carets_there_are() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one two\nthree\nfour\n");
        await Headless.Until(() => Said(rig, "1:1") is not null, "where the caret is");
        rig.Editor.Selections = SelectionSet.Single(new Selection(0, 3));
        await Headless.Until(() => Said(rig, "1:4 (3 selected)") is not null, "one word selected");
        // Two whole lines: the caret at the third's start selects nothing of it.
        rig.Editor.Selections = SelectionSet.Single(new Selection(0, rig.Text.IndexOf("four", StringComparison.Ordinal)));
        await Headless.Until(() => Said(rig, "3:1 (2 lines, 14 selected)") is not null, "two lines selected");
        rig.Shot("tour-selected");
        rig.Editor.Selections = SelectionSet.Create([Selection.At(0), Selection.At(8)], 0);
        await Headless.Until(() => Said(rig, "2 carets") is not null, "two carets");
    });

    [Fact]
    public Task The_palette_puts_the_commands_last_run_first() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        rig.Window.Restore(new Nibbles.Core.State.Session());
        foreach (string command in new[] { "Problems", "Toggle Upper and Lower Case" })
        {
            await rig.Press(PhysicalKey.P, CtrlShift);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await rig.Type(command);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await rig.Press(PhysicalKey.Enter);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
        }

        await rig.Press(PhysicalKey.P, CtrlShift);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("tour-palette");
        Choice[] shown = [.. rig.Find<Palette>()!.GetVisualDescendants().OfType<ListBox>().Single().ItemsSource!.Cast<Choice>()];
        Assert.Contains("Upper and Lower Case", shown[0].Name);
        Assert.Contains("Problems", shown[1].Name);
        Assert.Equal([false, false, true, false], shown.Take(4).Select(choice => choice.Apart));
        // Each is there once.
        Assert.Equal(shown.Length, shown.Select(choice => choice.Name).Distinct().Count());
        await rig.Press(PhysicalKey.Escape);
    });

    [Fact]
    public Task A_theme_with_no_light_variant_stays_dark_and_Settings_says_why() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", "class One { }\n");
        Application app = Application.Current!;
        try
        {
            Settings settings = new() { Theme = "Slate", Appearance = "Light" };
            settings.ApplyTheme(app);
            Assert.Equal(ThemeVariant.Dark, app.ActualThemeVariant);
            Assert.Equal("this theme is dark only", Declared.Appearance.When!.Off(settings));

            settings.Theme = "Nightjar";
            settings.ApplyTheme(app);
            Assert.Equal(ThemeVariant.Light, app.ActualThemeVariant);
            Assert.Null(Declared.Appearance.When!.Off(settings));
        }
        finally
        {
            new Settings().ApplyTheme(app);
        }
    });

    [Fact]
    public Task A_kept_Nocturne_is_Dracula_now() => Headless.Run(() =>
    {
        Themes.Load();
        Assert.Equal("Dracula", Themes.NameNow("Nocturne"));
        Assert.Equal("Dracula", Themes.Find("nocturne").Name);
        Assert.Equal("One of mine", Themes.NameNow("One of mine"));
        return Task.CompletedTask;
    });

    [Theory]
    [InlineData("Passenger")]
    [InlineData("Cubicle")]
    [InlineData("Harbour")]
    [InlineData("Orbit")]
    [InlineData("Dracula")]
    [InlineData("Nightjar")]
    [InlineData("Slate")]
    public Task A_theme_is_looked_at_with_its_marks_shown(string theme) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", """
            // Finds the largest total
            class Totals
            {
                int total = 0;
                int Largest(int[] totals)
                {
                    foreach (int one in totals)
                    {
                        total = one > total ? one : total;
                    }
                    return total;
                }
            }
            """);
        Application app = Application.Current!;
        try
        {
            foreach (string appearance in new[] { "Light", "Dark" })
            {
                new Settings { Theme = theme, Appearance = appearance }.ApplyTheme(app);
                rig.CaretTo(rig.Text.IndexOf("total", StringComparison.Ordinal));
                rig.Editor.Focus();
                await rig.Press(PhysicalKey.F, Ctrl);
                await rig.Type("total");
                await Headless.Pass(TimeSpan.FromMilliseconds(400));
                rig.Shot($"tour-theme-{theme.ToLowerInvariant()}-{appearance.ToLowerInvariant()}");
                await rig.Press(PhysicalKey.Escape);
                Assert.Equal(theme, Themes.Current.Name);
            }
        }
        finally
        {
            new Settings().ApplyTheme(app);
        }
    });

    private static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .SingleOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == name);

    private static TextBlock? Words(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<TextBlock>()
        .FirstOrDefault(text => text.IsEffectivelyVisible && text.Text == words);

    private static StatusItem? Said(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<StatusItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && item.Text == words);

    private static bool Cut(TextBlock text) => text.TextLayout.TextLines.Any(line => line.HasCollapsed);

    /// <summary>The first and last rows of pixels in a part of the window that hold anything but its ground.</summary>
    private static (int Top, int Bottom) Ink(TopLevel window, Rect part) =>
        InkOrNone(window, part) ?? throw new InvalidOperationException($"Nothing is drawn in {part}.");

    private static (int Top, int Bottom)? InkOrNone(TopLevel window, Rect part)
    {
        using WriteableBitmap frame = window.CaptureRenderedFrame()!;
        using ILockedFramebuffer pixels = frame.Lock();
        PixelRect rect = PixelRect.FromRect(part, 1);
        int? ground = null, top = null, bottom = null;
        for (int y = rect.Y; y < rect.Bottom; y++)
        {
            for (int x = rect.X; x < rect.Right; x++)
            {
                int pixel = System.Runtime.InteropServices.Marshal.ReadInt32(pixels.Address, (y * pixels.RowBytes) + (x * 4));
                ground ??= pixel;
                if (Differs(pixel, ground.Value))
                {
                    top ??= y;
                    bottom = y;
                }
            }
        }
        return top is { } first && bottom is { } last ? (first, last) : null;
    }

    private static bool Differs(int one, int other) =>
        Enumerable.Range(0, 3).Any(part => Math.Abs(((one >> (8 * part)) & 255) - ((other >> (8 * part)) & 255)) > 60);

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
