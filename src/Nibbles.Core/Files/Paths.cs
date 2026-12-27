namespace Nibbles.Core.Files;

/// <summary>How two paths are told the same: Windows' and macOS's file systems ignore the case of letters, Linux's do
/// not (/tmp/A and /tmp/a are two files). Every comparison of paths goes through here.</summary>
public static class Paths
{
    /// <summary>Whether the file system takes "A" and "a" for the same name.</summary>
    public static bool IgnoreCase { get; } = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

    public static StringComparison Comparison { get; } = IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public static StringComparer Comparer { get; } = IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>Whether two paths name the same file, as they are written (neither is made full).</summary>
    public static bool Same(string? one, string? other) => string.Equals(one, other, Comparison);

    /// <summary>Whether a path is the folder or lies under it, as they are written (neither is made full). A name that only
    /// begins the same (/a/bc under /a/b) is not under it.</summary>
    public static bool Within(string path, string folder)
    {
        string root = Path.TrimEndingDirectorySeparator(folder);
        // A file system's root ("/", "C:\") keeps its separator: all under it is what follows.
        return path.StartsWith(root, Comparison)
            && (path.Length == root.Length || (root.Length > 0 && IsSeparator(root[^1]))
                || (path.Length > root.Length && IsSeparator(path[root.Length])));
    }

    /// <summary>The innermost of some folders that is a path or holds it, as they are written; null where none does.</summary>
    public static string? Innermost(string path, IEnumerable<string> folders) =>
        folders.Where(folder => Within(path, folder)).MaxBy(folder => Path.TrimEndingDirectorySeparator(folder).Length);

    /// <summary>A path made full, with every link in it followed, those of the folders above it and Windows' junctions too:
    /// two names of one folder come out alike. What is not there stays as written, and a path whose links go round is
    /// only made full.</summary>
    public static string Real(string path)
    {
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        string at = Path.GetPathRoot(full)!;
        Stack<string> ahead = new();
        Push(ahead, full[at.Length..]);
        int followed = 0;
        while (ahead.TryPop(out string? part))
        {
            if (part == "..")
            {
                // From a link's target: up from where the links have led.
                at = Path.GetDirectoryName(at) ?? at;
                continue;
            }
            string next = Path.Combine(at, part);
            if (LinkOf(next) is not { } target)
            {
                at = next;
                continue;
            }
            if (++followed > MostLinks)
            {
                return full;
            }
            if (Path.IsPathRooted(target))
            {
                string whole = Path.IsPathFullyQualified(target) ? target : Path.GetFullPath(target, at);
                at = Path.GetPathRoot(whole)!;
                Push(ahead, whole[at.Length..]);
            }
            else
            {
                Push(ahead, target);
            }
        }
        return at;
    }

    /// <summary>Linux's own limit on the links one path may pass through.</summary>
    private const int MostLinks = 40;

    private static void Push(Stack<string> ahead, string path)
    {
        string[] parts = path.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        for (int i = parts.Length - 1; i >= 0; i--)
        {
            if (parts[i] != ".")
            {
                ahead.Push(parts[i]);
            }
        }
    }

    /// <summary>Where a path that is a link points; null where it is none, or cannot be told.</summary>
    private static string? LinkOf(string path)
    {
        try
        {
            return new FileInfo(path).LinkTarget;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Where a path goes when <paramref name="from"/> (a file or a folder) is moved or renamed to <paramref name="to"/>:
    /// <paramref name="to"/> for the file itself, the same place under it for a file under the folder, null for any other.</summary>
    public static string? Moved(string path, string from, string to)
    {
        if (!Within(path, from))
        {
            return null;
        }
        string root = Path.TrimEndingDirectorySeparator(from);
        string rest = path[root.Length..];
        // Under a file system's root, what is left does not begin with a separator.
        return rest.Length == 0 || IsSeparator(rest[0])
            ? Path.TrimEndingDirectorySeparator(to) + rest
            : Path.Join(to, rest);
    }

    private static bool IsSeparator(char c) => c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar;

    /// <summary>A folder's key in what is saved for it: its full path, with no separator at its end, in capitals where
    /// case is ignored.</summary>
    public static string Key(string folder)
    {
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        return IgnoreCase ? full.ToUpperInvariant() : full;
    }
}
