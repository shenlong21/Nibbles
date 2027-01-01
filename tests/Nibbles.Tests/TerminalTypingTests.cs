using System.Diagnostics;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What a terminal is typed: the paste's text, and how long a login is waited for before typing.</summary>
public sealed class TerminalTypingTests
{
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan Far = TimeSpan.FromSeconds(30);
    private const string BracketOn = "\x1b[?2004h";

    [Fact]
    public void PastedBracketsOnlyWhenAsked()
    {
        Assert.Equal("ls -l", TerminalSession.Pasted("ls -l", false));
        Assert.Equal("\x1b[200~ls -l\x1b[201~", TerminalSession.Pasted("ls -l", true));
    }

    [Fact]
    public void PastedDropsControlCharactersSoNoneCanEndItsBracketOrActAsAKey()
    {
        string pasted = TerminalSession.Pasted("a\u001b[201~b\u0003c\td", true);

        Assert.Equal("\x1b[200~a[201~bc\td\x1b[201~", pasted);
    }

    [Fact]
    public void PastedTakesLineBreaksAsEnterAndNothingIsNothing()
    {
        Assert.Equal("a\rb\rc", TerminalSession.Pasted("a\r\nb\nc", false));
        Assert.Equal(string.Empty, TerminalSession.Pasted(string.Empty, true));
        Assert.Equal(string.Empty, TerminalSession.Pasted("\x1b\x03", true));
    }

    [Fact]
    public void ALineTypedHasNoEnterInItsPasteSoTheEnterComesAfterTheClosingBracket()
    {
        string pasted = TerminalSession.Pasted("cd '/srv' && ./run.sh", true);

        Assert.EndsWith("\x1b[201~", pasted, StringComparison.Ordinal);
        Assert.DoesNotContain('\r', pasted);
    }

    [Fact]
    public async Task TypeLineOnASessionNotRunningWritesNothingAndFailsNot()
    {
        await using TerminalSession session = new();

        session.TypeLine("echo hi");
        session.Paste("echo hi");

        Assert.False(session.IsRunning);
    }

    [Fact]
    public async Task ReadyAsyncIsDoneAtOnceWhereTheShellHasTurnedBracketedPasteOn()
    {
        await using TerminalSession session = new();
        session.Say(BracketOn);

        bool ready = await session.ReadyAsync(Far, Far).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(ready);
    }

    [Fact]
    public async Task ReadyAsyncIsDoneWhenTheShellTurnsBracketedPasteOnLater()
    {
        await using TerminalSession session = new();
        Task<bool> ready = session.ReadyAsync(Far, Far);
        await Assert.ThrowsAsync<TimeoutException>(() => ready.WaitAsync(TimeSpan.FromMilliseconds(50)));

        session.Say(BracketOn);

        Assert.True(await ready.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task ReadyAsyncIsDoneOnceOutputHasComeAndStoppedForTheQuietTime()
    {
        await using TerminalSession session = new();
        Task<bool> ready = session.ReadyAsync(Quiet, Far);
        // Read before the output: read after it, a stall between the two would make the quiet look too short.
        DateTime said = DateTime.UtcNow;
        session.Say("Welcome to a server\r\n");

        bool done = await ready.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(done);
        Assert.True(DateTime.UtcNow - said >= Quiet - TimeSpan.FromMilliseconds(15));
    }

    [Fact]
    public async Task ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime()
    {
        // A busy machine that holds the test up for the quiet time itself makes a true quiet: that round says nothing, and is
        // done again.
        for (int round = 0; round < 10; round++)
        {
            if (await WaitedOn())
            {
                return;
            }
        }
        Assert.Fail("The machine stood still for the quiet time in every round.");
    }

    private static async Task<bool> WaitedOn()
    {
        TimeSpan quiet = TimeSpan.FromMilliseconds(300);
        await using TerminalSession session = new();
        Task<bool> ready = session.ReadyAsync(quiet, Far);
        for (int i = 0; i < 5; i++)
        {
            long said = Stopwatch.GetTimestamp();
            session.Say("line\r\n");
            await ready.WaitAsync(TimeSpan.FromMilliseconds(60)).ContinueWith(_ => { }, TaskScheduler.Default);
            if (Stopwatch.GetElapsedTime(said) >= quiet)
            {
                return false;
            }
            Assert.False(ready.IsCompleted, "It said ready while output kept coming.");
        }

        Assert.True(await ready.WaitAsync(TimeSpan.FromSeconds(10)));
        return true;
    }

    [Fact]
    public async Task ReadyAsyncGivesUpWaitingAtItsLimitWithNoOutputAtAllAndSaysReady()
    {
        await using TerminalSession session = new();

        bool ready = await session.ReadyAsync(Far, TimeSpan.FromMilliseconds(150)).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(ready);
    }

    [Fact]
    public async Task ReadyAsyncSaysNotReadyWhenTheSessionEndsFirst()
    {
        TerminalSession session = new();
        Task<bool> ready = session.ReadyAsync(Far, Far);

        await session.DisposeAsync();

        Assert.False(await ready.WaitAsync(TimeSpan.FromSeconds(10)));
    }
}
