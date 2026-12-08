using Avalonia;
using Nibbles.App;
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
}
