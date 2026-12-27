using System.Reflection;
using System.Text.RegularExpressions;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.Core.Features;
using Nibbles.Core.Preferences;
using Nibbles.Tests.Window;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Every feature can be turned off by one switch, and nothing gets round it (docs/feature-switches.md).</summary>
public sealed partial class FeatureRulesTests
{
    private static readonly string Root = FindRoot();

    /// <summary>The App's folders that are the window itself, not something a person could do without.</summary>
    private static readonly string[] TheWindowItself = ["About", "Assets", "Crashes", "Docking", "Preferences", "Shell", "Themes", "Ui", "Windows"];

    /// <summary>The features built before there were switches. A name only ever leaves this list, as the feature is given its
    /// switch; a new feature is never put on it.</summary>
    private static readonly string[] BeforeTheRule =
    [
        "Bookmarks", "Connections", "Explorer", "FindInFiles", "History", "LanguageServers", "Modes", "Navigation", "PasteHistory",
        "PathBar", "Problems", "RecentFiles", "Results", "ServerFiles", "ServerScripts", "SourceControl", "Structure", "Terminals",
        "Updates", "Welcome",
    ];

    /// <summary>The only places that make something move; each asks its feature.</summary>
    private static readonly string[] Movers = ["Slide.cs", "WorkingRing.cs"];

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static IEnumerable<string> Sources() => Directory.EnumerateFiles(Path.Combine(Root, "src"), "*", SearchOption.AllDirectories)
        .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".axaml", StringComparison.Ordinal))
        .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static List<string> Lines(Regex wrong, params string[] except) => [.. Sources()
        .Where(file => !except.Contains(Path.GetFileName(file)))
        .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
        .Where(at => wrong.IsMatch(at.line))
        .Select(at => $"{Path.GetRelativePath(Root, at.file)}:{at.i + 1}: {at.line.Trim()}")];

    /// <summary>On the window tests' thread, one at a time with them: the features are the whole app's.</summary>
    [Fact]
    public Task Every_feature_is_listed_and_has_one_switch_in_Settings_that_turns_it() => Headless.Run(() =>
    {
        List<Feature> declared = [.. typeof(AppFeatures).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.GetValue(null)).OfType<Feature>()];
        Assert.Equal(declared, AppFeatures.All);
        Assert.Equal(declared.Count, declared.Select(feature => feature.Name).Distinct().Count());

        Settings settings = new();
        try
        {
            foreach (Feature feature in AppFeatures.All)
            {
                ToggleSetting<Settings> toggle = FeatureSwitches.Of(feature);
                Assert.True(toggle.Row is not null, $"{feature.Name} has a switch nobody can reach: give it a row in Declared.cs");
                Assert.True(FeatureSwitches.IsSwitch(toggle));

                toggle.Set(settings, false);
                FeatureSwitches.PutInForce(settings);
                Assert.False(feature.IsOn, $"{feature.Name} is still on with its switch off");
                toggle.Set(settings, true);
                FeatureSwitches.PutInForce(settings);
                Assert.True(feature.IsOn, $"{feature.Name} is still off with its switch on");
            }
        }
        finally
        {
            FeatureSwitches.PutInForce(new Settings());
        }
        return Task.CompletedTask;
    });

    [Fact]
    public void A_part_of_a_feature_is_greyed_while_the_whole_is_off()
    {
        foreach (Feature part in AppFeatures.All.Where(feature => feature.Parent is not null))
        {
            Settings settings = new();
            SettingWhen<Settings>? when = FeatureSwitches.Of(part).When;
            Assert.True(when is not null, $"{part.Name}'s row says nothing while {part.Parent!.Name} is off: give it When = FeatureSwitches.PartOf(...)");
            FeatureSwitches.Of(part.Parent!).Set(settings, true);
            Assert.True(when.Holds(settings));
            FeatureSwitches.Of(part.Parent!).Set(settings, false);
            Assert.False(when.Holds(settings), $"{part.Name}'s row can be changed while {part.Parent!.Name} is off, and does nothing");
        }
    }

    [Fact]
    public void Nothing_moves_but_through_the_shared_slide()
    {
        List<string> found = Lines(Moves(), Movers);
        Assert.True(found.Count == 0, "An animation made here goes on with Animations off. Use a Slide (src/Nibbles.Ui/Motion) with its own feature:"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
        foreach (string mover in Movers)
        {
            string file = Sources().Single(file => Path.GetFileName(file) == mover);
            Assert.True(File.ReadAllText(file).Contains(".IsOn", StringComparison.Ordinal), $"{mover} makes something move and asks no feature");
        }
    }

    [Fact]
    public void A_feature_is_asked_of_and_turned_in_one_way()
    {
        string names = string.Join('|', AppFeatures.All.Select(feature => feature.Name));
        List<string> read = Lines(new Regex($@"(?<!nameof\()\b([sS]ettings|[hH]eld)\.({names})\b"), "Settings.cs", "Declared.cs", "SettingsWords.cs");
        Assert.True(read.Count == 0, "Ask the feature (AppFeatures.X.IsOn), which also knows what it is a part of:"
            + Environment.NewLine + string.Join(Environment.NewLine, read));
        List<string> turned = Lines(Turns(), "Feature.cs", "FeatureSwitches.cs");
        Assert.True(turned.Count == 0, "Only the settings turn a feature (FeatureSwitches):" + Environment.NewLine + string.Join(Environment.NewLine, turned));
    }

    [Fact]
    public void A_new_feature_folder_has_a_switch()
    {
        List<string> folders = [.. Directory.EnumerateDirectories(Path.Combine(Root, "src", "Nibbles.App")).Select(folder => Path.GetFileName(folder))
            .Where(name => name is not ("bin" or "obj"))];
        List<string> switched = [.. AppFeatures.All.Select(feature => feature.Name)];

        List<string> without = [.. folders.Except(TheWindowItself).Except(BeforeTheRule).Except(switched)];
        Assert.True(without.Count == 0, "Declare a feature of the folder's name in AppFeatures (docs/feature-switches.md): " + string.Join(", ", without));

        List<string> settled = [.. BeforeTheRule.Where(name => switched.Contains(name) || !folders.Contains(name))];
        Assert.True(settled.Count == 0, "These have a switch now, or are gone: take them off BeforeTheRule: " + string.Join(", ", settled));
    }

    [GeneratedRegex(@"RequestAnimationFrame|new\s+(\w+\.)*Animation\b|\bAnimations\s*=\s*[{\[]|using\s+Avalonia\.Animation|\bTransitions\b|TransitioningContentControl|<Animation\b|\.Animations>")]
    private static partial Regex Moves();

    [GeneratedRegex(@"\.Turn\(")]
    private static partial Regex Turns();
}
