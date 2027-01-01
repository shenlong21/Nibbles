using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Nibbles.App.FolderTrust;
using Nibbles.App.Terminals;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.Preferences;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;

namespace Nibbles.App.Preferences;

/// <summary>Every setting of <see cref="Settings"/>, declared once: how it is kept, what it allows, its page, label, note and
/// search words. The window, the search and the load's clamp all read <see cref="All"/>. A member is written with
/// <c>nameof</c>; the declarations stand in page order, the ones with no row last.</summary>
internal static class Declared
{
    private const double SizeStep = 1;
    private const double SpacingStep = 0.05;
    private const int SpacingDecimals = 2;

    // Appearance

    public static readonly ChoiceSetting<Settings> Theme = new(nameof(Settings.Theme), s => s.Theme, (s, v) => s.Theme = v,
        () => [.. Themes.Palettes.Select(p => new SettingChoice(p.Name, p.Name))],
        Row(Pages.Appearance, SettingsWords.Theme.Label, null, SettingsWords.Theme.Search), keepsUnknown: true)
    {
        When = new(s => !AsksContrast(s), SettingsWords.Whys.HighContrast),
    };

    public static readonly ChoiceSetting<Settings> Appearance = new(nameof(Settings.Appearance), s => s.Appearance, (s, v) => s.Appearance = v,
        () => [new("System", SettingsWords.Appearance.System), new("Dark", SettingsWords.Appearance.Dark), new("Light", SettingsWords.Appearance.Light)],
        Row(Pages.Appearance, SettingsWords.Appearance.Label, null, SettingsWords.Appearance.Search))
    {
        When = new(s => !AsksContrast(s), SettingsWords.Whys.HighContrast)
        {
            And = new(s => Themes.Find(s.Theme).Light is not null, SettingsWords.Whys.DarkTheme),
        },
    };

    public static readonly ToggleSetting<Settings> BackgroundPicture = new(nameof(Settings.BackgroundPicture), s => s.BackgroundPicture, (s, v) => s.BackgroundPicture = v,
        Row(Pages.Appearance, SettingsWords.BackgroundPicture.Label, SettingsWords.BackgroundPicture.Note, SettingsWords.BackgroundPicture.Search))
    {
        When = new(s => !AsksContrast(s), SettingsWords.Whys.HighContrast)
        {
            And = new(s => Themes.Find(s.Theme).HasPicture, SettingsWords.Whys.NoPicture),
        },
    };

    public static readonly ChoiceSetting<Settings> Corners = new(nameof(Settings.Corners), s => s.Corners, (s, v) => s.Corners = v,
        () => [new(Settings.CornersOfTheme, SettingsWords.Corners.Theme), .. ThemePalette.Shapes.Select(shape => new SettingChoice(shape, SettingsWords.Corners.Of(shape)))],
        Row(Pages.Appearance, SettingsWords.Corners.Label, SettingsWords.Corners.Note, SettingsWords.Corners.Search))
    {
        When = new(s => !AsksContrast(s), SettingsWords.Whys.HighContrast),
    };

    public static readonly ActionSetting<Settings> ThemesFolder = new("ThemesFolder", SettingsWords.ThemesFolder.Button, OpenThemesFolderAsync,
        Row(Pages.Appearance, SettingsWords.ThemesFolder.Label, ThemesNote(), SettingsWords.ThemesFolder.Search));

    // Appearance › Layout

    public static readonly ChoiceSetting<Settings> EditorTabs = new(nameof(Settings.EditorTabs), s => s.EditorTabs, (s, v) => s.EditorTabs = v,
        () => [new("Theme", SettingsWords.EditorTabs.Theme), new("Top", SettingsWords.EditorTabs.Top), new("Left", SettingsWords.EditorTabs.Left), new("Right", SettingsWords.EditorTabs.Right)],
        Row(Pages.Layout, SettingsWords.EditorTabs.Label, SettingsWords.EditorTabs.Note, SettingsWords.EditorTabs.Search));

    public static readonly ChoiceSetting<Settings> ToolWindowButtons = new(nameof(Settings.ToolWindowButtons), s => s.ToolWindowButtons, (s, v) => s.ToolWindowButtons = v,
        () => [new("Theme", SettingsWords.ToolWindowButtons.Theme), new("Icons", SettingsWords.ToolWindowButtons.Icons), new("Names", SettingsWords.ToolWindowButtons.Names)],
        Row(Pages.Layout, SettingsWords.ToolWindowButtons.Label, SettingsWords.ToolWindowButtons.Note, SettingsWords.ToolWindowButtons.Search));

    // Appearance › Animations: each a feature's switch (FeatureSwitches)

    public static readonly ToggleSetting<Settings> Animations = new(nameof(Settings.Animations), s => s.Animations, (s, v) => s.Animations = v,
        Row(Pages.Animations, SettingsWords.Animations.Label, SettingsWords.Animations.Note, SettingsWords.Animations.Search));

    public static readonly ToggleSetting<Settings> SidePanelAnimation = new(nameof(Settings.SidePanelAnimation), s => s.SidePanelAnimation, (s, v) => s.SidePanelAnimation = v,
        Row(Pages.Animations, SettingsWords.SidePanelAnimation.Label, SettingsWords.SidePanelAnimation.Note, SettingsWords.SidePanelAnimation.Search))
    {
        When = FeatureSwitches.PartOf(AppFeatures.Animations, SettingsWords.Whys.AnimationsOff),
    };

    public static readonly ToggleSetting<Settings> FolderAnimation = new(nameof(Settings.FolderAnimation), s => s.FolderAnimation, (s, v) => s.FolderAnimation = v,
        Row(Pages.Animations, SettingsWords.FolderAnimation.Label, SettingsWords.FolderAnimation.Note, SettingsWords.FolderAnimation.Search))
    {
        When = FeatureSwitches.PartOf(AppFeatures.Animations, SettingsWords.Whys.AnimationsOff),
    };

    public static readonly ToggleSetting<Settings> CodeFoldAnimation = new(nameof(Settings.CodeFoldAnimation), s => s.CodeFoldAnimation, (s, v) => s.CodeFoldAnimation = v,
        Row(Pages.Animations, SettingsWords.CodeFoldAnimation.Label, SettingsWords.CodeFoldAnimation.Note, SettingsWords.CodeFoldAnimation.Search))
    {
        When = FeatureSwitches.PartOf(AppFeatures.Animations, SettingsWords.Whys.AnimationsOff),
    };

    // Accessibility

    public static readonly ToggleSetting<Settings> HighContrastWithSystem = new(nameof(Settings.HighContrastWithSystem), s => s.HighContrastWithSystem, (s, v) => s.HighContrastWithSystem = v,
        Row(Pages.Accessibility, SettingsWords.HighContrast.Label, SettingsWords.HighContrast.Note, SettingsWords.HighContrast.Search));

    // General

    public static readonly ToggleSetting<Settings> ReopenLastFolder = new(nameof(Settings.ReopenLastFolder), s => s.ReopenLastFolder, (s, v) => s.ReopenLastFolder = v,
        Row(Pages.General, SettingsWords.ReopenLastFolder.Label, SettingsWords.ReopenLastFolder.Note, SettingsWords.ReopenLastFolder.Search));

    public static readonly ToggleSetting<Settings> ConfirmBeforeClosing = new(nameof(Settings.ConfirmBeforeClosing), s => s.ConfirmBeforeClosing, (s, v) => s.ConfirmBeforeClosing = v,
        Row(Pages.General, SettingsWords.ConfirmBeforeClosing.Label, SettingsWords.ConfirmBeforeClosing.Note, SettingsWords.ConfirmBeforeClosing.Search));

    public static readonly ChoiceSetting<Settings> OpenFolders = new(nameof(Settings.OpenFolders), s => s.OpenFolders, (s, v) => s.OpenFolders = v,
        () => [new("Ask", SettingsWords.OpenFolders.Ask), new("Here", SettingsWords.OpenFolders.Here), new("New", SettingsWords.OpenFolders.New)],
        Row(Pages.General, SettingsWords.OpenFolders.Label, SettingsWords.OpenFolders.Note, SettingsWords.OpenFolders.Search));

    public static readonly ToggleSetting<Settings> KeepHistory = new(nameof(Settings.KeepHistory), s => s.KeepHistory, (s, v) => s.KeepHistory = v,
        Row(Pages.General, SettingsWords.KeepHistory.Label, SettingsWords.KeepHistory.Note, SettingsWords.KeepHistory.Search));

    public static readonly ToggleSetting<Settings> CheckForUpdates = new(nameof(Settings.CheckForUpdates), s => s.CheckForUpdates, (s, v) => s.CheckForUpdates = v,
        Row(Pages.General, SettingsWords.CheckForUpdates.Label, SettingsWords.CheckForUpdates.Note, SettingsWords.CheckForUpdates.Search));

    public static readonly ToggleSetting<Settings> PlainSecrets = new(nameof(Settings.PlainSecrets), s => s.PlainSecrets, (s, v) => s.PlainSecrets = v,
        Row(Pages.General, SettingsWords.PlainSecrets.Label, SettingsWords.PlainSecrets.Note, SettingsWords.PlainSecrets.Search));

    // Editor

    public static readonly FontSetting<Settings> EditorFont = new(nameof(Settings.EditorFont), s => s.EditorFont, (s, v) => s.EditorFont = v, SettingsWords.EditorFont.None,
        Row(Pages.Editor, SettingsWords.EditorFont.Label, null, SettingsWords.EditorFont.Search));

    /// <summary>The size shown is the one in force, the theme's where none is chosen; changing it chooses one, and the default
    /// is "none chosen".</summary>
    public static readonly NumberSetting<Settings> FontSize = new(nameof(Settings.FontSize), s => s.EditorSize,
        (s, v) =>
        {
            s.FontSize = v;
            s.FontSizeChosen = true;
        },
        TextSizes.EditorLeast, TextSizes.EditorMost, SizeStep,
        Row(Pages.Editor, SettingsWords.FontSize.Label, null, SettingsWords.FontSize.Search),
        unit: SettingsWords.FontSize.Unit,
        follows: new NumberFollows<Settings>(SettingsWords.FontSize.Follows, s => s.SizeIsChosen, s =>
        {
            s.FontSize = TextSizes.EditorFirst;
            s.FontSizeChosen = false;
        }));

    public static readonly NumberSetting<Settings> LineSpacing = new(nameof(Settings.LineSpacing), s => s.LineSpacing, (s, v) => s.LineSpacing = v,
        TextSizes.EditorLeadingLeast, TextSizes.EditorLeadingMost, SpacingStep,
        Row(Pages.Editor, SettingsWords.LineSpacing.Label, SettingsWords.LineSpacing.Note, SettingsWords.LineSpacing.Search),
        decimals: SpacingDecimals);

    public static readonly ToggleSetting<Settings> Ligatures = new(nameof(Settings.Ligatures), s => s.Ligatures, (s, v) => s.Ligatures = v,
        Row(Pages.Editor, SettingsWords.Ligatures.Label, SettingsWords.Ligatures.Note, SettingsWords.Ligatures.Search));

    public static readonly ToggleSetting<Settings> LineNumbers = new(nameof(Settings.LineNumbers), s => s.LineNumbers, (s, v) => s.LineNumbers = v,
        Row(Pages.Editor, SettingsWords.LineNumbers.Label, null, SettingsWords.LineNumbers.Search));

    public static readonly ToggleSetting<Settings> WheelZoom = new(nameof(Settings.WheelZoom), s => s.WheelZoom, (s, v) => s.WheelZoom = v,
        Row(Pages.Editor, SettingsWords.WheelZoom.Label, SettingsWords.WheelZoom.Note, SettingsWords.WheelZoom.Search));

    public static readonly ToggleSetting<Settings> ShowWhitespace = new(nameof(Settings.ShowWhitespace), s => s.ShowWhitespace, (s, v) => s.ShowWhitespace = v,
        Row(Pages.Editor, SettingsWords.ShowWhitespace.Label, SettingsWords.ShowWhitespace.Note, SettingsWords.ShowWhitespace.Search));

    public static readonly ToggleSetting<Settings> WordWrap = new(nameof(Settings.WordWrap), s => s.WordWrap, (s, v) => s.WordWrap = v,
        Row(Pages.Editor, SettingsWords.WordWrap.Label, SettingsWords.WordWrap.Note, SettingsWords.WordWrap.Search));

    // Editor › Typing

    public static readonly ToggleSetting<Settings> VimKeys = new(nameof(Settings.VimKeys), s => s.VimKeys, (s, v) => s.VimKeys = v,
        Row(Pages.Typing, SettingsWords.VimKeys.Label, SettingsWords.VimKeys.Note, SettingsWords.VimKeys.Search));

    // Editor › Saving

    public static readonly ToggleSetting<Settings> TrimOnSave = new(nameof(Settings.TrimOnSave), s => s.TrimOnSave, (s, v) => s.TrimOnSave = v,
        Row(Pages.Saving, SettingsWords.TrimOnSave.Label, SettingsWords.TrimOnSave.Note, SettingsWords.TrimOnSave.Search, "trim_trailing_whitespace"));

    public static readonly ToggleSetting<Settings> FinalNewlineOnSave = new(nameof(Settings.FinalNewlineOnSave), s => s.FinalNewlineOnSave, (s, v) => s.FinalNewlineOnSave = v,
        Row(Pages.Saving, SettingsWords.FinalNewline.Label, SettingsWords.FinalNewline.Note, SettingsWords.FinalNewline.Search, "insert_final_newline"));

    // Explorer

    public static readonly ToggleSetting<Settings> AlwaysSelectOpenedFile = new(nameof(Settings.AlwaysSelectOpenedFile), s => s.AlwaysSelectOpenedFile, (s, v) => s.AlwaysSelectOpenedFile = v,
        Row(Pages.Explorer, SettingsWords.AlwaysSelect.Label, SettingsWords.AlwaysSelect.Note, SettingsWords.AlwaysSelect.Search));

    public static readonly ToggleSetting<Settings> OpenOnOneClick = new(nameof(Settings.OpenOnOneClick), s => s.OpenOnOneClick, (s, v) => s.OpenOnOneClick = v,
        Row(Pages.Explorer, SettingsWords.OpenOnOneClick.Label, SettingsWords.OpenOnOneClick.Note, SettingsWords.OpenOnOneClick.Search));

    public static readonly ToggleSetting<Settings> DeleteUnasked = new(nameof(Settings.DeleteUnasked), s => s.DeleteUnasked, (s, v) => s.DeleteUnasked = v,
        Row(Pages.Explorer, SettingsWords.DeleteUnasked.Label, SettingsWords.DeleteUnasked.Note, SettingsWords.DeleteUnasked.Search))
    {
        When = new(_ => Trash.Keeps, SettingsWords.Whys.NothingKeeps),
    };

    // Terminal

    public static readonly ChoiceSetting<Settings> TerminalShell = new(nameof(Settings.TerminalShell), s => s.TerminalShell, (s, v) => s.TerminalShell = v,
        ShellsOffered, Row(Pages.Terminal, SettingsWords.TerminalShell.Label, SettingsWords.TerminalShell.Note, SettingsWords.TerminalShell.Search),
        keepsUnknown: true)
    {
        Missing = ShellMissing,
    };

    public static readonly FontSetting<Settings> TerminalFont = new(nameof(Settings.TerminalFont), s => s.TerminalFont, (s, v) => s.TerminalFont = v, SettingsWords.TerminalFont.None,
        Row(Pages.Terminal, SettingsWords.TerminalFont.Label, null, SettingsWords.TerminalFont.Search));

    /// <summary>Follows the editor's size (zoom included) until one is chosen.</summary>
    public static readonly NumberSetting<Settings> TerminalFontSize = new(nameof(Settings.TerminalFontSize), s => s.TerminalFontSize ?? s.EditorSize,
        (s, v) => s.TerminalFontSize = v,
        TextSizes.EditorLeast, TextSizes.EditorMost, SizeStep,
        Row(Pages.Terminal, SettingsWords.TerminalFontSize.Label, null, SettingsWords.TerminalFontSize.Search),
        unit: SettingsWords.TerminalFontSize.Unit,
        follows: new NumberFollows<Settings>(SettingsWords.TerminalFontSize.Follows, s => s.TerminalFontSize is not null, s => s.TerminalFontSize = null));

    public static readonly ChoiceSetting<Settings> TerminalCursor = new(nameof(Settings.TerminalCursor), s => s.TerminalCursor, (s, v) => s.TerminalCursor = v,
        () => [new(nameof(CursorShape.Block), SettingsWords.TerminalCursor.Block), new(nameof(CursorShape.Underline), SettingsWords.TerminalCursor.Underline), new(nameof(CursorShape.Bar), SettingsWords.TerminalCursor.Bar)],
        Row(Pages.Terminal, SettingsWords.TerminalCursor.Label, null, SettingsWords.TerminalCursor.Search));

    public static readonly ToggleSetting<Settings> TerminalCopyOnSelection = new(nameof(Settings.TerminalCopyOnSelection), s => s.TerminalCopyOnSelection, (s, v) => s.TerminalCopyOnSelection = v,
        Row(Pages.Terminal, SettingsWords.TerminalCopy.Label, SettingsWords.TerminalCopy.Note, SettingsWords.TerminalCopy.Search));

    /// <summary>A feature's switch (FeatureSwitches).</summary>
    public static readonly ToggleSetting<Settings> ScriptArguments = new(nameof(Settings.ScriptArguments), s => s.ScriptArguments, (s, v) => s.ScriptArguments = v,
        Row(Pages.Terminal, SettingsWords.ScriptArguments.Label, SettingsWords.ScriptArguments.Note, SettingsWords.ScriptArguments.Search));

    // Version Control

    public static readonly ToggleSetting<Settings> DiffSideBySide = new(nameof(Settings.DiffSideBySide), s => s.DiffSideBySide, (s, v) => s.DiffSideBySide = v,
        Row(Pages.VersionControl, SettingsWords.DiffSideBySide.Label, SettingsWords.DiffSideBySide.Note, SettingsWords.DiffSideBySide.Search));

    public static readonly ToggleSetting<Settings> GitByFolder = new(nameof(Settings.GitByFolder), s => s.GitByFolder, (s, v) => s.GitByFolder = v,
        Row(Pages.VersionControl, SettingsWords.GitByFolder.Label, SettingsWords.GitByFolder.Note, SettingsWords.GitByFolder.Search));

    public static readonly ToggleSetting<Settings> SignOff = new(nameof(Settings.SignOff), s => s.SignOff, (s, v) => s.SignOff = v,
        Row(Pages.VersionControl, SettingsWords.SignOff.Label, SettingsWords.SignOff.Note, SettingsWords.SignOff.Search));

    /// <summary>A feature's switch (FeatureSwitches).</summary>
    public static readonly ToggleSetting<Settings> FolderTrust = new(nameof(Settings.FolderTrust), s => s.FolderTrust, (s, v) => s.FolderTrust = v,
        Row(Pages.VersionControl, SettingsWords.FolderTrust.Label, SettingsWords.FolderTrust.Note, SettingsWords.FolderTrust.Search));

    public static readonly ListSetting<Settings> AnsweredFolders = new("AnsweredFolders",
        () => TrustedList.Current?.Entries() ?? [], SettingsWords.AnsweredFolders.None,
        changed => TrustedList.Current?.Listen(changed) ?? TrustedList.Nothing,
        Row(Pages.VersionControl, SettingsWords.AnsweredFolders.Label, SettingsWords.AnsweredFolders.Note, SettingsWords.AnsweredFolders.Search))
    {
        When = FeatureSwitches.PartOf(AppFeatures.FolderTrust, SettingsWords.Whys.FolderTrustOff),
    };

    // Kept, with no row of their own

    public static readonly ToggleSetting<Settings> FontSizeChosen = new(nameof(Settings.FontSizeChosen), s => s.FontSizeChosen, (s, v) => s.FontSizeChosen = v);

    public static readonly TextSetting<Settings> InstallingUpdate = new(nameof(Settings.InstallingUpdate), s => s.InstallingUpdate, (s, v) => s.InstallingUpdate = v);

    /// <summary>All of them, in the order Settings shows them: what the window, the search and the load's clamp read.</summary>
    public static DeclaredSettings<Settings> All { get; } = new(
    [
        Theme, Appearance, BackgroundPicture, Corners, ThemesFolder, EditorTabs, ToolWindowButtons,
        Animations, SidePanelAnimation, FolderAnimation, CodeFoldAnimation, HighContrastWithSystem,
        ReopenLastFolder, ConfirmBeforeClosing, OpenFolders, KeepHistory, CheckForUpdates, PlainSecrets,
        EditorFont, FontSize, LineSpacing, Ligatures, LineNumbers, WheelZoom, ShowWhitespace, WordWrap,
        VimKeys, TrimOnSave, FinalNewlineOnSave,
        AlwaysSelectOpenedFile, OpenOnOneClick, DeleteUnasked,
        TerminalShell, TerminalFont, TerminalFontSize, TerminalCursor, TerminalCopyOnSelection, ScriptArguments,
        DiffSideBySide, GitByFolder, SignOff, FolderTrust, AnsweredFolders,
        FontSizeChosen, InstallingUpdate,
    ]);

    /// <summary>The system's own shell, naming it once it is known, then each shell the last search found.</summary>
    private static IReadOnlyList<SettingChoice> ShellsOffered() =>
    [
        new(TerminalShells.SystemId, InstalledShells.SystemName is { } name
            ? SettingsWords.TerminalShell.SystemDefault(name)
            : TerminalShells.Name(TerminalShells.SystemId)),
        .. InstalledShells.Shells.Select(shell => new SettingChoice(shell.Id, shell.Name)),
    ];

    /// <summary>The words for a kept shell the list lacks: its name, and that it is not installed once a search has told.</summary>
    private static string? ShellMissing(string id) => id == TerminalShells.SystemId ? null
        : InstalledShells.Searched ? $"{TerminalShells.Name(id)} {OptionWords.NotInstalled}"
        : TerminalShells.Name(id);

    private static SettingRow Row(string page, string label, string? note, string search, params string[] over) =>
        new(page, label, note, search) { Over = over.Length == 0 ? null : new EditorConfigOver(over) };

    /// <summary>Whether High Contrast stands in for the chosen theme, which turns the theme's rows off.</summary>
    private static bool AsksContrast(Settings settings) =>
        settings.HighContrastWithSystem && Application.Current is { } app && Themes.SystemAsksContrast(app);

    private static string ThemesNote() => Themes.Problems.Count == 0 ? SettingsWords.ThemesFolder.Note : string.Join(Environment.NewLine, Themes.Problems);

    private static async Task OpenThemesFolderAsync(object button)
    {
        Directory.CreateDirectory(Themes.UserFolder);
        // The system's own opener (Explorer, Finder, xdg-open), which says no rather than throwing where there is none.
        if (TopLevel.GetTopLevel(button as Visual) is { } top)
        {
            await top.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(Themes.UserFolder));
        }
    }
}
