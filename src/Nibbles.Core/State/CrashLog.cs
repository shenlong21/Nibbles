using System.Globalization;
using System.Text;

namespace Nibbles.Core.State;

/// <summary>The errors nothing expected, in <c>crash.log</c> in the data folder: one entry for each, with the time, what
/// the build is, where it was caught and the exception whole, so that a report can quote it. An error that ends the
/// process also leaves a mark, which the next start finds (<see cref="TakeUnexpectedEnd"/>) to say so. Writing here never
/// throws: a log that fails must not be a second fault. The file is kept to a size: past it, the older entries move to
/// <c>crash.old.log</c>, which the next move replaces.</summary>
public static class CrashLog
{
    public const string FileName = "crash.log";
    private const string OldFileName = "crash.old.log";
    private const string MarkName = "crash.pending";
    private const long Limit = 256 * 1024;

    private static readonly Lock Writing = new();

    public static string Path => DataFolder.Of(FileName);

    /// <summary>The log's own folder, unless a test gives another.</summary>
    private static string In(string? folder) => folder ?? DataFolder.Root;

    /// <param name="build">What the build is, as a person reporting it would say (version, system).</param>
    /// <param name="source">Where the error was caught.</param>
    /// <param name="error">The error.</param>
    /// <param name="endsProcess">Whether the process ends with it.</param>
    /// <param name="folder">Where the log is kept; the data folder by default.</param>
    public static void Write(string build, string source, Exception error, bool endsProcess, string? folder = null)
    {
        try
        {
            StringBuilder entry = new();
            entry.Append(CultureInfo.InvariantCulture, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {build}\n");
            entry.Append(CultureInfo.InvariantCulture, $"Caught by: {source}{(endsProcess ? " (the process ended)" : string.Empty)}\n");
            entry.Append(error).Append("\n\n");
            lock (Writing)
            {
                Directory.CreateDirectory(In(folder));
                string file = System.IO.Path.Combine(In(folder), FileName);
                if (File.Exists(file) && new FileInfo(file).Length > Limit)
                {
                    File.Move(file, System.IO.Path.Combine(In(folder), OldFileName), overwrite: true);
                }
                File.AppendAllText(file, entry.ToString());
                if (endsProcess)
                {
                    File.AppendAllText(System.IO.Path.Combine(In(folder), MarkName), string.Empty);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Nowhere to write it: there is nothing more to be done with it.
        }
    }

    /// <summary>Whether the last run ended by an error nothing caught; the mark is taken, so it is told once.</summary>
    public static bool TakeUnexpectedEnd(string? folder = null)
    {
        try
        {
            string mark = System.IO.Path.Combine(In(folder), MarkName);
            if (!File.Exists(mark))
            {
                return false;
            }
            File.Delete(mark);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
