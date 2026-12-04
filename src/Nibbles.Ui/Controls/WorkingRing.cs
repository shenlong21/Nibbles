using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace Nibbles.Ui;

/// <summary>A small turning ring in the accent's colour, beside words that say something is being worked on ("Searching…"),
/// as Passenger's WorkingRing: it turns only while it shows.</summary>
public sealed class WorkingRing : Arc
{
    /// <summary>A whole turn, in degrees.</summary>
    private const double Turn = 360;

    /// <summary>How much of the ring is drawn: three quarters, so its turning shows.</summary>
    private const double Drawn = Turn * 3 / 4;

    private static readonly Animation Turning = new()
    {
        Duration = Timing.Turn,
        IterationCount = IterationCount.Infinite,
        Children =
        {
            new KeyFrame { Cue = new Cue(0d), Setters = { new Setter(RotateTransform.AngleProperty, 0d) } },
            new KeyFrame { Cue = new Cue(1d), Setters = { new Setter(RotateTransform.AngleProperty, Turn) } },
        },
    };

    private CancellationTokenSource? turning;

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
        Spin(IsVisible);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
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
        turning?.Cancel();
        turning = null;
        if (on)
        {
            turning = new CancellationTokenSource();
            _ = Turning.RunAsync(this, turning.Token);
        }
    }
}
