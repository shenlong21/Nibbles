using Nibbles.Core.Files;

namespace Nibbles.Core.State;

/// <summary>What a start opens.</summary>
/// <param name="Folder">The folder; null for a window with none.</param>
/// <param name="File">The file to open in it.</param>
/// <param name="NotOpened">The path, the one named or the last folder, that could not be opened.</param>
/// <param name="Found">What was found at <paramref name="NotOpened"/>: nothing to open, or no answer in time.</param>
public sealed record StartChoice(string? Folder = null, string? File = null, string? NotOpened = null, PathFound Found = PathFound.Missing);

/// <summary>Which folder a start opens.</summary>
public static class StartFolder
{
    /// <summary>"nibbles &lt;folder&gt;" opens the folder; "nibbles &lt;file&gt;" opens the file's folder and the file;
    /// "nibbles" alone opens the folder last left while <paramref name="reopen"/> holds, else no folder. A path that cannot
    /// be opened gives way to no folder: never to the folder Nibbles was started from, or to home.</summary>
    /// <param name="given">The path named at the start, in full; null where none was.</param>
    /// <param name="lastFolder">The folder last left.</param>
    /// <param name="reopen">"Reopen the last folder at start".</param>
    /// <param name="look">What is at a path, asked within a limit (<see cref="PathLook"/>).</param>
    public static StartChoice Choose(string? given, string? lastFolder, bool reopen, Func<string, PathFound> look)
    {
        if ((given ?? (reopen && lastFolder is { Length: > 0 } ? lastFolder : null)) is not { } path)
        {
            return new();
        }
        PathFound found = look(path);
        return found switch
        {
            PathFound.Folder => new(path),
            PathFound.File when given is not null => new(Path.GetDirectoryName(path), path),
            PathFound.NoAnswer => new(NotOpened: path, Found: found),
            // A last folder that is a file by now is not there as a folder.
            _ => new(NotOpened: path),
        };
    }
}
