namespace Nibbles.Core.Files;

/// <summary>Files of one name told apart: for each file that shares its name with another of the list, the shortest end of
/// its folder (relative to the opened folder, written with "/") that no other file of that name has.</summary>
public static class NamesApart
{
    /// <summary>The folder to say after each path whose name another path of the list has; a path whose name is its own is
    /// not in the answer. A file directly in <paramref name="folder"/> is told by the folder's own name. With no folder, each is
    /// told by the end of its whole path.</summary>
    public static IReadOnlyDictionary<string, string> Of(IEnumerable<string> paths, string? folder)
    {
        Dictionary<string, string> told = new(Paths.Comparer);
        foreach (IGrouping<string?, string> same in paths.Distinct(Paths.Comparer).GroupBy(Path.GetFileName, Paths.Comparer))
        {
            if (same.Count() < 2)
            {
                continue;
            }
            List<(string Path, string[] Parts)> shared = [.. same.Select(path => (path, Parts(path, folder)))];
            int longest = shared.Max(one => one.Parts.Length);
            int depth = 1;
            while (depth < longest && shared.Select(one => End(one.Parts, depth)).Distinct(Paths.Comparer).Count() < shared.Count)
            {
                depth++;
            }
            foreach ((string path, string[] parts) in shared)
            {
                told[path] = End(parts, depth);
            }
        }
        return told;
    }

    private static string End(string[] parts, int depth) => string.Join('/', parts.TakeLast(depth));

    /// <summary>The folders from the opened folder down to the file's (the opened folder's own name for a file in it).</summary>
    private static string[] Parts(string path, string? folder)
    {
        string directory = Path.GetDirectoryName(path) ?? string.Empty;
        string within = folder is not null && Paths.Within(directory, folder)
            ? directory[Path.TrimEndingDirectorySeparator(folder).Length..]
            : directory;
        string[] parts = within.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        // Nothing is left of a file in the opened folder, or (with no folder) in the root of the file system.
        return parts.Length > 0 ? parts
            : [folder is null ? directory : Path.GetFileName(Path.TrimEndingDirectorySeparator(folder))];
    }
}
