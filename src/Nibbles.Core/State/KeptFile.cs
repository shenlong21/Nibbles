using System.Text.Json;
using Nibbles.Core.Files;

namespace Nibbles.Core.State;

/// <summary>What was found where a <see cref="KeptFile"/> was last read.</summary>
public enum KeptState
{
    /// <summary>No file: there is nothing kept yet.</summary>
    Missing,

    /// <summary>The file was read.</summary>
    Read,

    /// <summary>The file holds no JSON of the kind asked for (or <c>null</c>). <see cref="KeptFile.SetAside"/> says where it
    /// was moved; where it was not, the file is closed to writing.</summary>
    Damaged,

    /// <summary>Another program holds the file, or the system refuses it: it is closed to writing.</summary>
    Held,
}

/// <summary>A JSON file that keeps something of the user's from one run to the next. A file that cannot be read is never
/// written over: a damaged one is first moved to <c>.bad</c>, and one that is held, refused or cannot be moved is closed to
/// writing for as long as this object lives.</summary>
/// <param name="path">The file.</param>
/// <param name="readOnly">The file is only ever read: nothing is written and a damaged file stays where it is.</param>
public sealed class KeptFile(string path, bool readOnly = false)
{
    public string Path { get; } = path;

    /// <summary>What the last read found.</summary>
    public KeptState State { get; private set; }

    /// <summary>Where the last damaged file was moved to; null where none was.</summary>
    public string? SetAside { get; private set; }

    /// <summary>Whether <see cref="Write"/> does nothing.</summary>
    public bool Closed { get; private set; } = readOnly;

    /// <summary>What the file holds; null where <see cref="State"/> says why there is nothing.</summary>
    public T? Read<T>()
        where T : class
    {
        string text;
        try
        {
            text = AtomicFile.ReadText(Path);
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            State = KeptState.Missing;
            return null;
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            State = KeptState.Held;
            Closed = true;
            return null;
        }
        try
        {
            if (JsonSerializer.Deserialize<T>(text) is { } kept)
            {
                State = KeptState.Read;
                return kept;
            }
        }
        catch (JsonException)
        {
            // Damaged, as null is.
        }
        State = KeptState.Damaged;
        MoveAside();
        return null;
    }

    /// <summary>Keeps a value, whole or not at all; false where the file is closed to writing.</summary>
    /// <exception cref="IOException">The disk refused.</exception>
    /// <exception cref="UnauthorizedAccessException">The file is read-only, or not this user's to write.</exception>
    public bool Write<T>(T value)
    {
        if (Closed)
        {
            return false;
        }
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
        AtomicFile.Write(Path, JsonSerializer.Serialize(value));
        return true;
    }

    /// <summary>Moves the damaged file out of the way, in place of an older one set aside.</summary>
    private void MoveAside()
    {
        if (Closed)
        {
            return;
        }
        try
        {
            File.Move(Path, Path + ".bad", overwrite: true);
            SetAside = Path + ".bad";
        }
        catch (Exception stuck) when (stuck is IOException or UnauthorizedAccessException)
        {
            Closed = true;
        }
    }
}
