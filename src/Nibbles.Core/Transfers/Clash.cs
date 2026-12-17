namespace Nibbles.Core.Transfers;

/// <summary>What a name in a folder is, to a transfer.</summary>
public enum SideKind
{
    File,
    Folder,

    /// <summary>Something a transfer does not copy: a link to a folder (never followed), a link that leads nowhere. The
    /// <see cref="SideEntry.Why"/> says which.</summary>
    Skipped,
}

/// <summary>One entry on either side of a transfer. A link to a file is a <see cref="SideKind.File"/> with its target's size
/// and time: what it points to is copied.</summary>
/// <param name="Name">Its name in its folder.</param>
/// <param name="Path">Its whole path on its side.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Size">Its length, for a file.</param>
/// <param name="Modified">When it was last written.</param>
/// <param name="Why">For <see cref="SideKind.Skipped"/>: why it is not copied, in words.</param>
public sealed record SideEntry(string Name, string Path, SideKind Kind, long Size, DateTimeOffset Modified, string? Why = null);

/// <summary>A file that is there already where another is to be written: what is there and what comes.</summary>
/// <param name="Name">The file's name.</param>
/// <param name="Folder">The folder it is in, on the side written to.</param>
/// <param name="Existing">What is there.</param>
/// <param name="Incoming">What comes.</param>
public sealed record Clash(string Name, string Folder, SideEntry Existing, SideEntry Incoming);

/// <summary>What is done about a clash.</summary>
public enum ClashChoice
{
    /// <summary>The file there is replaced, by the safe swap.</summary>
    Replace,

    /// <summary>The file there stays; the one that comes is not copied.</summary>
    Skip,

    /// <summary>Nothing more is done.</summary>
    Cancel,
}

/// <summary>The person's answer to a clash.</summary>
/// <param name="Choice">What to do with this one.</param>
/// <param name="ForRest">The same for every clash that follows, without asking.</param>
public sealed record ClashAnswer(ClashChoice Choice, bool ForRest = false);

/// <summary>Asks about each clash, and remembers an answer given for the rest.</summary>
public sealed class ClashPolicy(Func<Clash, Task<ClashAnswer>> ask)
{
    private ClashChoice? rest;

    /// <summary>What to do with a clash: the answer given for the rest, or the person's answer, asked now.</summary>
    public async Task<ClashChoice> DecideAsync(Clash clash)
    {
        if (rest is { } known)
        {
            return known;
        }
        ClashAnswer answer = await ask(clash);
        if (answer.ForRest)
        {
            rest = answer.Choice;
        }
        return answer.Choice;
    }
}

/// <summary>A failure of one thing in a transfer that is not the server's: a name this computer cannot hold, a file that
/// cannot be replaced safely, a folder where a file was to go.</summary>
/// <param name="words">What is said of it.</param>
/// <param name="exists">The name was taken by a file made meanwhile: a clash that was missed, to be asked about.</param>
/// <param name="inner">What caused it.</param>
public sealed class SideFailure(string words, bool exists = false, Exception? inner = null) : Exception(words, inner)
{
    /// <summary>The name was taken meanwhile, where it was to be made new.</summary>
    public bool Exists { get; } = exists;
}
