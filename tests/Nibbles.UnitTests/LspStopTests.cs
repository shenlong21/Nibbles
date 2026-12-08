using Nibbles.Core.Lsp;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>A language server still starting is ended with what started it: PowerShell's takes seconds, long enough for a
/// window to be closed.</summary>
public sealed class LspStopTests
{
    [Fact]
    public async Task AServerThatHasNotYetSpokenEndsWhenToldTo()
    {
        // A program that runs for a minute and never writes the session file, as a server still loading.
        LspLaunch launch = OperatingSystem.IsWindows()
            ? new("ping", ["-n", "60", "127.0.0.1"], Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()))
            : new("sleep", ["60"], Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        using CancellationTokenSource ends = new();
        Task<LspSession> starting = LspSession.StartAsync(launch, Path.GetTempPath(), ends.Token);
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        Assert.False(starting.IsCompleted);

        await ends.CancelAsync();

        await Assert.ThrowsAnyAsync<IOException>(() => starting.WaitAsync(TimeSpan.FromSeconds(20)));
    }
}
