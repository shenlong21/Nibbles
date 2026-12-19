using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Who may build the line a server's terminal is typed, and change a file's mode, on the owner's behalf (server scripts
/// ledger, R8): a line is typed into a terminal only through <c>TerminalsController</c>, a login's <c>ssh</c> arguments are made
/// only by <c>ConnectionsController</c>, a script's line is built and sent only by <c>ServerScriptsController</c>, a mode is
/// set only by the safe save, the sudo save (its private copy's 0600) and the page's run bits, and no script is run with <c>sudo</c>.</summary>
public sealed partial class RemoteRunRulesTests
{
    internal static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !Directory.Exists(Path.Combine(at, "src", "Nibbles.App")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    internal static IEnumerable<string> Source() => Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
        .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>The code of a file with its comments left out (strings stay: a <c>"sudo"</c> is code).</summary>
    internal static string CodeOf(string file)
    {
        List<string> code = [];
        foreach (string line in File.ReadAllLines(file))
        {
            string stripped = Strings().Replace(line, match => new string('_', match.Length));
            int comment = stripped.IndexOf("//", StringComparison.Ordinal);
            code.Add(comment >= 0 ? line[..comment] : line);
        }
        return string.Join('\n', code);
    }

    /// <summary>The files (their names) whose code holds the call, as the named files.</summary>
    internal static List<string> Callers(string call) => [.. Source().Where(file => CodeOf(file).Contains(call, StringComparison.Ordinal)).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];

    [GeneratedRegex("\"(?:[^\"\\\\]|\\\\.)*\"")]
    private static partial Regex Strings();

    [Fact]
    public void A_line_is_typed_into_a_terminal_only_by_the_terminals_controller() =>
        Assert.Equal(["TerminalSession.cs", "TerminalsController.cs"], Callers(".TypeLine(").Concat(Callers("void TypeLine(")).Distinct().Order(StringComparer.Ordinal));

    [Fact]
    public void A_logins_ssh_arguments_are_made_only_by_the_connections_controller() =>
        Assert.Equal(["ConnectionsController.cs", "Ssh.cs"], Callers("Ssh.Arguments(").Concat(Callers("static IReadOnlyList<string> Arguments(")).Distinct().Order(StringComparer.Ordinal));

    [Fact]
    public void A_scripts_line_is_built_and_sent_only_by_the_script_controller() =>
        Assert.Equal(["RemoteRun.cs", "ServerScriptsController.cs"], Callers("RemoteRun.Line(").Concat(Callers("static string Line(")).Distinct().Order(StringComparer.Ordinal));

    [Fact]
    public void The_servers_terminal_is_typed_into_only_from_the_script_controller() =>
        Assert.Equal(["ConnectionsController.cs", "ServerScriptsController.cs"], Callers("ToServerTerminal(").Order(StringComparer.Ordinal));

    [Fact]
    public void A_mode_is_set_only_by_the_safe_save_and_the_pages_run_bits() =>
        Assert.Equal(["IRemoteLink.cs", "SafeSave.cs", "ServerFilesController.Modes.cs", "SshNetLink.cs", "SudoSave.cs"], Callers("SetModeAsync("));

    [Fact]
    public void Nothing_that_runs_a_script_uses_sudo()
    {
        List<string> files =
        [
            Path.Combine(Root, "src", "Nibbles.Core", "Remote", "RemoteRun.cs"),
            .. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.App", "ServerScripts"), "*.cs"),
        ];
        Assert.True(files.Count >= 4, "RemoteRun and the feature's files were not found");
        List<string> faults = [.. files.Where(file => Regex.IsMatch(CodeOf(file), @"\bsudo\b", RegexOptions.IgnoreCase)).Select(Path.GetFileName).OfType<string>()];
        Assert.True(faults.Count == 0, $"A script is never run with sudo here (the next item's): {string.Join(", ", faults)}");
    }
}
