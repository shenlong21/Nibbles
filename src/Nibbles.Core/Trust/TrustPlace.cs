using Nibbles.Core.Files;

namespace Nibbles.Core.Trust;

/// <summary>What is asked about for a folder, read from the disk alone: no program is started to find it. All paths are
/// real ones, with every link followed.</summary>
public sealed class TrustPlace
{
    /// <summary>The longest beginning of a ".git" file that is read for the place it names.</summary>
    private const int MostOfGitFile = 4096;

    private const string GitName = ".git";
    private const string GitFilePrefix = "gitdir:";

    private TrustPlace(string named, string folder, string? top, string? history, Predicate<string> alone)
    {
        Named = named;
        Folder = folder;
        Top = top;
        History = history;
        TopIsWide = top is not null && alone(top);
        Covers = top is null || TopIsWide ? folder : top;
        CoversBelow = !alone(Covers);
        Parent = Path.GetDirectoryName(Covers) is { } parent && !alone(parent) ? parent : null;
    }

    /// <summary>The folder by the name it was opened with, made full.</summary>
    public string Named { get; }

    /// <summary>The folder's real path.</summary>
    public string Folder { get; }

    /// <summary>The top of the repository the folder is in: the nearest folder upward with a ".git". Null where it is in
    /// none.</summary>
    public string? Top { get; }

    /// <summary>Where the repository keeps its history, when that is not under its top (a worktree, a submodule); null
    /// otherwise.</summary>
    public string? History { get; }

    /// <summary>Whether the top is a disk, the home folder or a folder that holds it, which no answer covers whole.</summary>
    public bool TopIsWide { get; }

    /// <summary>The folder an answer is about: the repository's top, or the folder itself where there is none or the top is
    /// wide.</summary>
    public string Covers { get; }

    /// <summary>Whether an answer for <see cref="Covers"/> takes in what is below it; false for a disk, the home folder and
    /// a folder that holds it, each answered for alone.</summary>
    public bool CoversBelow { get; }

    /// <summary>The folder "Trust Parent Folder" would trust; null where it is not offered.</summary>
    public string? Parent { get; }

    /// <summary>Which folders are covered only by an answer for themselves: a disk's root, the home folder and a folder that
    /// holds it. Where the home folder is not known, every folder is, as any might hold it.</summary>
    internal static Predicate<string> Alone(string home)
    {
        // Looked up once, as many folders are asked about. By its own name too: a folder that holds a link which is the
        // home folder holds the home folder.
        string[] homes = Path.IsPathFullyQualified(home) ? [Plain(Paths.Real(home)), Plain(Path.GetFullPath(home))] : [];
        return folder => homes.Length == 0
            || (Path.GetPathRoot(folder) is { } root && Paths.Same(Path.TrimEndingDirectorySeparator(root), folder))
            || homes.Any(at => Paths.Within(at, folder));
    }

    /// <summary>What is asked about for a folder; null where there is any doubt: a path that is not full, a folder that is
    /// not there, or a disk that does not let it be read.</summary>
    internal static TrustPlace? Of(string folder, string home)
    {
        if (!Path.IsPathFullyQualified(folder))
        {
            return null;
        }
        try
        {
            string named = Plain(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)));
            string real = Plain(Paths.Real(named));
            if (!Directory.Exists(real) || HasLink(real))
            {
                return null;
            }
            (string? top, string? history) = Repository(real);
            return new TrustPlace(named, real, top, history, Alone(home));
        }
        catch (Exception doubt) when (doubt is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Whether a link is left in a path that should have none: one that goes round, or that could not be
    /// read.</summary>
    private static bool HasLink(string path)
    {
        for (string? at = path; at is not null && Path.GetDirectoryName(at) is not null; at = Path.GetDirectoryName(at))
        {
            if (new DirectoryInfo(at).LinkTarget is not null)
            {
                return true;
            }
        }
        return false;
    }

    private static (string? Top, string? History) Repository(string folder)
    {
        for (string? at = folder; at is not null; at = Path.GetDirectoryName(at))
        {
            string git = Path.Combine(at, GitName);
            if (Directory.Exists(git))
            {
                return (at, null);
            }
            if (File.Exists(git) && NamedIn(git) is { } named)
            {
                string history = Plain(Paths.Real(Path.GetFullPath(named, at)));
                return (at, Paths.Within(history, at) ? null : history);
            }
        }
        return (null, null);
    }

    /// <summary>The folder a ".git" file names; null where the file names none.</summary>
    private static string? NamedIn(string file)
    {
        // Only a file with something in it is opened: a pipe or a device of that name would be waited on for ever.
        if (new FileInfo(file).Length == 0)
        {
            return null;
        }
        using StreamReader reader = new(file);
        char[] read = new char[MostOfGitFile];
        string first = new string(read, 0, reader.ReadBlock(read)).Split('\n')[0].TrimEnd('\r');
        if (!first.StartsWith(GitFilePrefix, StringComparison.Ordinal))
        {
            return null;
        }
        string named = first[GitFilePrefix.Length..].Trim();
        return named.Length > 0 ? named : null;
    }

    /// <summary>A path without Windows' long-path prefix, under which the home folder or a disk would pass for another
    /// folder.</summary>
    internal static string Plain(string path)
    {
        const string Unc = @"\\?\UNC\", Long = @"\\?\";
        if (!OperatingSystem.IsWindows())
        {
            return path;
        }
        if (path.StartsWith(Unc, StringComparison.OrdinalIgnoreCase))
        {
            return @"\\" + path[Unc.Length..];
        }
        // Only before a drive letter: a volume's own name has no other form.
        return path.StartsWith(Long, StringComparison.Ordinal) && path.Length > Long.Length + 1 && path[Long.Length + 1] == ':'
            ? path[Long.Length..]
            : path;
    }
}
