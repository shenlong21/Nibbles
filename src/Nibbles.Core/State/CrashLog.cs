using System.ComponentModel;
using System.Globalization;
using System.Net.Sockets;
using System.Reflection;
using System.Text;

namespace Nibbles.Core.State;

/// <summary>The errors nothing expected, in <c>crash.log</c> in the data folder: one entry for each, with the time, what
/// the build is, where it was caught and the exception with every one inside it, so that a report can quote it. No secret
/// Nibbles was given is written (<see cref="KnownSecrets"/>): the words are masked, the types and stack lines never. An
/// error that ends the
/// process also leaves a mark, which the next start finds (<see cref="TakeUnexpectedEnd"/>) to say so. Writing here never
/// throws: a log that fails must not be a second fault. The file is kept to a size: past it, the older entries move to
/// <c>crash.old.log</c>, which the next move replaces.</summary>
public static class CrashLog
{
    public const string FileName = "crash.log";
    private const string OldFileName = "crash.old.log";
    private const string MarkName = "crash.pending";
    private const long Limit = 256 * 1024;

    /// <summary>The most errors of one entry written, an aggregate's and theirs: past it they are only counted.</summary>
    private const int MostErrors = 100;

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
            Describe(entry, error);
            entry.Append('\n');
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
        catch (Exception)
        {
            // Nowhere to write it, or it could not be told: a boundary, past which there is nothing more to be done.
        }
    }

    /// <summary>The error and those inside it, by their parts, each outer one before its inner ones.</summary>
    private static void Describe(StringBuilder entry, Exception error)
    {
        KnownSecrets.Masker masker = new();
        Stack<Exception> next = new([error]);
        for (int written = 0; next.TryPop(out Exception? one); written++)
        {
            if (written == MostErrors)
            {
                entry.Append("(more errors left out)\n");
                return;
            }
            entry.Append(written > 0 ? " ---> " : string.Empty).Append(one.GetType().ToString())
                .Append(CultureInfo.InvariantCulture, $" ({Code(one)}): ")
                .Append(masker.Mask(Read(() => one.Message))).Append('\n');
            if (one is FileNotFoundException or FileLoadException or BadImageFormatException
                && Read(() => (one as FileNotFoundException)?.FileName ?? (one as FileLoadException)?.FileName ?? (one as BadImageFormatException)?.FileName) is { Length: > 0 } name)
            {
                entry.Append("File name: ").Append(masker.Mask(name)).Append('\n');
            }
            if (Read(() => one.StackTrace) is { Length: > 0 } place)
            {
                entry.Append(place).Append('\n');
            }
            IEnumerable<Exception?> inner = one switch
            {
                AggregateException many => many.InnerExceptions,
                ReflectionTypeLoadException load => load.LoaderExceptions,
                _ => [one.InnerException],
            };
            foreach (Exception held in inner.OfType<Exception>().Reverse())
            {
                next.Push(held);
            }
        }
    }

    private static string Code(Exception error) => error switch
    {
        SocketException socket => socket.SocketErrorCode.ToString(),
        Win32Exception system => system.NativeErrorCode.ToString(CultureInfo.InvariantCulture),
        _ => string.Create(CultureInfo.InvariantCulture, $"0x{error.HResult:X8}"),
    };

    /// <summary>A part of an error, which is the error's own code and may fail like any other.</summary>
    private static string? Read(Func<string?> part)
    {
        try
        {
            return part();
        }
        catch (Exception failed)
        {
            return $"(could not be read: {failed.GetType().Name})";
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
