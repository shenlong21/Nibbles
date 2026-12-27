using System.Text.Json;

namespace Nibbles.Core.State;

/// <summary>What a second start of Nibbles hands to the one that runs: a path to open, or nothing. It is sent as one line of
/// JSON, with the times after which the sender has given up, told by <see cref="Environment.TickCount64"/>, which every
/// process of the system reads alike.</summary>
/// <param name="path">The full path to open, or null.</param>
public sealed class StartRequest(string? path)
{
    /// <summary>The longest line taken, in bytes.</summary>
    internal const int Longest = 64 * 1024;

    private const int Version = 1;

    private long until = long.MaxValue;
    private long startingUntil = long.MaxValue;

    public string? Path { get; } = path;

    /// <summary>Whether the sender has stopped waiting, and so does something else: the request is then dropped. Asked again
    /// by the receiver at the moment it acts, as time may have passed since the request came.</summary>
    public bool TooOld => Environment.TickCount64 >= until;

    /// <summary>The request for a start's first argument, made full; null or empty asks for nothing.</summary>
    public static StartRequest For(string? argument) =>
        new(string.IsNullOrEmpty(argument) ? null : System.IO.Path.GetFullPath(argument));

    internal string ToLine(long waitsUntil, long waitsUntilIfStarting) =>
        JsonSerializer.Serialize(new Message(Version, Path, waitsUntil, waitsUntilIfStarting));

    /// <summary>The request a line holds; null where it is of another version, or its path is not full.</summary>
    internal static StartRequest? Parse(string line)
    {
        Message? message;
        try
        {
            message = JsonSerializer.Deserialize<Message>(line);
        }
        catch (JsonException)
        {
            return null;
        }
        if (message is not { Version: Version } || (message.Path is { } sent && !System.IO.Path.IsPathFullyQualified(sent)))
        {
            return null;
        }
        return new StartRequest(message.Path) { until = message.Until, startingUntil = message.StartingUntil };
    }

    /// <summary>The sender was told the receiver is still starting, and so waits longer.</summary>
    internal void Starting() => until = startingUntil;

    private sealed record Message(int Version, string? Path, long Until, long StartingUntil);
}
