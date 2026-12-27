using Nibbles.Terminal;
using Nibbles.Tests.Window;
using Xunit;

namespace Nibbles.Tests;

/// <summary>A terminal closed leaves no shell behind, also one closed while its shell was still being started.</summary>
public sealed class TerminalEndingTests
{
    [Fact]
    public Task A_terminal_closed_while_its_shell_starts_ends_that_shell() => Headless.Run(async () =>
    {
        TaskCompletionSource<IPseudoTerminal> opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TerminalSession session = new() { Opens = _ => opened.Task };
        Task starting = session.StartAsync(Path.GetTempPath());

        Task ending = session.DisposeAsync().AsTask();
        Assert.False(ending.IsCompleted);
        Shell shell = new();
        opened.SetResult(shell);

        await starting;
        await ending;
        Assert.True(shell.Killed);
        Assert.True(shell.Disposed);
        Assert.False(session.IsRunning);
    });

    [Fact]
    public Task A_terminal_closed_before_it_starts_starts_nothing() => Headless.Run(async () =>
    {
        bool asked = false;
        TerminalSession session = new()
        {
            Opens = _ =>
            {
                asked = true;
                return Task.FromResult<IPseudoTerminal>(new Shell());
            },
        };
        await session.DisposeAsync();

        await session.StartAsync(Path.GetTempPath());

        Assert.False(asked);
    });

    /// <summary>A shell that is not one: it notes how it was ended.</summary>
    private sealed class Shell : IPseudoTerminal
    {
        public event EventHandler<int>? Exited;

        public bool Killed { get; private set; }

        public bool Disposed { get; private set; }

        public int Pid => 1;

        public Stream ReaderStream => Stream.Null;

        public Stream WriterStream => Stream.Null;

        public bool HasExited => Killed;

        public int ExitCode => 0;

        public void LetRun()
        {
        }

        public void Resize(int columns, int rows)
        {
        }

        public void Kill()
        {
            Killed = true;
            Exited?.Invoke(this, 0);
        }

        public void Dispose() => Disposed = true;
    }
}
