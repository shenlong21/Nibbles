using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Nibbles.Core.Programs;

/// <summary>What a program that ran to its end gave.</summary>
public sealed record ChildResult(int ExitCode, string Output, string Errors);

/// <summary>
/// Where Nibbles starts programs, each by its full path (<see cref="ProgramPaths"/>), with no shell and no window, UTF-8
/// streams and a PATH of the folders <see cref="ProgramPaths"/> would look in: what the program starts in turn is not looked for
/// in the open folder either, which every caller names (null where there is none). One run or started here ends with Nibbles,
/// however Nibbles ends; one started apart does not.
/// </summary>
public static class ChildProcesses
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>How long output held open by something a program left behind is waited for, once the program has ended. What the
    /// program itself wrote is waited for until it is read.</summary>
    private static readonly TimeSpan Left = TimeSpan.FromSeconds(2);

    /// <summary>Runs a program to its end. <paramref name="input"/> is written to it as the output is read, and then its
    /// input is closed. <paramref name="said"/> hears each line of its errors as it comes, ended by a line feed or a
    /// carriage return, on the thread that reads them. <paramref name="start"/> is filled in here. With <paramref name="letGo"/>, what the
    /// program leaves behind once it has ended by itself is not Nibbles' to end: a browser that Git's sign-in opened, with the
    /// person's tabs in it.</summary>
    /// <exception cref="ArgumentException">The program is not a full path.</exception>
    /// <exception cref="Win32Exception">It did not start.</exception>
    /// <exception cref="ChildEndedException">The limit passed, or it was cancelled; it and all it started have been ended. Or it
    /// had ended by itself, and what it said could not be read to its end in time.</exception>
    public static async Task<ChildResult> RunAsync(ProcessStartInfo start, string? openFolder, ChildLimit limit, string? input = null,
        Action<string>? said = null, bool letGo = false, CancellationToken cancel = default)
    {
        Redirect(start, openFolder);
        string program = start.FileName;
        if (cancel.IsCancellationRequested)
        {
            throw new ChildEndedException(program, ChildEnd.Cancelled, limit.Time);
        }

        Lock gate = new();
        bool over = false;
        StringBuilder output = new();
        StringBuilder errors = new();
        StringBuilder line = new();
        // The first to set it says why: the limit and a cancel may come together.
        TaskCompletionSource<ChildEnd> ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ProcessFamily family = ProcessFamily.Start(start, out Process process);
        using Process run = process;
        using ITimer? timer = limit.Time is { } time
            ? limit.Clock.CreateTimer(_ => ended.TrySetResult(limit.OfSilence ? ChildEnd.SaidNothing : ChildEnd.TookTooLong), null, time, Timeout.InfiniteTimeSpan)
            : null;
        using CancellationTokenRegistration stop = cancel.Register(() => ended.TrySetResult(ChildEnd.Cancelled));

        void Say()
        {
            if (line.Length > 0)
            {
                said?.Invoke(line.ToString());
                line.Clear();
            }
        }

        bool Take(ReadOnlySpan<char> read, StringBuilder into, bool lines)
        {
            lock (gate)
            {
                if (over)
                {
                    return false;
                }
                into.Append(read);
                if (limit.OfSilence)
                {
                    timer?.Change(limit.Time!.Value, Timeout.InfiniteTimeSpan);
                }
                if (lines && said is not null)
                {
                    foreach (char c in read)
                    {
                        if (c is '\r' or '\n')
                        {
                            Say();
                        }
                        else
                        {
                            line.Append(c);
                        }
                    }
                }
                return true;
            }
        }

        ProgramOutput first = new(process.StandardOutput.BaseStream, start.StandardOutputEncoding ?? Utf8);
        ProgramOutput second = new(process.StandardError.BaseStream, start.StandardErrorEncoding ?? Utf8);
        Task firstRead = first.ReadAsync(read => Take(read, output, false));
        Task secondRead = second.ReadAsync(read => Take(read, errors, true));
        Task streams = Task.WhenAll(firstRead, secondRead);
        // Taken here: a process that is let go of has none.
        Stream into = process.StandardInput.BaseStream;
        Task written = Task.Run(() => WriteAsync(into, (start.StandardInputEncoding ?? Utf8).GetBytes(input ?? string.Empty)), CancellationToken.None);
        Task exit = process.WaitForExitAsync(CancellationToken.None);
        await Task.WhenAny(exit, ended.Task).ConfigureAwait(false);
        // A program that has ended by now did its work, whatever else came at the same moment.
        bool stopped = !process.HasExited;
        if (stopped)
        {
            await family.EndAsync().ConfigureAwait(false);
        }
        await Task.WhenAny(exit, Task.Delay(Left, CancellationToken.None)).ConfigureAwait(false);
        bool givenUp = false;
        if (stopped)
        {
            // What it said is not given, so it need not be whole.
            await Task.WhenAny(streams, Task.Delay(Left, CancellationToken.None)).ConfigureAwait(false);
        }
        else
        {
            first.ProgramEnded();
            second.ProgramEnded();
            // Looks are counted, not time: one that comes late only makes the wait longer.
            bool all = false;
            int since = 0;
            for (int looks = 0; !streams.IsCompleted && !(all && looks >= ProgramOutput.Looks); looks++)
            {
                // Ended by the limit or a cancel, it gets twice as long as what is left behind takes, and is then given up: what
                // has been read may not be whole, so it is not given as the program's.
                if (ended.Task.IsCompleted && ++since > 2 * ProgramOutput.Looks)
                {
                    givenUp = true;
                    break;
                }
                await Task.WhenAny(streams, Task.Delay(Left / ProgramOutput.Looks, CancellationToken.None)).ConfigureAwait(false);
                // Both are looked at each time, as each counts its own looks.
                bool firstAll = first.Look() || firstRead.IsCompleted, secondAll = second.Look() || secondRead.IsCompleted;
                all = firstAll && secondAll;
            }
        }
        if (letGo && !stopped)
        {
            family.LetGo();
        }
        else
        {
            family.Release();
        }
        lock (gate)
        {
            over = true;
            Say();
        }
        if (stopped || givenUp)
        {
            throw new ChildEndedException(program, await ended.Task.ConfigureAwait(false), limit.Time);
        }
        foreach (Task done in (Task[])[firstRead, secondRead, written])
        {
            if (done.IsFaulted)
            {
                await done.ConfigureAwait(false);
            }
        }
        return new ChildResult(process.ExitCode, output.ToString(), errors.ToString());
    }

    /// <summary>Starts a program that stays. It ends with its <see cref="RunningChild.End"/>, or with Nibbles.</summary>
    /// <exception cref="ArgumentException">The program is not a full path.</exception>
    /// <exception cref="Win32Exception">It did not start.</exception>
    public static RunningChild Start(ProcessStartInfo start, string? openFolder)
    {
        Redirect(start, openFolder);
        ProcessFamily family = ProcessFamily.Start(start, out Process process);
        return new RunningChild(process, family);
    }

    /// <summary>Starts a program that is not Nibbles' to end (the file manager): it goes on when Nibbles has gone.</summary>
    /// <exception cref="ArgumentException">The program is not a full path.</exception>
    /// <exception cref="Win32Exception">It did not start.</exception>
    public static void StartApart(ProcessStartInfo start, string? openFolder)
    {
        Prepare(start, openFolder);
        using Process process = new() { StartInfo = start };
        process.Start();
    }

    private static void Redirect(ProcessStartInfo start, string? openFolder)
    {
        Prepare(start, openFolder);
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.StandardInputEncoding ??= Utf8;
        start.StandardOutputEncoding ??= Utf8;
        start.StandardErrorEncoding ??= Utf8;
    }

    private static void Prepare(ProcessStartInfo start, string? openFolder)
    {
        if (!Path.IsPathFullyQualified(start.FileName))
        {
            throw new ArgumentException($"A program is started by its full path, not \"{start.FileName}\".", nameof(start));
        }
        // Said here, as starting through setsid would only give an exit code.
        if (!File.Exists(start.FileName))
        {
            throw new Win32Exception(2, $"{start.FileName} was not found.");
        }
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.Environment.TryGetValue("PATH", out string? path);
        start.Environment["PATH"] = string.Join(Path.PathSeparator, ProgramPaths.Folders(path ?? string.Empty, start.WorkingDirectory, openFolder));
        if (OperatingSystem.IsWindows())
        {
            start.Environment["NoDefaultCurrentDirectoryInExePath"] = "1";
        }
    }

    private static async Task WriteAsync(Stream input, byte[] bytes)
    {
        try
        {
            await input.WriteAsync(bytes).ConfigureAwait(false);
            await input.FlushAsync().ConfigureAwait(false);
            input.Close();
        }
        catch (Exception failed) when (failed is IOException or ObjectDisposedException)
        {
            // A program may end before it has read all, or any, of what it was given.
        }
    }
}
