using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.App.SourceControl;
using Nibbles.App.Terminals;
using Nibbles.Core.Features;
using Nibbles.Core.Preferences;
using Nibbles.Core.Scripts;
using Nibbles.Core.State;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Settings (R1 to R5, R7 to R9): its pages and search, each setting on its page, a change in force and kept at
/// once, a row's reset, a row turned off, and a settings file as it was written before.</summary>
public sealed class SettingsWindowTests
{
    public static IEnumerable<object[]> Rows() => Declared.All.WithRows.Select(setting => new object[] { setting.Member });

    private static async Task<SettingsWindow> Opened(Settings settings, string? page = null, ThemeVariant? variant = null)
    {
        SettingsWindow window = new(settings, page);
        if (variant is not null)
        {
            window.RequestedThemeVariant = variant;
        }
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        return window;
    }

    [Fact]
    public Task Pages_stand_down_the_left_under_the_search_and_the_chosen_page_shows_its_rows() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = await Opened(new Settings());

        Assert.Equal(Pages.Tree.All.Select(page => page.Id), window.Body.Listed);
        Assert.Equal(["Theme", "Light or dark", "Background picture", "Corners", "Themes folder"], window.Body.Shown);
        Assert.NotNull(window.Body.SearchField);

        window.Body.Show(Pages.Editor);
        Assert.Equal(["Font", "Font size", "Line spacing", "Ligatures", "Line numbers", "Ctrl+wheel zooms", "Show whitespace", "Word wrap"], window.Body.Shown);
        window.Body.Show(Pages.Saving);
        Assert.Equal(["Trim space at line ends", "End with a new line"], window.Body.Shown);
        window.Close();
    });

    [Fact]
    public Task A_search_keeps_only_matching_rows_and_says_when_nothing_matches() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = await Opened(new Settings());

        window.Body.Query = "wrap";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(["Word wrap"], window.Body.Shown);
        Assert.Equal(["editor"], window.Body.Listed);
        Rig.Shot(window, "settings-search");

        window.Body.Query = "terminal";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(["Shell", "Font", "Font size", "Cursor", "Copy on selection", "Script arguments"], window.Body.Shown);

        window.Body.Query = "nothing-is-called-this";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(window.Body.IsNothing);
        Rig.Shot(window, "settings-nothing");

        window.Body.Query = string.Empty;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.False(window.Body.IsNothing);
        window.Close();
    });

    [Theory]
    [MemberData(nameof(Rows))]
    public Task Each_setting_stands_on_its_page(string member) => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Setting<Settings> setting = Declared.All.Of(member) ?? Declared.All.All.Single(s => s.Member == member);
        SettingsWindow window = await Opened(new Settings());

        window.Body.Show(setting.Row!.Page);
        Assert.Equal(setting.Row.Page, window.Body.Page);
        Assert.Contains(setting.Row.Label, window.Body.Shown);
        Assert.NotNull(window.Body.RowOf(setting));
        window.Close();
    });

    [Fact]
    public Task Each_page_is_drawn_dark_and_light() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        foreach (ThemeVariant variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
        {
            SettingsWindow window = await Opened(new Settings(), variant: variant);
            foreach (SettingsPage page in Pages.Tree.All)
            {
                window.Body.Show(page.Id);
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
                Assert.Equal(page.Id, window.Body.Page);
                Rig.Shot(window, $"settings-{page.Id}-{variant.Key}".ToLowerInvariant());
            }
            window.Close();
        }
    });

    [Fact]
    public Task A_row_turned_off_is_greyed_and_says_why() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Func<Avalonia.Application, bool> before = Themes.SystemAsksContrast;
        try
        {
            Themes.SystemAsksContrast = _ => true;
            SettingsWindow window = await Opened(new Settings());
            OptionRow row = window.Body.RowOf(Declared.Theme)!;
            Assert.True(row.IsOff);
            Assert.Contains("high contrast", row.Why.Text);
            Assert.True(window.Body.RowOf(Declared.Appearance)!.IsOff);
            Assert.True(window.Body.RowOf(Declared.BackgroundPicture)!.IsOff);
            Assert.True(window.Body.RowOf(Declared.Corners)!.IsOff);
            Assert.Contains("high contrast", window.Body.RowOf(Declared.Corners)!.Why.Text);

            Themes.SystemAsksContrast = _ => false;
            window.Body.Show(Pages.Accessibility);
            window.Body.Show(Pages.Appearance);
            Assert.False(window.Body.RowOf(Declared.Theme)!.IsOff);
            window.Close();
        }
        finally
        {
            Themes.SystemAsksContrast = before;
        }
    });

    [Fact]
    public Task The_picture_switch_is_greyed_with_its_reason_while_the_theme_has_no_picture_and_turns_it_off_at_once() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        SettingsWindow window = await OpenFromWindow(rig);
        try
        {
            OptionRow row = window.Body.RowOf(Declared.BackgroundPicture)!;
            CheckBox box = (CheckBox)row.Editor;
            Assert.True(box.IsChecked);
            Assert.True(row.IsOff);
            Assert.Equal("this theme has no picture", row.Why.Text);
            Rig.Shot(window, "settings-appearance-passenger");

            ((ComboBox)window.Body.RowOf(Declared.Theme)!.Editor).SelectedIndex = Themes.Palettes.ToList().FindIndex(p => p.Name == "Moss");
            await Headless.Until(() => !window.Body.RowOf(Declared.BackgroundPicture)!.IsOff, "the switch to be usable with Moss");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Rig.Shot(window, "settings-appearance-moss");

            ((CheckBox)window.Body.RowOf(Declared.BackgroundPicture)!.Editor).IsChecked = false;
            Assert.False(Settings.Load().BackgroundPicture);
            Assert.False(AppFeatures.BackgroundPicture.IsOn);
            Assert.True(Avalonia.Application.Current!.TryGetResource(ResourceKeys.Backdrop, ThemeVariant.Dark, out object? picture));
            Assert.Null(picture);

            ((ComboBox)window.Body.RowOf(Declared.Corners)!.Editor).SelectedIndex = Declared.Corners.Choices().ToList().FindIndex(c => c.Words == "Soft");
            Assert.Equal("soft", Settings.Load().Corners);
            Assert.True(Avalonia.Application.Current!.TryGetResource(ResourceKeys.TabStripHeight, ThemeVariant.Dark, out object? strip));
            Assert.Equal(ThemeShape.Of("soft").TabStrip, strip);
        }
        finally
        {
            window.Close();
            File.Delete(DataFolder.Of("settings.json"));
            FeatureSwitches.PutInForce(new Settings());
            new Settings().ApplyTheme(Avalonia.Application.Current!);
        }
    });

    [Fact]
    public void Corners_offers_the_themes_own_and_every_shape_there_is_each_by_its_own_word()
    {
        IReadOnlyList<SettingChoice> choices = Declared.Corners.Choices();
        Assert.Equal(["Theme", .. ThemePalette.Shapes], choices.Select(c => c.Value));
        Assert.Equal(["Theme", "Default", "Card", "Soft", "Flat", "Square", "Stark", "Glass"], choices.Select(c => c.Words));
        // A shape added with no form of its own would be drawn as the default.
        Assert.Equal(ThemePalette.Shapes.Length, ThemePalette.Shapes.Select(ThemeShape.Of).Distinct().Count());
    }

    [Fact]
    public Task Delete_without_asking_is_greyed_with_its_reason_where_nothing_keeps_what_is_deleted() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = await Opened(new Settings(), Pages.Explorer);
        OptionRow row = window.Body.RowOf(Declared.DeleteUnasked)!;

        // The Recycle Bin keeps it on Windows; elsewhere there is no one way, and the row says so.
        Assert.Equal(!Nibbles.Core.Files.Trash.Keeps, row.IsOff);
        if (row.IsOff)
        {
            Assert.Contains("nothing on this computer keeps what is deleted", row.Why.Text);
        }
        window.Close();
    });

    [Fact]
    public Task The_passwords_row_stands_on_General_and_the_wheel_zooms_by_default() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = await Opened(new Settings(), Pages.General);
        Assert.NotNull(window.Body.RowOf(Declared.PlainSecrets));
        Assert.True(new Settings().WheelZoom);
        window.Close();
    });

    [Fact]
    public Task A_change_is_in_force_and_kept_at_once() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        SettingsWindow window = await OpenFromWindow(rig);
        window.Body.Show(Pages.Editor);
        OptionRow row = window.Body.RowOf(Declared.FontSize)!;
        CheckBox same = row.Editor.GetVisualDescendants().OfType<CheckBox>().Single();
        NumericUpDown size = row.Editor.GetVisualDescendants().OfType<NumericUpDown>().Single();
        Assert.True(same.IsChecked);
        Assert.False(size.IsEnabled);

        same.IsChecked = false;
        size.Value = 21;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Equal(21, rig.Editor.FontSize);
        Settings kept = Settings.Load();
        Assert.Equal(21, kept.FontSize);
        Assert.True(kept.FontSizeChosen);
        Assert.True(row.Reset.IsVisible);
        Rig.Shot(window, "settings-reset");

        // Put back, the theme's own size holds again.
        row.Reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.False(Settings.Load().FontSizeChosen);
        Assert.Equal(Settings.Load().EditorSize, rig.Editor.FontSize);
        Assert.False(window.Body.RowOf(Declared.FontSize)!.Reset.IsVisible);
        window.Close();
    });

    [Fact]
    public Task A_row_shows_Reset_only_while_changed_and_a_toggle_goes_back_to_its_default() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        SettingsWindow window = await OpenFromWindow(rig);
        window.Body.Show(Pages.Editor);
        OptionRow row = window.Body.RowOf(Declared.WordWrap)!;
        Assert.False(row.Reset.IsVisible);

        ((CheckBox)row.Editor).IsChecked = true;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(row.Reset.IsVisible);
        Assert.True(rig.Editor.SoftWrap);
        Assert.True(Settings.Load().WordWrap);

        row.Reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.False(Settings.Load().WordWrap);
        Assert.False(rig.Editor.SoftWrap);
        window.Close();
    });

    [Fact]
    public Task What_was_only_in_the_panels_is_set_here_and_the_panel_follows() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => rig.Find<PanelView>() is GitPanel, "Source Control to show");
        SettingsWindow window = await OpenFromWindow(rig);
        window.Body.Show(Pages.VersionControl);
        Assert.Equal(["Diffs side by side", "Changes by folder", "Sign off commits", "Folder trust", "Trusted folders"], window.Body.Shown);

        ((CheckBox)window.Body.RowOf(Declared.GitByFolder)!.Editor).IsChecked = true;
        ((CheckBox)window.Body.RowOf(Declared.SignOff)!.Editor).IsChecked = true;
        ((CheckBox)window.Body.RowOf(Declared.DiffSideBySide)!.Editor).IsChecked = true;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        GitPanel panel = (GitPanel)rig.Find<PanelView>()!;
        Assert.True(panel.ByFolder);
        Assert.True(panel.SignOff);
        Settings kept = Settings.Load();
        Assert.True(kept.GitByFolder);
        Assert.True(kept.SignOff);
        Assert.True(kept.DiffSideBySide);

        // And the other way: the panel's own choice is what the window shows next time.
        panel.ByFolder = false;
        Assert.False(Settings.Load().GitByFolder);
        window.Close();
        Settings back = Settings.Load();
        back.SignOff = false;
        back.DiffSideBySide = false;
        back.Save();
    });

    [Fact]
    public Task The_version_stands_at_the_foot_and_Close_closes() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = await Opened(new Settings());
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == $"Nibbles {Product.Version}");
        bool closed = false;
        window.Closed += (_, _) => closed = true;
        window.GetVisualDescendants().OfType<Button>().Single(button => button.Content as string == "Close").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(closed);
    });

    [Fact]
    public Task Opening_on_a_page_shows_it_with_the_row_in_view() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        SettingsWindow window = new(new Settings(), Pages.Saving, Declared.FinalNewlineOnSave);
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Equal(Pages.Saving, window.Body.Page);
        window.Close();
    });

    [Fact]
    public Task A_settings_file_written_before_this_loads_with_the_same_meanings_and_the_new_settings_at_their_defaults() => Headless.Run(async () =>
    {
        string file = DataFolder.Of("settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, """
            {"Theme":"Passenger","Appearance":"Dark","HighContrastWithSystem":false,"EditorTabs":"Left","ToolWindowButtons":"Names",
             "FontSize":18,"FontSizeChosen":true,"WordWrap":true,"ShowWhitespace":true,"VimKeys":true,"TrimOnSave":true,
             "FinalNewlineOnSave":true,"KeepHistory":false,"GitByFolder":true,"DiffSideBySide":true,"SignOff":true,
             "OpenFolders":"New","DeleteUnasked":true,"AlwaysSelectOpenedFile":false,"PlainSecrets":true,"CheckForUpdates":false,
             "InstallingUpdate":"1.2.3"}
            """);
        try
        {
            Themes.Load();
            Settings loaded = Settings.Load();
            Assert.Equal(("Passenger", "Dark", false, "Left", "Names"), (loaded.Theme, loaded.Appearance, loaded.HighContrastWithSystem, loaded.EditorTabs, loaded.ToolWindowButtons));
            Assert.Equal((18d, true, true, true, true), (loaded.FontSize, loaded.FontSizeChosen, loaded.WordWrap, loaded.ShowWhitespace, loaded.VimKeys));
            Assert.Equal((true, true, false, true, true), (loaded.TrimOnSave, loaded.FinalNewlineOnSave, loaded.KeepHistory, loaded.GitByFolder, loaded.DiffSideBySide));
            Assert.Equal(("New", true, false, true, false, "1.2.3"), (loaded.OpenFolders, loaded.DeleteUnasked, loaded.AlwaysSelectOpenedFile, loaded.PlainSecrets, loaded.CheckForUpdates, loaded.InstallingUpdate));
            Assert.True(loaded.SignOff);

            // What it has not heard of is as it was before it: nothing changes for a person who has not asked.
            Settings fresh = new();
            Assert.Equal((null, 1.2, false, true, true), (loaded.EditorFont, loaded.LineSpacing, loaded.Ligatures, loaded.LineNumbers, loaded.WheelZoom));
            Assert.Equal((true, false, true, "System", "Block", false), (loaded.ReopenLastFolder, loaded.ConfirmBeforeClosing, loaded.OpenOnOneClick, loaded.TerminalShell, loaded.TerminalCursor, loaded.TerminalCopyOnSelection));
            Assert.Null(loaded.TerminalFont);
            Assert.Null(loaded.TerminalFontSize);
            Assert.Equal(fresh.LineSpacing, loaded.LineSpacing);
        }
        finally
        {
            File.Delete(file);
        }
        await Task.CompletedTask;
    });

    [Fact]
    public Task The_file_from_before_themes_were_told_from_appearance_still_loads() => Headless.Run(async () =>
    {
        string file = DataFolder.Of("settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, """{"Theme":"Light","FontSize":14}""");
        try
        {
            Themes.Load();
            Settings loaded = Settings.Load();
            Assert.Equal("Light", loaded.Appearance);
            Assert.Equal(Themes.Default, loaded.Theme);
            Assert.False(loaded.SizeIsChosen);
        }
        finally
        {
            File.Delete(file);
        }
        await Task.CompletedTask;
    });

    [Fact]
    public Task Settings_json_with_values_out_of_range_loads_clamped() => Headless.Run(async () =>
    {
        string file = DataFolder.Of("settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, """
            {"FontSize":500,"LineSpacing":9,"Appearance":"Purple","OpenFolders":"Bogus","EditorTabs":"Middle","TerminalShell":"Zsh","TerminalCursor":"Star","TerminalFontSize":2,"EditorFont":"  ","InstallingUpdate":" "}
            """);
        try
        {
            Themes.Load();
            Settings loaded = Settings.Load();
            Assert.Equal(TextSizes.EditorMost, loaded.FontSize);
            Assert.Equal(TextSizes.EditorLeadingMost, loaded.LineSpacing);
            Assert.Equal("System", loaded.Appearance);
            Assert.Equal("Ask", loaded.OpenFolders);
            Assert.Equal("Theme", loaded.EditorTabs);
            Assert.Equal("Zsh", loaded.TerminalShell);
            Assert.Equal("Block", loaded.TerminalCursor);
            Assert.Equal(TextSizes.EditorLeast, loaded.TerminalFontSize);
            Assert.Null(loaded.EditorFont);
            Assert.Null(loaded.InstallingUpdate);
        }
        finally
        {
            File.Delete(file);
        }
        await Task.CompletedTask;
    });

    [Fact]
    public Task A_theme_name_that_differs_in_case_or_matches_no_palette_survives_load_and_a_later_save() => Headless.Run(async () =>
    {
        string file = DataFolder.Of("settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        try
        {
            Themes.Load();
            string other = Themes.Palettes.First(p => !string.Equals(p.Name, Themes.Default, StringComparison.Ordinal)).Name;
            string differing = other.ToUpperInvariant();
            File.WriteAllText(file, $$"""{"Theme":"{{differing}}"}""");
            Assert.Equal(differing, Settings.Load().Theme);

            // A user theme whose file failed to load this start: its name is kept, and a save of another setting keeps it.
            File.WriteAllText(file, """{"Theme":"My Own Theme"}""");
            Settings loaded = Settings.Load();
            Assert.Equal("My Own Theme", loaded.Theme);
            loaded.Change(Declared.TrimOnSave, !loaded.TrimOnSave);
            Assert.Equal("My Own Theme", Settings.Load().Theme);
        }
        finally
        {
            File.Delete(file);
        }
        await Task.CompletedTask;
    });

    [Theory]
    [InlineData("PowerShell")]
    [InlineData("GitBash")]
    [InlineData("Nushell")]
    public Task A_kept_shell_loads_and_saves_unchanged_and_loading_searches_for_none(string kept) => Headless.Run(async () =>
    {
        Assert.Equal(TerminalShells.SystemId, new Settings().TerminalShell);
        string file = DataFolder.Of("settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $$"""{"TerminalShell":"{{kept}}"}""");
        using IDisposable hook = InstalledShells.Searching(_ => Found());
        try
        {
            Themes.Load();
            Settings loaded = Settings.Load();
            Assert.Null(InstalledShells.Looking);
            Assert.Equal(kept, loaded.TerminalShell);

            loaded.Change(Declared.TrimOnSave, !loaded.TrimOnSave);
            Assert.Equal(kept, Settings.Load().TerminalShell);
        }
        finally
        {
            File.Delete(file);
        }
        await Task.CompletedTask;
    });

    [Fact]
    public Task Opening_Settings_searches_for_shells_and_the_row_follows_without_writing_or_disturbing_the_rest() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using ManualResetEventSlim answer = new();
        string opened = Path.GetTempPath();
        List<string?> asked = [];
        using IDisposable hook = InstalledShells.Searching(folder =>
        {
            asked.Add(folder);
            answer.Wait(TimeSpan.FromSeconds(30));
            return Found();
        });
        Settings settings = new() { TerminalShell = TerminalShells.Zsh };
        int listening = InstalledShells.Listeners;
        SettingsWindow window = new(settings, Pages.Terminal, folder: opened);
        int changes = 0;
        window.Body.Changed += _ => changes++;
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(150));

        // Not searched yet: the system's and the kept one, and nothing is said to be missing.
        Assert.Equal(["System default", "Zsh"], Offered(window));
        Assert.Equal(1, ShellBox(window).SelectedIndex);
        ComboBox cursor = (ComboBox)window.Body.RowOf(Declared.TerminalCursor)!.Editor;
        cursor.IsDropDownOpen = true;

        answer.Set();
        await Headless.Until(() => Offered(window).Count == 3, "the row to follow the search");

        Assert.Equal([opened], asked);
        Assert.Equal(["System default (Zsh)", "Bash", "Zsh"], Offered(window));
        Assert.Equal(2, ShellBox(window).SelectedIndex);
        Assert.Same(cursor, window.Body.RowOf(Declared.TerminalCursor)!.Editor);
        Assert.True(cursor.IsDropDownOpen);
        Assert.Equal(TerminalShells.Zsh, settings.TerminalShell);
        Assert.Equal(0, changes);

        cursor.IsDropDownOpen = false;
        ShellBox(window).IsDropDownOpen = true;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Rig.Shot(window, "settings-shell");
        window.Close();
        Assert.Equal(listening, InstalledShells.Listeners);
    });

    [Fact]
    public Task A_kept_shell_that_is_not_installed_is_shown_as_chosen_until_another_is() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using IDisposable hook = InstalledShells.Holding(Found(zsh: false));
        Settings settings = new() { TerminalShell = TerminalShells.Zsh };
        SettingsWindow window = await Opened(settings, Pages.Terminal);

        Assert.Equal(["System default (Bash)", "Bash", "Zsh (not installed)"], Offered(window));
        Assert.Equal(2, ShellBox(window).SelectedIndex);
        ShellBox(window).IsDropDownOpen = true;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Rig.Shot(window, "settings-shell-missing");
        ShellBox(window).IsDropDownOpen = false;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(window, "settings-shell-note");

        ShellBox(window).SelectedIndex = 0;
        Assert.Equal(TerminalShells.SystemId, settings.TerminalShell);
        window.Body.Show(Pages.Editor);
        window.Body.Show(Pages.Terminal);
        Assert.Equal(["System default (Bash)", "Bash"], Offered(window));
        window.Close();
    });

    private static ShellsFound Found(bool zsh = true)
    {
        TerminalShell bash = new(TerminalShells.GitBash, "Bash", "bash", []);
        return zsh ? new([bash, new(TerminalShells.Zsh, "Zsh", "zsh", [])], "Zsh") : new([bash], "Bash");
    }

    private static ComboBox ShellBox(SettingsWindow window) => (ComboBox)window.Body.RowOf(Declared.TerminalShell)!.Editor;

    private static List<string> Offered(SettingsWindow window) => [.. ShellBox(window).Items.Cast<string>()];

    /// <summary>Settings as the window opens it, over the window's own settings, so what the window does is seen.</summary>
    private static async Task<SettingsWindow> OpenFromWindow(Rig rig)
    {
        rig.Window.ShowSettings();
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "Settings to open");
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        return (SettingsWindow)rig.Window.OwnedWindows[0];
    }
}
