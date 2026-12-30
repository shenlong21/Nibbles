using System.Diagnostics;

namespace Nibbles.Core.Programs;

/// <summary>A program that stays (a language server), started by <see cref="ChildProcesses.Start"/>: its streams, and
/// <see cref="End"/>. Its errors must be read, or they fill and stop it.</summary>
public sealed class RunningChild : IDisposable
{
    private readonly Process process;
    private readonly ProcessFamily family;

    internal RunningChild(Process process, ProcessFamily family)
    {
        this.process = process;
        this.family = family;
    }

    public int Id => process.Id;

    public bool HasExited => process.HasExited;

    public int ExitCode => process.ExitCode;

    public StreamWriter StandardInput => process.StandardInput;

    public StreamReader StandardOutput => process.StandardOutput;

    public StreamReader StandardError => process.StandardError;

    public Task WaitForExitAsync(CancellationToken cancel = default) => process.WaitForExitAsync(cancel);

    /// <summary>Ends the program and all it started, what it left behind after ending itself too.</summary>
    public void End() => family.End();

    /// <summary><see cref="End"/>, and lets the streams go.</summary>
    public void Dispose()
    {
        End();
        process.Dispose();
    }
}
