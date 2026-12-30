using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.Core.State;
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
        Settings settings = new() { Theme = "Moss", Corners = "soft" };
        try
        {
            Themes.SystemAsksContrast = _ => true;
            settings.ApplyTheme(Application.Current!);
            Assert.Equal("High Contrast", Themes.Current.Name);
            Assert.Equal("Moss", settings.Theme);
            // It keeps its own shape, whatever Corners says.
            Assert.Equal(ThemeShape.Of("stark").TabStrip, Resource(ResourceKeys.TabStripHeight, ThemeVariant.Dark));
            Assert.Equal(ThemeShape.Of("stark").Card, Resource(ResourceKeys.RadiusCard, ThemeVariant.Light));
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
            await Headless.Until(() => rig.Editor.FontSize == 12 && TabStrip(rig.Window).Bounds.Height == 30, "Cubicle's size and tabs");

            new Settings { Theme = "Sorbet" }.ApplyTheme(Application.Current!);
            await Headless.Until(() => rig.Editor.FontSize == 14 && TabStrip(rig.Window).Bounds.Height == 40, "Sorbet's size and tabs");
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
            // Moss: the editor, the welcome page and the tool windows.
            new Settings { Theme = "Moss" }.ApplyTheme(Application.Current!);
            await Headless.Until(() => Drawing(rig.Window).Length > 0, "Moss's picture");
            Assert.Equal([BackdropPlaces.Editor, BackdropPlaces.ToolWindows], Drawing(rig.Window).Select(b => b.Place).Distinct().Order());
            rig.Shot("picture-moss");

            new Settings().ApplyTheme(Application.Current!);
            await Headless.Until(() => Drawing(rig.Window).Length == 0, "no picture");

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
    public Task With_the_picture_off_no_window_draws_one_in_any_place_and_the_rest_of_the_theme_stays() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string other = Directory.CreateDirectory(rig.PathOf("second")).FullName;
        try
        {
            Settings settings = rig.Owner.Settings;
            Assert.True(settings.BackgroundPicture);
            MainWindow second = rig.Another(other);
            // Orbit's lies over the frame, the editor and, in the window with no file open, the welcome page.
            settings.Change(Declared.Theme, "Orbit");
            await Headless.Until(() => Drawing(rig.Window).Concat(Drawing(second)).Select(b => b.Place).Distinct().Order()
                .SequenceEqual([BackdropPlaces.Editor, BackdropPlaces.Frame, BackdropPlaces.Welcome]), "Orbit's picture in its three places");
            settings.Change(Declared.Theme, "Moss");
            await Headless.Until(() => Drawing(rig.Window).Length > 0 && Drawing(second).Length > 0, "Moss's picture in both windows");
            object? panel = Resource(BrushKeys.Panel, ThemeVariant.Dark)?.ToString();
            object? strip = Resource(ResourceKeys.TabStripHeight, ThemeVariant.Dark);
            object? font = Application.Current!.Resources[ResourceKeys.CodeFont];

            settings.Change(Declared.BackgroundPicture, false);
            await Headless.Until(() => Drawing(rig.Window).Length == 0 && Drawing(second).Length == 0, "no picture in either window");
            rig.Shot("picture-moss-off");
            Assert.Equal(panel, Resource(BrushKeys.Panel, ThemeVariant.Dark)?.ToString());
            Assert.Equal(strip, Resource(ResourceKeys.TabStripHeight, ThemeVariant.Dark));
            Assert.Equal(font, Application.Current!.Resources[ResourceKeys.CodeFont]);
            Assert.Same(Themes.Find("Moss").Layout, Themes.Current.Layout);

            // Every theme that has one, the frame's and the welcome page's included, dark and light.
            foreach (ThemePalette theme in Themes.Palettes.Where(p => p.HasPicture).ToArray())
            {
                settings.Change(Declared.Theme, theme.Name);
                Assert.Null(Resource(ResourceKeys.Backdrop, ThemeVariant.Dark));
                Assert.Null(Resource(ResourceKeys.Backdrop, ThemeVariant.Light));
                await Headless.Pass(TimeSpan.FromMilliseconds(20));
                Assert.Empty(Drawing(rig.Window));
                Assert.Empty(Drawing(second));
            }

            // Kept for the next start.
            second.Close();
            settings.Change(Declared.Theme, "Moss");
            Assert.False(Settings.Load().BackgroundPicture);
            await rig.Reopen();
            Assert.Null(Resource(ResourceKeys.Backdrop, ThemeVariant.Dark));
            Assert.Empty(Drawing(rig.Window));

            rig.Owner.Settings.Change(Declared.BackgroundPicture, true);
            Assert.NotNull(Resource(ResourceKeys.Backdrop, ThemeVariant.Dark));
            Assert.NotNull(Resource(ResourceKeys.Backdrop, ThemeVariant.Light));
        }
        finally
        {
            PutBack();
        }
    });

    [Fact]
    public Task A_picture_that_is_off_is_not_read_and_a_users_own_is_not_drawn() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(Themes.UserFolder);
        string moss;
        using (StreamReader reader = new(AssetLoader.Open(new Uri("avares://nibbles/Themes/palettes/moss.json"))))
        {
            moss = reader.ReadToEnd();
        }
        string[] made = [.. new[] { "mine.json", "lost.json", "mine.webp" }.Select(name => Path.Combine(Themes.UserFolder, name))];
        File.WriteAllText(made[0], moss.Replace("\"Moss\"", "\"Mine\"").Replace("moss.webp", "mine.webp"));
        File.WriteAllText(made[1], moss.Replace("\"Moss\"", "\"Lost\"").Replace("moss.webp", "lost.webp"));
        using (Stream from = AssetLoader.Open(new Uri("avares://nibbles/Themes/pictures/moss.webp")))
        using (FileStream to = File.Create(made[2]))
        {
            from.CopyTo(to);
        }
        try
        {
            Themes.Load();
            Settings settings = new() { BackgroundPicture = false };
            FeatureSwitches.PutInForce(settings);
            foreach (string name in new[] { "Mine", "Lost" })
            {
                settings.Theme = name;
                settings.ApplyTheme(Application.Current!);
                Assert.Null(Resource(ResourceKeys.Backdrop, ThemeVariant.Dark));
                Assert.Null(Resource(ResourceKeys.Backdrop, ThemeVariant.Light));
            }
            // A file that was read would have said it could not be.
            Assert.Empty(Themes.Problems);

            settings.BackgroundPicture = true;
            FeatureSwitches.PutInForce(settings);
            Assert.Contains("lost.webp", Assert.Single(Themes.Problems));
            settings.Theme = "Mine";
            settings.ApplyTheme(Application.Current!);
            Assert.NotNull(Resource(ResourceKeys.Backdrop, ThemeVariant.Dark));
        }
        finally
        {
            foreach (string file in made)
            {
                File.Delete(file);
            }
            Themes.Load();
            PutBack();
        }
        await Task.CompletedTask;
    });

    [Fact]
    public Task Corners_put_a_shape_over_every_theme_in_every_window_and_Theme_gives_its_own_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.cs", "class Greeter\n{\n}\n");
        string other = Directory.CreateDirectory(rig.PathOf("second")).FullName;
        File.WriteAllText(Path.Combine(other, "b.cs"), "class Other;\n");
        try
        {
            Settings settings = rig.Owner.Settings;
            Assert.Equal("Theme", settings.Corners);
            MainWindow second = rig.Another(other);
            second.OpenFile(Path.Combine(other, "b.cs"));
            string[] themes = ["Passenger", "Moss", "Cubicle", "Sorbet", "Phosphor"];
            foreach (string shape in ThemePalette.Shapes)
            {
                settings.Change(Declared.Corners, shape);
                ThemeShape form = ThemeShape.Of(shape);
                foreach (string name in themes)
                {
                    settings.Change(Declared.Theme, name);
                    foreach (ThemeVariant variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
                    {
                        Assert.Equal(form.Card, Resource(ResourceKeys.RadiusCard, variant));
                        Assert.Equal(form.Control, Resource(ResourceKeys.RadiusControl, variant));
                        Assert.Equal(form.Tab, Resource(ResourceKeys.RadiusTab, variant));
                        Assert.Equal(form.TabStrip, Resource(ResourceKeys.TabStripHeight, variant));
                        Assert.Equal(form.Header, Resource(ResourceKeys.HeaderHeight, variant));
                        // The picture stays where the theme has one for the variant (Phosphor has none by day).
                        ThemePalette theme = Themes.Find(name);
                        ThemeBackground? own = variant == ThemeVariant.Light && theme.Light is not null ? theme.LightBackground : theme.DarkBackground;
                        Assert.Equal(own is not null, Resource(ResourceKeys.Backdrop, variant) is BackdropPicture);
                    }
                    // Its fonts and arrangement are its own still.
                    Assert.Same(Themes.Find(name).Layout, Themes.Current.Layout);
                    Assert.Same(Themes.Find(name).Fonts, Themes.Current.Fonts);
                }
                await Headless.Until(() => TabStrip(rig.Window).Bounds.Height == form.TabStrip && TabStrip(second).Bounds.Height == form.TabStrip,
                    $"{shape}'s tabs in both windows");
            }

            settings.Change(Declared.Theme, "Moss");
            foreach (string shape in new[] { "square", "soft" })
            {
                settings.Change(Declared.Corners, shape);
                await Headless.Until(() => TabStrip(rig.Window).Bounds.Height == ThemeShape.Of(shape).TabStrip, $"{shape}'s tabs");
                rig.Shot("corners-moss-" + shape);
            }

            // In the dark: Passenger fixes the open tab's colour, Sorbet's hangs on the shape.
            settings.Change(Declared.Appearance, "Dark");
            foreach (string name in new[] { "Passenger", "Sorbet" })
            {
                settings.Change(Declared.Theme, name);
                foreach (string shape in new[] { "square", "soft" })
                {
                    settings.Change(Declared.Corners, shape);
                    await Headless.Until(() => TabStrip(rig.Window).Bounds.Height == ThemeShape.Of(shape).TabStrip, $"{shape}'s tabs in the dark");
                    rig.Shot($"corners-{name}-{shape}-dark".ToLowerInvariant());
                }
            }

            settings.Change(Declared.Theme, "Cubicle");
            settings.Change(Declared.Corners, Settings.CornersOfTheme);
            await Headless.Until(() => TabStrip(rig.Window).Bounds.Height == 30, "Cubicle's own tabs");

            // Kept for the next start.
            second.Close();
            settings.Change(Declared.Corners, "soft");
            Assert.Equal("soft", Settings.Load().Corners);
            await rig.Reopen();
            Assert.Equal(ThemeShape.Of("soft").TabStrip, Resource(ResourceKeys.TabStripHeight, ThemeVariant.Dark));

            // A kept value that is no shape is the theme's own.
            File.WriteAllText(DataFolder.Of("settings.json"), """{"Corners":"hexagon"}""");
            Assert.Equal(Settings.CornersOfTheme, Settings.Load().Corners);
        }
        finally
        {
            PutBack();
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

    private static ListBox TabStrip(MainWindow window) => window.GetVisualDescendants().OfType<ListBox>().First(list => list.Classes.Contains(StyleClasses.Tabs));

    private static ThemeBackdrop[] Drawing(MainWindow window) =>
        [.. window.GetVisualDescendants().OfType<ThemeBackdrop>().Where(b => b.IsEffectivelyVisible && b.Drawn is not null)];

    private static object? Resource(string key, ThemeVariant variant) =>
        Application.Current!.TryGetResource(key, variant, out object? found) ? found : null;

    /// <summary>What these tests change that the whole run shares: the settings file, the features and the theme.</summary>
    private static void PutBack()
    {
        File.Delete(DataFolder.Of("settings.json"));
        FeatureSwitches.PutInForce(new Settings());
        new Settings().ApplyTheme(Application.Current!);
    }
}
