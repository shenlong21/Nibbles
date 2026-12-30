using Nibbles.Core.Files;

namespace Nibbles.Core.Programs;

/// <summary>The one lookup of a program on the PATH. It gives a full path, and looks only in the PATH's own absolute
/// folders: never in the folder that is open or the one Nibbles runs in, which hold whatever a project put there.</summary>
public static class ProgramPaths
{
    /// <summary>A program by its bare name, with Windows' ".exe" added where the name lacks it; null if it is not found.
    /// <paramref name="folder"/> is the open one, which is skipped; null, said outright, where none can be.
    /// <paramref name="path"/> stands for the PATH.</summary>
    public static string? Find(string name, string? folder, string? path = null) =>
        Look(OperatingSystem.IsWindows() && !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name + ".exe" : name, folder, path);

    /// <summary>A batch file (".cmd") by its name, as <see cref="Find"/> looks; null if it is not found.</summary>
    public static string? Batch(string name, string? folder, string? path = null) => Look(name + ".cmd", folder, path);

    /// <summary>The PATH's folders that may be looked in: each absolute, and none of them <paramref name="folders"/> or the
    /// current one.</summary>
    internal static IEnumerable<string> Folders(string? path, params IEnumerable<string?> folders)
    {
        string[] skipped = [.. folders.Append(Current(Directory.GetCurrentDirectory)).Where(folder => !string.IsNullOrEmpty(folder)).Select(folder => Plain(folder!))];
        return (path ?? Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Trim('"'))
            .Where(entry => Path.IsPathFullyQualified(entry) && !skipped.Contains(Plain(entry), Paths.Comparer));
    }

    /// <summary>The folder Nibbles runs in; null where it has been deleted since, which Linux allows and then throws for:
    /// nothing can be found in a folder that is gone.</summary>
    internal static string? Current(Func<string> ask)
    {
        try
        {
            return ask();
        }
        catch (Exception gone) when (gone is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static string? Look(string file, string? folder, string? path) =>
        Path.GetFileName(file) != file
            ? null
            : Folders(path, folder).Select(entry => Path.Combine(entry, file)).FirstOrDefault(File.Exists);

    private static string Plain(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
