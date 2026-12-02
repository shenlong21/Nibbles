using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Lsp;

/// <summary>How to start a server: the program and its arguments. A server that does not speak over its standard streams
/// (PowerShell Editor Services, which opens a named pipe) names, in the file <paramref name="SessionFile"/>, the pipe to connect to.</summary>
public sealed record LspLaunch(string File, IReadOnlyList<string> Arguments, string? SessionFile = null)
{
    public ProcessStartInfo ToStart(string workingFolder)
    {
        ProcessStartInfo start = new(File) { WorkingDirectory = workingFolder };
        foreach (string argument in Arguments)
        {
            start.ArgumentList.Add(argument);
        }
        return start;
    }
}

/// <summary>A language server Nibbles knows: which files it serves, where it is found, and how it is installed. Nothing is
/// bundled: a server is found on the path or in Nibbles' own folder of servers, and is downloaded only when the user says so.</summary>
public sealed class LspServerKind
{
    private readonly Func<LspServerKind, LspLaunch?> find;
    private readonly Func<LspServerKind, IProgress<string>, CancellationToken, Task> install;

    internal LspServerKind(string id, string name, string[] extensions, Func<string, string> languageId, string installNote,
        Func<LspServerKind, LspLaunch?> find, Func<LspServerKind, IProgress<string>, CancellationToken, Task> install)
    {
        Id = id;
        Name = name;
        Extensions = extensions;
        LanguageOf = languageId;
        InstallNote = installNote;
        this.find = find;
        this.install = install;
    }

    public string Id { get; }

    public string Name { get; }

    public IReadOnlyList<string> Extensions { get; }

    /// <summary>What installing does, in words for the user to read before they agree.</summary>
    public string InstallNote { get; }

    internal Func<string, string> LanguageOf { get; }

    /// <summary>Where this server's files go: a folder of Nibbles' own, in the user's local application data.</summary>
    public string Folder => Path.Combine(LspServers.Root, Id);

    public LspLaunch? Find() => find(this);

    public Task InstallAsync(IProgress<string> progress, CancellationToken cancel) => install(this, progress, cancel);

    public string LanguageId(string path) => LanguageOf(Path.GetExtension(path).ToLowerInvariant());
}

public static class LspServers
{
    private static readonly HttpClient Web = new();

    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nibbles", "servers");

    public static IReadOnlyList<LspServerKind> All { get; } =
    [
        new("powershell", "PowerShell Editor Services", [".ps1", ".psm1", ".psd1"], _ => "powershell",
            "Downloads PowerShellEditorServices.zip from the project's GitHub releases (github.com/PowerShell/PowerShellEditorServices, MIT) into Nibbles' own folder. It runs on PowerShell, which is already installed.",
            FindPowerShell, InstallPowerShell),
        Npm("bash", "Bash Language Server", [".sh", ".bash", ".zsh"], _ => "shellscript", "bash-language-server", "bash-language-server", ["start"]),
        Npm("yaml", "YAML Language Server", [".yml", ".yaml"], _ => "yaml", "yaml-language-server", "yaml-language-server", ["--stdio"]),
        Npm("json", "JSON Language Server", [".json", ".jsonc"], ext => ext == ".jsonc" ? "jsonc" : "json",
            "vscode-langservers-extracted", "vscode-json-language-server", ["--stdio"]),
    ];

    /// <summary>The server that serves a file, by its extension; null where there is none.</summary>
    public static LspServerKind? For(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return All.FirstOrDefault(kind => kind.Extensions.Contains(extension));
    }

    // ---- PowerShell ----

    private static string? PowerShellHost() => OnPath("pwsh") ?? OnPath("powershell");

    private static LspLaunch? FindPowerShell(LspServerKind kind)
    {
        string script = Path.Combine(kind.Folder, "PowerShellEditorServices", "Start-EditorServices.ps1");
        string? host = PowerShellHost();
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
        string command = $"& '{script}' -HostName 'Nibbles' -HostProfileId 'nibbles' -HostVersion '0.1.0' "
            + $"-BundledModulesPath '{kind.Folder}' -LogPath '{Path.Combine(logs, "server.log")}' "
            + $"-SessionDetailsPath '{session}' -FeatureFlags @() -AdditionalModules @() -LogLevel Warning -LanguageServicePipeName '{pipe}'";
        return new LspLaunch(host, ["-NoLogo", "-NoProfile", "-Command", command], session);
    }

    private static async Task InstallPowerShell(LspServerKind kind, IProgress<string> progress, CancellationToken cancel)
    {
        const string Address = "https://github.com/PowerShell/PowerShellEditorServices/releases/latest/download/PowerShellEditorServices.zip";
        Directory.CreateDirectory(kind.Folder);
        string zip = Path.Combine(kind.Folder, "download.zip");
        progress.Report("Downloading PowerShell Editor Services…");
        await using (Stream from = await Web.GetStreamAsync(Address, cancel))
        await using (FileStream to = File.Create(zip))
        {
            await from.CopyToAsync(to, cancel);
        }
        progress.Report("Unpacking…");
        // Unpacking is many files: off the thread the window is drawn on.
        await Task.Run(() => ZipFile.ExtractToDirectory(zip, kind.Folder, overwriteFiles: true), cancel);
        File.Delete(zip);
    }

    // ---- npm ----

    private static LspServerKind Npm(string id, string name, string[] extensions, Func<string, string> languageId,
        string package, string command, string[] arguments) =>
        new(id, name, extensions, languageId,
            $"Runs: npm install --prefix \"{Path.Combine(Root, id)}\" {package}. The package comes from the npm registry, and needs Node.js.",
            kind => FindNpm(kind, package, command, arguments),
            (kind, progress, cancel) => InstallNpm(kind, package, progress, cancel));

    private static LspLaunch? FindNpm(LspServerKind kind, string package, string command, string[] arguments)
    {
        // The copy Nibbles installed: run its script with node, which needs no shell.
        string? node = OnPath("node");
        string packageFolder = Path.Combine(kind.Folder, "node_modules", package);
        if (node is not null && ScriptOf(packageFolder, command) is { } script)
        {
            return new LspLaunch(node, [script, .. arguments]);
        }
        // One the user installed themselves: found on the path (a .cmd shim on Windows, run by the shell).
        if (OperatingSystem.IsWindows() && OnPath(command, ".cmd") is { } shim)
        {
            return new LspLaunch("cmd.exe", ["/c", shim, .. arguments]);
        }
        return OnPath(command) is { } program ? new LspLaunch(program, arguments) : null;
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

    private static async Task InstallNpm(LspServerKind kind, string package, IProgress<string> progress, CancellationToken cancel)
    {
        Directory.CreateDirectory(kind.Folder);
        progress.Report($"Installing {package} with npm…");
        ProcessStartInfo start = OperatingSystem.IsWindows()
            ? new("cmd.exe") { ArgumentList = { "/c", "npm" } }
            : new("npm");
        foreach (string argument in new[] { "install", "--prefix", kind.Folder, "--no-fund", "--no-audit", package })
        {
            start.ArgumentList.Add(argument);
        }
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        using Process npm = Process.Start(start) ?? throw new IOException("npm did not start.");
        Task<string> errors = npm.StandardError.ReadToEndAsync(cancel);
        _ = npm.StandardOutput.ReadToEndAsync(cancel);
        await npm.WaitForExitAsync(cancel);
        if (npm.ExitCode != 0)
        {
            string said = (await errors).Trim();
            throw new IOException(said.Length > 0 ? said[^Math.Min(said.Length, 400)..] : $"npm ended with {npm.ExitCode}.");
        }
    }

    /// <summary>Where a program is on the path, by its name (and extension, if one is wanted); null if it is not.</summary>
    public static string? OnPath(string name, string? extension = null)
    {
        string[] extensions = extension is not null
            ? [extension]
            : OperatingSystem.IsWindows() ? [".exe"] : [string.Empty];
        foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (string suffix in extensions)
            {
                try
                {
                    string candidate = Path.Combine(folder.Trim('"'), name + suffix);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch (ArgumentException)
                {
                    // A path with characters that are not allowed.
                }
            }
        }
        return null;
    }
}
