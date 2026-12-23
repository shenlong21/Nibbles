using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Nibbles.Core.Features;

namespace Nibbles.Ui;

/// <summary>A number taken from where it is to where it should be, a frame at a time and slowing as it comes: the one way
/// anything in the window moves. It belongs to a feature, and while that is off a run lands at once, by the same callback that
/// ends a slide, so whoever uses one asks nothing itself and has one end state to get right.</summary>
/// <param name="feature">The animation this is (<see cref="AppFeatures"/>).</param>
/// <param name="moved">Takes the number at each step, the first included.</param>
/// <param name="landed">Puts the end state in place, whatever the slide was doing.</param>
public sealed class Slide(Feature feature, Action<double> moved, Action landed)
{
    /// <summary>The least part of the time a run takes, however little of the way is left.</summary>
    private const double ShortestShare = 0.25;

    /// <summary>The part of the way under which nothing would be seen to move.</summary>
    private const double Unseen = 0.002;

    private static readonly CubicEaseOut Easing = new();

    private TopLevel? host;
    private TopLevel? asked;
    private double from;
    private TimeSpan time;
    private long started;

    /// <summary>What the time is read from, for a test to hold.</summary>
    internal static TimeProvider Clock { get; set; } = TimeProvider.System;

    /// <summary>How long an animation takes, for a part that draws its own (the editor's folds): no time at all while its
    /// feature is off.</summary>
    public static TimeSpan TimeOf(Feature feature) => feature.IsOn ? Timing.Slide : TimeSpan.Zero;

    public bool Running { get; private set; }

    /// <summary>Where it is going, which may change on the way.</summary>
    public double To { get; set; }

    /// <summary>Goes from one number to another; a run already under way gives up its own.</summary>
    /// <param name="on">The window whose frames it moves by; with none it lands at once.</param>
    /// <param name="start">The number it starts from.</param>
    /// <param name="end">The number it goes to.</param>
    /// <param name="whole">The whole way, of which a part takes a part of the time.</param>
    public void Run(TopLevel? on, double start, double end, double whole)
    {
        To = end;
        double share = whole > 0 ? Math.Abs(end - start) / whole : 0;
        TimeSpan full = TimeOf(feature);
        if (on is null || full == TimeSpan.Zero || share < Unseen)
        {
            Land();
            return;
        }
        host = on;
        from = start;
        time = full * Math.Clamp(share, ShortestShare, 1);
        started = Clock.GetTimestamp();
        Running = true;
        moved(start);
        AskForFrame();
    }

    /// <summary>Ends it where it was going, now.</summary>
    public void Land()
    {
        Running = false;
        host = null;
        landed();
    }

    private void AskForFrame()
    {
        // A window that was closed never answers, so what is kept is which window was asked, not that one was.
        if (Running && host is not null && asked != host)
        {
            asked = host;
            host.RequestAnimationFrame(Step);
        }
    }

    private void Step(TimeSpan frame)
    {
        asked = null;
        if (!Running)
        {
            return;
        }
        double part = feature.IsOn ? Clock.GetElapsedTime(started) / time : 1;
        if (part >= 1)
        {
            Land();
            return;
        }
        moved(from + ((To - from) * Easing.Ease(part)));
        AskForFrame();
    }
}
