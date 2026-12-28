using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Nibbles.Core.Lsp;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Installing the language servers, with the test's own web, npm and folder of servers: nothing is fetched.</summary>
[Collection(ServersCollection.Name)]
public sealed class ServerInstallTests : IDisposable
{
    private readonly ScratchServers scratch = new();
    private readonly List<string> said = [];

    public void Dispose()
    {
        string ids = Path.Combine(scratch.Folder, "npm.ids");
        if (File.Exists(ids))
        {
            foreach (int id in Fake.Ids(ids))
            {
                Fake.Kill(id);
            }
        }
        scratch.Dispose();
    }

    private static LspServerKind Kind(string id) => LspServers.All.Single(kind => kind.Id == id);

    private Task Install(string id, CancellationToken cancel = default) =>
        Kind(id).InstallAsync(new Told(said), scratch.Open, cancel);

    private sealed class Told(List<string> said) : IProgress<string>
    {
        public void Report(string value) => said.Add(value);
    }

    /// <summary>A server as an earlier install left it.</summary>
    private static string Old(string id, params string[] file)
    {
        string path = Path.Combine([Kind(id).Folder, .. file]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "old");
        return path;
    }

    private static string[] PowerShellScript => ["PowerShellEditorServices", "Start-EditorServices.ps1"];

    private static byte[] Archive(params string[] names)
    {
        MemoryStream bytes = new();
        using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string name in names)
            {
                using Stream entry = zip.CreateEntry(name).Open();
                entry.Write("new"u8);
            }
        }
        return bytes.ToArray();
    }

    private List<Uri> Serve(HttpContent content, HttpStatusCode status = HttpStatusCode.OK, Uri? arrivedAt = null)
    {
        List<Uri> asked = [];
        LspServers.Web = new HttpClient(new ScratchServers.Answers(request =>
        {
            asked.Add(request.RequestUri!);
            if (arrivedAt is not null)
            {
                request.RequestUri = arrivedAt;
            }
            return new HttpResponseMessage(status) { Content = content, RequestMessage = request };
        }));
        return asked;
    }

    private List<Uri> Serve(byte[] archive, bool expected = true)
    {
        LspServers.PowerShellHash = expected ? Convert.ToHexStringLower(SHA256.HashData(archive)) : ServerVersions.PowerShellSha256;
        return Serve(new ByteArrayContent(archive));
    }

    private static void OnlyTheOldOne(string id, string file)
    {
        Assert.Equal("old", File.ReadAllText(file));
        Assert.Equal([Kind(id).Folder], Directory.GetFileSystemEntries(LspServers.Root));
    }

    [Fact]
    public async Task An_archive_with_the_named_checksum_is_installed_from_the_named_versions_address()
    {
        string old = Old("powershell", "leftover.txt");
        List<Uri> asked = Serve(Archive("PowerShellEditorServices/Start-EditorServices.ps1"));

        await Install("powershell");

        Assert.Equal($"https://github.com/PowerShell/PowerShellEditorServices/releases/download/v{ServerVersions.PowerShell}/PowerShellEditorServices.zip",
            Assert.Single(asked).ToString());
        Assert.Equal("new", File.ReadAllText(Path.Combine([Kind("powershell").Folder, .. PowerShellScript])));
        Assert.False(File.Exists(old));
        Assert.Equal([Kind("powershell").Folder], Directory.GetFileSystemEntries(LspServers.Root));
        Assert.False(File.Exists(Path.Combine(Kind("powershell").Folder, "download.zip")));
    }

    [Fact]
    public async Task An_archive_with_another_checksum_is_not_unpacked_and_the_old_server_stays()
    {
        string old = Old("powershell", PowerShellScript);
        Serve(Archive("PowerShellEditorServices/Start-EditorServices.ps1"), expected: false);

        InvalidDataException failed = await Assert.ThrowsAsync<InvalidDataException>(() => Install("powershell"));

        Assert.Contains("checksum differs", failed.Message);
        Assert.Contains("nothing was installed", failed.Message);
        OnlyTheOldOne("powershell", old);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, null)]
    [InlineData(HttpStatusCode.OK, "http://elsewhere.invalid/a.zip")]
    public async Task A_download_that_fails_or_leaves_https_installs_nothing(HttpStatusCode status, string? arrivedAt)
    {
        string old = Old("powershell", PowerShellScript);
        byte[] archive = Archive("PowerShellEditorServices/Start-EditorServices.ps1");
        LspServers.PowerShellHash = Convert.ToHexStringLower(SHA256.HashData(archive));
        Serve(new ByteArrayContent(archive), status, arrivedAt is null ? null : new Uri(arrivedAt));

        IOException failed = await Assert.ThrowsAsync<IOException>(() => Install("powershell"));

        Assert.Contains("Nothing was installed", failed.Message);
        OnlyTheOldOne("powershell", old);
    }

    [Fact]
    public async Task An_archive_with_an_entry_that_leaves_the_folder_is_refused()
    {
        string old = Old("powershell", PowerShellScript);
        Serve(Archive("PowerShellEditorServices/Start-EditorServices.ps1", "../../outside.txt"));

        await Assert.ThrowsAsync<IOException>(() => Install("powershell"));

        Assert.False(File.Exists(Path.Combine(scratch.Folder, "outside.txt")));
        OnlyTheOldOne("powershell", old);
    }

    [Fact]
    public async Task A_cancel_while_downloading_leaves_nothing()
    {
        string old = Old("powershell", PowerShellScript);
        TaskCompletionSource begun = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Serve(new StreamContent(new Endless(begun)));
        using CancellationTokenSource cancel = new();
        Task installing = Install("powershell", cancel.Token);
        await begun.Task.WaitAsync(TimeSpan.FromSeconds(20));

        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => installing.WaitAsync(TimeSpan.FromSeconds(20)));
        OnlyTheOldOne("powershell", old);
    }

    [Fact]
    public async Task A_download_that_stops_arriving_is_given_up_and_said_and_can_be_tried_again()
    {
        string old = Old("powershell", PowerShellScript);
        Serve(new StreamContent(new Endless(new TaskCompletionSource())));
        LspServers.Stalled = TimeSpan.FromMilliseconds(50);

        IOException failed = await Assert.ThrowsAsync<IOException>(() => Install("powershell").WaitAsync(TimeSpan.FromSeconds(20)));

        Assert.Contains("Nothing was installed.\n\nThe download stopped arriving.", failed.Message);
        OnlyTheOldOne("powershell", old);
        LspServers.Stalled = TimeSpan.FromSeconds(60);
        Serve(Archive("PowerShellEditorServices/Start-EditorServices.ps1"));
        await Install("powershell");
        Assert.Equal("new", File.ReadAllText(old));
    }

    /// <summary>A download that has begun and never ends.</summary>
    private sealed class Endless(TaskCompletionSource begun) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            begun.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancel);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancel) =>
            ReadAsync(buffer.AsMemory(offset, count), cancel).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Theory]
    [InlineData("bash", "bash-language-server", "bash-language-server")]
    [InlineData("yaml", "yaml-language-server", "yaml-language-server")]
    [InlineData("json", "vscode-langservers-extracted", "vscode-json-language-server")]
    public async Task Npm_is_given_ci_without_scripts_and_the_shipped_files_and_what_it_made_is_found(string id, string package, string command)
    {
        ScratchServers.Node(scratch.Tools);
        scratch.Npm($"install {package} {command}");
        string old = Old(id, "leftover.txt");

        await Install(id);

        string[] ci = ScratchServers.Starts(scratch.Tools).Single(start => start.Contains("ci"));
        // In a folder of its own beside the server's: no .npmrc of the open folder is read.
        Assert.StartsWith(Kind(id).Folder + ".new-", ci[0]);
        Assert.EndsWith("npm-cli.js", ci[1]);
        Assert.Equal(["ci", "--ignore-scripts", "--omit=dev", "--no-audit", "--no-fund"], ci[2..]);
        foreach (string file in new[] { "package.json", "package-lock.json" })
        {
            Assert.Equal(ServerVersions.File(id, file), File.ReadAllBytes(Path.Combine(scratch.Tools, "given-" + file)));
        }
        LspLaunch found = Kind(id).Find(scratch.Open)!;
        Assert.Equal(Path.Combine(Kind(id).Folder, "node_modules", package, "cli.js"), found.Arguments[0]);
        Assert.Equal(LspServers.Root, found.Folder);
        Assert.False(File.Exists(old));
        Assert.Equal([Kind(id).Folder], Directory.GetFileSystemEntries(LspServers.Root));
    }

    [Fact]
    public async Task What_npm_says_is_told_when_it_fails_and_the_old_server_stays()
    {
        ScratchServers.Node(scratch.Tools);
        scratch.Npm("fail EINTEGRITY-sha512");
        string old = Old("yaml", "node_modules", "yaml-language-server", "cli.js");

        IOException failed = await Assert.ThrowsAsync<IOException>(() => Install("yaml"));

        Assert.Contains("npm could not install yaml-language-server 2.0.0. Nothing was installed.", failed.Message);
        Assert.Contains("EINTEGRITY-sha512", failed.Message);
        OnlyTheOldOne("yaml", old);
    }

    [Theory]
    [InlineData("bash", "v18.19.0", "needs Node.js 20 or newer. You have 18.19.0.")]
    [InlineData("yaml", "v22.12.0", "needs Node.js 22.13 or newer. You have 22.12.0.")]
    [InlineData("json", "v20.11.1", "needs Node.js 22 or newer. You have 20.11.1.")]
    public async Task A_Node_that_is_too_old_is_said_before_npm_is_run(string id, string version, string words)
    {
        ScratchServers.Node(scratch.Tools, version);
        scratch.Npm("install x x");

        IOException failed = await Assert.ThrowsAsync<IOException>(() => Install(id));

        Assert.Contains(words, failed.Message);
        Assert.Equal(["--version"], Assert.Single(ScratchServers.Starts(scratch.Tools))[1..]);
        Assert.False(Directory.Exists(Kind(id).Folder));
        Assert.Empty(said);
    }

    [Fact]
    public async Task A_missing_npm_or_Node_is_said()
    {
        IOException noNpm = await Assert.ThrowsAsync<IOException>(() => Install("bash"));
        Assert.Contains("npm, which was not found", noNpm.Message);

        scratch.Npm("install x x");
        if (!OperatingSystem.IsWindows())
        {
            IOException noNode = await Assert.ThrowsAsync<IOException>(() => Install("bash"));
            Assert.Contains("Node.js was not found", noNode.Message);
        }
        else
        {
            // npm.cmd alone: its script is there, node is not.
            IOException noNode = await Assert.ThrowsAsync<IOException>(() => Install("bash"));
            Assert.Contains("needs Node.js 20 or newer, and Node.js was not found", noNode.Message);
        }
    }

    [Fact]
    public async Task A_cancel_ends_npm_and_what_it_started_and_leaves_nothing()
    {
        ScratchServers.Node(scratch.Tools);
        string ids = Path.Combine(scratch.Folder, "npm.ids");
        File.WriteAllText(Path.Combine(scratch.Folder, "placeholder"), string.Empty);
        scratch.Npm("wait x");
        File.WriteAllLines(Path.Combine(scratch.Tools, "npm.does"), ["wait", ids]);
        string old = Old("yaml", "node_modules", "yaml-language-server", "cli.js");
        using CancellationTokenSource cancel = new();
        Task installing = Install("yaml", cancel.Token);
        Fake.Until(() => File.Exists(ids), "npm to be running");

        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => installing.WaitAsync(TimeSpan.FromSeconds(30)));
        Fake.Until(() => Fake.Ids(ids).All(id => !Fake.Runs(id)), "npm and its child to go");
        OnlyTheOldOne("yaml", old);
    }

    [Fact]
    public async Task A_folder_a_program_is_still_using_is_left_as_it_was_and_said_so()
    {
        // Linux renames a folder with a file open in it.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        string old = Old("powershell", PowerShellScript);
        Serve(Archive("PowerShellEditorServices/Start-EditorServices.ps1"));
        IOException failed;
        using (new FileStream(old, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            failed = await Assert.ThrowsAsync<IOException>(() => Install("powershell"));
        }

        Assert.Contains("a program is still using the folder", failed.Message);
        Assert.Contains("Nothing was changed", failed.Message);
        OnlyTheOldOne("powershell", old);
    }

    [Fact]
    public void A_server_installed_before_at_another_version_is_still_found()
    {
        ScratchServers.Node(scratch.Tools, "v18.0.0");
        string package = Path.Combine(Kind("yaml").Folder, "node_modules", "yaml-language-server");
        Directory.CreateDirectory(package);
        File.WriteAllText(Path.Combine(package, "package.json"), """{"version":"1.0.0","bin":{"yaml-language-server":"cli.js"}}""");
        File.WriteAllText(Path.Combine(package, "cli.js"), string.Empty);

        Assert.Equal(Path.Combine(package, "cli.js"), Kind("yaml").Find(scratch.Open)!.Arguments[0]);
    }

    [Fact]
    public void Each_question_before_installing_names_the_version_the_source_the_check_and_the_Node_needed()
    {
        string powershell = Kind("powershell").InstallNote;
        Assert.Contains($"PowerShell Editor Services {ServerVersions.PowerShell}", powershell);
        Assert.Contains("GitHub", powershell);
        Assert.Contains("checked against the checksum", powershell);
        foreach ((string id, string wanted, string node) in new[]
        {
            ("bash", "bash-language-server 5.8.1", "20"),
            ("yaml", "yaml-language-server 2.0.0", "22.13"),
            ("json", "vscode-langservers-extracted 4.10.0", "22"),
        })
        {
            string note = Kind(id).InstallNote;
            Assert.Contains(wanted, note);
            Assert.Contains("npm registry", note);
            Assert.Contains("checked against the list that ships with Nibbles", note);
            Assert.Contains($"Node.js {node} or newer", note);
        }
    }

    [Theory]
    [InlineData("bash")]
    [InlineData("yaml")]
    [InlineData("json")]
    public void Every_locked_package_has_a_hash_and_the_registrys_address_and_only_one_known_has_a_script(string id)
    {
        JsonObject packages = JsonNode.Parse(ServerVersions.File(id, "package-lock.json"))!["packages"]!.AsObject();
        JsonObject wanted = JsonNode.Parse(ServerVersions.File(id, "package.json"))!["dependencies"]!.AsObject();
        (string name, JsonNode? version) = Assert.Single(wanted);
        Assert.Equal(version!.GetValue<string>(), packages["node_modules/" + name]!["version"]!.GetValue<string>());
        Assert.True(packages.Count > 1);
        foreach ((string path, JsonNode? package) in packages.Where(package => package.Key.Length > 0))
        {
            Assert.True(package!["integrity"]?.GetValue<string>().StartsWith("sha512-", StringComparison.Ordinal) == true, $"{path} has no SHA-512");
            Assert.True(package["resolved"]?.GetValue<string>().StartsWith("https://registry.npmjs.org/", StringComparison.Ordinal) == true, $"{path} is not from the registry");
            Assert.True(package["hasInstallScript"] is null || path == "node_modules/core-js", $"{path} has an install script, which Nibbles does not run");
        }
    }
}
