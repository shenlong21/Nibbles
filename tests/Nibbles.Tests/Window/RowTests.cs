using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A chosen row in every list and tree is the shared style's rounded wash, inset from the list's sides, with its mark
/// inside the rounding; the row under the pointer has the same shape in the hover colour.</summary>
public sealed class RowTests
{
    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task A_chosen_tree_row_is_a_rounded_wash_inset_from_both_sides(string appearance) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("folder"));
        try
        {
            new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
            await Headless.Until(() => Rows(rig).Count == 2, "the Explorer's rows");
            TreeView tree = rig.Find<TreeView>()!;
            TreeViewItem chosen = Rows(rig)[0];
            TreeViewItem other = Rows(rig)[1];
            tree.SelectedItem = chosen.DataContext;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));

            Border wash = Wash(chosen);
            Assert.Equal(Inset(rig), tree.Padding);
            Assert.Equal(rig.Of(tree).Left + Inset(rig).Left, rig.Of(wash).Left);
            Assert.True(rig.Of(wash).Right <= rig.Of(tree).Right - Inset(rig).Right);
            Assert.Equal(Corner(rig), wash.CornerRadius);
            Assert.NotEqual(default, wash.CornerRadius);
            AssertMark(chosen, wash);
            AssertRounded(rig, rig.Of(wash), wash.CornerRadius);
            rig.Shot("rows-explorer-passenger-" + appearance.ToLowerInvariant());

            // The row under the pointer has the same shape, in the hover colour.
            await rig.PointAt(rig.Of(other).Center);
            Border hovered = Wash(other);
            Assert.Equal(Corner(rig), hovered.CornerRadius);
            Assert.Equal(Brush(rig, BrushKeys.Hover), hovered.Background);
            AssertRounded(rig, rig.Of(hovered), hovered.CornerRadius);
            rig.Shot("rows-explorer-hover-passenger-" + appearance.ToLowerInvariant());
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    [Fact]
    public Task A_chosen_row_of_a_list_has_the_same_shape() => Headless.Run(async () =>
    {
        ListBox list = new() { Classes = { StyleClasses.Rows }, ItemsSource = new[] { "one", "two", "three" }, SelectedIndex = 1 };
        Avalonia.Controls.Window window = new() { Content = list, Width = 300, Height = 200 };
        window.Show();
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            await Headless.Until(() => list.GetVisualDescendants().OfType<ListBoxItem>().Count(i => i.Bounds.Height > 0) == 3, "the rows");
            ListBoxItem row = list.GetVisualDescendants().OfType<ListBoxItem>().ElementAt(1);
            ContentPresenter wash = row.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");
            Point origin = list.TranslatePoint(default, window)!.Value;
            Point at = wash.TranslatePoint(default, window)!.Value;
            Assert.Equal(origin.X + Inset(window).Left, at.X);
            Assert.True(at.X + wash.Bounds.Width <= origin.X + list.Bounds.Width - Inset(window).Right);
            Assert.Equal(Corner(window), wash.CornerRadius);
            AssertMark(row, wash);
            Rig.Shot(window, "rows-list-passenger-dark");
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public Task A_row_with_a_lead_text_shows_it_in_code_and_muted_before_the_icon() => Headless.Run(async () =>
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Avalonia.Application.Current!);
        DockPanel plain = ListRow.Content(Icons.Get(IconKeys.FolderOpen), null, "plain.txt", "1 KB");
        DockPanel led = ListRow.Content(Icons.Get(IconKeys.FolderOpen), null, "nginx.conf", "-> file", before: new RowColumns(["-rw-r--r--  ", "root  ", "root   ", "1.2K  ", "Dec 16 10:20"], [2, 1, 0, 3, 4]));
        ListBox list = new() { Classes = { StyleClasses.Rows }, ItemsSource = new Control[] { plain, led }, Width = 600 };
        Avalonia.Controls.Window window = new() { Content = list, Width = 640, Height = 120 };
        window.Show();
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            TextBlock lead = led.Children.OfType<RowColumns>().Single().Children.OfType<TextBlock>().Single();
            Assert.Equal("-rw-r--r--  root  root   1.2K  Dec 16 10:20", lead.Text);
            Assert.Contains(StyleClasses.Code, lead.Classes);
            Assert.Contains(StyleClasses.Muted, lead.Classes);
            PathIcon icon = led.Children.OfType<PathIcon>().Single();
            Assert.True(lead.TranslatePoint(default, window)!.Value.X + lead.Bounds.Width <= icon.TranslatePoint(default, window)!.Value.X);
            // A row with none has no such text.
            Assert.DoesNotContain(plain.Children.OfType<TextBlock>(), text => text.Classes.Contains(StyleClasses.Code));
            Rig.Shot(window, "row-lead-text");
        }
        finally
        {
            window.Close();
        }
    });

    // Found in review: which columns went hung on what the row showed before, so a row made while scrolling could differ.
    [Fact]
    public Task The_same_columns_go_at_a_width_whatever_a_row_showed_before() => Headless.Run(async () =>
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Avalonia.Application.Current!);
        Panel host = new();
        Avalonia.Controls.Window window = new() { Content = host, Width = 800, Height = 120 };
        window.Show();
        try
        {
            RowColumns old = Row();
            host.Children.Add(old);
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            for (int width = 719; width >= 160; width--)
            {
                RowColumns fresh = Row();
                host.Children.Add(fresh);
                Assert.Equal(Shown(fresh, width), Shown(old, width));
                host.Children.Remove(fresh);
            }
            Assert.Equal(string.Empty, Shown(old, 160));
        }
        finally
        {
            window.Close();
        }

        static RowColumns Row() => new(["-rw-r--r--  ", "user  ", "user ", "18 ", "Dec 16 10:20"], [2, 1, 0, 3, 4]);

        static string Shown(RowColumns row, double width)
        {
            row.Measure(new Size(width, ListRow.Height));
            return row.Children.OfType<TextBlock>().Single().Text!;
        }
    });

    [Fact]
    public Task EachThemesShapeSetsTheRowCorner() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("folder"));
        try
        {
            foreach (string name in Themes.Palettes.Select(p => p.Name).ToArray())
            {
                new Settings { Theme = name, Appearance = "Dark" }.ApplyTheme(Application.Current!);
                await Headless.Until(() => Rows(rig).Count == 2, "the rows in " + name);
                CornerRadius expected = ThemeShape.Of(Themes.Palettes.Single(p => p.Name == name).Shape).Row;
                Assert.Equal(expected, Corner(rig));
                TreeViewItem chosen = Rows(rig)[0];
                rig.Find<TreeView>()!.SelectedItem = chosen.DataContext;
                await Headless.Pass(TimeSpan.FromMilliseconds(50));
                Assert.Equal(expected, Wash(chosen).CornerRadius);
                if (name == "Phosphor")
                {
                    Assert.Equal(default, expected);
                    rig.Shot("rows-explorer-glass");
                }
            }
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    private static List<TreeViewItem> Rows(Rig rig) =>
        [.. rig.Window.GetVisualDescendants().OfType<TreeViewItem>().Where(item => item.IsEffectivelyVisible)];

    private static Border Wash(TreeViewItem item) =>
        item.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_LayoutRoot");

    private static CornerRadius Corner(Rig rig) => Corner(rig.Window);

    private static CornerRadius Corner(Control host) => host.TryFindResource(ResourceKeys.RowCorner, host.ActualThemeVariant, out object? found)
        ? (CornerRadius)found! : default;

    private static Thickness Inset(Rig rig) => Inset(rig.Window);

    private static Thickness Inset(Control host) => host.TryFindResource(ResourceKeys.RowInset, host.ActualThemeVariant, out object? found)
        ? (Thickness)found! : default;

    private static IBrush? Brush(Rig rig, string key) =>
        rig.Window.TryFindResource(key, rig.Window.ActualThemeVariant, out object? found) ? found as IBrush : null;

    /// <summary>The mark shows between the host's corners.</summary>
    private static void AssertMark(Control row, Control wash)
    {
        ChosenMark mark = row.GetVisualDescendants().OfType<ChosenMark>().First();
        Assert.True(mark.IsVisible);
        Rect bar = mark.Bar;
        CornerRadius corners = (wash as Border)?.CornerRadius ?? (wash as ContentPresenter)!.CornerRadius;
        Assert.Equal(corners.TopLeft, bar.Top);
        Assert.Equal(wash.Bounds.Height - corners.BottomLeft, bar.Bottom);
        Assert.Equal(0, bar.Left);
    }

    /// <summary>The pixel at the wash's corner is not the wash while the one a corner in is.</summary>
    private static void AssertRounded(Rig rig, Rect at, CornerRadius corner)
    {
        // The right-hand end is clear of the mark.
        int x = (int)at.Right - 1;
        int y = (int)at.Top;
        uint inside = Pixel(rig, x - (int)corner.TopRight, y + (int)corner.TopRight);
        uint edge = Pixel(rig, x, y);
        Assert.NotEqual(inside, edge);
    }

    private static uint Pixel(Rig rig, int x, int y)
    {
        using WriteableBitmap frame = rig.Window.CaptureRenderedFrame()!;
        using ILockedFramebuffer pixels = frame.Lock();
        return (uint)Marshal.ReadInt32(pixels.Address, (y * pixels.RowBytes) + (x * sizeof(uint)));
    }
}
