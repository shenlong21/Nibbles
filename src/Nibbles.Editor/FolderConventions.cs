using Nibbles.Core.Files;
using Nibbles.Core.Preferences;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>What the open folder's .editorconfig files set over the keys a setting's row names
/// (<see cref="EditorConfigOver"/>), as Passenger's Settings says it: each key a section sets, a line each ("./.editorconfig
/// sets trim_trailing_whitespace = true for *"), at most <see cref="Most"/>, the last saying how many more.</summary>
public static class FolderConventions
{
    /// <summary>The most lines said of a row.</summary>
    public const int Most = 4;

    /// <summary>Reads the .editorconfig files in <paramref name="folder"/> and below it, and those above it, off the calling
    /// thread, and says what they set over each of <paramref name="overs"/>. <paramref name="andMore"/> words the last line
    /// where there are more than <see cref="Most"/> (given the number left out), for the words are the caller's.</summary>
    public static Task<IReadOnlyDictionary<EditorConfigOver, IReadOnlyList<string>>> ReadAsync(
        string folder, IEnumerable<EditorConfigOver> overs, Func<int, string> andMore, CancellationToken cancel = default)
    {
        EditorConfigOver[] asked = [.. overs];
        return Task.Run(() => Read(folder, asked, andMore, cancel), cancel);
    }

    private static IReadOnlyDictionary<EditorConfigOver, IReadOnlyList<string>> Read(string folder, EditorConfigOver[] overs, Func<int, string> andMore, CancellationToken cancel)
    {
        Dictionary<EditorConfigOver, IReadOnlyList<string>> said = [];
        if (!Directory.Exists(folder))
        {
            return said;
        }
        string[] configs = [.. Workspace.Find(folder, EditorConfig.FileName, cancel).Where(f => Path.GetFileName(f) == EditorConfig.FileName)];
        EditorConfigFolder read = EditorConfigFolder.Read(folder, configs);
        foreach (EditorConfigOver over in overs)
        {
            List<string> lines = [.. read.Keys
                .Where(k => over.Keys.Contains(k.Key, StringComparer.OrdinalIgnoreCase))
                .Select(k => k.Said(folder))];
            said[over] = Shortly(lines, andMore);
        }
        return said;
    }

    private static IReadOnlyList<string> Shortly(List<string> lines, Func<int, string> andMore) => lines.Count <= Most
        ? lines
        : [.. lines.Take(Most - 1), andMore(lines.Count - (Most - 1))];
}
