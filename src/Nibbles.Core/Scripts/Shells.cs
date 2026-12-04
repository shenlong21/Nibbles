using System.Text;
using Nibbles.Core.Files;

namespace Nibbles.Core.Scripts;

public enum ShellType
{
    PowerShell,
    GitBash,
}

/// <summary>A program and its arguments, to start in a terminal.</summary>
public sealed record LaunchCommand(string Program, IReadOnlyList<string> Arguments);

/// <summary>Where Windows' shells are, and how a script is run in one.</summary>
public static class Shells
{
    public static string Name(ShellType type) => type == ShellType.PowerShell ? "PowerShell" : "Git Bash";

    /// <summary>The shell a script runs in, by its extension; null for a file that is not run.</summary>
    public static ShellType? ForScript(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".ps1" => ShellType.PowerShell,
        ".sh" or ".bash" => ShellType.GitBash,
        _ => null,
    };

    /// <summary>The shell's program, or null where it is not installed.</summary>
    public static string? Find(ShellType type)
    {
        if (type == ShellType.PowerShell)
        {
            string system = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            return OnPath("pwsh.exe") ?? (File.Exists(system) ? system : null);
        }

        // Git's bash, not the bash.exe of System32, which is WSL's.
        List<string> installs = [];
        if (OnPath("git.exe") is { } git && Path.GetDirectoryName(Path.GetDirectoryName(git)) is { } root)
        {
            installs.Add(root);
        }
        installs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git"));
        installs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Git"));
        return installs.Select(folder => Path.Combine(folder, "bin", "bash.exe")).FirstOrDefault(File.Exists);
    }

    /// <summary>An interactive shell.</summary>
    public static LaunchCommand? Open(ShellType type) => Find(type) is not { } program
        ? null
        : new LaunchCommand(program, type == ShellType.PowerShell ? ["-NoLogo"] : ["--login", "-i"]);

    /// <summary>A shell that runs the script and then stays, so its output can be read and worked with. The script's path
    /// is an argument of its own, never part of a command's text, so no character in it is read as code.</summary>
    public static LaunchCommand? Run(ShellType type, string script) => Find(type) is not { } program
        ? null
        : new LaunchCommand(program, type == ShellType.PowerShell
            ? ["-NoLogo", "-NoExit", "-File", script]
            : ["--login", "-c", "bash \"$1\"; echo; echo \"[finished with exit code $?]\"; exec bash -i", "nibbles", script]);

    /// <summary>Writes a selection out as a script of its own, for <see cref="Run"/>.</summary>
    public static string WriteSelection(ShellType type, string folder, string text)
    {
        Directory.CreateDirectory(folder);
        bool powershell = type == ShellType.PowerShell;
        string path = Path.Combine(folder, $"selection-{Guid.NewGuid():N}{(powershell ? ".ps1" : ".sh")}");
        // Windows PowerShell reads a script without a byte order mark as ANSI; bash reads neither a mark nor CRLF.
        AtomicFile.Write(path, powershell ? text : text.ReplaceLineEndings("\n") + "\n", new UTF8Encoding(powershell));
        return path;
    }

    internal static string? OnPath(string file) =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(Path.IsPathFullyQualified)
            .Select(folder => Path.Combine(folder, file))
            .FirstOrDefault(File.Exists);
}
