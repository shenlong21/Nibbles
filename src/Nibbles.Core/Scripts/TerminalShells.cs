using Nibbles.Core.Programs;

namespace Nibbles.Core.Scripts;

/// <summary>A shell a terminal can open: its kept name (<see cref="TerminalShells"/>), the name a person reads, and what
/// is started. Made only by <see cref="TerminalShells"/>.</summary>
public sealed record TerminalShell(string Id, string Name, string Program, IReadOnlyList<string> Arguments);

/// <summary>The shells a terminal can open: their names, where each is looked for, what it starts with, and which is the
/// system's own. Scripts run by their kind instead (<see cref="Shells"/>). <c>folder</c> is the open one, which is never
/// looked in (<see cref="ProgramPaths.Find"/>).</summary>
public static class TerminalShells
{
    /// <summary>The system's own shell, whichever it is: what a new install keeps.</summary>
    public const string SystemId = "System";

    public const string PowerShell = nameof(ShellType.PowerShell);

    /// <summary>Git's bash on Windows, the system's bash elsewhere.</summary>
    public const string GitBash = nameof(ShellType.GitBash);

    public const string CommandPrompt = "CommandPrompt";

    public const string Zsh = "Zsh";

    public const string Fish = "Fish";

    public const string Sh = "Sh";

    /// <summary>The ids of the shells that can be on this system, in the order they are offered, installed or not.</summary>
    public static IReadOnlyList<string> Known { get; } = ShellFacts.KnownOn(ShellFacts.Here);

    /// <summary>A shell's name as a person reads it; an id not known is given back as it is.</summary>
    public static string Name(string id) => ShellFacts.NameOn(id, ShellFacts.Here);

    /// <summary>The system's own shell: PowerShell on Windows, elsewhere the person's ($SHELL), else bash, else sh. Its
    /// id is <see cref="SystemId"/> where it is none of the list.</summary>
    public static TerminalShell System(string? folder) => Facts(folder).System();

    /// <summary>The shells of <see cref="Known"/> that are on this computer.</summary>
    public static IReadOnlyList<TerminalShell> Found(string? folder) => Facts(folder).Found();

    /// <summary>One shell by its id; null where it is not on this computer.</summary>
    public static TerminalShell? Find(string id, string? folder) => Facts(folder).Find(id);

    /// <summary>The shell a kept id opens: that one, else the system's.</summary>
    public static TerminalShell Chosen(string? id, string? folder) => Facts(folder).Chosen(id);

    private static ShellFacts Facts(string? folder) => new(
        ShellFacts.Here,
        Environment.GetEnvironmentVariable("SHELL"),
        program => Where(program, folder),
        CanRun);

    private static string? Where(string program, string? folder) => program switch
    {
        ShellFacts.PowerShellProgram => Shells.Find(ShellType.PowerShell, folder),
        ShellFacts.BashProgram => Shells.Find(ShellType.GitBash, folder),
        ShellFacts.CmdProgram => File.Exists(ShellFacts.SystemCmd) ? ShellFacts.SystemCmd : null,
        _ when Path.IsPathRooted(program) => CanRun(program) ? program : null,
        _ => ProgramPaths.Find(program, folder),
    };

    /// <summary>Whether a path is a file that can be run: on Linux and macOS one with an executable bit.</summary>
    private static bool CanRun(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }
        if (OperatingSystem.IsWindows())
        {
            return true;
        }
        try
        {
            return (File.GetUnixFileMode(path) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

/// <summary>The kinds of system whose shells differ.</summary>
internal enum ShellSystem
{
    Windows,
    Linux,
    MacOS,
}

/// <summary>What the rules of <see cref="TerminalShells"/> are told of a computer, so that every system's are tested on any:
/// the system, $SHELL, where a program is (by its name, or by its full path) and whether a file can be run.</summary>
internal sealed record ShellFacts(ShellSystem Os, string? Shell, Func<string, string?> Where, Func<string, bool> CanRun)
{
    public const string PowerShellProgram = "pwsh";
    public const string BashProgram = "bash";
    public const string CmdProgram = "cmd";
    private const string ShPath = "/bin/sh";
    private const string MacZshPath = "/bin/zsh";

    public static ShellSystem Here { get; } = OperatingSystem.IsWindows() ? ShellSystem.Windows
        : OperatingSystem.IsMacOS() ? ShellSystem.MacOS
        : ShellSystem.Linux;

    public static string SystemCmd => Path.Combine(Environment.SystemDirectory, "cmd.exe");

    public static IReadOnlyList<string> KnownOn(ShellSystem os) => os == ShellSystem.Windows
        ? [TerminalShells.PowerShell, TerminalShells.GitBash, TerminalShells.CommandPrompt]
        : [TerminalShells.GitBash, TerminalShells.Zsh, TerminalShells.Fish, TerminalShells.PowerShell, TerminalShells.Sh];

    public static string NameOn(string id, ShellSystem os) => id switch
    {
        TerminalShells.SystemId => "System default",
        TerminalShells.PowerShell => "PowerShell",
        TerminalShells.GitBash => os == ShellSystem.Windows ? "Git Bash" : "Bash",
        TerminalShells.CommandPrompt => "Command Prompt",
        TerminalShells.Sh => "sh",
        _ => id,
    };

    public TerminalShell System()
    {
        if (Os == ShellSystem.Windows)
        {
            // Command Prompt is part of Windows, so there is always a shell.
            return Find(TerminalShells.PowerShell) ?? Find(TerminalShells.CommandPrompt) ?? Made(TerminalShells.CommandPrompt, SystemCmd);
        }
        if (Own() is { } own)
        {
            return own;
        }
        if (Os == ShellSystem.MacOS && CanRun(MacZshPath))
        {
            return Made(TerminalShells.Zsh, MacZshPath);
        }
        return Find(TerminalShells.GitBash) ?? Made(TerminalShells.Sh, ShPath);
    }

    public IReadOnlyList<TerminalShell> Found() => [.. KnownOn(Os).Select(Find).OfType<TerminalShell>()];

    public TerminalShell? Find(string id)
    {
        if (id == TerminalShells.SystemId)
        {
            return System();
        }
        // sh is offered only where there is no bash.
        if (!KnownOn(Os).Contains(id) || (id == TerminalShells.Sh && Find(TerminalShells.GitBash) is not null))
        {
            return null;
        }
        // The person's own, where it is one of the list, is the program the list opens, on the PATH or not.
        if (Own() is { } own && own.Id == id)
        {
            return own;
        }
        string program = id switch
        {
            TerminalShells.PowerShell => PowerShellProgram,
            TerminalShells.GitBash => BashProgram,
            TerminalShells.CommandPrompt => CmdProgram,
            TerminalShells.Zsh => "zsh",
            TerminalShells.Fish => "fish",
            _ => ShPath,
        };
        // A file of that name that cannot be run (no executable bit) is no shell to offer.
        return Where(program) is { } found && CanRun(found) ? Made(id, found) : null;
    }

    public TerminalShell Chosen(string? id) => (id is null ? null : Find(id)) ?? System();

    /// <summary>The shell $SHELL names, on Linux and macOS, where it is one to work in; else null.</summary>
    private TerminalShell? Own()
    {
        if (Os == ShellSystem.Windows || Shell is not { } path || !path.StartsWith('/') || !CanRun(path))
        {
            return null;
        }
        string name = path[(path.LastIndexOf('/') + 1)..];
        if (name is "nologin" or "false" or "true")
        {
            return null;
        }
        string? id = ShellKinds.Of(path) switch
        {
            ShellKind.Bash => TerminalShells.GitBash,
            ShellKind.Zsh => TerminalShells.Zsh,
            ShellKind.Fish => TerminalShells.Fish,
            ShellKind.PowerShell => TerminalShells.PowerShell,
            _ => name == "sh" ? TerminalShells.Sh : null,
        };
        // One not known is given no arguments: an option it does not know would end it.
        return id is null ? new TerminalShell(TerminalShells.SystemId, name, path, []) : Made(id, path);
    }

    private TerminalShell Made(string id, string program) => new(id, NameOn(id, Os), program, id switch
    {
        TerminalShells.PowerShell => ["-NoLogo"],
        TerminalShells.GitBash => ["--login", "-i"],
        TerminalShells.CommandPrompt => [],
        _ => ["-l"],
    });
}
