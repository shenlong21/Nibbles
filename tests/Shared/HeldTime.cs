namespace Nibbles.Tests;

/// <summary>A clock with timers that a test holds: time passes only as the test says, and a timer whose time has come
/// runs there and then, on the test's thread.</summary>
internal sealed class HeldTime : TimeProvider
{
    private readonly Lock gate = new();
    private readonly List<Held> timers = [];
    private long now = 1;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Read(ref now);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Held timer = new(this, callback, state);
        timer.Change(dueTime, period);
        lock (gate)
        {
            timers.Add(timer);
        }
        return timer;
    }

    public void Pass(TimeSpan time)
    {
        Held[] due;
        lock (gate)
        {
            Interlocked.Add(ref now, time.Ticks);
            due = [.. timers.Where(timer => timer.Due <= now)];
            foreach (Held timer in due)
            {
                timer.Next();
            }
        }
        foreach (Held timer in due)
        {
            timer.Run();
        }
    }

    private sealed class Held(HeldTime clock, TimerCallback callback, object? state) : ITimer
    {
        private TimeSpan period;

        public long Due { get; private set; } = long.MaxValue;

        public bool Change(TimeSpan dueTime, TimeSpan every)
        {
            lock (clock.gate)
            {
                period = every;
                Due = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : clock.now + dueTime.Ticks;
            }
            return true;
        }

        public void Next() => Due = period > TimeSpan.Zero ? clock.now + period.Ticks : long.MaxValue;

        public void Run() => callback(state);

        public void Dispose()
        {
            lock (clock.gate)
            {
                clock.timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
