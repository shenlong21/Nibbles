using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Connections;
using Nibbles.App.Preferences;
using Nibbles.Core.Remote;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The parts every window is built from keep one look (docs/look.md): forms, breadcrumbs, tabs, popups.</summary>
public sealed class LookTests
{
    [Theory]
    [InlineData("settings")]
    [InlineData("connection")]
    public Task A_forms_labels_stand_in_one_column_and_its_fields_in_another(string which) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        foreach (ThemeVariant variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
        {
            DialogWindow dialog = which == "settings"
                ? new SettingsWindow(Settings.Load(), Pages.Terminal)
                : new ConnectionDialog(null, SecretPlace.Keyring);
            dialog.RequestedThemeVariant = variant;
            dialog.Show();
            await Headless.Pass(TimeSpan.FromMilliseconds(100));

            List<Control> fields = [.. dialog.GetVisualDescendants().OfType<Control>()
                .Where(control => control is ComboBox or NumericUpDown || control is TextBox { TemplatedParent: null })
                .Where(control => control is not TextBox || which != "settings")
                .Where(control => control.IsEffectivelyVisible)];
            Assert.True(fields.Count >= 3);
            Assert.Single(fields.Select(field => Math.Round(field.TranslatePoint(default, dialog)!.Value.X)).Distinct());
            // A number box has the width of its own token.
            Assert.Single(fields.Where(field => field is not NumericUpDown || which != "settings").Select(field => Math.Round(field.Bounds.Width)).Distinct());
            Rig.Shot(dialog, $"look-{which}-{variant.Key}");
            dialog.Close();
        }
    });

    [Fact]
    public Task The_breadcrumbs_shorten_to_their_room_and_keep_the_file() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string deep = Path.Combine("a-folder-with-a-long-name", "another-folder-with-a-long-name", "the-script-itself.ps1");
        Directory.CreateDirectory(Path.GetDirectoryName(rig.PathOf(deep))!);
        File.WriteAllText(rig.PathOf(deep), "1\n");
        rig.Window.OpenFile(rig.PathOf(deep));
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        PathCrumbs crumbs = rig.Find<PathCrumbs>()!;
        rig.Shot("look-breadcrumbs");

        rig.Window.Width = 640;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Button file = crumbs.Children.OfType<Button>().Last();
        Assert.True(rig.Of(file).Right <= rig.Of(crumbs).Right + 1);
        Assert.True(file.Bounds.Width >= Sizes.CrumbLeast);
        rig.Shot("look-breadcrumbs-narrow");

        // A step lists what is beside it: the file's own lists its folder.
        await rig.Click(file);
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<MenuItem>()
            .Any(item => Avalonia.Automation.AutomationProperties.GetName(item) == "the-script-itself.ps1"), "the folder's menu to open");
        rig.Shot("look-breadcrumbs-menu");
    });

    [Fact]
    public Task A_tab_shows_a_dot_while_unsaved_and_closes_by_its_cross_or_the_middle_button() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        File.WriteAllText(rig.PathOf("b.txt"), "b\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Equal(2, Tabs(rig).Count);
        Assert.Equal("b.txt", Tabs(rig)[1].GetVisualDescendants().OfType<TextBlock>().First().Text);

        rig.Editor.Focus();
        await rig.Type("x");
        Control dot = Tabs(rig)[1].GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().Single();
        Assert.True(dot.IsVisible);
        Assert.Contains(StyleClasses.Dirty, ((Control)dot.Parent!).Classes);
        rig.Shot("look-tabs");

        Point first = rig.Of(Tabs(rig)[0]).Center;
        rig.Window.MouseMove(first);
        rig.Window.MouseDown(first, MouseButton.Middle);
        rig.Window.MouseUp(first, MouseButton.Middle);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Single(Tabs(rig));

        // Saved first, so that closing asks nothing.
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await rig.Click(Tabs(rig)[0].GetVisualDescendants().OfType<Button>().Single());
        Assert.Empty(Tabs(rig));
    });

    [Fact]
    public Task The_palette_and_the_find_bar_are_popups_with_the_designs_rows() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "$a = 1\n");
        rig.Window.RequestedThemeVariant = ThemeVariant.Dark;
        await rig.Press(PhysicalKey.H, RawInputModifiers.Control);
        await rig.Type("a");
        FindBar find = rig.Find<FindBar>()!;
        Assert.Equal(Radii.Card, find.CornerRadius);
        rig.Shot("look-find");
        await rig.Press(PhysicalKey.Escape);

        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Row(rig) is { Bounds.Height: > 0 }, "the commands to be listed");
        Assert.Equal(Sizes.Row, Row(rig)!.Bounds.Height);
        rig.Shot("look-palette");
        rig.Window.RequestedThemeVariant = ThemeVariant.Light;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("look-palette-light");
        await rig.Press(PhysicalKey.Escape);
        rig.Shot("look-window-light");
    });

    [Fact]
    public Task The_title_bars_buttons_act_on_their_window() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        List<Button> buttons = [.. rig.Find<CaptionButtons>()!.Children.OfType<Button>()];

        await rig.Click(buttons[1]);
        Assert.Equal(WindowState.Maximized, rig.Window.WindowState);
        await rig.Click(buttons[0]);
        Assert.Equal(WindowState.Minimized, rig.Window.WindowState);

        SettingsWindow dialog = new(Settings.Load());
        bool closed = false;
        dialog.Closed += (_, _) => closed = true;
        dialog.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Button close = Assert.Single(dialog.GetVisualDescendants().OfType<CaptionButtons>().Single()
            .Children.OfType<Button>(), button => button.IsVisible);
        Point at = close.TranslatePoint(new Point(close.Bounds.Width / 2, close.Bounds.Height / 2), dialog)!.Value;
        dialog.MouseMove(at);
        dialog.MouseDown(at, MouseButton.Left);
        dialog.MouseUp(at, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(closed);
    });

    private static ListBoxItem? Row(Rig rig) =>rig.Window.GetVisualDescendants().OfType<ListBox>()
        .Where(list => list.Classes.Contains(StyleClasses.Rows) && list.IsEffectivelyVisible)
        .SelectMany(list => list.GetVisualDescendants().OfType<ListBoxItem>())
        .LastOrDefault(item => item.IsEffectivelyVisible);

    private static List<TabHeader> Tabs(Rig rig) => [.. rig.Window.GetVisualDescendants().OfType<TabHeader>()];
}
