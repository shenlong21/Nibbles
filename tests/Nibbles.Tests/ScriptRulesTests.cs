using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Where a script's arguments could get round their one home (script arguments ledger, R8 and R9).</summary>
public sealed partial class ScriptRulesTests
{
    /// <summary>Called, or handed over by its name alone.</summary>
    [Fact]
    public void A_local_script_is_run_only_by_the_terminal_panel() =>
        Assert.Equal(["TerminalPanel.cs"], RemoteRunRulesTests.Callers("Shells.Run"));

    [Fact]
    public void Arguments_are_kept_only_by_their_controller() =>
        Assert.Equal(["ScriptArgumentsController.cs"], RemoteRunRulesTests.Source()
            .Where(file => Made().IsMatch(RemoteRunRulesTests.CodeOf(file))).Select(Path.GetFileName));

    /// <summary>A store made, by its name or by <c>new()</c> where the type is said.</summary>
    [GeneratedRegex(@"new\s+ArgumentStore\b|\bArgumentStore\??\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex Made();
}
