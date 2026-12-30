using System.Text.RegularExpressions;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Tests.Window;
using Xunit;

namespace Nibbles.Tests;

/// <summary>The rules that keep a window with no folder from standing on the home folder, or on whatever folder Nibbles was
/// started from, and its Git commands saying why they are greyed.</summary>
public sealed partial class NoFolderRulesTests
{
    private static readonly string Root = FindRoot();

    /// <summary>The files that may name the user's own folder, each with its reason.</summary>
    private static readonly string[] MayReadHome =
    [
        // Where a window with no folder stands, for what must start somewhere.
        Path.Combine("Shell", "MainWindow.Windows.cs"),
        // What that is told from.
        Path.Combine("Windows", "WindowsController.cs"),
        // The start, which is given it.
        "App.axaml.cs",
        // Where ssh keeps its keys.
        Path.Combine("Connections", "ConnectionDialog.cs"),
    ];

    /// <summary>The files that may ask where a window with no folder stands: a terminal, Save As, Clone and Vim's <c>:e</c>.</summary>
    private static readonly string[] MayStand =
    [
        Path.Combine("Shell", "MainWindow.Windows.cs"),
        Path.Combine("Shell", "MainWindow.Terminals.cs"),
        Path.Combine("Shell", "MainWindow.Tabs.cs"),
        Path.Combine("Shell", "MainWindow.SourceControl.cs"),
        Path.Combine("Shell", "MainWindow.Modes.cs"),
    ];

    [GeneratedRegex(@"\bowner\.Home\b|SpecialFolder\.(UserProfile|Personal)\b")]
    private static partial Regex Home();

    [GeneratedRegex(@"\bStanding\b")]
    private static partial Regex Standing();

    [GeneratedRegex(@"\bCurrentDirectory\b|Directory\.GetCurrentDirectory")]
    private static partial Regex Current();

    [Fact]
    public void Home_is_read_only_where_it_is_named() => Assert.Equal([], Reading(Home(), MayReadHome));

    [Fact]
    public void Only_what_must_start_somewhere_asks_where_a_window_stands() =>
        // The Terminals and SourceControl folders take it from the window, through their hosts.
        Assert.Equal([], Reading(Standing(), MayStand).Where(file => !file.StartsWith("Terminals", StringComparison.Ordinal)
            && !file.StartsWith("SourceControl", StringComparison.Ordinal)));

    [Fact]
    public void Only_the_start_reads_the_current_folder() => Assert.Equal([], Reading(Current(), ["Program.cs"]));

    [Fact]
    public Task With_no_folder_every_Git_command_but_Stop_has_the_one_reason() => Headless.Run(async () =>
    {
        Window.Windows.ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        MainWindow window = rig.Another();
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        List<AppAction> git = [.. window.Commands.Where(command => command.Palette?.StartsWith("Git:", StringComparison.Ordinal) == true
            && command.Palette != GitWords.StopPalette)];

        Assert.NotEmpty(git);
        Assert.All(git, command => Assert.Equal((command.Name, NoFolderWords.Why), (command.Name, command.Why)));
        window.Close();
    });

    private static IEnumerable<string> Reading(Regex what, string[] allowed)
    {
        string app = Path.Combine(Root, "src", "Nibbles.App");
        return Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(app, file))
            .Where(file => !file.StartsWith("obj", StringComparison.Ordinal) && !file.StartsWith("bin", StringComparison.Ordinal)
                && !allowed.Contains(file)
                // A comment says what it likes.
                && File.ReadLines(Path.Combine(app, file)).Any(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && what.IsMatch(line)));
    }

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }
}
