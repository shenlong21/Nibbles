using Nibbles.Core.Files;
using Nibbles.Core.Programs;
using Nibbles.Core.State;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Lsp;

/// <summary>How to start a server: the program and its arguments. A server that does not speak over its standard streams
/// (PowerShell Editor Services, which opens a named pipe) names, in the file <paramref name="SessionFile"/>, the pipe to connect to.
/// <paramref name="Folder"/> is where it runs, for one that must not run in the folder that is open: what an npm server
/// and the shims before it look up by the current folder is then not the project's.</summary>
public sealed record LspLaunch(string File, IReadOnlyList<string> Arguments, string? SessionFile = null, string? Folder = null)
{
    /// <summary>How it is started for a folder that is open, or (null) with none: then it runs in Nibbles' data folder, not
    /// wherever Nibbles happens to. A batch file goes through cmd.exe.</summary>
    public ProcessStartInfo ToStart(string? openFolder)
    {
        ProcessStartInfo start = Command(File, Arguments);
        start.WorkingDirectory = Folder ?? openFolder ?? DataFolder.Root;
        if (Folder is not null)
        {
            start.Environment["PATH"] = string.Join(Path.PathSeparator, ProgramPaths.Folders(LspServers.SearchPath, openFolder));
        }
        return start;
    }

    internal static ProcessStartInfo Command(string program, IEnumerable<string> words)
    {
        if (WindowsCommandLine.IsBatch(program))
        {
            // cmd.exe reads its line by its own rules: one made for it, not a list .NET would paste by others.
            return new ProcessStartInfo(WindowsCommandLine.Cmd) { Arguments = WindowsCommandLine.ThroughCmd(program, words) };
        }
        return new ProcessStartInfo(program, words);
    }
}

/// <summary>A language server Nibbles knows: where it is found and how it is installed (which files it serves is each
/// language's, in <see cref="Files.Languages"/>). Nothing is
/// bundled: a server is found on the path or in Nibbles' own folder of servers, and is downloaded only when the user says so.</summary>
public sealed class LspServerKind
{
    private readonly Func<LspServerKind, string?, LspLaunch?> find;
    private readonly Func<LspServerKind, IProgress<string>, string?, CancellationToken, Task> install;

    internal LspServerKind(string id, string name, string installNote,
        Func<LspServerKind, string?, LspLaunch?> find, Func<LspServerKind, IProgress<string>, string?, CancellationToken, Task> install)
    {
        Id = id;
        Name = name;
        InstallNote = installNote;
        this.find = find;
        this.install = install;
    }

    public string Id { get; }

    public string Name { get; }

    /// <summary>What installing does, in words for the user to read before they agree.</summary>
    public string InstallNote { get; }

    /// <summary>Where this server's files go: a folder of Nibbles' own, in the user's local application data.</summary>
    public string Folder => Path.Combine(LspServers.Root, Id);

    /// <summary>How to start it, or null where it is not installed. <paramref name="openFolder"/> is never looked in for a
    /// program.</summary>
    public LspLaunch? Find(string? openFolder) => find(this, openFolder);

    /// <summary>Installs the version Nibbles names. A failure or a cancel leaves what was there as it was.</summary>
    /// <exception cref="IOException">It could not be downloaded, run or put in place; the words are for the person.</exception>
    /// <exception cref="InvalidDataException">The download is not the one expected.</exception>
    /// <exception cref="OperationCanceledException">Cancelled; all it started has been ended.</exception>
    public Task InstallAsync(IProgress<string> progress, string? openFolder, CancellationToken cancel) =>
        Task.Run(() => install(this, progress, openFolder, cancel), cancel);

    /// <summary>A file's language's id in the protocol.</summary>
    public static string LanguageId(string path) => Languages.Of(path) is { } language ? language.ProtocolId ?? language.Id : "plaintext";
}

public static class LspServers
{
    private static readonly TimeSpan AskNode = TimeSpan.FromSeconds(30);

    /// <summary>How much of what npm said is shown.</summary>
    private const int Said = 800;

    public static string Root { get; internal set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nibbles", "servers");

    /// <summary>What downloads; a test puts its own in place of the web.</summary>
    internal static HttpClient Web { get; set; } = new();

    /// <summary>The checksum a downloaded PowerShell Editor Services must have; a test names its own archive's.</summary>
    internal static string PowerShellHash { get; set; } = ServerVersions.PowerShellSha256;

    /// <summary>How long a download may bring nothing before it is given up; a test's own is short.</summary>
    internal static TimeSpan Stalled { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>Stands for the PATH in a test; null for the PATH.</summary>
    internal static string? SearchPath { get; set; }

    /// <summary>Nibbles' own version, without the commit a build adds after it.</summary>
    internal static string Version { get; } = typeof(LspServers).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    private static readonly Uri PowerShellArchive = new(
        $"https://github.com/PowerShell/PowerShellEditorServices/releases/download/v{ServerVersions.PowerShell}/PowerShellEditorServices.zip");

    public static IReadOnlyList<LspServerKind> All { get; } =
    [
        new("powershell", "PowerShell Editor Services",
            $"Downloads PowerShell Editor Services {ServerVersions.PowerShell} (about 20 MB) from the project's releases on GitHub "
            + "(github.com/PowerShell/PowerShellEditorServices, MIT) into Nibbles' own folder. The download is checked against the "
            + "checksum Nibbles holds for this version before it is unpacked. It runs on PowerShell, which is already installed.",
            FindPowerShell, InstallPowerShell),
        Npm("bash", "Bash Language Server", "bash-language-server", "bash-language-server", ["start"]),
        Npm("yaml", "YAML Language Server", "yaml-language-server", "yaml-language-server", ["--stdio"]),
        Npm("json", "JSON Language Server", "vscode-langservers-extracted", "vscode-json-language-server", ["--stdio"]),
    ];

    /// <summary>The server that serves a file's language; null where it has none.</summary>
    public static LspServerKind? For(string path) =>
        Languages.Of(path)?.Server is { } id ? All.FirstOrDefault(kind => kind.Id == id) : null;

    private static string? Program(string name, string? openFolder) => ProgramPaths.Find(name, openFolder, SearchPath);

    // ---- PowerShell ----

    private static string Script(string folder) => Path.Combine(folder, "PowerShellEditorServices", "Start-EditorServices.ps1");

    private static LspLaunch? FindPowerShell(LspServerKind kind, string? openFolder)
    {
        string script = Script(kind.Folder);
        string? host = Program("pwsh", openFolder) ?? Program("powershell", openFolder);
        if (host is null || !File.Exists(script))
        {
            return null;
        }
        string logs = Path.Combine(kind.Folder, "logs");
        Directory.CreateDirectory(logs);
        // Its standard streams do not carry the language server (they are not read when it is started this way): it opens a
        // named pipe, and tells where in the session file it wrote.
        string session = Path.Combine(logs, $"session-{Guid.NewGuid():N}.json");
        string pipe = $"nibbles-{Guid.NewGuid():N}";
        // PowerShell's version type takes numbers and dots alone.
        string command = $"& {Quoted(script)} -HostName 'Nibbles' -HostProfileId 'nibbles' -HostVersion '{Version.Split('-')[0]}' "
            + $"-BundledModulesPath {Quoted(kind.Folder)} -LogPath {Quoted(Path.Combine(logs, "server.log"))} "
            + $"-SessionDetailsPath {Quoted(session)} -FeatureFlags @() -AdditionalModules @() -LogLevel Warning -LanguageServicePipeName '{pipe}'";
        return new LspLaunch(host, ["-NoLogo", "-NoProfile", "-Command", command], session);
    }

    private static string Quoted(string path) => $"'{path.Replace("'", "''", StringComparison.Ordinal)}'";

    private static async Task InstallPowerShell(LspServerKind kind, IProgress<string> progress, string? openFolder, CancellationToken cancel)
    {
        string what = $"{kind.Name} {ServerVersions.PowerShell}";
        using FreshFolder fresh = FreshFolder.For(kind.Folder);
        string zip = Path.Combine(fresh.Path, "download.zip");
        progress.Report($"Downloading {what}…");
        string hash;
        try
        {
            hash = await DownloadAsync(PowerShellArchive, zip, cancel);
        }
        catch (Exception failed) when (failed is HttpRequestException or IOException
            || (failed is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            throw new IOException($"{what} could not be downloaded. Nothing was installed.\n\n{failed.Message}", failed);
        }
        if (!hash.Equals(PowerShellHash, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"The download is not the {what} Nibbles expects: its checksum differs. It was removed, "
                + "and nothing was installed. Try again; if it happens again, your connection or the release has been changed.");
        }
        progress.Report("Unpacking…");
        ZipFile.ExtractToDirectory(zip, fresh.Path);
        File.Delete(zip);
        await PutInPlaceAsync(kind, fresh, Script(fresh.Path), cancel);
    }

    /// <summary>Writes an https address into a file, and gives the SHA-256 of what was written.</summary>
    private static async Task<string> DownloadAsync(Uri address, string file, CancellationToken cancel)
    {
        using HttpResponseMessage answer = await Web.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, cancel);
        // .NET follows no redirect from https to http; this holds it however the answer came.
        if (answer.RequestMessage?.RequestUri is { } from && from.Scheme != Uri.UriSchemeHttps)
        {
            throw new IOException("The download was sent on to an address that is not https.");
        }
        answer.EnsureSuccessStatusCode();
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using Stream body = await answer.Content.ReadAsStreamAsync(cancel);
        await using FileStream to = File.Create(file);
        byte[] part = new byte[81920];
        // The client's own limit is only for the answer to begin.
        using CancellationTokenSource stalled = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        try
        {
            while (true)
            {
                stalled.CancelAfter(Stalled);
                int count = await body.ReadAsync(part, stalled.Token);
                if (count == 0)
                {
                    return Convert.ToHexString(hash.GetHashAndReset());
                }
                hash.AppendData(part, 0, count);
                await to.WriteAsync(part.AsMemory(0, count), cancel);
            }
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new IOException("The download stopped arriving.");
        }
    }

    private static async Task PutInPlaceAsync(LspServerKind kind, FreshFolder fresh, string made, CancellationToken cancel)
    {
        if (!File.Exists(made))
        {
            throw new IOException($"What was installed does not hold {Path.GetFileName(made)}. Nothing was changed.");
        }
        cancel.ThrowIfCancellationRequested();
        try
        {
            await fresh.TakeAsync(cancel);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"{kind.Name} could not be put in place: a program is still using the folder {kind.Folder}. "
                + "Nothing was changed. Close Nibbles, open it again and install once more.", failed);
        }
    }

    // ---- npm ----

    private static LspServerKind Npm(string id, string name, string package, string command, string[] arguments)
    {
        string version = ServerVersions.Of(id, package);
        return new(id, name,
            $"Installs {package} {version}, and the packages it depends on, into Nibbles' own folder with npm. They come from the "
            + "npm registry (registry.npmjs.org, or the one your npm is set to), and each is checked against the list that ships "
            + $"with Nibbles. None of their install scripts is run. It needs Node.js {Shown(ServerVersions.Node(id))} or newer.",
            (kind, openFolder) => FindNpm(kind, openFolder, package, command, arguments),
            (kind, progress, openFolder, cancel) => InstallNpm(kind, $"{package} {version}", package, command, progress, openFolder, cancel));
    }

    private static LspLaunch? FindNpm(LspServerKind kind, string? openFolder, string package, string command, string[] arguments)
    {
        // The copy Nibbles installed: run its script with node, which needs no shell.
        string? node = Program("node", openFolder);
        if (node is not null && ScriptOf(Path.Combine(kind.Folder, "node_modules", package), command) is { } script)
        {
            return new LspLaunch(node, [script, .. arguments], Folder: Root);
        }
        // One the user installed themselves: found on the path (on Windows a .cmd shim, run by cmd.exe).
        string? own = (OperatingSystem.IsWindows() ? ProgramPaths.Batch(command, openFolder, SearchPath) : null)
            ?? Program(command, openFolder);
        return own is null ? null : new LspLaunch(own, arguments, Folder: Root);
    }

    /// <summary>The script a package's "bin" names for a command, as a full path.</summary>
    private static string? ScriptOf(string packageFolder, string command)
    {
        string manifest = Path.Combine(packageFolder, "package.json");
        if (!File.Exists(manifest))
        {
            return null;
        }
        try
        {
            JsonNode? bin = JsonNode.Parse(File.ReadAllText(manifest))?["bin"];
            string? relative = bin switch
            {
                JsonValue text => text.GetValue<string>(),
                JsonObject map => map[command]?.GetValue<string>(),
                _ => null,
            };
            string? full = relative is null ? null : Path.GetFullPath(Path.Combine(packageFolder, relative));
            return full is not null && File.Exists(full) ? full : null;
        }
        catch (Exception failed) when (failed is IOException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>npm, with these words. On Windows it is a batch file, so where its script is found node runs it, with no
    /// cmd.exe between.</summary>
    private static ProcessStartInfo? NpmCommand(string? openFolder, params string[] words)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Program("npm", openFolder) is { } npm ? LspLaunch.Command(npm, words) : null;
        }
        string? batch = ProgramPaths.Batch("npm", openFolder, SearchPath);
        string? node = Program("node", openFolder);
        string? script = new[] { batch, node }.OfType<string>()
            .Select(beside => Path.Combine(Path.GetDirectoryName(beside)!, "node_modules", "npm", "bin", "npm-cli.js"))
            .FirstOrDefault(File.Exists);
        if (node is not null && script is not null)
        {
            return LspLaunch.Command(node, [script, .. words]);
        }
        return batch is null ? null : LspLaunch.Command(batch, words);
    }

    private static async Task InstallNpm(LspServerKind kind, string what, string package, string command,
        IProgress<string> progress, string? openFolder, CancellationToken cancel)
    {
        // What is missing or too old is said before anything is fetched.
        ProcessStartInfo npm = NpmCommand(openFolder, "ci", "--ignore-scripts", "--omit=dev", "--no-audit", "--no-fund")
            ?? throw new IOException($"{kind.Name} is installed with npm, which was not found. Install Node.js, then try again.");
        Version needed = ServerVersions.Node(kind.Id);
        string node = Program("node", openFolder)
            ?? throw new IOException($"{kind.Name} needs Node.js {Shown(needed)} or newer, and Node.js was not found. Install it, then try again.");

        using FreshFolder fresh = FreshFolder.For(kind.Folder);
        ChildResult asked = await RunAsync(LspLaunch.Command(node, ["--version"]), fresh.Path, openFolder, ChildLimit.Whole(AskNode), cancel);
        if (!System.Version.TryParse(asked.Output.Trim().TrimStart('v').Split('-')[0], out Version? has))
        {
            throw new IOException($"Node.js did not say its version, so {kind.Name} was not installed. It needs {Shown(needed)} or newer.");
        }
        if (has < needed)
        {
            throw new IOException($"{kind.Name} needs Node.js {Shown(needed)} or newer. You have {asked.Output.Trim().TrimStart('v')}. "
                + "Nothing was downloaded. Install a newer Node.js, then try again.");
        }
        foreach (string file in new[] { "package.json", "package-lock.json" })
        {
            AtomicFile.Write(Path.Combine(fresh.Path, file), ServerVersions.File(kind.Id, file));
        }
        progress.Report($"Installing {what} with npm…");
        // No limit: npm says nothing until it is done, so a limit would end a slow line's install; a network that does not
        // answer npm gives up on by itself. Closing the window cancels it.
        ChildResult ran = await RunAsync(npm, fresh.Path, openFolder, ChildLimit.None, cancel);
        if (ran.ExitCode != 0)
        {
            string said = (ran.Errors.Trim().Length > 0 ? ran.Errors : ran.Output).Trim();
            throw new IOException($"npm could not install {what}. Nothing was installed.\n\n"
                + (said.Length > 0 ? said[^Math.Min(said.Length, Said)..] : $"npm ended with {ran.ExitCode}."));
        }
        string made = Path.Combine(fresh.Path, "node_modules", package);
        await PutInPlaceAsync(kind, fresh, ScriptOf(made, command) ?? Path.Combine(made, "package.json"), cancel);
    }

    private static async Task<ChildResult> RunAsync(ProcessStartInfo start, string folder, string? openFolder, ChildLimit limit,
        CancellationToken cancel)
    {
        start.WorkingDirectory = folder;
        start.Environment["PATH"] = string.Join(Path.PathSeparator, ProgramPaths.Folders(SearchPath, openFolder));
        try
        {
            return await ChildProcesses.RunAsync(start, openFolder, limit, cancel: cancel);
        }
        catch (ChildEndedException ended) when (ended.Why == ChildEnd.Cancelled)
        {
            throw new OperationCanceledException(cancel);
        }
        catch (Exception failed) when (failed is ChildEndedException or Win32Exception)
        {
            throw new IOException(failed.Message, failed);
        }
    }

    private static string Shown(Version version) => version.Minor == 0 ? $"{version.Major}" : $"{version.Major}.{version.Minor}";
}
