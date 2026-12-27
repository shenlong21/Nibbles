using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Nibbles.Core.Files;

namespace Nibbles.Core.State;

/// <summary>Why a start that found another Nibbles running could not hand over to it, and so runs apart from it.</summary>
public enum ApartReason
{
    /// <summary>It did not answer in time.</summary>
    NoAnswer,

    /// <summary>The system refused to let it be reached: one of the two runs as administrator and the other does not.</summary>
    Refused,

    /// <summary>It runs in another session of this person's (remote desktop), where it cannot come to the front.</summary>
    OtherSession,

    /// <summary>The data folder cannot be written.</summary>
    CannotWrite,
}

public enum StartKind
{
    /// <summary>This is the Nibbles that runs.</summary>
    TheOne,

    /// <summary>The one that runs has taken the request: this start ends.</summary>
    HandedOver,

    /// <summary>Another runs, or may: this one keeps nothing.</summary>
    Apart,
}

/// <summary>How a start came out.</summary>
/// <param name="Kind">What this start is.</param>
/// <param name="Run">For <see cref="StartKind.TheOne"/>: what holds its place, to be disposed as it ends.</param>
/// <param name="Apart">For <see cref="StartKind.Apart"/>: why.</param>
public sealed record StartOutcome(StartKind Kind, OneRun? Run = null, ApartReason? Apart = null);

/// <summary>The limits of a hand-over.</summary>
public sealed record OneRunOptions
{
    /// <summary>How long a start waits for the one that runs.</summary>
    public TimeSpan Limit { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How long it waits where the one that runs says it is still starting.</summary>
    public TimeSpan StartingLimit { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>Lets the process of this id bring a window to the front, as only the process just started may on Windows.
    /// Null for the system's own call.</summary>
    public Action<int>? AllowForeground { get; init; }
}

/// <summary>One Nibbles for a data folder. The first to hold <c>running.lock</c> is the one: it listens on a pipe only this
/// user can open and names it in <c>running.json</c>. A later start sends its <see cref="StartRequest"/> there.</summary>
public sealed partial class OneRun : IDisposable
{
    private const string LockName = "running.lock";
    private const string FoundName = "running.json";
    private const string Running = "running";
    private const string Starting = "starting";
    private const string Taken = "taken";
    private const string No = "no";
    private const int ConnectMost = 250;
    private const int Pause = 30;

    // The sender waits this much past the time it says it gives up, so that whatever it has stopped waiting for is old to the
    // receiver: the two never both act on it.
    private const long Grace = 100;

    // A Unix socket's path has room for about a hundred bytes.
    private const int LongestSocket = 100;

    private readonly string folder;
    private readonly FileStream held;
    private readonly OneRunOptions options;
    private readonly CancellationTokenSource ending = new();
    private readonly TaskCompletionSource<Func<StartRequest, Task<bool>>> receiver = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<Task> answering = [];
    private readonly Task listening = Task.CompletedTask;
    private bool ended;

    private OneRun(string folder, FileStream held, OneRunOptions options)
    {
        this.folder = folder;
        this.held = held;
        this.options = options;
        // What an earlier run left names a pipe nobody listens on.
        Forget();
        try
        {
            string pipe = NewPipeName();
            NamedPipeServerStream server = Listen(pipe);
            listening = ListenAsync(pipe, server);
            AtomicFile.Write(Path.Combine(folder, FoundName), JsonSerializer.Serialize(new Found(pipe, Environment.ProcessId, Session())));
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or PlatformNotSupportedException)
        {
            // It is still the one; a later start finds no way to it and runs apart.
        }
    }

    /// <summary>Becomes the one for a data folder, or hands the path to the one that is. Nothing here needs the UI thread; a
    /// caller that must stay on its own thread waits for the task.</summary>
    /// <param name="folder">The data folder.</param>
    /// <param name="path">What to open, as given; null for nothing.</param>
    /// <param name="options">The limits.</param>
    /// <param name="cancel">Gives up.</param>
    public static async Task<StartOutcome> StartAsync(string folder, string? path, OneRunOptions? options = null, CancellationToken cancel = default)
    {
        options ??= new();
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return Apart(ApartReason.CannotWrite);
        }
        long began = Environment.TickCount64;
        long until = began + (long)options.Limit.TotalMilliseconds;
        long startingUntil = began + (long)options.StartingLimit.TotalMilliseconds;
        string message = StartRequest.For(path).ToLine(until, startingUntil);
        Attempt attempt = new() { Deadline = until };
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            try
            {
                FileStream held = new(Path.Combine(folder, LockName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                return new StartOutcome(StartKind.TheOne, new OneRun(folder, held, options));
            }
            catch (IOException busy) when (HeldByAnother(busy))
            {
                // Another is the one, or has just been.
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                return Apart(ApartReason.CannotWrite);
            }
            if (Find(folder) is { } other)
            {
                if (OperatingSystem.IsWindows() && other.Session != Session())
                {
                    return Apart(ApartReason.OtherSession);
                }
                if (await SendAsync(other, message, attempt, startingUntil, options, cancel) is { } outcome)
                {
                    return outcome;
                }
            }
            if (Environment.TickCount64 >= attempt.Deadline)
            {
                return Apart(ApartReason.NoAnswer);
            }
            await Task.Delay(Pause, cancel);
        }
    }

    /// <summary>Takes the requests of later starts, those that came while this one was starting among them. Called once. The
    /// receiver is called away from the UI thread and answers whether it took the request: false as it ends, so that the
    /// sender becomes the next one.</summary>
    public void Receive(Func<StartRequest, Task<bool>> take) => receiver.SetResult(take);

    public void Dispose()
    {
        if (ended)
        {
            return;
        }
        ended = true;
        ending.Cancel();
        Forget();
        held.Dispose();
    }

    private static StartOutcome Apart(ApartReason why) => new(StartKind.Apart, Apart: why);

    private static int Session()
    {
        if (!OperatingSystem.IsWindows())
        {
            return 0;
        }
        using Process own = Process.GetCurrentProcess();
        return own.SessionId;
    }

    /// <summary>A sharing violation, as each system numbers it (Windows, Linux's and macOS's EWOULDBLOCK).</summary>
    private static bool HeldByAnother(IOException busy) => OperatingSystem.IsWindows()
        ? (busy.HResult & 0xFFFF) is 32 or 33
        : busy.HResult == (OperatingSystem.IsMacOS() ? 35 : 11);

    private static string NewPipeName()
    {
        string name = $"nibbles-{Guid.NewGuid():N}";
        if (OperatingSystem.IsWindows())
        {
            return name;
        }
        // A full path, so that a start with another TMPDIR finds it all the same.
        string path = Path.GetFullPath(Path.Combine(Path.GetTempPath(), name));
        return Encoding.UTF8.GetByteCount(path) <= LongestSocket ? path : $"/tmp/{name}";
    }

    private static NamedPipeServerStream Listen(string pipe) => new(pipe, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    private static Found? Find(string folder)
    {
        try
        {
            return JsonSerializer.Deserialize<Found>(File.ReadAllText(Path.Combine(folder, FoundName))) is { Pipe.Length: > 0 } found ? found : null;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException)
        {
            // Not written yet, or gone: looked for again.
            return null;
        }
    }

    /// <summary>The outcome, where this attempt settles it; null to go round again.</summary>
    private static async Task<StartOutcome?> SendAsync(Found other, string message, Attempt attempt, long startingUntil, OneRunOptions options, CancellationToken cancel)
    {
        try
        {
            await using NamedPipeClientStream client = new(".", other.Pipe, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await client.ConnectAsync((int)Math.Clamp(attempt.Deadline - Environment.TickCount64, 1, ConnectMost), cancel);
            if (options.AllowForeground is { } allow)
            {
                allow(other.Process);
            }
            else if (OperatingSystem.IsWindows())
            {
                AllowSetForegroundWindow(other.Process);
            }
            using CancellationTokenSource waiting = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            waiting.CancelAfter(Left(attempt.Deadline));
            await WriteLineAsync(client, message, waiting.Token);
            string? state = await ReadLineAsync(client, StartRequest.Longest, waiting.Token);
            if (state == Starting)
            {
                attempt.Deadline = startingUntil;
                waiting.CancelAfter(Left(attempt.Deadline));
            }
            else if (state != Running)
            {
                return null;
            }
            return await ReadLineAsync(client, StartRequest.Longest, waiting.Token) == Taken ? new StartOutcome(StartKind.HandedOver) : null;
        }
        catch (UnauthorizedAccessException)
        {
            return Apart(ApartReason.Refused);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return Apart(ApartReason.NoAnswer);
        }
        catch (Exception gone) when (gone is IOException or TimeoutException)
        {
            return null;
        }
    }

    private static TimeSpan Left(long deadline) => TimeSpan.FromMilliseconds(Math.Max(0, deadline + Grace - Environment.TickCount64));

    private static ValueTask WriteLineAsync(Stream pipe, string line, CancellationToken cancel) =>
        pipe.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), cancel);

    /// <summary>A line without its end; null where the other side closed first or the line is longer than asked.</summary>
    private static async Task<string?> ReadLineAsync(Stream pipe, int longest, CancellationToken cancel)
    {
        using MemoryStream line = new();
        byte[] next = new byte[1];
        while (await pipe.ReadAsync(next, cancel) == 1)
        {
            if (next[0] == '\n')
            {
                return Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length);
            }
            if (line.Length == longest)
            {
                return null;
            }
            line.WriteByte(next[0]);
        }
        return null;
    }

    private async Task ListenAsync(string pipe, NamedPipeServerStream server)
    {
        try
        {
            while (!ending.IsCancellationRequested)
            {
                try
                {
                    await server.WaitForConnectionAsync(ending.Token);
                }
                catch (IOException)
                {
                    // It left before it was heard.
                    await server.DisposeAsync();
                    server = Listen(pipe);
                    continue;
                }
                NamedPipeServerStream connected = server;
                // The next one listens before this one is answered.
                server = Listen(pipe);
                answering.RemoveAll(done => done.IsCompletedSuccessfully);
                answering.Add(AnswerAsync(connected));
            }
        }
        catch (Exception failed) when (failed is OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            // Ending, or no pipe can be made: no more is heard.
        }
        finally
        {
            await server.DisposeAsync();
        }
    }

    private async Task AnswerAsync(NamedPipeServerStream pipe)
    {
        await using NamedPipeServerStream server = pipe;
        try
        {
            using CancellationTokenSource reading = CancellationTokenSource.CreateLinkedTokenSource(ending.Token);
            reading.CancelAfter(options.Limit);
            if (await ReadLineAsync(server, StartRequest.Longest, reading.Token) is not { } line || StartRequest.Parse(line) is not { } request)
            {
                return;
            }
            bool ready = receiver.Task.IsCompleted;
            if (!ready)
            {
                request.Starting();
            }
            await WriteLineAsync(server, ready ? Running : Starting, ending.Token);
            bool taken = false;
            try
            {
                Func<StartRequest, Task<bool>> take = await receiver.Task.WaitAsync(ending.Token);
                taken = !request.TooOld && await take(request);
            }
            catch (OperationCanceledException)
            {
                // Ended before it could be taken.
            }
            await WriteLineAsync(server, taken ? Taken : No, CancellationToken.None);
            // Until the sender has read it and closed.
            using CancellationTokenSource closing = new(options.Limit);
            await ReadLineAsync(server, 0, closing.Token);
        }
        catch (Exception gone) when (gone is IOException or OperationCanceledException)
        {
            // The sender went away.
        }
    }

    private void Forget()
    {
        try
        {
            File.Delete(Path.Combine(folder, FoundName));
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            // Being read; it is written over, or names a pipe nobody listens on.
        }
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(int process);

    /// <summary>What <c>running.json</c> holds.</summary>
    private sealed record Found(string Pipe, int Process, int Session);

    private sealed class Attempt
    {
        public long Deadline { get; set; }
    }
}
