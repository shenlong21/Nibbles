// The job object and the watcher's list are adapted from Passenger (https://github.com/Zaneris/passenger, Lifeline.cs),
// MIT, Copyright (c) 2026 Ted L. See THIRD_PARTY_NOTICES.md.
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Nibbles.Core.Programs;

/// <summary>A child with all it starts, held until it is empty so that none of it outlives Nibbles. On Windows it is a job
/// object, which the system ends as its last handle closes. Elsewhere it is a process group (made by <c>setsid</c>), and a
/// shell that reads a pipe only Nibbles holds kills every group on its list once the pipe closes. What a program that ended by
/// itself left behind can be let go of (<see cref="LetGo"/>).</summary>
internal sealed partial class ProcessFamily
{
    private const int NoSuchProcess = 3;
    private const int Terminate = 15;
    private const int Kill = 9;

    /// <summary>JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE.</summary>
    private const uint KillOnJobClose = 0x2000;
    private const int BasicAccounting = 1;
    private const int ExtendedLimit = 9;

    /// <summary>How long a group asked to end has before it is killed.</summary>
    private static readonly TimeSpan Asked = TimeSpan.FromSeconds(2);

    /// <summary>How long processes that were killed are waited for.</summary>
    private static readonly TimeSpan Dying = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan PruneEvery = TimeSpan.FromSeconds(1);
    private static readonly Lock Gate = new();
    private static readonly HashSet<ProcessFamily> Held = [];

    /// <summary>Looked for only where a system keeps its own programs, never on the PATH: it starts every child.</summary>
    private static readonly Lazy<string?> Setsid = new(() => ProgramPaths.Find("setsid", folder: null, "/usr/bin:/bin:/run/current-system/sw/bin"));

    private static Timer? pruning;
    private static Process? watcher;

    private readonly Process process;
    private SafeFileHandle? job;
    private Timer? killing;
    private volatile bool leaderEnded;
    private bool empty;

    /// <summary>The group's id, and the leader's own; and what the watcher is told to kill.</summary>
    private int id;
    private bool group;

    private ProcessFamily(Process process) => this.process = process;

    private string Watched => group ? $"-{id}" : $"{id}";

    public static ProcessFamily Start(ProcessStartInfo start, out Process process)
    {
        process = new Process { StartInfo = start, EnableRaisingEvents = true };
        ProcessFamily family = new(process);
        process.Exited += family.LeaderEnded;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                family.StartInJob();
            }
            else
            {
                family.StartInGroup();
            }
        }
        catch
        {
            family.job?.Dispose();
            process.Dispose();
            throw;
        }
        return family;
    }

    /// <summary>Ends the whole family, without waiting for it to go.</summary>
    public void End()
    {
        lock (Gate)
        {
            if (empty)
            {
                return;
            }
            if (OperatingSystem.IsWindows())
            {
                if (job is null)
                {
                    KillTree();
                }
                else
                {
                    TerminateJobObject(job, 1);
                }
                return;
            }
            if (!group)
            {
                KillTree();
            }
            Signal(Terminate);
            killing ??= new Timer(_ => KillNow(), null, Asked, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary><see cref="End"/>, and waits until nothing of the family is left.</summary>
    public async Task EndAsync()
    {
        End();
        if (!OperatingSystem.IsWindows() && !await GoneAsync(Asked).ConfigureAwait(false))
        {
            KillNow();
        }
        await GoneAsync(Dying).ConfigureAwait(false);
    }

    /// <summary>Lets go of the family if nothing of it is left; else it is looked at again until it is.</summary>
    public bool Release()
    {
        lock (Gate)
        {
            if (!empty && !IsEmpty())
            {
                return false;
            }
            Drop();
            return true;
        }
    }

    /// <summary>Lets go of the family whatever is left of it, which then goes on by itself, after Nibbles too.</summary>
    public void LetGo()
    {
        lock (Gate)
        {
            if (empty)
            {
                return;
            }
            if (OperatingSystem.IsWindows() && job is not null)
            {
                JobLimits none = new();
                if (!SetInformationJobObject(job, ExtendedLimit, ref none, Marshal.SizeOf<JobLimits>()))
                {
                    // Closed as it is, the job would end them there and then: they are kept, as any other family is.
                    return;
                }
            }
            Drop();
        }
    }

    /// <summary>Under the gate.</summary>
    private void Drop()
    {
        empty = true;
        killing?.Dispose();
        job?.Dispose();
        job = null;
        if (Held.Remove(this) && !OperatingSystem.IsWindows())
        {
            Tell($"-{Watched}");
        }
        if (Held.Count == 0)
        {
            pruning?.Dispose();
            pruning = null;
        }
    }

    private async Task<bool> GoneAsync(TimeSpan within)
    {
        long begun = Stopwatch.GetTimestamp();
        while (!Release())
        {
            if (Stopwatch.GetElapsedTime(begun) >= within)
            {
                return false;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(10)).ConfigureAwait(false);
        }
        return true;
    }

    private void LeaderEnded(object? sender, EventArgs e) => leaderEnded = true;

    private void Hold()
    {
        lock (Gate)
        {
            Held.Add(this);
            if (!OperatingSystem.IsWindows())
            {
                Tell($"+{Watched}");
            }
            pruning ??= new Timer(_ => Prune(), null, PruneEvery, PruneEvery);
        }
    }

    private static void Prune()
    {
        ProcessFamily[] held;
        lock (Gate)
        {
            held = [.. Held];
        }
        foreach (ProcessFamily family in held)
        {
            family.Release();
        }
    }

    /// <summary>Under the gate.</summary>
    private bool IsEmpty()
    {
        if (OperatingSystem.IsWindows())
        {
            if (job is null)
            {
                return leaderEnded;
            }
            return QueryInformationJobObject(job, BasicAccounting, out JobAccounting accounting, Marshal.SizeOf<JobAccounting>(), IntPtr.Zero)
                && accounting.ActiveProcesses == 0;
        }
        // A group is made a moment after its leader starts, so an empty one with its leader still there is not empty yet. A
        // leader let go of (RunningChild.Dispose) is never heard to end, so the system is asked for it too.
        return (!group || Missing(-id)) && (leaderEnded || Missing(id));
    }

    private static bool Missing(int target) => SendSignal(target, 0) != 0 && Marshal.GetLastPInvokeError() == NoSuchProcess;

    private void StartInJob()
    {
        SafeFileHandle made = CreateJobObject(IntPtr.Zero, null);
        JobLimits limits = new() { LimitFlags = KillOnJobClose };
        bool set = !made.IsInvalid && SetInformationJobObject(made, ExtendedLimit, ref limits, Marshal.SizeOf<JobLimits>());
        process.Start();
        id = process.Id;
        // .NET 10 cannot start a child inside a job, so it is put in while it is still loading. One that has already ended
        // cannot be, and is held by its tree alone.
        if (set && AssignProcessToJobObject(made, process.SafeHandle))
        {
            job = made;
            Hold();
        }
        else
        {
            made.Dispose();
        }
    }

    private void StartInGroup()
    {
        lock (Gate)
        {
            Watch();
        }
        ProcessStartInfo start = process.StartInfo;
        string program = start.FileName;
        string arguments = start.Arguments;
        group = Setsid.Value is not null;
        if (group)
        {
            // setsid makes the group and then becomes the program, so the id is the program's.
            start.FileName = Setsid.Value!;
            if (arguments.Length > 0)
            {
                start.Arguments = WindowsCommandLine.Of([program]) + " " + arguments;
            }
            else
            {
                start.ArgumentList.Insert(0, program);
            }
        }
        try
        {
            process.Start();
        }
        finally
        {
            if (group)
            {
                start.FileName = program;
                if (arguments.Length > 0)
                {
                    start.Arguments = arguments;
                }
                else
                {
                    start.ArgumentList.RemoveAt(0);
                }
            }
        }
        id = process.Id;
        Hold();
    }

    private void KillNow()
    {
        lock (Gate)
        {
            if (!empty && !OperatingSystem.IsWindows())
            {
                Signal(Kill);
            }
        }
    }

    /// <summary>Under the gate. A group found empty is never signalled again, as its id may then be another's.</summary>
    private void Signal(int signal)
    {
        if (IsEmpty())
        {
            Release();
            return;
        }
        if (SendSignal(group ? -id : id, signal) != 0 && group && !leaderEnded)
        {
            // Its group is not made yet.
            SendSignal(id, signal);
        }
    }

    private void KillTree()
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception failed) when (failed is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Gone already, or let go of.
        }
    }

    // ---- The watcher (not on Windows). All under the gate. ----

    /// <summary>"+T" puts T (a process, or with "-" before it a group) on the list and "-T" strikes it off; at the end of its
    /// input every one listed is killed. The source's line ends are the machine's it was built on, and a shell reads only
    /// Linux's.</summary>
    internal static readonly string WatchScript = """
        exec >/dev/null 2>&1
        trap '' HUP INT TERM
        list=' '
        while IFS= read -r line; do
          case $line in
            +*) list="$list${line#+} " ;;
            -*) case $list in *" ${line#-} "*) list="${list%% ${line#-} *} ${list#* ${line#-} }" ;; esac ;;
          esac
        done
        for target in $list; do kill -s KILL -- "$target"; done
        """.ReplaceLineEndings("\n");

    /// <summary>Starts the watcher, if none runs, and tells it what is held.</summary>
    private static void Watch()
    {
        if (watcher is { HasExited: false })
        {
            return;
        }
        ProcessStartInfo start = new(Setsid.Value ?? "/bin/sh") { RedirectStandardInput = true, UseShellExecute = false };
        if (Setsid.Value is not null)
        {
            start.ArgumentList.Add("/bin/sh");
        }
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(WatchScript);
        Process made = new() { StartInfo = start };
        made.Start();
        watcher = made;
        foreach (ProcessFamily family in Held)
        {
            Tell($"+{family.Watched}");
        }
    }

    private static void Tell(string line)
    {
        try
        {
            watcher?.StandardInput.Write(line + "\n");
            watcher?.StandardInput.Flush();
        }
        catch (IOException)
        {
            // It has gone; the next child starts another, which is told of all that is held.
            watcher = null;
        }
    }

    // ---- The system's calls. ----

    [LibraryImport("libc", EntryPoint = "kill", SetLastError = true)]
    private static partial int SendSignal(int process, int signal);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateJobObjectW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateJobObject(IntPtr security, string? name);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(SafeFileHandle job, int kind, ref JobLimits limits, int size);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryInformationJobObject(SafeFileHandle job, int kind, out JobAccounting accounting, int size, IntPtr returned);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateJobObject(SafeFileHandle job, uint exitCode);

    /// <summary>JOBOBJECT_EXTENDED_LIMIT_INFORMATION.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct JobLimits
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
        public long ReadOperationCount;
        public long WriteOperationCount;
        public long OtherOperationCount;
        public long ReadTransferCount;
        public long WriteTransferCount;
        public long OtherTransferCount;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    /// <summary>JOBOBJECT_BASIC_ACCOUNTING_INFORMATION.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct JobAccounting
    {
        public long TotalUserTime;
        public long TotalKernelTime;
        public long ThisPeriodTotalUserTime;
        public long ThisPeriodTotalKernelTime;
        public uint TotalPageFaultCount;
        public uint TotalProcesses;
        public uint ActiveProcesses;
        public uint TotalTerminatedProcesses;
    }
}
