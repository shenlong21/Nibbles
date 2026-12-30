using Nibbles.Core.State;

namespace Nibbles.Tests.Window;

/// <summary>The files a test may have left something in that must not reach the disk: all in the settings folder and the test's
/// own, and in the temp folder those written to since it began (another program's, too, so what cannot be read is passed over).</summary>
internal static class LeftFiles
{
    /// <summary>The files whose text is as it must not be.</summary>
    /// <param name="own">The test's own folder.</param>
    /// <param name="since">When the test began.</param>
    /// <param name="wrong">Whether a text is; told too whether its file is in the temp folder at large.</param>
    public static List<string> With(string own, DateTime since, Func<string, bool, bool> wrong) =>
        [.. In(DataFolder.Root, null, text => wrong(text, false)), .. In(own, null, text => wrong(text, false)), .. In(Path.GetTempPath(), since, text => wrong(text, true))];

    /// <summary>The files of one folder whose text is as it must not be: all, or those written to since a time and not huge.</summary>
    public static List<string> In(string root, DateTime? since, Func<string, bool> wrong)
    {
        List<string> found = [];
        if (!Directory.Exists(root))
        {
            return found;
        }
        EnumerationOptions all = new() { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        // The folder's listing gives the times and lengths on Windows, where asking each file of a full temp folder takes minutes.
        foreach (FileInfo file in new DirectoryInfo(root).EnumerateFiles("*", all))
        {
            try
            {
                // Nothing long is what the pipes of Linux say too, which every .NET program that starts puts in the temp
                // folder: to read one that no one writes to is to wait for ever. Windows has none there, and its listing may say
                // it of a file still being written.
                if (!OperatingSystem.IsWindows() && file.Length == 0 || since is { } start && (file.LastWriteTimeUtc < start || file.Length > 4_000_000))
                {
                    continue;
                }
                if (wrong(File.ReadAllText(file.FullName)))
                {
                    found.Add(file.FullName);
                }
            }
            catch (IOException)
            {
                // A file in use is not one of ours.
            }
            catch (UnauthorizedAccessException)
            {
                // Nor is one that may not be read.
            }
        }
        return found;
    }
}
