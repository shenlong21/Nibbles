using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>A program is started, and looked for on the PATH, in one place: <c>Nibbles.Core/Programs</c>, which takes a full
/// path and never looks in the open folder. The static <c>Process.Start</c> calls fail the build
/// (<c>BannedSymbols.txt</c>); the other ways round are found here. Not caught, as none is a way to name a program of the
/// open folder's: the pseudo-terminal's one file, Avalonia's <c>Launcher</c> and Velopack's updater.</summary>
public sealed partial class ProgramRulesTests
{
    private static readonly string Home = Path.Combine("src", "Nibbles.Core", "Programs") + Path.DirectorySeparatorChar;

    /// <summary>The one home of the shells a terminal opens: of $SHELL, and of their names.</summary>
    private static readonly string Shells = Path.Combine("src", "Nibbles.Core", "Scripts", "TerminalShells.cs");

    private static readonly string Pseudo = Path.Combine("src", "Nibbles.Terminal", "PseudoTerminal.cs");

    [Fact]
    public void A_program_is_started_and_looked_for_only_in_Core_Programs()
    {
        List<string> faults = [.. RemoteRunRulesTests.Source().SelectMany(file =>
        {
            string relative = Path.GetRelativePath(RemoteRunRulesTests.Root, file);
            return Faults(relative, RemoteRunRulesTests.CodeOf(file)).Select(fault => $"{relative}: {fault}");
        })];

        Assert.True(faults.Count == 0,
            "A program is started through Nibbles.Core.Programs.ChildProcesses, by a full path that ProgramPaths found:"
            + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Theory]
    [InlineData("using Process process = new Process { StartInfo = start };")]
    [InlineData("var process = new System.Diagnostics.Process();")]
    [InlineData("var process = new Process\n{\n    StartInfo = start,\n};")]
    [InlineData("using Process process = new() { StartInfo = start };")]
    [InlineData("Process? process = new();")]
    [InlineData("start.UseShellExecute = true;")]
    [InlineData("new ProcessStartInfo(url) { UseShellExecute=true }")]
    [InlineData("string path = Environment.GetEnvironmentVariable(\"PATH\")!;")]
    [InlineData("Environment.GetEnvironmentVariable( \"Path\" )")]
    [InlineData("start.Environment.TryGetValue(\"PATH\", out string? path);")]
    [InlineData("string path = start.Environment[\"PATH\"]!;")]
    [InlineData("if (start.Environment[\"PATH\"] == null)")]
    [InlineData("Environment.ExpandEnvironmentVariables(\"%PATH%\")")]
    [InlineData("new ProcessStartInfo(\"cmd.exe\", \"/c x\")")]
    [InlineData("ProcessStartInfo start = new(\"cmd\");")]
    [InlineData("start.FileName = \"sh\";")]
    [InlineData("new LaunchCommand(\"bash\", [\"-c\", line])")]
    [InlineData("await PtyProvider.SpawnAsync(options, cancel);")]
    [InlineData("Environment.GetEnvironmentVariable(\"SHELL\")")]
    [InlineData("new AppAction(\"New Git Bash Terminal\", null, run)")]
    public void The_rule_catches(string code) => Assert.NotEmpty(Faults(Path.Combine("src", "Nibbles.App", "A.cs"), code));

    [Theory]
    [InlineData("ChildProcesses.StartApart(start);")]
    [InlineData("new ProcessStartInfo(program) { WorkingDirectory = root, UseShellExecute = false }")]
    [InlineData("var made = new ProcessFamily(start);")]
    [InlineData("new ProcessStartInfo(WindowsCommandLine.Cmd)")]
    [InlineData("new ProcessStartInfo(\"/bin/sh\")")]
    [InlineData("\"cmd\" => ShellKind.Cmd,")]
    [InlineData("start.Environment[\"PATH\"] = string.Join(Path.PathSeparator, folders);")]
    [InlineData("Environment.GetEnvironmentVariable(\"PATHEXT\")")]
    [InlineData("w.terminal.New(TerminalShells.GitBash)")]
    public void The_rule_lets_through(string code) => Assert.Empty(Faults(Path.Combine("src", "Nibbles.App", "A.cs"), code));

    [Fact]
    public void The_home_of_programs_and_the_pseudo_terminal_are_each_let_their_own()
    {
        Assert.Empty(Faults(Shells, "Environment.GetEnvironmentVariable(\"SHELL\") is var x && x == \"Git Bash\""));
        Assert.Empty(Faults(Home + "ChildProcesses.cs", "using Process process = new() { StartInfo = start };"));
        Assert.Empty(Faults(Pseudo, "await PtyProvider.SpawnAsync(options, cancel);"));
        Assert.NotEmpty(Faults(Pseudo, "Process process = new();"));
        Assert.NotEmpty(Faults(Home + "ChildProcesses.cs", "await PtyProvider.SpawnAsync(options, cancel);"));
    }

    [Fact]
    public void A_shells_script_written_as_a_raw_string_is_given_Linux_line_ends()
    {
        List<string> faults = [.. RemoteRunRulesTests.Source()
            .SelectMany(file => Unended(File.ReadAllText(file), RemoteRunRulesTests.CodeOf(file))
                .Select(name => $"{Path.GetRelativePath(RemoteRunRulesTests.Root, file)}: {name}"))];

        Assert.True(faults.Count == 0,
            "A raw string has the line ends of the machine that built it, and a shell reads only Linux's: add .ReplaceLineEndings(\"\\n\") to "
            + "these, at the string or at every use of its name:" + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Theory]
    [InlineData("string s = \"\"\"\r\n    while read line; do\r\n      echo\r\n    done\r\n    \"\"\";", 1)]
    [InlineData("const string S = \"\"\"\n    if [ -f x ]; then y; fi\n    \"\"\";\nRun(S);", 1)]
    [InlineData("const string S = \"\"\"\n    case $x in a) ;; esac\n    \"\"\";\nRun(S.ReplaceLineEndings(\"\\n\"), S);", 1)]
    [InlineData("const string S = \"\"\"\n    PROMPT_COMMAND=${PROMPT_COMMAND#x}\n    \"\"\";\nRun(S.ReplaceLineEndings(\"\\n\"));", 0)]
    [InlineData("string s = \"\"\"\n    trap '' HUP\n    \"\"\".ReplaceLineEndings(\"\\n\");", 0)]
    [InlineData("string s = \"\"\"\n    { \"done\": true }\n    Nothing here is run by a shell, for what it is.\n    \"\"\";", 0)]
    public void The_line_ends_rule_reads(string code, int faults) => Assert.Equal(faults, Unended(code, code).Count());

    /// <summary>What a file's code (comments left out) does that only <c>Core/Programs</c> may.</summary>
    private static IEnumerable<string> Faults(string relative, string code)
    {
        if (relative != Pseudo && Pty().IsMatch(code))
        {
            yield return "a pseudo-terminal is started only by PseudoTerminal";
        }
        if (relative != Shells && ShellRead().IsMatch(code))
        {
            yield return "$SHELL is read only in TerminalShells, which says what the system's shell is";
        }
        if (relative != Shells && GitBashWords().IsMatch(code))
        {
            yield return "a shell's name is said by TerminalShells.Name: Git Bash is Bash away from Windows";
        }
        if (relative.StartsWith(Home, StringComparison.Ordinal))
        {
            yield break;
        }
        if (Made().IsMatch(code))
        {
            yield return "a Process is made here";
        }
        if (ShellExecute().IsMatch(code))
        {
            yield return "UseShellExecute looks the program up its own way, the open folder included";
        }
        if (PathRead().IsMatch(code))
        {
            yield return "the PATH is read here: ProgramPaths looks programs up";
        }
        if (Bare().IsMatch(code))
        {
            yield return "a shell is named without its full path";
        }
    }

    /// <summary>The shell scripts among a file's raw strings that keep the line ends they were built with.</summary>
    private static IEnumerable<string> Unended(string text, string code)
    {
        foreach (Match raw in Raw().Matches(text))
        {
            if (!Script().IsMatch(raw.Groups["body"].Value) || raw.Groups["ended"].Success)
            {
                continue;
            }
            string name = raw.Groups["name"].Value;
            // Used with its line ends changed, and otherwise named only where it is declared.
            int changed = name.Length == 0 ? 0 : Regex.Count(code, $@"\b{name}\.ReplaceLineEndings\(""\\n""\)");
            if (changed == 0 || Regex.Count(code, $@"\b{name}\b") - changed != 1)
            {
                yield return name.Length > 0 ? name : "a raw string";
            }
        }
    }

    [GeneratedRegex(@"\bnew\s+(?:System\.Diagnostics\.)?Process\s*[({]|\bProcess\??\s+\w+\s*=\s*new\s*[({]")]
    private static partial Regex Made();

    [GeneratedRegex(@"UseShellExecute\s*=\s*true")]
    private static partial Regex ShellExecute();

    [GeneratedRegex("""(?:GetEnvironmentVariable|TryGetValue)\s*\(\s*"PATH"|(?:Environment|EnvironmentVariables)\s*\[\s*"PATH"\s*\](?!\s*=(?!=))|%PATH%""", RegexOptions.IgnoreCase)]
    private static partial Regex PathRead();

    [GeneratedRegex("(?:ProcessStartInfo\\s*\\(|ProcessStartInfo\\??\\s+\\w+\\s*=\\s*new\\s*\\(|LaunchCommand\\s*\\(|LspLaunch\\s*\\(|FileName\\s*=)\\s*\"(?:cmd|sh|bash|pwsh|powershell)(?:\\.exe)?\"", RegexOptions.IgnoreCase)]
    private static partial Regex Bare();

    [GeneratedRegex("""GetEnvironmentVariable\s*\(\s*"SHELL""")]
    private static partial Regex ShellRead();

    [GeneratedRegex("\"[^\"\n]*Git Bash[^\"\n]*\"")]
    private static partial Regex GitBashWords();

    [GeneratedRegex(@"\bPtyProvider\b")]
    private static partial Regex Pty();

    /// <summary>A raw string over more than one line, the name it is given to and whether its line ends are changed there.</summary>
    [GeneratedRegex("""""(?:\b(?<name>\w+)\s*=\s*)?\$*"""[ \t]*\r?\n(?<body>.*?)\r?\n[ \t]*"""(?<ended>\.ReplaceLineEndings\("\\n"\))?""""", RegexOptions.Singleline)]
    private static partial Regex Raw();

    /// <summary>What only a shell's script holds.</summary>
    [GeneratedRegex(@"(?:^|;)[ \t]*(?:done|fi|esac)[ \t\r]*(?:$|;)|;;|\bif \[|\btrap '|\$\{\w+[#%:\[]", RegexOptions.Multiline)]
    private static partial Regex Script();
}
