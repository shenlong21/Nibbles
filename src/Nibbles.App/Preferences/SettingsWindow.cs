using Nibbles.Core.History;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Nibbles.App.Preferences;

/// <summary>The settings: theme, font size, and which version this is.</summary>
internal sealed class SettingsWindow : DialogWindow
{
    public SettingsWindow(Settings settings, Action<string> theme, Action<string> appearance, Action<double> fontSize, Action arrangement, Action whitespace, Action vim, Action updates) : base("Settings", PopupFrame.Narrow)
    {
        ComboBox themes = new() { ItemsSource = Themes.Palettes.Select(p => p.Name).ToList(), SelectedItem = Themes.Find(settings.Theme).Name };
        themes.SelectionChanged += (_, _) => theme((string)themes.SelectedItem!);
        ComboBox looks = new() { ItemsSource = new[] { "System", "Dark", "Light" }, SelectedItem = settings.Appearance };
        looks.SelectionChanged += (_, _) => appearance((string)looks.SelectedItem!);
        CheckBox contrast = new() { Content = "Use High Contrast while the system asks for it", IsChecked = settings.HighContrastWithSystem };
        contrast.IsCheckedChanged += (_, _) =>
        {
            settings.HighContrastWithSystem = contrast.IsChecked == true;
            // Applies the theme that now holds, and keeps the choice.
            appearance(settings.Appearance);
        };
        ComboBox tabs = Chosen(["Theme", "Top", "Left", "Right"], settings.EditorTabs, value =>
        {
            settings.EditorTabs = value;
            arrangement();
        });
        ComboBox windows = Chosen(["Theme", "Icons", "Names"], settings.ToolWindowButtons, value =>
        {
            settings.ToolWindowButtons = value;
            arrangement();
        });
        Button folder = Buttons.Of("Open themes folder");
        folder.Click += async (_, _) =>
        {
            Directory.CreateDirectory(Themes.UserFolder);
            // The system's own opener (Explorer, Finder, xdg-open), which says no rather than throwing where there is none.
            await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(Themes.UserFolder));
        };
        NumericUpDown size = new() { Minimum = (decimal)TextSizes.EditorLeast, Maximum = (decimal)TextSizes.EditorMost, Increment = 1, FormatString = "0", Value = (decimal)settings.EditorSize };
        size.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } value)
            {
                fontSize((double)value);
            }
        };
        CheckBox spaces = new() { Content = "Show whitespace", IsChecked = settings.ShowWhitespace };
        spaces.IsCheckedChanged += (_, _) => whitespace();
        CheckBox vimKeys = new() { Content = "Vim keys", IsChecked = settings.VimKeys };
        vimKeys.IsCheckedChanged += (_, _) => vim();
        CheckBox trim = new() { Content = "Remove space at the ends of lines", IsChecked = settings.TrimOnSave };
        trim.IsCheckedChanged += (_, _) =>
        {
            settings.TrimOnSave = trim.IsChecked == true;
            settings.Save();
        };
        CheckBox final = new() { Content = "End the file with a new line", IsChecked = settings.FinalNewlineOnSave };
        final.IsCheckedChanged += (_, _) =>
        {
            settings.FinalNewlineOnSave = final.IsChecked == true;
            settings.Save();
        };
        CheckBox versions = new() { Content = "Keep earlier versions of files", IsChecked = settings.KeepHistory };
        versions.IsCheckedChanged += (_, _) =>
        {
            settings.KeepHistory = versions.IsChecked == true;
            settings.Save();
        };
        ComboBox folders = new() { ItemsSource = new[] { "Ask", "This window", "A new window" } };
        folders.SelectedIndex = settings.OpenFolders switch { "Here" => 1, "New" => 2, _ => 0 };
        folders.SelectionChanged += (_, _) =>
        {
            settings.OpenFolders = folders.SelectedIndex switch { 1 => "Here", 2 => "New", _ => "Ask" };
            settings.Save();
        };
        CheckBox unasked = new() { Content = "Delete to the Recycle Bin without asking", IsChecked = settings.DeleteUnasked, IsVisible = Nibbles.Core.Files.Trash.Keeps };
        unasked.IsCheckedChanged += (_, _) =>
        {
            settings.DeleteUnasked = unasked.IsChecked == true;
            settings.Save();
        };
        CheckBox follows = new() { Content = Explorer.ExplorerController.AlwaysSelectOpenedFile, IsChecked = settings.AlwaysSelectOpenedFile };
        follows.IsCheckedChanged += (_, _) =>
        {
            settings.AlwaysSelectOpenedFile = follows.IsChecked == true;
            settings.Save();
        };
        CheckBox newer = new() { Content = "Check for new versions", IsChecked = settings.CheckForUpdates };
        newer.IsCheckedChanged += (_, _) =>
        {
            settings.CheckForUpdates = newer.IsChecked == true;
            settings.Save();
            updates();
        };
        TextBlock themesNote = FormRows.Note(Themes.Problems.Count == 0
            ? "Put a palette file (.json) there to add a theme."
            : string.Join(Environment.NewLine, Themes.Problems));

        Content = Dialogs.WithFooter(
            FormRows.Page(
                FormRows.Row("Theme", themes),
                FormRows.Row("Appearance", looks),
                FormRows.Row(null, contrast),
                FormRows.Row(null, folder, themesNote),
                FormRows.Row("Editor tabs", tabs),
                FormRows.Row("Tool windows", windows, FormRows.Note("\"Theme\" is as the theme arranges them.")),
                FormRows.Row("Font size", size),
                FormRows.Row("Editor", spaces),
                FormRows.Row(null, vimKeys),
                FormRows.Row("On save", trim),
                FormRows.Row(null, final, FormRows.Note("An .editorconfig over a file wins.")),
                FormRows.Row("Local history", versions, FormRows.Note($"Kept on this computer for {FileHistory.Days} days.")),
                FormRows.Row("Open folders", folders),
                FormRows.Row("Explorer", follows, FormRows.Note("Chooses the row of the file in front. Locate works either way.")),
                Deleting(unasked),
                FormRows.Row("Updates", newer, FormRows.Note("Asks GitHub for the list of releases, at start and once a day.")),
                FormRows.Row("Version", new TextBlock { Text = Product.Version })),
            Buttons.Of("Close", Close));
    }

    private static ComboBox Chosen(string[] choices, string chosen, Action<string> choose)
    {
        ComboBox box = new() { ItemsSource = choices, SelectedItem = chosen };
        box.SelectionChanged += (_, _) => choose((string)box.SelectedItem!);
        return box;
    }

    /// <summary>The row about deleting, which is not there where nothing keeps what is deleted.</summary>
    private static Grid Deleting(CheckBox unasked)
    {
        Grid row = FormRows.Row("Deleting", unasked);
        row.IsVisible = unasked.IsVisible;
        return row;
    }
}
