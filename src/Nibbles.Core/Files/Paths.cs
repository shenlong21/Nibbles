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

    /// <summary>A folder's key in what is saved for it: its full path, with no separator at its end, in capitals where
    /// case is ignored.</summary>
    public static string Key(string folder)
    {
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        return IgnoreCase ? full.ToUpperInvariant() : full;
    }
}
