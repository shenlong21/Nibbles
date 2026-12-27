using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>One owner of what there is one of: a window is made, and the settings, the session, the saved connections and
/// the updates are had, only by <c>WindowsController</c>, which alone puts the theme and the features in place. A second
/// copy anywhere would write over the owner's.</summary>
public sealed partial class WindowRulesTests
{
    private const string Owner = "WindowsController.cs";

    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "Nibbles.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }
        return folder ?? throw new InvalidOperationException("The solution folder was not found.");
    }

    [Fact]
    public void Windows_and_what_there_is_one_of_are_made_by_the_owner_alone() => Holds(Made(), Owner);

    [Fact]
    public void The_theme_is_put_in_place_by_the_owner_alone() => Holds(ApplyTheme(), Owner, "Settings.cs");

    [Fact]
    public void The_features_are_turned_by_the_owner_alone() => Holds(PutInForce(), Owner, "FeatureSwitches.cs");

    /// <summary>A window opens in the Nibbles that runs: our own program is not started again. Its path is had only for ssh,
    /// which asks it for a password.</summary>
    [Fact]
    public void Our_own_program_is_not_started_again() => Holds(OwnProgram(), "ConnectionsController.cs");

    private static void Holds(Regex wrong, params string[] homes)
    {
        List<string> found = [.. Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !homes.Contains(Path.GetFileName(file)))
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => wrong.IsMatch(at.line))
            .Select(at => $"{Path.GetRelativePath(Root, at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, $"Only {string.Join(", ", homes)} does this; ask the owner (docs/architecture.md):"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    /// <summary>Written out or target-typed.</summary>
    [GeneratedRegex(@"\bnew (MainWindow|ConnectionStore|UpdatesController)\b"
        + @"|\b(MainWindow|ConnectionStore|UpdatesController)\??\s+\w+\s*(\{[^}]*\}\s*)?=\s*new\s*\("
        + @"|\b(Settings|Session)\.Load\(")]
    private static partial Regex Made();

    [GeneratedRegex(@"\bEnvironment\.ProcessPath\b|\bGetCurrentProcess\(\)[^;]*\.MainModule\b|\bGetCommandLineArgs\(\)\[0\]")]
    private static partial Regex OwnProgram();

    [GeneratedRegex(@"\bApplyTheme\(")]
    private static partial Regex ApplyTheme();

    [GeneratedRegex(@"\bPutInForce\(")]
    private static partial Regex PutInForce();
}
