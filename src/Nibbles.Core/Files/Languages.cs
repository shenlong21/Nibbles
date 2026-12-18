using Nibbles.Core.Scripts;

namespace Nibbles.Core.Files;

/// <summary>A kind of file Nibbles knows, and all it knows of it: its name, the extensions (or whole names) it goes by, its
/// icon and colour, its language server, the shell that runs it, and what the editor does for it. A new language is one
/// entry in <see cref="Languages.All"/>.</summary>
/// <param name="Id">Its id, which nothing shows.</param>
/// <param name="Name">Its name, as the status bar shows it.</param>
/// <param name="Extensions">The extensions it goes by, lower case with their dot.</param>
/// <param name="Icon">Its icon's name (FileIcon.<c>Icon</c> in the Ui's icons).</param>
/// <param name="Tint">Its icon's colour, a hue of the theme's file colours (blue, cyan, green, yellow, red, purple, grey).</param>
public sealed record Language(string Id, string Name, IReadOnlyList<string> Extensions, string Icon, string Tint)
{
    /// <summary>Whole file names it goes by, lower case (<c>.gitignore</c>), which come before any extension.</summary>
    public IReadOnlyList<string> FileNames { get; init; } = [];

    /// <summary>The id of its language server (<see cref="Lsp.LspServers"/>), if it has one.</summary>
    public string? Server { get; init; }

    /// <summary>Its id in the language server protocol (<c>shellscript</c>), its own id where that is the same.</summary>
    public string? ProtocolId { get; init; }

    /// <summary>What starts a comment to a line's end, if it has one.</summary>
    public string? LineComment { get; init; }

    /// <summary>What a comment of any length is written between, if it has that.</summary>
    public (string Start, string End)? BlockComment { get; init; }

    /// <summary>What a documentation comment starts with (<c>///</c>, <c>/**</c>), if it has such; each is the start of a
    /// comment's first line.</summary>
    public IReadOnlyList<string> DocComment { get; init; } = [];

    /// <summary>The shell a file of it runs in (Run Script, the gutter's run mark), if it runs.</summary>
    public ShellType? Runs { get; init; }

    /// <summary>Whether a file of it, on a server, is a script that can be run there as <c>./name</c>.</summary>
    public bool RunsOnServer { get; init; }

    /// <summary>JSON: checked as it is typed, folded by its braces, laid out by Format JSON.</summary>
    public bool Json { get; init; }

    /// <summary>JSON that may hold comments (<c>.jsonc</c>).</summary>
    public bool Comments { get; init; }

    /// <summary>Markdown: a preview, and folded by its headings.</summary>
    public bool Markdown { get; init; }
}

/// <summary>The one list of the kinds of file Nibbles knows (<see cref="Language"/>), and the one place a file's extension
/// is read: every other place asks <see cref="Of"/>. A rule test fails an extension read anywhere else.</summary>
public static class Languages
{
    // Declared before All, which reads it as it is made.
    private static readonly string[] PowerShellDocs = ["<#", "##"];

    public static IReadOnlyList<Language> All { get; } =
    [
        new("powershell", "PowerShell", [".ps1"], "PowerShell", "blue") { Server = "powershell", Runs = ShellType.PowerShell, LineComment = "#", BlockComment = ("<#", "#>"), DocComment = PowerShellDocs },
        new("powershell-module", "PowerShell Module", [".psm1", ".psd1"], "PowerShell", "blue") { Server = "powershell", ProtocolId = "powershell", LineComment = "#", BlockComment = ("<#", "#>"), DocComment = PowerShellDocs },
        new("bash", "Shell Script", [".sh", ".bash"], "Terminal", "green") { Server = "bash", ProtocolId = "shellscript", Runs = ShellType.GitBash, RunsOnServer = true, LineComment = "#" },
        new("zsh", "Zsh", [".zsh"], "Terminal", "green") { Server = "bash", ProtocolId = "shellscript", LineComment = "#" },
        new("batch", "Batch", [".cmd", ".bat"], "Terminal", "green") { LineComment = "REM" },
        new("markdown", "Markdown", [".md", ".markdown"], "Markdown", "blue") { Markdown = true, BlockComment = ("<!--", "-->") },
        new("json", "JSON", [".json"], "Json", "cyan") { Server = "json", Json = true },
        new("jsonc", "JSON with Comments", [".jsonc"], "Json", "cyan") { Server = "json", Json = true, Comments = true, LineComment = "//", BlockComment = ("/*", "*/") },
        new("yaml", "YAML", [".yml", ".yaml"], "Yaml", "red") { Server = "yaml", LineComment = "#" },
        new("csharp", "C#", [".cs"], "CSharp", "blue") { LineComment = "//", BlockComment = ("/*", "*/"), DocComment = ["///", "/**"] },
        new("msbuild", "MSBuild", [".csproj", ".props", ".targets", ".sln", ".slnx"], "Stack", "purple") { BlockComment = ("<!--", "-->") },
        new("toml", "TOML", [".toml"], "Config", "yellow") { LineComment = "#" },
        new("ini", "INI", [".ini"], "Config", "yellow") { LineComment = ";" },
        new("dotenv", "Environment", [".env"], "Config", "yellow") { LineComment = "#" },
        new("config", "Config", [".config"], "Config", "yellow") { BlockComment = ("<!--", "-->") },
        new("xml", "XML", [".xml", ".axaml", ".xaml"], "Code", "yellow") { BlockComment = ("<!--", "-->") },
        new("html", "HTML", [".html"], "Code", "yellow") { BlockComment = ("<!--", "-->") },
        new("javascript", "JavaScript", [".js"], "Code", "yellow") { LineComment = "//", BlockComment = ("/*", "*/"), DocComment = ["/**"] },
        new("typescript", "TypeScript", [".ts"], "Code", "yellow") { LineComment = "//", BlockComment = ("/*", "*/"), DocComment = ["/**"] },
        new("python", "Python", [".py"], "Code", "yellow") { LineComment = "#" },
        new("git", "Git", [], "Git", "red") { FileNames = [".gitignore", ".gitattributes", ".gitmodules"], LineComment = "#" },
        new("image", "Image", [".png", ".jpg", ".jpeg", ".gif", ".ico", ".svg"], "Image", "purple"),
        new("archive", "Archive", [".zip", ".gz", ".7z", ".nupkg"], "Archive", "grey"),
        new("binary", "Binary", [".exe", ".dll", ".pdb"], "Binary", "grey"),
        new("lock", "Lock", [".lock"], "Lock", "grey"),
    ];

    /// <summary>A file's extension, lower case with its dot; empty where it has none.</summary>
    public static string Extension(string path) => Path.GetExtension(path).ToLowerInvariant();

    /// <summary>The kind of a file, by its whole name, else its extension; null for one Nibbles does not know.</summary>
    public static Language? Of(string path)
    {
        string name = Path.GetFileName(path).ToLowerInvariant();
        string extension = Extension(path);
        return All.FirstOrDefault(language => language.FileNames.Contains(name))
            ?? All.FirstOrDefault(language => language.Extensions.Contains(extension));
    }

    /// <summary>Whether a file is known by its whole name (<c>.gitignore</c>), which nothing else about its name overrides.</summary>
    public static bool ByName(string path) => All.Any(language => language.FileNames.Contains(Path.GetFileName(path).ToLowerInvariant()));

    /// <summary>The extension a script for a shell is written with (a selection run on its own).</summary>
    public static string ScriptExtension(ShellType shell) => All.First(language => language.Runs == shell).Extensions[0];
}
