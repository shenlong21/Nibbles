using System.Diagnostics;
using Xunit;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;

namespace Nibbles.UnitTests;

public sealed class ShellsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-shell-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    [Theory]
    [InlineData("a.ps1", ShellType.PowerShell)]
    [InlineData("a.SH", ShellType.GitBash)]
    [InlineData("a.bash", ShellType.GitBash)]
    [InlineData("a.md", null)]
    [InlineData("a.psm1", null)]
    public void ScriptsRunInTheirShell(string name, ShellType? expected) => Assert.Equal(expected, Shells.ForScript(name));

    [Fact]
    public void ABashSelectionHasNoMarkAndNoCarriageReturns()
    {
        string path = Shells.WriteSelection(ShellType.GitBash, folder, "echo a\r\necho b");

        Assert.Equal("echo a\necho b\n"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void APowerShellSelectionHasAMark()
    {
        string path = Shells.WriteSelection(ShellType.PowerShell, folder, "'é'");

        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(path)[..3]);
    }

    [Fact]
    public void A_bash_run_ends_with_the_finished_line()
    {
        Assert.Equal("[finished with exit code ", Shells.FinishedLine);
        if (Shells.Run(ShellType.GitBash, "/x/a.sh", arguments: null, folder: null) is { } command)
        {
            Assert.Contains($"echo \"{Shells.FinishedLine}$code]\"", command.Arguments[2], StringComparison.Ordinal);
        }
    }

    /// <summary>Runs the real shells (without their interactive part), on a path full of characters a shell would read, with
    /// arguments full of them too.</summary>
    [Theory]
    [InlineData(ShellType.PowerShell, ".ps1", "'ran-ok'; $args | ForEach-Object { \"[$_]\" }", "\"it's\" '$x & (y) ;z'")]
    [InlineData(ShellType.GitBash, ".sh", "echo ran-ok\nprintf '[%s]\\n' \"$@\"\n", "\"it's\" '$x & (y) ;z'")]
    public async Task AScriptWithAnAwkwardPathRuns(ShellType type, string extension, string content, string arguments)
    {
        string script = Script("it's $x & (y) ;z", "a b" + extension, content);

        string output = await Ran(Shells.Run(type, script, arguments, folder: null)!);

        Assert.Contains("ran-ok", output);
        Assert.Contains("[it's]", output);
        Assert.Contains("[$x & (y) ;z]", output);
    }

    [PowerShellFact]
    public async Task PowerShell_gets_each_word()
    {
        string program = Shells.Find(ShellType.PowerShell, folder: null)!;

        await GetsEachWord(program);

        // PowerShell's own: a switch given a value is taken by 7 and refused by Windows PowerShell.
        if (!program.EndsWith("powershell.exe", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Contains("[False]", await Words(program, "-Force:$false"));
            Assert.Contains("[True]", await Words(program, "-Force:$true"));
        }
    }

    [WindowsPowerShellFact]
    public async Task Windows_PowerShell_gets_each_word()
    {
        await GetsEachWord(WindowsPowerShellFactAttribute.Program);

        Assert.DoesNotContain("ran-ok", await Words(WindowsPowerShellFactAttribute.Program, "-Force:$false"));
        Assert.DoesNotContain("ran-ok", await Words(WindowsPowerShellFactAttribute.Program, "-Force:$true"));
    }

    private async Task GetsEachWord(string program)
    {
        string named = await Words(program, "-Name \"John Smith\" -Force \"\" $env:USERNAME a,b 'a\"b' \"c d\\\" -NoExit --%");

        // PowerShell's own: a word of --% is dropped from a script's arguments, quoted or not; the words after it arrive.
        Assert.Equal("ran-ok [John Smith][True][0][][$env:USERNAME][a,b][a\"b][c d\\][-NoExit]", named.Split('\n')[0].TrimEnd());
        // A value that begins with a dash is a value.
        Assert.Contains("ran-ok [-foo][False][-5]", await Words(program, "-Offset -5 -Name -foo"));
    }

    private async Task<string> Words(string program, string arguments)
    {
        string script = Script("words", "words.ps1",
            "[CmdletBinding(PositionalBinding=$false)]param([string]$Name, [switch]$Force, [int]$Offset, [Parameter(ValueFromRemainingArguments)]$Rest)\n"
            + "\"ran-ok [$Name][$Force][$Offset]\" + (($Rest | ForEach-Object { \"[$_]\" }) -join '')\n");
        return await Ran(Shells.Run(ShellType.PowerShell, script, arguments, folder: null)! with { Program = program });
    }

    /// <summary>The line is the shell's to read: what expands, what parts words, and lines that end oddly. The finished line
    /// comes after each.</summary>
    [Theory]
    [InlineData("\"b c\" 'd\\e' f\\\\g a!b", "[b c][d\\e][f\\g][a!b]", 0)]
    [InlineData("*", "[one][two]", 0)]
    [InlineData("a ;", "[a]", 0)]
    [InlineData("a &", "[a]", 0)]
    [InlineData("a |", "", 2)]
    [InlineData("a; exit 4", "[a]", 4)]
    [InlineData("", "[]", 0)]
    public async Task Bash_reads_the_line(string arguments, string printed, int code)
    {
        string output = await RanBash("printf '[%s]' \"$@\"\necho\n", arguments);

        Assert.True(output.Contains(printed), output);
        Assert.Contains($"{Shells.FinishedLine}{code}]", output);
    }

    [Fact]
    public async Task Bash_expands_the_line_and_redirects_as_typed()
    {
        const string script = "printf '[%s]' \"$@\"\necho \"<${NIBBLES_ARGUMENTS-unset}>\"\n";

        string home = await RanBash(script, "$HOME");
        string redirected = await RanBash(script, "kept > out.txt");

        Assert.Contains("[/", home);
        Assert.DoesNotContain("$HOME", home);
        // The line's variable is not the script's to see.
        Assert.Contains("<unset>", home);
        Assert.DoesNotContain("[kept]", redirected);
        Assert.Contains($"{Shells.FinishedLine}0]", redirected);
        Assert.Contains("[kept]", File.ReadAllText(Path.Combine(folder, "open", "out.txt")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("a b")]
    public async Task A_bash_run_ends_with_its_scripts_code(string? arguments) =>
        Assert.Contains($"{Shells.FinishedLine}3]", await RanBash("exit 3\n", arguments));

    [Theory]
    [InlineData(ShellType.PowerShell, "\"a")]
    [InlineData(ShellType.GitBash, "a # b")]
    public void Refused_arguments_are_not_run(ShellType type, string arguments)
    {
        Assert.NotNull(Shells.CheckArguments(type, arguments));
        Assert.Throws<ArgumentException>(() => Shells.Run(type, "a", arguments, folder: null));
    }

    [Fact]
    public void Each_shell_has_its_own_rules()
    {
        Assert.Null(Shells.CheckArguments(ShellType.PowerShell, "a # b"));
        Assert.Equal(RemoteRun.CommentWhy, Shells.CheckArguments(ShellType.GitBash, "a # b"));
    }

    private string Script(string within, string name, string content)
    {
        string at = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, within)).FullName, name);
        File.WriteAllText(at, content);
        return at;
    }

    private async Task<string> RanBash(string content, string? arguments) =>
        await Ran(Shells.Run(ShellType.GitBash, Script("it's{a,b}[c]", "a.sh", content), arguments, folder: null)!);

    /// <summary>What a run writes, its shell's input closed so that the one left open ends, started in a folder that holds
    /// the files "one" and "two".</summary>
    private async Task<string> Ran(LaunchCommand command)
    {
        string open = Directory.CreateDirectory(Path.Combine(folder, "open")).FullName;
        File.WriteAllText(Path.Combine(open, "one"), string.Empty);
        File.WriteAllText(Path.Combine(open, "two"), string.Empty);
        ProcessStartInfo start = new(command.Program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            WorkingDirectory = open,
        };
        foreach (string argument in command.Arguments.Where((argument, at) => argument != "-NoExit" || at > 1))
        {
            start.ArgumentList.Add(argument);
        }
        // As a terminal starts it, which keeps Git Bash in the folder.
        start.Environment["CHERE_INVOKING"] = "1";
        foreach ((string name, string value) in command.Variables ?? new Dictionary<string, string>())
        {
            start.Environment[name] = value;
        }

        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        Task<string> errors = process.StandardError.ReadToEndAsync();
        string output = await process.StandardOutput.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(60));
        return output + await errors.WaitAsync(TimeSpan.FromSeconds(60));
    }
}

/// <summary>Skips a test, saying why, where no PowerShell is installed.</summary>
public sealed class PowerShellFactAttribute : FactAttribute
{
    public PowerShellFactAttribute()
    {
        if (Shells.Find(ShellType.PowerShell, folder: null) is null)
        {
            Skip = "PowerShell was not found on this computer.";
        }
    }
}

/// <summary>Skips a test, saying why, where Windows PowerShell is not installed.</summary>
public sealed class WindowsPowerShellFactAttribute : FactAttribute
{
    public WindowsPowerShellFactAttribute()
    {
        if (!File.Exists(Program))
        {
            Skip = "Windows PowerShell is only on Windows.";
        }
    }

    public static string Program { get; } = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
}
