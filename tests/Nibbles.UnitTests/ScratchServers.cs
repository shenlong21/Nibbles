using Nibbles.Core.Lsp;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Where the servers' folder, the web and the PATH are the test's own. They are the whole process's, so these
/// tests run by themselves.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ServersCollection
{
    public const string Name = "servers";
}

/// <summary>A scratch folder of servers and of programs, in place of the person's, until disposed.</summary>
internal sealed class ScratchServers : IDisposable
{
    private readonly string root = LspServers.Root;
    private readonly HttpClient web = LspServers.Web;
    private readonly string hash = LspServers.PowerShellHash;
    private readonly TimeSpan stalled = LspServers.Stalled;

    public ScratchServers()
    {
        Folder = Directory.CreateTempSubdirectory("nibbles-servers-").FullName;
        Tools = Make("tools");
        Open = Make("open");
        LspServers.Root = Path.Combine(Folder, "servers");
        LspServers.SearchPath = Tools;
        // Nothing here may reach the web.
        LspServers.Web = new HttpClient(new Answers(_ => throw new HttpRequestException("No network in a test.")));
    }

    public string Folder { get; }

    /// <summary>The one folder on the PATH.</summary>
    public string Tools { get; }

    /// <summary>The folder that is open.</summary>
    public string Open { get; }

    public string Make(string name) => Directory.CreateDirectory(Path.Combine(Folder, name)).FullName;

    /// <summary>The fake program as node, in a folder.</summary>
    public static string Node(string folder, string version = "v24.1.0")
    {
        foreach (string file in new[] { "Nibbles.FakeProgram.dll", "Nibbles.FakeProgram.runtimeconfig.json", "Nibbles.Core.dll" })
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, file), Path.Combine(folder, file), true);
        }
        string node = Path.Combine(folder, OperatingSystem.IsWindows() ? "node.exe" : "node");
        File.Copy(Fake.Program, node, true);
        File.WriteAllText(Path.Combine(folder, "version.txt"), version);
        return node;
    }

    /// <summary>An npm as each system has it, whose script is run by the fake node.</summary>
    public void Npm(string does)
    {
        File.WriteAllText(Path.Combine(Tools, "npm.does"), does.Replace(' ', '\n'));
        if (OperatingSystem.IsWindows())
        {
            File.WriteAllText(Path.Combine(Tools, "npm.cmd"), "@echo the batch file was run 1>&2\r\n@exit /b 9\r\n");
            string bin = Make(Path.Combine("tools", "node_modules", "npm", "bin"));
            File.WriteAllText(Path.Combine(bin, "npm-cli.js"), string.Empty);
        }
        else
        {
            Script(Path.Combine(Tools, "npm"), "#!/bin/sh\nexec \"${0%/*}/node\" npm-cli.js \"$@\"\n");
        }
    }

    public static void Script(string file, string text)
    {
        File.WriteAllText(file, text);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>What the node in a folder was started with: for each start, the folder it ran in and its arguments.</summary>
    public static List<string[]> Starts(string folder)
    {
        string log = Path.Combine(folder, "node.log");
        return !File.Exists(log) ? [] : [.. string.Join('\n', File.ReadAllLines(log)).Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(start => start.TrimEnd('\n').Split('\n'))];
    }

    public void Dispose()
    {
        LspServers.Root = root;
        LspServers.SearchPath = null;
        LspServers.Web = web;
        LspServers.PowerShellHash = hash;
        LspServers.Stalled = stalled;
        try
        {
            Directory.Delete(Folder, recursive: true);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // A program that just ended may hold its folder a moment longer.
        }
    }

    public sealed class Answers(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(answer(request));
    }
}
