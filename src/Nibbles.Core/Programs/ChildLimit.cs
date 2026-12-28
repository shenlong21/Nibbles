namespace Nibbles.Core.Programs;

/// <summary>How long a program may take before it is ended. There is no default: every caller says which.</summary>
public sealed class ChildLimit
{
    private ChildLimit(TimeSpan? time, bool ofSilence, TimeProvider? clock)
    {
        if (time is { } given)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(given, TimeSpan.Zero, nameof(time));
        }
        Time = time;
        OfSilence = ofSilence;
        Clock = clock ?? TimeProvider.System;
    }

    /// <summary>As long as it takes; only a cancel ends it.</summary>
    public static ChildLimit None { get; } = new(null, false, null);

    /// <summary>The time itself; null for none.</summary>
    public TimeSpan? Time { get; }

    /// <summary>Whether the time is counted from the last thing the program said, not from its start.</summary>
    public bool OfSilence { get; }

    /// <summary>What the time is counted by.</summary>
    public TimeProvider Clock { get; }

    /// <summary>Ended once it has run this long.</summary>
    public static ChildLimit Whole(TimeSpan time, TimeProvider? clock = null) => new(time, false, clock);

    /// <summary>Ended once it has written nothing, on either stream, for this long.</summary>
    public static ChildLimit Silent(TimeSpan time, TimeProvider? clock = null) => new(time, true, clock);
}
