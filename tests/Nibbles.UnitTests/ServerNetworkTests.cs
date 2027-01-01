using Nibbles.Core.Lsp;
using Nibbles.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Nibbles.UnitTests;

/// <summary>Runs only where <c>NIBBLES_NETWORK</c> is set: it downloads.</summary>
public sealed class NetworkFactAttribute : FactAttribute
{
    public NetworkFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("NIBBLES_NETWORK") is not { Length: > 0 })
        {
            Skip = "set NIBBLES_NETWORK to download and start the four servers";
        }
    }
}

/// <summary>All four servers installed for real, into a scratch folder, and each started and asked about a file. To run
/// after a version is raised.</summary>
[Collection(ServersCollection.Name)]
public sealed class ServerNetworkTests(ITestOutputHelper output)
{
    [NetworkFact]
    public async Task Each_server_installs_at_its_named_version_and_answers()
    {
        string scratch = Directory.CreateTempSubdirectory("nibbles-network-").FullName;
        string root = LspServers.Root;
        LspServers.Root = Path.Combine(scratch, "servers");
        // npm's cache is the test's own too, and it asks the registry about nothing but the lock.
        Environment.SetEnvironmentVariable("npm_config_cache", Path.Combine(scratch, "cache"));
        Environment.SetEnvironmentVariable("npm_config_update_notifier", "false");
        List<string> failed = [];
        try
        {
            foreach ((string id, string file, string text) in new[]
            {
                ("powershell", "a.ps1", "function Get-Hello {\n  'hi'\n}\n"),
                ("bash", "a.sh", "greet() {\n  echo hi\n}\n"),
                ("yaml", "a.yaml", "name: a\nlist: [1, 2\n"),
                ("json", "a.json", "{\"name\": 1,, }\n"),
            })
            {
                try
                {
                    await TryAsync(LspServers.All.Single(kind => kind.Id == id), Directory.CreateDirectory(Path.Combine(scratch, "work-" + id)).FullName, file, text);
                    output.WriteLine($"{id}: installed, started and named the file's symbols");
                }
                catch (Exception fault)
                {
                    failed.Add($"{id}: {fault.Message}");
                }
            }
        }
        finally
        {
            LspServers.Root = root;
            Environment.SetEnvironmentVariable("npm_config_cache", null);
            Environment.SetEnvironmentVariable("npm_config_update_notifier", null);
            try
            {
                Directory.Delete(scratch, recursive: true);
            }
            catch (Exception held) when (held is IOException or UnauthorizedAccessException)
            {
                output.WriteLine($"Left behind: {scratch}");
            }
        }
        Assert.True(failed.Count == 0, string.Join(Environment.NewLine, failed));
    }

    private static async Task TryAsync(LspServerKind kind, string folder, string name, string text)
    {
        await kind.InstallAsync(new Progress<string>(), folder, CancellationToken.None).WaitAsync(TimeSpan.FromMinutes(5));
        LspLaunch launch = kind.Find(folder) ?? throw new InvalidOperationException("installed, but not found");
        using LspSession session = await LspSession.StartAsync(launch, folder, Trusting.Folders().Trust(folder));
        Assert.True(await session.InitializeAsync(folder, TimeSpan.FromSeconds(90)), "did not answer its introduction");
        string path = Path.Combine(folder, name);
        File.WriteAllText(path, text);
        await session.OpenAsync(path, LspServerKind.LanguageId(path), 1, text);
        // A server just given a file may answer with nothing before it has read it.
        for (long begun = Environment.TickCount64; ;)
        {
            using CancellationTokenSource limit = new(TimeSpan.FromSeconds(30));
            if ((await session.SymbolsAsync(path, limit.Token)).Count > 0)
            {
                return;
            }
            Assert.True(Environment.TickCount64 - begun < 60_000, "named no symbol in the file");
            await Task.Yield();
        }
    }
}
