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
        return path.StartsWith(root, Comparison)
            && (path.Length == root.Length || (path.Length > root.Length && IsSeparator(path[root.Length])));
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
        return Path.TrimEndingDirectorySeparator(to) + path[root.Length..];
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
