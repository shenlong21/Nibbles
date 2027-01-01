using Nibbles.Core.Lsp;
using Nibbles.Core.Trust;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>A language server still starting is ended with what started it: PowerShell's takes seconds, long enough for a
/// window to be closed.</summary>
public sealed class LspStopTests
{
    [Fact]
    public async Task A_server_that_has_not_yet_spoken_ends_when_told_to()
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-stop-").FullName;
        string ids = Path.Combine(folder, "server.ids");
        // It runs and never writes the session file, as a server still loading.
        LspLaunch launch = new(Fake.Program, ["pid", ids], Path.Combine(folder, "session.json"));
        using CancellationTokenSource ends = new();
        TrustGrant grant = Trusting.Folders().Trust(folder);
        Task<LspSession> starting = LspSession.StartAsync(launch, folder, grant, ends.Token);
        try
        {
            Fake.Until(() => File.Exists(ids), "the server to run");
            Assert.False(starting.IsCompleted);

            await ends.CancelAsync();

            await Assert.ThrowsAnyAsync<IOException>(() => starting.WaitAsync(TimeSpan.FromSeconds(20)));
            Fake.Until(() => !Fake.Runs(Fake.Ids(ids)[0]), "the server to go");
        }
        finally
        {
            foreach (int id in File.Exists(ids) ? Fake.Ids(ids) : [])
            {
                Fake.Kill(id);
            }
        }
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_server_still_starting_ends_with_its_folders_trust_and_none_starts_without_it()
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-stop-").FullName;
        string ids = Path.Combine(folder, "server.ids");
        LspLaunch launch = new(Fake.Program, ["pid", ids], Path.Combine(folder, "session.json"));
        TrustedFolders trust = Trusting.Folders();
        TrustGrant grant = trust.Trust(folder);
        Task<LspSession> starting = LspSession.StartAsync(launch, folder, grant);
        try
        {
            Fake.Until(() => File.Exists(ids), "the server to run");

            trust.TakeBack(trust.Answers.Trusted.Single());

            await Assert.ThrowsAnyAsync<IOException>(() => starting.WaitAsync(TimeSpan.FromSeconds(20)));
            Fake.Until(() => !Fake.Runs(Fake.Ids(ids)[0]), "the server to go");
            File.Delete(ids);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LspSession.StartAsync(launch, folder, grant));
            Assert.False(File.Exists(ids), "A server was started with no trust");
        }
        finally
        {
            foreach (int id in File.Exists(ids) ? Fake.Ids(ids) : [])
            {
                Fake.Kill(id);
            }
        }
        Directory.Delete(folder, recursive: true);
    }
}
