using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Nibbles.Ui;

/// <summary>A theme's picture, read, and how it is to be drawn.</summary>
public sealed record BackdropPicture(Bitmap Picture, ThemeBackground How);

/// <summary>The theme's background picture over one area, as Passenger's: drawn above what the area holds at the theme's
/// opacity, so text and its ground take the picture alike. Fitted to its own area, or for the frame to the window, of which
/// each piece draws its own share. It takes no pointer and draws nothing without a picture.</summary>
public sealed class ThemeBackdrop : Control
{
    private static readonly StyledProperty<object?> ShownProperty = AvaloniaProperty.Register<ThemeBackdrop, object?>("Shown");

    private Rect window;

    static ThemeBackdrop() => AffectsRender<ThemeBackdrop>(ShownProperty);

    public ThemeBackdrop()
    {
        IsHitTestVisible = false;
        Focusable = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        Bind(ShownProperty, this.GetResourceObservable(ResourceKeys.Backdrop));
        EffectiveViewportChanged += OnViewport;
    }

    public ThemeBackdrop(BackdropPlaces place) : this() => Place = place;

    /// <summary>Where it lies, which says whether the theme's picture is drawn on it.</summary>
    public BackdropPlaces Place { get; set; }

    /// <summary>The picture it draws, or none where the theme has none for its place.</summary>
    public BackdropPicture? Drawn => GetValue(ShownProperty) is BackdropPicture shown && (shown.How.Places & Place) != 0 ? shown : null;

    /// <summary>The window's area in this one's own coordinates, which moves as the frame's parts move in it.</summary>
    private void OnViewport(object? sender, EffectiveViewportChangedEventArgs e)
    {
        if (e.EffectiveViewport != window)
        {
            window = e.EffectiveViewport;
            if (Place == BackdropPlaces.Frame)
            {
                InvalidateVisual();
            }
        }
    }

    public override void Render(DrawingContext context)
    {
        if (Drawn is not { } shown || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }
        Rect own = new(Bounds.Size);
        Rect area = Place == BackdropPlaces.Frame && window.Width > 0 ? window : own;
        ThemeBackground how = shown.How;
        Size size = shown.Picture.Size;
        double scale = how.Fit switch
        {
            BackdropFit.Cover => Math.Max(area.Width / size.Width, area.Height / size.Height),
            BackdropFit.Contain => Math.Min(area.Width / size.Width, area.Height / size.Height),
            _ => 1,
        };
        Size drawn = size * scale;
        Rect placed = new(area.X + ((area.Width - drawn.Width) * how.AlignX), area.Y + ((area.Height - drawn.Height) * how.AlignY), drawn.Width, drawn.Height);
        using (context.PushClip(own))
        using (context.PushOpacity(how.Opacity))
        {
            if (how.Fit == BackdropFit.Tile)
            {
                ImageBrush tiles = new(shown.Picture)
                {
                    TileMode = TileMode.Tile,
                    Stretch = Stretch.None,
                    AlignmentX = AlignmentX.Left,
                    AlignmentY = AlignmentY.Top,
                    DestinationRect = new RelativeRect(placed, RelativeUnit.Absolute),
                };
                context.FillRectangle(tiles, area);
            }
            else
            {
                context.DrawImage(shown.Picture, new Rect(size), placed);
            }
        }
    }
}
