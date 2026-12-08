namespace Nibbles.Core.Files;

/// <summary>Copying and moving files and folders about a folder, as the Explorer's Paste does: nothing already there is ever
/// written over.</summary>
public static class FileCopies
{
    /// <summary>Where <paramref name="from"/> would go in <paramref name="folder"/>: by its own name, or, where that is taken,
    /// "name - copy", "name - copy 2" and so on.</summary>
    public static string FreeName(string folder, string from)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(from));
        string path = Path.Combine(folder, name);
        if (!Path.Exists(path))
        {
            return path;
        }
        // A name that is all extension (.gitignore) keeps its dot at the front.
        string stem = Directory.Exists(from) ? name : Path.GetFileNameWithoutExtension(name) is { Length: > 0 } part ? part : name;
        string extension = name[stem.Length..];
        for (int number = 1; ; number++)
        {
            path = Path.Combine(folder, stem + (number == 1 ? " - copy" : $" - copy {number}") + extension);
            if (!Path.Exists(path))
            {
                return path;
            }
        }
    }

    /// <summary>Whether <paramref name="folder"/> is <paramref name="of"/> or inside it, where it cannot be copied or
    /// moved to.</summary>
    public static bool Inside(string folder, string of) =>
        Paths.Same(folder, of) || folder.StartsWith(of + Path.DirectorySeparatorChar, Paths.Comparison);

    /// <summary>Copies a file, or a folder and all it holds, to a path where nothing is. A link to a folder is not
    /// followed: it could lead back to the folder being copied.</summary>
    public static void Copy(string from, string to)
    {
        if (!Directory.Exists(from))
        {
            File.Copy(from, to);
            return;
        }
        if (Inside(to, from))
        {
            throw new IOException("A folder cannot be copied into itself.");
        }
        Directory.CreateDirectory(to);
        foreach (FileSystemInfo entry in new DirectoryInfo(from).EnumerateFileSystemInfos())
        {
            if (entry is DirectoryInfo { LinkTarget: not null })
            {
                continue;
            }
            Copy(entry.FullName, Path.Combine(to, entry.Name));
        }
    }
}
