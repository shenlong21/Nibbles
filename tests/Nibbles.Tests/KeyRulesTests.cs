using System.Reflection;
using System.Text.RegularExpressions;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Every key has one home, so a typo is a failed test and not a control that silently loses its look: a style
/// class is a <see cref="StyleClasses"/> constant, an icon an <see cref="IconKeys"/> one, a brush a <see cref="BrushKeys"/>
/// one, any other resource a <see cref="ResourceKeys"/> one. C# writes the constant, never the words; XAML, which cannot,
/// writes words the home holds.</summary>
public sealed partial class KeyRulesTests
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

    private static readonly string[] Projects = ["Nibbles.App", "Nibbles.Ui", "Nibbles.Editor"];

    private static IEnumerable<string> Files(string pattern, params string[] projects) =>
        projects.SelectMany(project => Directory.EnumerateFiles(Path.Combine(Root, "src", project), pattern, SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    private static string Short(string file) => Path.GetRelativePath(Root, file);

    private static HashSet<string> Values(Type home) =>
        [.. home.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!)];

    private static bool IsHome(string file) =>
        Path.GetFileName(file) is "StyleClasses.cs" or "IconKeys.cs" or "BrushKeys.cs" or "ResourceKeys.cs";

    [Fact]
    public void Every_style_class_in_xaml_is_in_its_home_and_every_one_there_is_styled()
    {
        HashSet<string> home = Values(typeof(StyleClasses));
        HashSet<string> styled = [];
        List<string> wrong = [];
        foreach (string file in Files("*.axaml", Projects))
        {
            string text = File.ReadAllText(file);
            foreach (Match selector in SelectorPattern().Matches(text))
            {
                string withoutNames = NamePattern().Replace(selector.Groups[1].Value, string.Empty);
                foreach (Match name in ClassInSelector().Matches(withoutNames))
                {
                    styled.Add(name.Groups[1].Value);
                }
            }
            foreach (Match attribute in ClassesAttribute().Matches(text))
            {
                foreach (string name in attribute.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!home.Contains(name))
                    {
                        wrong.Add($"{Short(file)}: the class \"{name}\" is not in StyleClasses");
                    }
                }
            }
        }
        wrong.AddRange(styled.Except(home).Order().Select(name => $"A style names the class \"{name}\", which is not in StyleClasses"));
        wrong.AddRange(home.Except(styled).Order().Select(name => $"StyleClasses.{name}: no style takes it, so it changes nothing"));
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Csharp_names_a_style_class_only_by_its_constant()
    {
        List<string> wrong = [];
        foreach (string file in Files("*.cs", Projects).Where(file => !IsHome(file)))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                if (ClassLiteral().IsMatch(lines[i]))
                {
                    wrong.Add($"{Short(file)}:{i + 1}: {lines[i].Trim()}  (take a StyleClasses constant)");
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Every_icon_key_is_an_icon_and_every_icon_has_a_key()
    {
        string icons = File.ReadAllText(Path.Combine(Root, "src", "Nibbles.Ui", "Icons.axaml"));
        HashSet<string> drawn = [.. IconKey().Matches(icons).Select(m => m.Groups[1].Value)];
        HashSet<string> home = Values(typeof(IconKeys));
        List<string> wrong = [];
        wrong.AddRange(home.Except(drawn).Order().Select(key => $"IconKeys has {key}, which Icons.axaml does not draw"));
        wrong.AddRange(drawn.Except(home).Order().Select(key => $"Icons.axaml draws {key}, which IconKeys does not name"));
        foreach (string file in Files("*.axaml", Projects))
        {
            foreach (Match used in IconInXaml().Matches(File.ReadAllText(file)))
            {
                if (!drawn.Contains(used.Groups[1].Value))
                {
                    wrong.Add($"{Short(file)}: {used.Groups[1].Value} is not in Icons.axaml");
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Every_brush_key_is_made_by_the_theme()
    {
        ThemePalette palette = ThemePalette.Parse(File.ReadAllText(Path.Combine(Root, "src", "Nibbles.App", "Themes", "palettes", "passenger.json")));
        foreach (bool dark in new[] { true, false })
        {
            ThemeColours made = ThemeBuilder.Build((dark ? palette.Dark : palette.Light)!, palette, dark);
            string[] missing = [.. Values(typeof(BrushKeys)).Where(key => !made.Brushes.ContainsKey(key)).Order()];
            Assert.True(missing.Length == 0, $"BrushKeys names what the theme does not make: {string.Join(", ", missing)}");
        }
    }

    [Fact]
    public void Csharp_names_a_brush_an_icon_or_a_resource_only_by_its_constant()
    {
        HashSet<string> keys = [.. Values(typeof(BrushKeys)), .. Values(typeof(IconKeys)), .. Values(typeof(ResourceKeys))];
        List<string> wrong = [];
        IEnumerable<string> files = Files("*.cs", Projects)
            .Append(Path.Combine(Root, "src", "Nibbles.Core", "Theming", "ThemeBuilder.cs"))
            .Where(file => !IsHome(file));
        foreach (string file in files)
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                foreach (Match literal in StringLiteral().Matches(lines[i]))
                {
                    if (keys.Contains(literal.Groups[1].Value) || literal.Groups[1].Value.StartsWith("Icon.", StringComparison.Ordinal))
                    {
                        wrong.Add($"{Short(file)}:{i + 1}: \"{literal.Groups[1].Value}\"  (take its BrushKeys, IconKeys or ResourceKeys constant)");
                    }
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [GeneratedRegex("Selector=\"([^\"]*)\"")]
    private static partial Regex SelectorPattern();

    [GeneratedRegex(@"#\w+")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"\.([A-Za-z][A-Za-z0-9]*)")]
    private static partial Regex ClassInSelector();

    [GeneratedRegex("\\bClasses=\"([^\"{]*)\"")]
    private static partial Regex ClassesAttribute();

    [GeneratedRegex("Classes\\s*(?:\\.(?:Add|Set|Remove|Contains)\\s*\\(\\s*\"|=\\s*\\{[^}]*\")")]
    private static partial Regex ClassLiteral();

    [GeneratedRegex("x:Key=\"(Icon\\.[A-Za-z0-9]+)\"")]
    private static partial Regex IconKey();

    [GeneratedRegex(@"\{StaticResource (Icon\.[A-Za-z0-9]+)\}")]
    private static partial Regex IconInXaml();

    [GeneratedRegex("\"([^\"\\\\]*)\"")]
    private static partial Regex StringLiteral();
}
