namespace Nibbles.Core.Programs;

/// <summary>Why Nibbles ended a program before it ended itself.</summary>
public enum ChildEnd
{
    /// <summary>It was asked to stop.</summary>
    Cancelled,

    /// <summary>It passed <see cref="ChildLimit.Whole"/>.</summary>
    TookTooLong,

    /// <summary>It passed <see cref="ChildLimit.Silent"/>.</summary>
    SaidNothing,
}

/// <summary>A program, and all it started, was ended by Nibbles: its limit passed or it was cancelled.</summary>
public sealed class ChildEndedException : Exception
{
    internal ChildEndedException(string program, ChildEnd why, TimeSpan? limit)
        : base(Words(Path.GetFileName(program), why, limit))
    {
        Why = why;
        Limit = limit;
    }

    public ChildEnd Why { get; }

    /// <summary>The limit's time; null where it had none.</summary>
    public TimeSpan? Limit { get; }

    private static string Words(string program, ChildEnd why, TimeSpan? limit) => why switch
    {
        ChildEnd.TookTooLong => $"{program} was ended: it did not finish within {limit}.",
        ChildEnd.SaidNothing => $"{program} was ended: it said nothing for {limit}.",
        _ => $"{program} was stopped.",
    };
}
