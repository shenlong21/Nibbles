using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What choosing a theme does to the window.</summary>
public sealed class ThemeWindowTests
{
    [Fact]
    public Task High_contrast_takes_over_only_while_the_system_asks_and_that_is_wanted() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Func<Application, bool> real = Themes.SystemAsksContrast;
        Settings settings = new() { Theme = "Moss" };
        try
        {
            Themes.SystemAsksContrast = _ => true;
            settings.ApplyTheme(Application.Current!);
            Assert.Equal("High Contrast", Themes.Current.Name);
            Assert.Equal("Moss", settings.Theme);
            rig.Shot("theme-high-contrast");

            settings.HighContrastWithSystem = false;
            settings.ApplyTheme(Application.Current!);
            Assert.Equal("Moss", Themes.Current.Name);
        }
        finally
        {
            Themes.SystemAsksContrast = real;
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    [Fact]
    public Task A_theme_brings_its_shape_and_its_size_of_code() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", """
            // A comment
            class Greeter
            {
                string Greet(string name) => $"Hello {name}";
            }
            """);
        try
        {
            foreach (string name in Themes.Palettes.Select(p => p.Name).ToArray())
            {
                new Settings { Theme = name, Appearance = "Dark" }.ApplyTheme(Application.Current!);
                await Headless.Until(() => true, "the theme to be in place");
                rig.Shot("theme-" + name.ToLowerInvariant().Replace(' ', '-'));
            }

            new Settings { Theme = "Cubicle" }.ApplyTheme(Application.Current!);
            await Headless.Until(() => rig.Editor.FontSize == 12 && TabStrip(rig).Bounds.Height == 30, "Cubicle's size and tabs");

            new Settings { Theme = "Sorbet" }.ApplyTheme(Application.Current!);
            await Headless.Until(() => rig.Editor.FontSize == 14 && TabStrip(rig).Bounds.Height == 40, "Sorbet's size and tabs");
            Assert.Contains("JetBrains Mono", rig.Editor.FontFamily.FamilyNames.ToString());
            Assert.StartsWith("Victor Mono", rig.Editor.FontFamily.Name);
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    [Fact]
    public Task A_themes_picture_lies_where_it_asks_and_nowhere_else() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        try
        {
            ThemeBackdrop[] Drawing() => [.. rig.Window.GetVisualDescendants().OfType<ThemeBackdrop>().Where(b => b.IsEffectivelyVisible && b.Drawn is not null)];

            // Moss: the editor, the welcome page and the tool windows.
            new Settings { Theme = "Moss" }.ApplyTheme(Application.Current!);
            await Headless.Until(() => Drawing().Length > 0, "Moss's picture");
            Assert.Equal([BackdropPlaces.Editor, BackdropPlaces.ToolWindows], Drawing().Select(b => b.Place).Distinct().Order());
            rig.Shot("picture-moss");

            new Settings().ApplyTheme(Application.Current!);
            await Headless.Until(() => Drawing().Length == 0, "no picture");

            // Every theme that names a picture has one that is read.
            foreach (ThemePalette theme in Themes.Palettes.Where(p => p.DarkBackground is not null).ToArray())
            {
                new Settings { Theme = theme.Name, Appearance = "Dark" }.ApplyTheme(Application.Current!);
                Assert.True(Application.Current!.TryGetResource(ResourceKeys.Backdrop, Avalonia.Styling.ThemeVariant.Dark, out object? found)
                    && found is BackdropPicture, theme.Name);
            }
            Assert.Empty(Themes.Problems);
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    [Fact]
    public void A_themes_file_cannot_point_its_picture_elsewhere()
    {
        string theme = """{"background": {"image": "../secret.png"}}""";
        Assert.Throws<PaletteException>(() => ThemeBackground.Read(System.Text.Json.Nodes.JsonNode.Parse(theme)!["background"]));
    }

    [Fact]
    public Task The_users_own_size_wins_over_a_themes() => Headless.Run(() =>
    {
        Themes.Load();
        new Settings { Theme = "Cubicle" }.ApplyTheme(Application.Current!);
        try
        {
            Assert.Equal(12, new Settings().EditorSize);
            Assert.Equal(17, new Settings { FontSize = 17 }.EditorSize);
            Assert.Equal(14, new Settings { FontSize = 14, FontSizeChosen = true }.EditorSize);
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
        return Task.CompletedTask;
    });

    private static ListBox TabStrip(Rig rig) => rig.Window.GetVisualDescendants().OfType<ListBox>().First(list => list.Classes.Contains(StyleClasses.Tabs));
}
