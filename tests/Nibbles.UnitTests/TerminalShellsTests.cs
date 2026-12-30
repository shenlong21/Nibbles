using Nibbles.Core.Scripts;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Which shells a terminal is offered and which is the system's own, on Linux, macOS and Windows alike: the rules
/// are told of the computer (<see cref="ShellFacts"/>), so none of the three is needed to test them.</summary>
public sealed class TerminalShellsTests
{
    private const string Bash = "/usr/bin/bash";
    private const string Sh = "/bin/sh";

    /// <summary>A computer whose programs are these, each found on the PATH by its name unless it is off it; a file runs
    /// where it is one of them.</summary>
    private static ShellFacts Computer(ShellSystem os, string? shell, string[] onPath, params string[] offPath) => new(
        os, shell,
        program => program.StartsWith('/')
            ? onPath.Concat(offPath).FirstOrDefault(path => path == program)
            : onPath.FirstOrDefault(path => path[(path.LastIndexOf('/') + 1)..].Split('.')[0] == program),
        path => onPath.Contains(path) || offPath.Contains(path));

    [Theory]
    [InlineData("/bin/bash", "GitBash", "Bash", "--login -i")]
    [InlineData("/usr/bin/zsh", "Zsh", "Zsh", "-l")]
    [InlineData("/usr/local/bin/fish", "Fish", "Fish", "-l")]
    [InlineData("/usr/bin/pwsh", "PowerShell", "PowerShell", "-NoLogo")]
    [InlineData("/bin/sh", "Sh", "sh", "-l")]
    [InlineData("/usr/bin/nu", "System", "nu", "")]
    [InlineData("/bin/rbash", "System", "rbash", "")]
    public void The_systems_shell_is_the_persons_own(string shell, string id, string name, string arguments)
    {
        TerminalShell found = Computer(ShellSystem.Linux, shell, [Bash, Sh], shell).System();

        Assert.Equal((id, name, shell, arguments), (found.Id, found.Name, found.Program, string.Join(' ', found.Arguments)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("zsh")]
    [InlineData("usr/bin/zsh")]
    [InlineData("/usr/bin/gone")]
    [InlineData("/home/a-folder")]
    [InlineData("/home/not-executable")]
    [InlineData("/usr/sbin/nologin")]
    [InlineData("/bin/false")]
    [InlineData("/bin/true")]
    public void A_SHELL_that_is_no_shell_to_work_in_gives_bash_and_without_bash_sh(string? shell)
    {
        // A folder and a file with no executable bit cannot be run; nologin, false and true can.
        string[] runs = ["/usr/sbin/nologin", "/bin/false", "/bin/true", "usr/bin/zsh", "zsh"];

        TerminalShell bash = Computer(ShellSystem.Linux, shell, [Bash, Sh], runs).System();
        TerminalShell sh = Computer(ShellSystem.Linux, shell, [Sh], runs).System();

        Assert.Equal((TerminalShells.GitBash, "Bash", Bash, "--login -i"), (bash.Id, bash.Name, bash.Program, string.Join(' ', bash.Arguments)));
        Assert.Equal((TerminalShells.Sh, "sh", Sh, "-l"), (sh.Id, sh.Name, sh.Program, string.Join(' ', sh.Arguments)));
    }

    [Fact]
    public void A_file_on_the_PATH_that_cannot_be_run_is_not_offered_and_gives_way_where_it_is_kept()
    {
        ShellFacts computer = Computer(ShellSystem.Linux, null, [Bash, Sh, "/usr/bin/zsh"]) with { CanRun = path => path is Bash or Sh };

        Assert.Equal([TerminalShells.GitBash], computer.Found().Select(shell => shell.Id));
        Assert.Null(computer.Find(TerminalShells.Zsh));
        Assert.Equal(TerminalShells.GitBash, computer.Chosen(TerminalShells.Zsh).Id);
    }

    [Fact]
    public void MacOS_takes_its_zsh_before_bash_where_SHELL_says_nothing()
    {
        Assert.Equal("/bin/zsh", Computer(ShellSystem.MacOS, null, [Bash, Sh], "/bin/zsh").System().Program);
        Assert.Equal(Bash, Computer(ShellSystem.MacOS, null, [Bash, Sh]).System().Program);
    }

    [Theory]
    [InlineData(@"C:\Program Files\PowerShell\7\pwsh.exe")]
    [InlineData(@"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe")]
    public void Windows_opens_the_PowerShell_it_has_whatever_SHELL_says(string powershell)
    {
        // Shells.Find answers PowerShell 7, else Windows PowerShell, to the one question.
        ShellFacts computer = new(ShellSystem.Windows, "/usr/bin/bash", program => program == "pwsh" ? powershell : null, _ => true);

        TerminalShell found = computer.System();

        Assert.Equal((TerminalShells.PowerShell, "PowerShell", powershell, "-NoLogo"),
            (found.Id, found.Name, found.Program, string.Join(' ', found.Arguments)));
    }

    [Fact]
    public void Each_system_offers_what_it_has_under_its_own_names()
    {
        ShellFacts windows = Computer(ShellSystem.Windows, null, ["pwsh.exe", "bash.exe", "cmd.exe", "zsh.exe"]);
        ShellFacts linux = Computer(ShellSystem.Linux, null, [Bash, "/usr/bin/zsh", "/usr/bin/cmd", Sh]);
        ShellFacts bare = Computer(ShellSystem.Linux, null, [Sh]);

        Assert.Equal(["PowerShell", "Git Bash", "Command Prompt"], windows.Found().Select(shell => shell.Name));
        Assert.Empty(windows.Find(TerminalShells.CommandPrompt)!.Arguments);
        Assert.Equal(["Bash", "Zsh"], linux.Found().Select(shell => shell.Name));
        Assert.Equal(["sh"], bare.Found().Select(shell => shell.Name));
    }

    [Fact]
    public void A_SHELL_of_the_list_is_the_program_the_list_opens_on_the_PATH_or_not()
    {
        ShellFacts computer = Computer(ShellSystem.Linux, "/opt/zsh/bin/zsh", [Bash, Sh], "/opt/zsh/bin/zsh");

        Assert.Equal("/opt/zsh/bin/zsh", computer.Find(TerminalShells.Zsh)?.Program);
        Assert.Equal(["Bash", "Zsh"], computer.Found().Select(shell => shell.Name));
    }

    [Theory]
    [InlineData("Zsh")]
    [InlineData("CommandPrompt")]
    [InlineData("Sh")]
    [InlineData("Nothing known")]
    [InlineData(null)]
    [InlineData("System")]
    public void A_kept_shell_that_is_not_here_gives_way_to_the_systems(string? kept)
    {
        ShellFacts computer = Computer(ShellSystem.Linux, "/usr/bin/fish", [Bash, Sh], "/usr/bin/fish");

        Assert.Equal("/usr/bin/fish", computer.Chosen(kept).Program);
    }

    [Fact]
    public void A_kept_shell_that_is_here_is_opened_and_one_that_is_not_is_not_found()
    {
        ShellFacts computer = Computer(ShellSystem.Linux, "/usr/bin/fish", [Bash, Sh], "/usr/bin/fish");

        Assert.Equal(Bash, computer.Chosen(TerminalShells.GitBash).Program);
        Assert.Null(computer.Find(TerminalShells.Zsh));
        Assert.Null(computer.Find("Nothing known"));
    }

    [Fact]
    public void This_computer_has_a_system_shell_that_is_really_there()
    {
        TerminalShell system = TerminalShells.System(null);

        Assert.True(File.Exists(system.Program), $"A new terminal would start {system.Program}, which is not there.");
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(TerminalShells.PowerShell, system.Id);
        }
    }
}
