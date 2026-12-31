using System.Text.Json;
using System.Text.RegularExpressions;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.Core.Preferences;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Every setting kept in settings.json is declared once, and the window's rows come from the declarations alone.</summary>
public sealed partial class SettingsRulesTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static List<string> KeptMembers()
    {
        using JsonDocument written = JsonDocument.Parse(JsonSerializer.Serialize(new Settings()));
        return [.. written.RootElement.EnumerateObject().Select(member => member.Name)];
    }

    [Fact]
    public void Every_member_kept_in_the_settings_file_has_one_declaration_and_every_declaration_names_a_member()
    {
        List<string> kept = KeptMembers();
        List<string> declared = [.. Declared.All.All.Where(s => s is not ActionSetting<Settings> and not ListSetting<Settings>).Select(s => s.Member)];

        Assert.Empty(kept.Except(declared));
        Assert.Empty(declared.Except(kept));
        Assert.Equal(declared.Count, declared.Distinct().Count());
        foreach (string member in kept)
        {
            Assert.NotNull(Declared.All.Of(member));
        }
    }

    [Fact]
    public void Every_row_stands_on_a_page_of_the_tree_and_every_page_is_named()
    {
        foreach (Setting<Settings> setting in Declared.All.WithRows)
        {
            Assert.True(Pages.Tree.Has(setting.Row!.Page), $"{setting.Member} is on {setting.Row.Page}, which is not a page");
            Assert.False(string.IsNullOrWhiteSpace(setting.Row.Label));
        }
        Assert.All(Pages.Tree.All, page => Assert.False(string.IsNullOrWhiteSpace(page.Name)));
    }

    [Fact]
    public void No_row_is_built_by_hand_in_the_settings_window()
    {
        Regex byHand = ByHand();
        List<string> found = [.. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.App", "Preferences"), "*.cs")
            .Where(file => byHand.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(Root, file))];
        Assert.True(found.Count == 0, "Declare a setting in Declared.cs; its row is made from it:" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void A_setting_that_is_changed_goes_through_the_settings_change()
    {
        // The window, the menus and the panels are alike only while every change is said: nothing outside Settings sets a
        // declared member by hand and saves.
        Regex assigned = new(@"\bsettings\.(" + string.Join('|', KeptMembers()) + @")\s*=[^=]");
        List<string> found = [.. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.App"), "*.cs", SearchOption.AllDirectories)
            .Where(file => Path.GetFileName(file) is not "Settings.cs" and not "Declared.cs")
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(file => assigned.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(Root, file))];
        Assert.True(found.Count == 0, "Change a setting with settings.Change(Declared.X, value):" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [GeneratedRegex(@"new\s+(CheckBox|ComboBox|NumericUpDown|TextBox)\b|FormRows\.Row\(")]
    private static partial Regex ByHand();
}
