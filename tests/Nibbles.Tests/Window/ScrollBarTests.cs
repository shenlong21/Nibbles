using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Passenger.Editor;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Every scrollbar is thin and rounded, has no arrows and shows its track only under the pointer; the editor's, broader,
/// keeps its marks readable.</summary>
public sealed class ScrollBarTests
{
    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task A_scrollbar_is_thin_and_rounded_with_no_arrows_and_a_track_only_under_the_pointer(string appearance) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        for (int i = 0; i < 80; i++)
        {
            Directory.CreateDirectory(rig.PathOf("folder" + i));
        }
        try
        {
            new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
            TreeView tree = rig.Find<TreeView>()!;
            await Headless.Until(() => Bar(tree) is { IsVisible: true, Bounds.Height: > 0 }, "the Explorer's scrollbar");
            ScrollBar bar = Bar(tree)!;
            Assert.Equal(Sizes.ScrollBar, bar.Bounds.Width);

            // No arrows: the track's two page areas are all the bar has beside its thumb.
            Assert.DoesNotContain(bar.GetVisualDescendants().OfType<RepeatButton>(), button => button.Name is "PART_LineUpButton" or "PART_LineDownButton");
            Thumb thumb = bar.GetVisualDescendants().OfType<Thumb>().Single();
            Assert.Equal(Sizes.ScrollThumb, thumb.Bounds.Width);
            Assert.True(thumb.Bounds.Height >= Sizes.ScrollThumbLeast);
            Assert.Equal(Radii.Thumb, thumb.GetVisualDescendants().OfType<Border>().First().CornerRadius);
            Border root = bar.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Root");
            Assert.Equal(Colors.Transparent, ((ISolidColorBrush)root.Background!).Color);
            rig.Shot("scrollbars-rest-passenger-" + appearance.ToLowerInvariant());

            // Under the pointer the track shows, and the thumb broadens.
            await rig.PointAt(rig.Of(bar).Center);
            Assert.Equal(Colour(rig, BrushKeys.ScrollTrack), ((ISolidColorBrush)root.Background!).Color);
            Assert.Equal(Colour(rig, BrushKeys.ThumbHover), ((ISolidColorBrush)thumb.Background!).Color);
            Assert.Equal(Sizes.ScrollThumbHover, thumb.Bounds.Width);
            rig.Shot("scrollbars-hover-passenger-" + appearance.ToLowerInvariant());
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    [Fact]
    public Task The_editors_bar_is_broader() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ScrollBar bar = EditorBar(rig);
        Assert.Equal(Sizes.EditorScrollBar, bar.Bounds.Width);
        Assert.True(rig.Of(bar).Width > Sizes.ScrollBar);
    });

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task EditorMarksStayReadable(string appearance) => Headless.Run(async () =>
    {
        string text = string.Join('\n', Enumerable.Range(0, 30).Select(i => "line " + i)) + "\n";
        using Rig rig = await Rig.Open("a.txt", text);
        try
        {
            new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
            rig.Editor.SetMarkers([new Marker(new TextRange(0, 4), MarkerKind.Error, "an error")]);
            rig.CaretTo(text.IndexOf("line 20", StringComparison.Ordinal));
            await Headless.Pass(TimeSpan.FromMilliseconds(150));

            ScrollBar bar = EditorBar(rig);
            Rect barAt = bar.TranslatePoint(default, rig.Editor) is { } at ? new Rect(at, bar.Bounds.Size) : default;
            Rect track = rig.Editor.StripeTrack;
            // Without arrows the track runs the bar's whole height.
            Assert.Equal(barAt.Height, track.Height);
            Assert.Equal(Sizes.EditorScrollBar, track.Width);
            Assert.NotEmpty(rig.Editor.StripeMarks);
            foreach (CodeEditor.StripeMark mark in rig.Editor.StripeMarks)
            {
                Point point = rig.Editor.StripePoint(mark);
                Assert.True(track.Contains(point), $"{mark.Kind} at {point} is outside {track}");
            }

            // The error's mark is drawn in red on the bar, which is not where nothing is marked.
            CodeEditor.StripeMark error = rig.Editor.StripeMarks.First(mark => mark.Kind == StripeMarkKind.Error);
            Point inWindow = rig.Editor.TranslatePoint(rig.Editor.StripePoint(error), rig.Window)!.Value;
            Color drawn = Pixel(rig, (int)inWindow.X, (int)inWindow.Y);
            Color bare = Pixel(rig, (int)inWindow.X, (int)(inWindow.Y + (track.Height / 2)));
            Assert.True(drawn.R > drawn.G + 40 && drawn.R > drawn.B + 40, $"the error's mark is {drawn}");
            Assert.NotEqual(bare, drawn);
            rig.Shot("editor-stripe-passenger-" + appearance.ToLowerInvariant());
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    private static ScrollBar? Bar(Control host) =>
        host.GetVisualDescendants().OfType<ScrollBar>().FirstOrDefault(bar => bar.Orientation == Avalonia.Layout.Orientation.Vertical);

    private static ScrollBar EditorBar(Rig rig) =>
        rig.Editor.GetVisualDescendants().OfType<ScrollBar>().First(bar => bar.Classes.Contains(StyleClasses.Stripe));

    private static Color Colour(Rig rig, string key) =>
        rig.Window.TryFindResource(key, rig.Window.ActualThemeVariant, out object? found) && found is ISolidColorBrush brush ? brush.Color : default;

    private static Color Pixel(Rig rig, int x, int y)
    {
        using WriteableBitmap frame = rig.Window.CaptureRenderedFrame()!;
        using ILockedFramebuffer pixels = frame.Lock();
        uint value = (uint)Marshal.ReadInt32(pixels.Address, (y * pixels.RowBytes) + (x * sizeof(uint)));
        // The headless frame is RGBA: the red byte is the lowest.
        return Color.FromArgb((byte)(value >> 24), (byte)value, (byte)(value >> 8), (byte)(value >> 16));
    }
}
