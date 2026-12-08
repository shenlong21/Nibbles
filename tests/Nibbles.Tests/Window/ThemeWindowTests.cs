using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App;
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
    public void The_users_own_size_wins_over_a_themes()
    {
        Themes.Load();
        Assert.Equal(17, new Settings { FontSize = 17 }.EditorSize);
        Assert.Equal(14, new Settings { FontSize = 14, FontSizeChosen = true }.EditorSize);
    }

    private static ListBox TabStrip(Rig rig) => rig.Window.GetVisualDescendants().OfType<ListBox>().First(list => list.Classes.Contains(StyleClasses.Tabs));
}
