// Adapted from Passenger (https://github.com/Zaneris/passenger), MIT, Copyright (c) 2026 Ted L.
// See THIRD_PARTY_NOTICES.md.
using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Avalonia.Threading;
using Nibbles.Terminal.Support;
using Porta.Pty;

namespace Nibbles.Terminal;

/// <summary>A shell in a pseudo-terminal (<see cref="IPseudoTerminal"/>): the user's login shell in the folder, its
/// output read off the window's thread and fed to the <see cref="TerminalScreen"/> on it a slice at a time, keys and
/// pastes written to it off the window's thread, its size kept to the view's. Its reads and writes block, so each has a
/// thread of its own: on the thread pool, a pool every thread of which a build or a debugger holds would hold the shell
/// too.</summary>
public sealed partial class TerminalSession : IAsyncDisposable
{
    /// <summary>Output read but not yet on the screen past which reading waits, so a program writing faster than the
    /// window draws is held in its own write, as on a slow terminal, instead of its output piling up in memory.</summary>
    private const int MostHeld = 256 * 1024;

    /// <summary>How much the screen takes between looks at the clock.</summary>
    private const int PieceSize = 4096;

    /// <summary>The longest the window's thread parses output in one go before it takes keys and draws again.</summary>
    private static readonly TimeSpan Slice = TimeSpan.FromMilliseconds(10);

    private readonly ConcurrentQueue<Piece> arrived = new();
    private readonly SemaphoreSlim room = new(0);
    private readonly BlockingCollection<byte[]> outgoing = new(new ConcurrentQueue<byte[]>());
    private IPseudoTerminal? pty;

    /// <summary>The pseudo-terminal being opened: a session closed meanwhile still ends the shell it gives.</summary>
    private Task<IPseudoTerminal>? opening;

    /// <summary>The piece the screen is taking, and how much of it it has taken.</summary>
    private Piece feeding;
    private int fed;

    /// <summary>What takes the next slice of output once the window has drawn and taken its keys.</summary>
    private DispatcherTimer? next;

    /// <summary><see cref="TakeOutput"/>, made once for every post of it.</summary>
    private readonly Action take;
    private int held;
    private int posted;
    private volatile bool closed;

    /// <summary>Whether the shell's end has been told, which <see cref="ReadyAsync"/> waits for.</summary>
    private volatile bool finished;

    /// <summary>When output was last read (a <see cref="Stopwatch"/> timestamp), and whether reading has ended: what tells
    /// that the shell's last output is in once it has exited.</summary>
    private long lastRead;
    private volatile bool readEnded;

    /// <summary>The shell's end and its pseudo-terminal's close, once asked for (<see cref="End"/>).</summary>
    private Task? ending;

    /// <summary>Whether the shell's end has been told: the pseudo-terminal's watcher and the start's own look may both find it.</summary>
    private int endTold;

    /// <summary>How long output must have stopped, after the shell has exited, for its end to be told where its
    /// pseudo-terminal stays open.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(150);

    /// <summary>The longest the end is told after the shell has exited, its output still coming, where its
    /// pseudo-terminal stays open.</summary>
    private static readonly TimeSpan LastOutputLimit = TimeSpan.FromSeconds(2);

    public TerminalSession(int columns = 80, int rows = 24)
    {
        Screen = new TerminalScreen(columns, rows);
        Screen.Reply += Write;
        Screen.CommandEnded += command => CommandEnded?.Invoke(this, command.Status.GetValueOrDefault());
        take = TakeOutput;
    }

    /// <summary>What opens the pseudo-terminal; a test gives its own.</summary>
    internal Func<PtyOptions, Task<IPseudoTerminal>> Opens { get; init; } = PseudoTerminals.StartAsync;

    public TerminalScreen Screen { get; }

    /// <summary>Raised on the window's thread when output has been taken onto the screen.</summary>
    public event EventHandler? Output;

    /// <summary>Raised on the window's thread as the shell marks a command it ran as ended, with its exit status
    /// (Passenger's <c>ShellMarks</c>).</summary>
    public event EventHandler<int>? CommandEnded;

    /// <summary>Raised on the window's thread when the shell has ended and its last output is on the screen, with its exit
    /// code, which is 0 for one a signal ended on macOS and Linux.</summary>
    public event EventHandler<int>? Exited;

    public bool IsRunning { get; private set; }

    /// <summary>The shell's process id, once it runs.</summary>
    public int? ProcessId => pty?.Pid;

    /// <summary>How the program run reads a quoted word, once it is started.</summary>
    public ShellKind Shell { get; private set; }

    /// <summary>Starts a shell in a folder. <paramref name="shell"/> names a program other than the default;
    /// <paramref name="variables"/> are set over the inherited environment, an empty value taking one away.</summary>
    public async Task StartAsync(string folder, string? shell = null, IReadOnlyList<string>? arguments = null, IReadOnlyDictionary<string, string>? variables = null)
    {
        if (closed)
        {
            return;
        }
        (string app, string[] args) = shell is null ? DefaultShell() : (shell, [.. arguments ?? []]);
        Shell = ShellKinds.Of(app);
        Dictionary<string, string> environment = new(variables ?? new Dictionary<string, string>())
        {
            ["TERM"] = "xterm-256color",
            ["COLORTERM"] = "truecolor",
            ["TERM_PROGRAM"] = "Nibbles",
        };
        string cwd = Directory.Exists(folder) ? folder : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        (string program, string[] commandLine) = Launch(app, args);
        PtyOptions options = new()
        {
            Name = "Nibbles",
            Cols = Screen.Columns,
            Rows = Screen.Rows,
            Cwd = cwd,
            App = program,
            CommandLine = commandLine,
            VerbatimCommandLine = OperatingSystem.IsWindows(),
            Environment = environment,
        };
        opening = Opens(options);
        IPseudoTerminal started = await opening;
        if (closed)
        {
            // Closed while it opened: DisposeAsync ends what came of it.
            return;
        }
        pty = started;
        IsRunning = true;
        started.Exited += (_, code) => Ended(code);
        // Watched from its start on, a program that ends at once may have ended unheard before the line above.
        if (started.HasExited)
        {
            Ended(started.ExitCode);
        }
        Stream reader = pty.ReaderStream;
        Stream writer = pty.WriterStream;
        StartThread("Terminal output", () => Read(reader, started));
        StartThread("Terminal input", () => Send(writer));
    }

    /// <summary>What the pseudo-terminal starts for a program and its arguments. Windows hands a program one command line,
    /// so there they are quoted into one, as the C runtime splits it back (a batch file's run through cmd.exe, as it reads
    /// one). Elsewhere a program takes its arguments apart, each one whole: quoted into one, ssh read "-p" followed by
    /// "22 -l user -- host" as its port.</summary>
    public static (string Program, string[] CommandLine) Launch(string app, IReadOnlyList<string> arguments)
    {
        string[] args = [.. arguments];
        if (!OperatingSystem.IsWindows())
        {
            return (app, args);
        }
        return WindowsCommandLine.IsBatch(app)
            ? (WindowsCommandLine.Cmd, [WindowsCommandLine.ThroughCmd(app, args)])
            : (app, [WindowsCommandLine.Of(args)]);
    }

    private static void StartThread(string name, ThreadStart work) => new Thread(work) { IsBackground = true, Name = name }.Start();

    /// <summary>Puts the IDE's own words on the screen, as if the shell had written them: why a program did not start, or
    /// how it ended. Window's thread.</summary>
    public void Say(string text)
    {
        Screen.Feed(Encoding.UTF8.GetBytes(text));
        Output?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Text for the shell, as typed.</summary>
    public void Write(string text) => Write(Encoding.UTF8.GetBytes(text));

    /// <summary>Bytes for the shell, in order with everything written before. They go from another thread: a program
    /// that reads nothing (a paste during sleep 30) leaves that write waiting in the kernel, never the window.</summary>
    public void Write(byte[] bytes)
    {
        if (pty is null || !IsRunning || bytes.Length == 0 || outgoing.IsAddingCompleted)
        {
            return;
        }
        if (Array.IndexOf(bytes, (byte)'\r') >= 0)
        {
            Screen.Entered();
        }
        try
        {
            outgoing.Add(bytes);
        }
        catch (InvalidOperationException)
        {
            // The session closed between the look and the add.
        }
    }

    /// <summary>A paste: line breaks as Enter sends them, every other control character left out (so no ESC in it can
    /// end its own bracket, nor a Ctrl+C or an escape sequence act as keys), and bracketed when the program asked (so a
    /// shell takes it as text and runs none of its lines).</summary>
    public void Paste(string text)
    {
        if (Pasted(text, Screen.BracketedPaste) is { Length: > 0 } pasted)
        {
            Write(pasted);
        }
    }

    /// <summary>A line typed as a paste, then Enter: the line goes in as <see cref="Paste"/> takes it, and the Enter after
    /// it, apart, so it comes after the closing bracket and the shell runs what it was given as text.</summary>
    public void TypeLine(string line)
    {
        Paste(line);
        Write("\r");
    }

    /// <summary>Whether the shell is ready for what is typed: true once it turns bracketed paste on (mode 2004, which a
    /// shell does as it shows its prompt), or once output has come and nothing more for <paramref name="quiet"/>, or at
    /// <paramref name="limit"/> at the most; false when the session ends or is closed first.</summary>
    public async Task<bool> ReadyAsync(TimeSpan quiet, TimeSpan limit, CancellationToken cancel = default)
    {
        long begun = Stopwatch.GetTimestamp();
        long heard = 0;
        void Heard(object? sender, EventArgs e) => Interlocked.Exchange(ref heard, Stopwatch.GetTimestamp());
        Output += Heard;
        try
        {
            TimeSpan step = TimeSpan.FromTicks(Math.Clamp(quiet.Ticks / 4, TimeSpan.FromMilliseconds(5).Ticks, TimeSpan.FromMilliseconds(25).Ticks));
            while (true)
            {
                if (finished || closed)
                {
                    return false;
                }
                if (Screen.BracketedPaste || Stopwatch.GetElapsedTime(begun) >= limit)
                {
                    return true;
                }
                long last = Interlocked.Read(ref heard);
                if (last != 0 && Stopwatch.GetElapsedTime(last) >= quiet)
                {
                    return true;
                }
                await Task.Delay(step, cancel);
            }
        }
        finally
        {
            Output -= Heard;
        }
    }

    /// <summary>What a paste writes for a text: line breaks as Enter sends them, every other control character left out,
    /// and the whole in the bracket when <paramref name="bracketed"/>; empty where nothing is left.</summary>
    public static string Pasted(string text, bool bracketed)
    {
        StringBuilder kept = new(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                continue;
            }
            if (c is '\r' or '\n')
            {
                kept.Append('\r');
            }
            else if (c == '\t' || !char.IsControl(c))
            {
                kept.Append(c);
            }
        }
        if (kept.Length == 0)
        {
            return string.Empty;
        }
        return bracketed ? $"\x1b[200~{kept}\x1b[201~" : kept.ToString();
    }

    public void Resize(int columns, int rows)
    {
        if (columns == Screen.Columns && rows == Screen.Rows)
        {
            return;
        }
        Screen.Resize(columns, rows);
        try
        {
            pty?.Resize(columns, rows);
        }
        catch (Exception failed) when (failed is IOException or InvalidOperationException)
        {
            // A shell that has just ended has no size to set.
        }
    }

    /// <summary>Ends the shell, killed if it runs, and closes its pseudo-terminal, off the window's thread, since both may
    /// wait on the shell (<see cref="End"/>); what it writes from now on is read and left off the screen.</summary>
    public ValueTask DisposeAsync()
    {
        if (ending is null)
        {
            closed = true;
            outgoing.CompleteAdding();
            room.Release();
            IPseudoTerminal? connection = pty;
            pty = null;
            bool running = IsRunning;
            ending = connection is not null ? Task.Factory.StartNew(() => End(connection, running), TaskCreationOptions.LongRunning)
                : opening is not null ? EndOpenedAsync(opening)
                : Task.CompletedTask;
        }
        return new ValueTask(ending);
    }

    /// <summary>Ends the shell of a pseudo-terminal that was still being opened as the session closed. It never comes back to
    /// the window's thread, which may be waiting for it.</summary>
    private async Task EndOpenedAsync(Task<IPseudoTerminal> opened)
    {
        IPseudoTerminal connection;
        try
        {
            connection = await opened.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Nothing was started; StartAsync tells its caller why.
            return;
        }
        // Read to its end as any other: closing a pseudo-terminal may wait for its output to be taken.
        Stream reader = connection.ReaderStream;
        StartThread("Terminal output", () => Read(reader, connection));
        await Task.Factory.StartNew(() => End(connection, true), TaskCreationOptions.LongRunning).ConfigureAwait(false);
    }

    /// <summary>Kills the shell if it runs and closes its pseudo-terminal.</summary>
    private static void End(IPseudoTerminal connection, bool running)
    {
        if (running)
        {
            try
            {
                connection.Kill();
            }
            catch (Exception failed) when (failed is IOException or InvalidOperationException)
            {
                // Already gone.
            }
        }
        connection.Dispose();
    }

    /// <summary>On Windows PowerShell 7 when it is installed, else Windows PowerShell; elsewhere the user's own shell
    /// ($SHELL), else bash.</summary>
    public static (string App, string[] Arguments) DefaultShell() => OperatingSystem.IsWindows()
        ? (FindOnPath("pwsh.exe") ?? Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"), ["-NoLogo"])
        : (Environment.GetEnvironmentVariable("SHELL") is { Length: > 0 } own && File.Exists(own) ? own : "/bin/bash", []);

    private static string? FindOnPath(string file) =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(folder => Path.Combine(folder, file))
            .FirstOrDefault(File.Exists);

    /// <summary>The shell has ended, as its pseudo-terminal tells or as its start found: told on the window's thread once.</summary>
    private void Ended(int exitCode)
    {
        if (Interlocked.Exchange(ref endTold, 1) == 0)
        {
            Dispatcher.UIThread.Post(() => AfterLastOutput(exitCode));
        }
    }

    /// <summary>Tells of the shell's end once what it wrote last is on the screen: once its read has ended, however long
    /// that takes where the pseudo-terminal has hung up (the shell's end hangs it up on macOS, and on Linux unless what
    /// the shell left behind holds it); where it stays open (ConPTY keeps it until it is closed), once nothing more has
    /// come for a moment, two seconds at the most.</summary>
    private void AfterLastOutput(int exitCode)
    {
        long exited = Stopwatch.GetTimestamp();
        if (Done())
        {
            End();
            return;
        }
        DispatcherTimer waiting = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(20) };
        waiting.Tick += (_, _) =>
        {
            if (Done())
            {
                waiting.Stop();
                End();
            }
        };
        waiting.Start();

        // ConPTY keeps its output open until it closes, so the end is told once nothing more has come for a moment.
        bool Done() => closed || readEnded
            || Stopwatch.GetElapsedTime(exited) >= LastOutputLimit
            || Stopwatch.GetElapsedTime(Math.Max(exited, Interlocked.Read(ref lastRead))) >= Quiet;

        void End()
        {
            TakeAll();
            IsRunning = false;
            finished = true;
            Exited?.Invoke(this, exitCode);
        }
    }

    /// <summary>Puts all the output read so far on the screen at once, as the shell ends.</summary>
    private void TakeAll()
    {
        if (closed)
        {
            return;
        }
        int taken = 0;
        if (feeding.Bytes is not null)
        {
            Screen.Feed(feeding.Bytes.AsSpan(fed, feeding.Length - fed));
            taken += feeding.Length - fed;
            ArrayPool<byte>.Shared.Return(feeding.Bytes);
        }
        feeding = default;
        fed = 0;
        while (arrived.TryDequeue(out Piece piece))
        {
            Screen.Feed(piece.Bytes.AsSpan(0, piece.Length));
            taken += piece.Length;
            ArrayPool<byte>.Shared.Return(piece.Bytes);
        }
        if (taken > 0)
        {
            if (Interlocked.Add(ref held, -taken) < MostHeld && room.CurrentCount == 0)
            {
                room.Release();
            }
            Output?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Reads the shell's output as it comes and hands it to the window's thread, each read in an array of the
    /// pool's about its size, waiting while the screen has <see cref="MostHeld"/> still to take; once the session is
    /// closed, to the end, the shell's end waiting for it (<see cref="End"/>). The shell runs only once this reads.</summary>
    private void Read(Stream reader, IPseudoTerminal shell)
    {
        byte[] buffer = new byte[64 * 1024];
        shell.LetRun();
        try
        {
            while (true)
            {
                int read = reader.Read(buffer);
                if (read <= 0)
                {
                    break;
                }
                if (closed)
                {
                    continue;
                }
                Interlocked.Exchange(ref lastRead, Stopwatch.GetTimestamp());
                byte[] piece = ArrayPool<byte>.Shared.Rent(read);
                buffer.AsSpan(0, read).CopyTo(piece);
                arrived.Enqueue(new Piece(piece, read));
                Interlocked.Add(ref held, read);
                if (Interlocked.Exchange(ref posted, 1) == 0)
                {
                    Dispatcher.UIThread.Post(take, DispatcherPriority.Input);
                }
                while (Volatile.Read(ref held) >= MostHeld && !closed)
                {
                    room.Wait();
                }
            }
        }
        catch (Exception failed) when (failed is IOException or ObjectDisposedException or UnauthorizedAccessException)
        {
            // The pseudo-terminal closed with the shell; Windows refuses a read of a ConPTY pipe closed under it as denied.
        }
        finally
        {
            readEnded = true;
        }
    }

    /// <summary>Writes what was typed and pasted, in order, for as long as the shell runs.</summary>
    private void Send(Stream writer)
    {
        try
        {
            foreach (byte[] bytes in outgoing.GetConsumingEnumerable())
            {
                writer.Write(bytes);
                writer.Flush();
            }
        }
        catch (Exception failed) when (failed is IOException or ObjectDisposedException or UnauthorizedAccessException)
        {
            // The shell has gone, its pipe closed (on Windows refused as denied); its exit says so.
        }
    }

    /// <summary>Puts output on the screen for at most a <see cref="Slice"/>, then, while more comes, lets the window take
    /// its keys and draw before the next: a flood of output never holds the window nor keeps Ctrl+C
    /// from the program. The next waits on a timer, since one posted would run ahead of the keys.</summary>
    private void TakeOutput()
    {
        if (closed)
        {
            return;
        }
        long started = Stopwatch.GetTimestamp();
        int taken = 0;
        while (Stopwatch.GetElapsedTime(started) < Slice)
        {
            if (feeding.Bytes is null)
            {
                if (!arrived.TryDequeue(out feeding))
                {
                    break;
                }
                fed = 0;
            }
            int piece = Math.Min(PieceSize, feeding.Length - fed);
            Screen.Feed(feeding.Bytes.AsSpan(fed, piece));
            fed += piece;
            taken += piece;
            if (fed == feeding.Length)
            {
                ArrayPool<byte>.Shared.Return(feeding.Bytes);
                feeding = default;
            }
        }
        if (taken > 0)
        {
            // Only this thread releases, so the reader is never owed more than one wake.
            if (Interlocked.Add(ref held, -taken) < MostHeld && room.CurrentCount == 0)
            {
                room.Release();
            }
            Output?.Invoke(this, EventArgs.Empty);
            // Even when this slice emptied the queue, the reader's next post would run straight after it.
            if (next is null)
            {
                next = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(1) };
                next.Tick += (_, _) =>
                {
                    next.Stop();
                    TakeOutput();
                };
            }
            next.Start();
            return;
        }
        Interlocked.Exchange(ref posted, 0);
        // Output that came after the queue was found empty, whose reader saw this still posted.
        if (!arrived.IsEmpty && Interlocked.Exchange(ref posted, 1) == 0)
        {
            Dispatcher.UIThread.Post(take, DispatcherPriority.Input);
        }
    }

    /// <summary>Output as read: an array of the pool's, and how much of it the read filled.</summary>
    private readonly record struct Piece(byte[] Bytes, int Length);
}
