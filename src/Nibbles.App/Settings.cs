using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia;
using Nibbles.Core.State;

namespace Nibbles.App;

/// <summary>The theme, font size and wrapping, kept in the user's application data.</summary>
internal sealed class Settings
{
    private static readonly string Location = DataFolder.Of("settings.json");

    /// <summary>The name of the theme (a palette): one the app carries, or a file in the themes folder.</summary>
    public string Theme { get; set; } = Themes.Default;

    /// <summary>"System" (as Windows is set), "Dark" or "Light".</summary>
    public string Appearance { get; set; } = "System";

    /// <summary>Whether the High Contrast theme takes the chosen one's place while the system asks for high contrast.</summary>
    public bool HighContrastWithSystem { get; set; } = true;

    /// <summary>Where the editor's tabs stand: "Theme" (as the theme says), "Top", "Left" or "Right".</summary>
    public string EditorTabs { get; set; } = "Theme";

    /// <summary>How the tool windows are switched: "Theme" (as the theme says), "Icons" or "Names".</summary>
    public string ToolWindowButtons { get; set; } = "Theme";

    public double FontSize { get; set; } = TextSizes.EditorFirst;

    /// <summary>Whether the size is the user's own choice; until it is, a theme's size holds.</summary>
    public bool FontSizeChosen { get; set; }

    /// <summary>The size code is written at: the user's, else the theme's, else the first one.</summary>
    [JsonIgnore]
    public double EditorSize =>
        // A size other than the first one, from before the choice was kept apart, was chosen.
        FontSizeChosen || FontSize != TextSizes.EditorFirst ? FontSize : Themes.Current?.Fonts.CodeSize ?? FontSize;

    /// <summary>Whether long lines wrap at the editor's edge instead of running off it.</summary>
    public bool WordWrap { get; set; }

    /// <summary>Whether spaces are drawn as dots and tabs as arrows.</summary>
    public bool ShowWhitespace { get; set; }

    /// <summary>Whether the editor takes Vim's keys and modes.</summary>
    public bool VimKeys { get; set; }

    /// <summary>Whether a save takes the space off the ends of lines, where no .editorconfig says.</summary>
    public bool TrimOnSave { get; set; }

    /// <summary>Whether a save ends a file with a line break, where no .editorconfig says.</summary>
    public bool FinalNewlineOnSave { get; set; }

    /// <summary>Whether Local History keeps earlier versions of the files seen.</summary>
    public bool KeepHistory { get; set; } = true;

    /// <summary>Whether the changed files are listed under their folders.</summary>
    public bool GitByFolder { get; set; }

    /// <summary>Whether a diff is shown in two columns.</summary>
    public bool DiffSideBySide { get; set; }

    /// <summary>Whether a commit is signed off with the committer's name.</summary>
    public bool SignOff { get; set; }

    /// <summary>Where a folder opens while files are open: "Ask", "Here" or "New" (a new window).</summary>
    public string OpenFolders { get; set; } = "Ask";

    /// <summary>Whether the Explorer deletes to the Recycle Bin without asking.</summary>
    public bool DeleteUnasked { get; set; }

    /// <summary>Whether the Explorer chooses the row of the file whose tab comes to the front.</summary>
    public bool AlwaysSelectOpenedFile { get; set; } = true;

    /// <summary>Whether connections' passwords may be kept unencrypted where no keyring runs; asked the first time one would be.</summary>
    public bool PlainSecrets { get; set; }

    /// <summary>Whether GitHub is asked for newer releases, at start and once a day.</summary>
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>The version being installed as the last window closed, for the next start to say how it went.</summary>
    public string? InstallingUpdate { get; set; }

    public static Settings Load()
    {
        try
        {
            Settings settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Location)) ?? new();
            settings.FontSize = Math.Clamp(settings.FontSize, TextSizes.EditorLeast, TextSizes.EditorMost);
            // A file from before themes and appearance were told apart: it named either.
            if (settings.Theme is "System" or "Dark" or "Light")
            {
                settings.Appearance = settings.Theme;
                settings.Theme = Themes.Default;
            }

            return settings;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Location)!);
            Nibbles.Core.Files.AtomicFile.Write(Location, JsonSerializer.Serialize(this));
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // The settings still hold for this run.
        }
    }

    /// <summary>Puts the chosen theme in place, or High Contrast, dark or light as the system is, while the system asks for
    /// high contrast and that is wanted.</summary>
    public void ApplyTheme(Application app)
    {
        bool high = HighContrastWithSystem && Themes.SystemAsksContrast(app);
        Themes.Apply(app, high ? Themes.HighContrast : Theme, high ? "System" : Appearance);
    }
}
