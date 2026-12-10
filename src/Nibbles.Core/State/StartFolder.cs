namespace Nibbles.Core.State;

/// <summary>Which folder a start opens.</summary>
public static class StartFolder
{
    /// <summary>"nibbles &lt;folder&gt;" opens the folder; "nibbles &lt;file&gt;" opens the file's folder; "nibbles" alone
    /// opens the folder last left while <paramref name="reopen"/> holds, else <paramref name="home"/>. A folder that is not
    /// there gives way to the current folder (or <paramref name="home"/> where the last folder is not reopened).</summary>
    public static string Choose(string? given, bool isFile, string? lastFolder, bool reopen, string home)
    {
        string fallback = reopen ? Environment.CurrentDirectory : home;
        string folder = isFile ? Path.GetDirectoryName(given)!
            : given ?? (reopen && Directory.Exists(lastFolder) ? lastFolder! : fallback);
        return Directory.Exists(folder) ? folder : fallback;
    }

    /// <summary>Whether the folder's saved tabs come back: where it was named, or the last folder is reopened. A bare start
    /// that does not reopen opens the home folder on the Welcome page.</summary>
    public static bool RestoresTabs(string? given, bool reopen) => given is not null || reopen;
}
