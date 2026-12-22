using Nibbles.Ui;

namespace Nibbles.Tests.Window;

/// <summary>Holds the clock that slides run by, so that a test can look at the middle of one however slow the machine is.
/// Time passes only as the test says.</summary>
internal sealed class HeldClock : TimeProvider, IDisposable
{
    private long now = 1;

    public HeldClock() => Slide.Clock = this;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => now;

    public void Pass(TimeSpan time) => now += time.Ticks;

    public void Dispose() => Slide.Clock = System;
}
