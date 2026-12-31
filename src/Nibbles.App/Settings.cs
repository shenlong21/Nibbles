using System.Text.Json.Serialization;
using Avalonia;
using Nibbles.App.Preferences;
using Nibbles.Core.Preferences;
using Nibbles.Core.State;

namespace Nibbles.App;

/// <summary>What the user chose, kept in the user's application data.</summary>
internal sealed class Settings
{
    private static readonly string Location = DataFolder.Of("settings.json");

    /// <summary>The name of the theme (a palette): one the app carries, or a file in the themes folder.</summary>
    public string Theme { get; set; } = Themes.Default;

    /// <summary>"System" (as Windows is set), "Dark" or "Light".</summary>
    public string Appearance { get; set; } = "System";

    /// <summary>Whether the High Contrast theme takes the chosen one's place while the system asks for high contrast.</summary>
    public bool HighContrastWithSystem { get; set; } = true;

    /// <summary>Whether a theme's background picture is drawn.</summary>
    public bool BackgroundPicture { get; set; } = true;

    /// <summary><see cref="Corners"/> as the theme has them.</summary>
    public const string CornersOfTheme = "Theme";

    /// <summary>The shape of the window's corners, tabs and headers: the theme's own, or one of <c>ThemePalette.Shapes</c>.</summary>
    public string Corners { get; set; } = CornersOfTheme;

    /// <summary>Where the editor's tabs stand: "Theme" (as the theme says), "Top", "Left" or "Right".</summary>
    public string EditorTabs { get; set; } = "Theme";

    /// <summary>How the tool windows are switched: "Theme" (as the theme says), "Icons" or "Names".</summary>
    public string ToolWindowButtons { get; set; } = "Theme";

    /// <summary>Whether anything moves for the look of it. This and the three after it are features' switches, asked of as
    /// <see cref="Nibbles.Core.Features.AppFeatures"/> and never read from here.</summary>
    public bool Animations { get; set; } = true;

    /// <summary>Whether the side panels slide open and shut.</summary>
    public bool SidePanelAnimation { get; set; } = true;

    /// <summary>Whether the rows under a folder slide open and shut.</summary>
    public bool FolderAnimation { get; set; } = true;

    /// <summary>Whether the lines under a fold in the editor slide.</summary>
    public bool CodeFoldAnimation { get; set; } = true;

    public double FontSize { get; set; } = TextSizes.EditorFirst;

    /// <summary>Whether the size is the user's own choice; until it is, a theme's size holds.</summary>
    public bool FontSizeChosen { get; set; }

    /// <summary>The size code is written at: the user's, else the theme's, else the first one.</summary>
    [JsonIgnore]
    public double EditorSize =>
        // A size other than the first one, from before the choice was kept apart, was chosen.
        SizeIsChosen ? FontSize : Themes.Current?.Fonts.CodeSize ?? FontSize;

    /// <summary>Whether the size is the user's own: chosen, or one other than the first from before the choice was kept apart.</summary>
    [JsonIgnore]
    public bool SizeIsChosen => FontSizeChosen || FontSize != TextSizes.EditorFirst;

    /// <summary>The family code is written in, ahead of the theme's; null for the theme's.</summary>
    public string? EditorFont { get; set; }

    /// <summary>How tall a line is, as a multiple of the font size.</summary>
    public double LineSpacing { get; set; } = TextSizes.EditorLeading;

    /// <summary>Whether pairs of characters are drawn as one sign where the font has one.</summary>
    public bool Ligatures { get; set; }

    /// <summary>Whether the editor shows its line numbers.</summary>
    public bool LineNumbers { get; set; } = true;

    /// <summary>Whether Ctrl and the mouse wheel change the font size.</summary>
    public bool WheelZoom { get; set; } = true;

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

    /// <summary>Whether a start with no folder given opens the last one; off, no folder, with the Welcome page.</summary>
    public bool ReopenLastFolder { get; set; } = true;

    /// <summary>Whether closing the window asks first.</summary>
    public bool ConfirmBeforeClosing { get; set; }

    /// <summary>Whether the Explorer opens a file on one click; off, a click picks the row and a double click opens it.</summary>
    public bool OpenOnOneClick { get; set; } = true;

    /// <summary>The shell a new terminal starts: one of <see cref="Nibbles.Core.Scripts.TerminalShells"/>' ids, the
    /// system's own at first. One not on this computer is kept, and gives way where a terminal opens.</summary>
    public string TerminalShell { get; set; } = Nibbles.Core.Scripts.TerminalShells.SystemId;

    /// <summary>The terminal's font family; null for the editor's.</summary>
    public string? TerminalFont { get; set; }

    /// <summary>The terminal's text size; null for the editor's, zoom included.</summary>
    public double? TerminalFontSize { get; set; }

    /// <summary>The terminal cursor's shape: a <see cref="Nibbles.Terminal.CursorShape"/>'s name.</summary>
    public string TerminalCursor { get; set; } = nameof(Nibbles.Terminal.CursorShape.Block);

    /// <summary>Whether text selected in a terminal is copied at once.</summary>
    public bool TerminalCopyOnSelection { get; set; }

    /// <summary>Whether a script can be given arguments. A feature's switch, asked of as
    /// <see cref="Nibbles.Core.Features.AppFeatures"/> and never read from here.</summary>
    public bool ScriptArguments { get; set; } = true;

    /// <summary>Whether a folder has to be trusted before Git or a language server runs in it. A feature's switch, asked of
    /// as <see cref="Nibbles.Core.Features.AppFeatures"/> and never read from here.</summary>
    public bool FolderTrust { get; set; } = true;

    /// <summary>Whether GitHub is asked for newer releases, at start and once a day.</summary>
    public bool CheckForUpdates { get; set; } = true;

    /// <summary>The version being installed as the last window closed, for the next start to say how it went.</summary>
    public string? InstallingUpdate { get; set; }

    /// <summary>The file this was loaded from, which says what was found in it; null for settings not loaded.</summary>
    [JsonIgnore]
    public KeptFile? Kept { get; private set; }

    /// <summary>What the file holds, else the defaults; a file that cannot be read is set aside or left unwritten
    /// (<see cref="KeptFile"/>).</summary>
    /// <param name="readOnly">The file is only ever read, and changes hold while the process runs.</param>
    public static Settings Load(bool readOnly = false)
    {
        KeptFile file = new(Location, readOnly);
        if (file.Read<Settings>() is not { } settings)
        {
            return new() { Kept = file };
        }
        settings.Kept = file;
        // A file from before themes and appearance were told apart: it named either.
        if (settings.Theme is "System" or "Dark" or "Light")
        {
            settings.Appearance = settings.Theme;
            settings.Theme = Themes.Default;
        }
        settings.Theme = Themes.NameNow(settings.Theme);

        // What every setting allows: the one clamp, from the declarations.
        Declared.All.Clamp(settings);
        return settings;
    }

    /// <summary>Raised after a setting is changed, from Settings or from a menu or panel, and kept.</summary>
    public event Action<Setting<Settings>>? Changed;

    /// <summary>Gives a setting a value, keeps it and says so; nothing happens where it already holds it. Every place that
    /// changes a setting goes through here, so the window, the menus and the panels are always alike.</summary>
    public void Change<TValue>(Setting<Settings, TValue> setting, TValue value)
    {
        if (EqualityComparer<TValue>.Default.Equals(setting.Value(this), value))
        {
            return;
        }
        setting.Set(this, value);
        Announce(setting);
    }

    /// <summary>Puts a setting's default back, keeps it and says so.</summary>
    public void Reset(Setting<Settings> setting)
    {
        setting.Reset(this);
        Announce(setting);
    }

    /// <summary>Keeps what has been changed in a setting and says so: for an editor that has set the value itself.</summary>
    public void Announce(Setting<Settings> setting)
    {
        Save();
        Changed?.Invoke(setting);
    }

    public void Save()
    {
        try
        {
            (Kept ?? new KeptFile(Location)).Write(this);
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
        Themes.ChooseFonts(EditorFont, TerminalFont);
        string? shape = high || Corners == CornersOfTheme ? null : Corners;
        Themes.Apply(app, high ? Themes.HighContrast : Theme, high ? "System" : Appearance, shape);
    }
}
