using System.Reflection;
using System.Text.RegularExpressions;
using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What keeps sudo's password and its calls where they belong (sudo-saves ledger, R7 and R9): a <c>sudo</c> call is made
/// only by <see cref="SudoCommand"/>, the command login is reached only through the session and the sudo save, the password is
/// named and read only where the save needs it, no builder takes it, and the sudoers check cannot be left out by a caller.</summary>
public sealed partial class SudoRulesTests
{
    private const BindingFlags Every = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    // sudo with a flag, or as the command a string starts with or runs after a separator, or as a program's name. "sudo on" is
    // how the words to the person name it.
    [GeneratedRegex(@"\bsudo\s+(-|"")|(?:[""'|;&(]|\benv\s+\S+)\s*sudo\s+(?!on\b)\w|""sudo""")]
    private static partial Regex SudoCall();

    [Fact]
    public void A_sudo_call_is_written_only_in_SudoCommand()
    {
        List<string> files = [.. RemoteRunRulesTests.Source()
            .Where(file => SudoCall().IsMatch(RemoteRunRulesTests.CodeOf(file)))
            .Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];
        Assert.Equal(["SudoCommand.cs"], files);
    }

    [Theory]
    [InlineData("\"sudo cat x\"", true)]
    [InlineData("\"cd /etc && sudo rm x\"", true)]
    [InlineData("\"env A=b sudo tee x\"", true)]
    [InlineData("\"sudo -n true\"", true)]
    [InlineData("Program(\"sudo\")", true)]
    [InlineData("$\"sudo on {address} needs a terminal\"", false)]
    [InlineData("\"Saved with sudo: later saves use it\"", false)]
    public void The_rule_knows_a_call_from_words(string code, bool call) => Assert.Equal(call, SudoCall().IsMatch(code));

    [Fact]
    public void The_command_login_is_made_and_used_only_by_the_session_and_the_sudo_save()
    {
        Assert.Equal(["IRemoteLink.cs", "RemoteSessions.cs", "SshNetLinks.cs"], RemoteRunRulesTests.Callers("MakeCommands("));
        Assert.Equal(["ServerFilesController.Sudo.cs"], RemoteRunRulesTests.Callers("RunWithCommandsAsync("));
        Assert.Equal(
            ["IRemoteLink.cs", "RemoteSessions.cs", "ServerFilesController.Sudo.cs", "SshNetCommands.cs", "SshNetLinks.cs", "SudoSave.cs"],
            RemoteRunRulesTests.Callers("IRemoteCommands"));
        List<string> runs = [.. RemoteRunRulesTests.Source()
            .Where(file => RunsCommands(RemoteRunRulesTests.CodeOf(file)))
            .Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];
        Assert.Equal(["SudoSave.cs"], runs);
    }

    /// <summary>Whether code runs a line on a command login, whatever it calls it: every name declared as one, made by
    /// <c>MakeCommands</c>, or given to a lambda beside the link.</summary>
    private static bool RunsCommands(string code) =>
        Regex.Matches(code, @"\bIRemoteCommands\??\s+(\w+)|(\w+)\s*=\s*[\w.]*MakeCommands\(|\(\w+,\s*(\w+)\)\s*=>")
            .SelectMany(match => match.Groups.Cast<Group>().Skip(1)).Where(group => group.Success && group.Value != "_").Select(group => group.Value).Distinct()
            .Any(name => Regex.IsMatch(code, $@"\b{name}[?!]?\.RunAsync\("));

    [Theory]
    [InlineData("IRemoteCommands login = x; login.RunAsync(line)", true)]
    [InlineData("var shell = links.MakeCommands(c); shell.RunAsync(line)", true)]
    [InlineData("session.RunWithCommandsAsync((link, any) => any.RunAsync(line))", true)]
    [InlineData("(_, commands) => SudoSave.RemoveAsync(commands); session.RunAsync(work)", false)]
    public void The_rule_sees_a_command_login_under_any_name(string code, bool runs) => Assert.Equal(runs, RunsCommands(code));

    [Fact]
    public void The_password_is_named_only_where_the_sudo_save_needs_it()
    {
        // Never in the terminal, the server scripts or the connections: those files are not in the list.
        Assert.Equal(["ServerFilesController.Sudo.cs", "SudoPassword.cs", "SudoSave.cs"], RemoteRunRulesTests.Callers("SudoPassword"));
    }

    [Fact]
    public void No_builder_of_a_sudo_line_takes_the_password()
    {
        IEnumerable<MethodInfo> methods = typeof(SudoCommand).GetMethods(Every);
        Assert.NotEmpty(methods);
        List<string> faults = [.. methods
            .Where(method => method.GetParameters().Any(parameter => parameter.ParameterType == typeof(SudoPassword) || parameter.ParameterType == typeof(SudoState)))
            .Select(method => method.Name)];
        Assert.True(faults.Count == 0, "A line is built with a flag that says whether a password is sent, never with the password: " + string.Join(", ", faults));
    }

    [Fact]
    public void The_passwords_bytes_are_read_only_by_the_sudo_save() =>
        Assert.Equal(["SudoSave.cs"], RemoteRunRulesTests.Callers(".Input("));

    [Fact]
    public void The_script_decides_sudoers_before_it_chooses_and_checks_before_it_moves()
    {
        string script = SudoCommand.Script;
        int sudoers = script.IndexOf("case \"$real\" in /etc/sudoers|/etc/sudoers.d/*)", StringComparison.Ordinal);
        int choice = script.IndexOf("*) case \"$kind\" in", StringComparison.Ordinal);
        int check = script.IndexOf("visudo -c -f", StringComparison.Ordinal);
        int move = script.IndexOf("put new \"$base\"", StringComparison.Ordinal);
        Assert.True(sudoers >= 0 && choice >= 0 && check >= 0 && move >= 0, "The script's sudoers case, its choice, its check or its move is gone.");
        Assert.True(sudoers < choice, "The sudoers case must come before the choice of swap or in place, or a link could steer around it.");
        Assert.True(sudoers < check && check < move && move < choice, "visudo -c -f must come before the move, both inside the sudoers case.");
        Assert.Equal(check, script.LastIndexOf("visudo -c -f", StringComparison.Ordinal));
    }

    [Fact]
    public void No_member_of_the_sudo_save_takes_a_parameter_that_names_a_check()
    {
        List<string> faults = [];
        foreach (Type type in new[] { typeof(SudoCommand), typeof(SudoSave) })
        {
            foreach (MethodInfo method in type.GetMethods(Every).Where(method => !method.IsSpecialName))
            {
                faults.AddRange(method.GetParameters()
                    .Where(parameter => Names(parameter.Name) || Names(parameter.ParameterType.Name))
                    .Select(parameter => $"{type.Name}.{method.Name}({parameter.Name})"));
            }
        }
        Assert.True(faults.Count == 0, "No caller may say that a check is to be skipped: " + string.Join(", ", faults));

        static bool Names(string? word) => word is not null
            && (word.Contains("check", StringComparison.OrdinalIgnoreCase) || word.Contains("visudo", StringComparison.OrdinalIgnoreCase) || word.Contains("sudoers", StringComparison.OrdinalIgnoreCase));
    }
}
