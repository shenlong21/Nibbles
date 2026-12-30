using Nibbles.Core.Lsp;
using Nibbles.Core.Programs;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "batch files are Windows'";
        }
    }
}

/// <summary>What a batch file goes on to start: npm, and a language server the person installed themselves.</summary>
[Collection(ServersCollection.Name)]
public sealed class BatchTests : IDisposable
{
    private readonly ScratchServers scratch = new();

    public void Dispose() => scratch.Dispose();

    /// <summary>A node, real by its place on the PATH, and one planted in the open folder under both names cmd tries.</summary>
    private void Nodes()
    {
        ScratchServers.Node(scratch.Tools);
        ScratchServers.Node(scratch.Open);
        File.WriteAllText(Path.Combine(scratch.Open, "node.cmd"), "@echo planted> \"%~dp0planted.txt\"\r\n");
    }

    private void NothingPlantedRan()
    {
        Assert.Empty(ScratchServers.Starts(scratch.Open));
        Assert.False(File.Exists(Path.Combine(scratch.Open, "planted.txt")));
    }

    private static async Task Run(LspLaunch launch, string open)
    {
        Directory.CreateDirectory(launch.Folder!);
        ChildResult ran = await ChildProcesses.RunAsync(launch.ToStart(open), open, ChildLimit.Whole(TimeSpan.FromSeconds(30)));
        Assert.True(ran.ExitCode == 0, ran.Errors);
    }

    [WindowsFact]
    public async Task A_persons_own_server_starts_the_node_on_the_PATH_and_is_run_from_Nibbles_own_folder()
    {
        Nodes();
        // As npm writes a shim: node by its bare name.
        File.WriteAllText(Path.Combine(scratch.Tools, "bash-language-server.cmd"), "@node \"%~dp0server.js\" %*\r\n");

        LspLaunch launch = LspServers.All.Single(kind => kind.Id == "bash").Find(scratch.Open)!;
        await Run(launch, scratch.Open);

        string[] started = Assert.Single(ScratchServers.Starts(scratch.Tools));
        Assert.Equal([LspServers.Root, Path.Combine(scratch.Tools, "server.js"), "start"], started);
        NothingPlantedRan();
    }

    [WindowsFact]
    public async Task Words_with_what_cmd_reads_as_its_own_arrive_whole()
    {
        Nodes();
        string shim = Path.Combine(scratch.Make("a & b %PATH%"), "server.cmd");
        File.WriteAllText(shim, "@node server.js %*\r\n");
        string[] words = ["a&b", "50% %PATH%", "say \"hi\"", "a|b>c^d", string.Empty + "x y\\"];

        await Run(new LspLaunch(shim, words, Folder: LspServers.Root), scratch.Open);

        Assert.Equal(words, Assert.Single(ScratchServers.Starts(scratch.Tools))[2..]);
        NothingPlantedRan();
    }

    [WindowsFact]
    public async Task Npm_with_no_script_to_be_found_runs_as_its_batch_file_and_still_starts_the_real_node()
    {
        Nodes();
        File.WriteAllText(Path.Combine(scratch.Tools, "npm.cmd"), "@node \"%~dp0other-npm-cli.js\" %*\r\n");
        File.WriteAllLines(Path.Combine(scratch.Tools, "npm.does"), ["install", "yaml-language-server", "yaml-language-server"]);

        await LspServers.All.Single(kind => kind.Id == "yaml").InstallAsync(new Progress<string>(), scratch.Open, CancellationToken.None);

        string[] ci = ScratchServers.Starts(scratch.Tools).Single(start => start.Contains("ci"));
        Assert.Equal(Path.Combine(scratch.Tools, "other-npm-cli.js"), ci[1]);
        Assert.Equal("--no-fund", ci[^1]);
        NothingPlantedRan();
    }
}
