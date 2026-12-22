using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Nibbles.Core.Features;

namespace Nibbles.Ui;

/// <summary>A small turning ring in the accent's colour, beside words that say something is being worked on ("Searching…"),
/// as Passenger's WorkingRing: it turns only while it shows, and stands still while the animations are off.</summary>
public sealed class WorkingRing : Arc
{
    /// <summary>A whole turn, in degrees.</summary>
    private const double Turn = 360;

    /// <summary>How much of the ring is drawn: three quarters, so its turning shows.</summary>
    private const double Drawn = Turn * 3 / 4;

    /// <summary>The turning, as a style of the ring's own: a looping animation is run by a style, and ends as the style leaves
    /// (Avalonia refuses <c>RunAsync</c> on one, which waits for an end it has not).</summary>
    private static Style Turning() => new(selector => selector.OfType<WorkingRing>())
    {
        Animations = { Turn360 },
    };

    private static readonly Animation Turn360 = new()
    {
        Duration = Timing.Turn,
        IterationCount = IterationCount.Infinite,
        Children =
        {
            new KeyFrame { Cue = new Cue(0d), Setters = { new Setter(RotateTransform.AngleProperty, 0d) } },
            new KeyFrame { Cue = new Cue(1d), Setters = { new Setter(RotateTransform.AngleProperty, Turn) } },
        },
    };

    private Style? turning;

    public WorkingRing()
    {
        Width = Sizes.IconSmall;
        Height = Sizes.IconSmall;
        StrokeThickness = Hairlines.Thick;
        StrokeLineCap = PenLineCap.Round;
        SweepAngle = Drawn;
        VerticalAlignment = VerticalAlignment.Center;
        RenderTransform = new RotateTransform();
        this[!StrokeProperty] = this.GetResourceObservable(BrushKeys.Accent).ToBinding();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AppFeatures.Animations.Changed += FollowFeature;
        Spin(IsVisible);
    }

    private void FollowFeature() => Spin(IsVisible);

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        AppFeatures.Animations.Changed -= FollowFeature;
        Spin(false);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && VisualRoot is not null)
        {
            Spin(IsVisible);
        }
    }

    private void Spin(bool on)
    {
        if (turning is not null)
        {
            Styles.Remove(turning);
            turning = null;
        }
        if (on && AppFeatures.Animations.IsOn)
        {
            turning = Turning();
            Styles.Add(turning);
        }
    }
}
