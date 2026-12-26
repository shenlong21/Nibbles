using System.Text;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;

namespace Nibbles.Core.Scripts;

public enum ShellType
{
    PowerShell,
    GitBash,
}

/// <summary>A program and its arguments, to start in a terminal, with the environment variables it needs set over the
/// inherited ones (an empty value takes one away).</summary>
public sealed record LaunchCommand(string Program, IReadOnlyList<string> Arguments,
    IReadOnlyDictionary<string, string>? Variables = null);

/// <summary>Where the shells are, and how a script is run in one.</summary>
public static class Shells
{
    /// <summary>The words that begin the line a run ends with, before the exit code and a closing bracket.</summary>
    public const string FinishedLine = "[finished with exit code ";

    /// <summary>Where a bash run's line of arguments travels: the text of <c>-c</c> stays the same whatever they are.</summary>
    public const string ArgumentsVariable = "NIBBLES_ARGUMENTS";

    /// <summary>Where a bash run's script path travels too: Git Bash reads its Windows command line by rules of its own, in
    /// which a <c>'</c> in a path with no space is a quote and is lost.</summary>
    private const string ScriptVariable = "NIBBLES_SCRIPT";

    /// <summary>A bash run's whole text. The line of arguments is read by <c>eval</c>, as the shell would read it typed; the
    /// script's path is <c>$1</c>, taken from its variable, never text. The subshell ends alone for a <c>; exit</c> or a syntax
    /// error in the line, and outlives Ctrl+C (<c>trap : INT</c>, which the script does not inherit), so the finished line and the prompt still
    /// come. The variables are taken from what the script and the shell left open inherit.</summary>
    private const string BashRun = $"export -n {ArgumentsVariable} {ScriptVariable}; set -- \"${ScriptVariable}\"; "
        + $"(trap : INT; eval 'bash \"$1\" '\"${ArgumentsVariable}\"); "
        + $"code=$?; echo; echo \"{FinishedLine}$code]\"; exec bash -i";

    /// <summary>The shell's name as the user knows it: bash is Git's on Windows, the system's elsewhere.</summary>
    public static string Name(ShellType type) =>
        type == ShellType.PowerShell ? "PowerShell" : OperatingSystem.IsWindows() ? "Git Bash" : "Bash";

    /// <summary>The shell a script runs in, by its language; null for a file that is not run.</summary>
    public static ShellType? ForScript(string path) => Languages.Of(path)?.Runs;

    /// <summary>The shell's program, or null where it is not installed.</summary>
    public static string? Find(ShellType type)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Program(type == ShellType.PowerShell ? "pwsh" : "bash");
        }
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

    /// <summary>Why a line of arguments cannot be passed to a script of this shell, or null: PowerShell's is split into
    /// words (<see cref="PowerShellArguments"/>), bash's is read by the shell, as on a server
    /// (<see cref="RemoteRun.CheckArguments"/>).</summary>
    public static string? CheckArguments(ShellType type, string line) =>
        type == ShellType.PowerShell ? PowerShellArguments.Check(line) : RemoteRun.CheckArguments(line);

    /// <summary>A shell that runs the script and then stays, so its output can be read and worked with. The script's path
    /// is an argument of its own, never part of a command's text, so no character in it is read as code. A line of
    /// <paramref name="arguments"/> is passed to the script: split into words after <c>-File</c> for PowerShell, read by the
    /// shell for bash.</summary>
    /// <exception cref="ArgumentException">The arguments are ones <see cref="CheckArguments"/> refuses.</exception>
    public static LaunchCommand? Run(ShellType type, string script, string? arguments = null)
    {
        string line = arguments ?? string.Empty;
        if (CheckArguments(type, line) is { } why)
        {
            throw new ArgumentException(why);
        }
        if (Find(type) is not { } program)
        {
            return null;
        }
        if (type == ShellType.PowerShell)
        {
            return new LaunchCommand(program, ["-NoLogo", "-NoExit", "-File", script, .. PowerShellArguments.Split(line)]);
        }
        // The arguments' variable is always given, empty for none, which takes away one that was inherited. The path is the
        // command's last argument as well, for whoever reads the command.
        return new LaunchCommand(program, ["--login", "-c", BashRun, "nibbles", script],
            new Dictionary<string, string> { [ArgumentsVariable] = line, [ScriptVariable] = script });
    }

    /// <summary>Writes a selection out as a script of its own, for <see cref="Run"/>.</summary>
    public static string WriteSelection(ShellType type, string folder, string text)
    {
        Directory.CreateDirectory(folder);
        bool powershell = type == ShellType.PowerShell;
        string path = Path.Combine(folder, $"selection-{Guid.NewGuid():N}{Languages.ScriptExtension(type)}");
        // Windows PowerShell reads a script without a byte order mark as ANSI; bash reads neither a mark nor CRLF.
        AtomicFile.Write(path, powershell ? text : text.ReplaceLineEndings("\n") + "\n", new UTF8Encoding(powershell));
        return path;
    }

    /// <summary>A program on the PATH by its name, with Windows' ".exe" where it takes one.</summary>
    public static string? Program(string name) => OnPath(OperatingSystem.IsWindows() ? name + ".exe" : name);

    internal static string? OnPath(string file) =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(Path.IsPathFullyQualified)
            .Select(folder => Path.Combine(folder, file))
            .FirstOrDefault(File.Exists);
}
