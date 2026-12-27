using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Docking;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Windows;
using Nibbles.Core.Preferences;
using Nibbles.Core.State;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Settings opened from elsewhere (R6: the indentation menu, Local History's empty state) and what the open folder's
/// .editorconfig files set, said under the rows that name those keys (R4).</summary>
public sealed class SettingsLinksTests
{
    [Fact]
    public Task Saving_shows_what_the_folder_editorconfig_sets() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        File.WriteAllText(rig.PathOf(".editorconfig"), "root = true\n[*]\ntrim_trailing_whitespace = true\n[*.md]\ntrim_trailing_whitespace = false\n");

        rig.Window.ShowSettings(Pages.Saving);
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "Settings to open");
        SettingsWindow window = (SettingsWindow)rig.Window.OwnedWindows[0];
        OptionRow trim = window.Body.RowOf(Declared.TrimOnSave)!;
        OptionRow newline = window.Body.RowOf(Declared.FinalNewlineOnSave)!;
        Assert.Contains("trim_trailing_whitespace", trim.Note!.Text);

        await Headless.Until(() => trim.SaidOver.IsVisible, "the folder's lines");
        Assert.Equal(
            ["./.editorconfig sets trim_trailing_whitespace = true for *", "./.editorconfig sets trim_trailing_whitespace = false for *.md"],
            trim.SaidOver.Text!.Split('\n'));
        Assert.False(newline.SaidOver.IsVisible);
        Rig.Shot(window, "settings-saving");
        window.Close();
    });

    [Fact]
    public Task A_folder_with_many_lines_says_the_first_and_how_many_more() => Headless.Run(async () =>
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-conventions-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, ".editorconfig"),
                "root = true\n[*.a]\nindent_size = 1\n[*.b]\nindent_size = 2\n[*.c]\nindent_size = 3\n[*.d]\nindent_size = 4\n[*.e]\nindent_size = 5\n[*.f]\nindent_size = 6\n");
            EditorConfigOver over = new(["indent_size"]);

            IReadOnlyDictionary<EditorConfigOver, IReadOnlyList<string>> said = await FolderConventions.ReadAsync(folder, [over], SettingsWords.AndMore);

            Assert.Equal(FolderConventions.Most, said[over].Count);
            Assert.Equal("./.editorconfig sets indent_size = 1 for *.a", said[over][0]);
            Assert.Equal("and 3 more", said[over][^1]);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    });

    [Fact]
    public Task Closing_settings_cancels_the_walk_of_the_folder_and_says_nothing_after() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        File.WriteAllText(rig.PathOf(".editorconfig"), "root = true\n[*]\ntrim_trailing_whitespace = true\n");
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            FolderConventions.ReadAsync(rig.PathOf(string.Empty), [new EditorConfigOver(["trim_trailing_whitespace"])], SettingsWords.AndMore, cancelled.Token));

        // Settings closed at once, before the walk is said: it ends without an error.
        rig.Window.ShowSettings(Pages.Saving);
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "Settings to open");
        ((SettingsWindow)rig.Window.OwnedWindows[0]).Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
    });

    [Fact]
    public Task The_indentation_menu_opens_settings_at_Saving() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        StatusItem indent = rig.Window.GetVisualDescendants().OfType<StatusItem>().Single(item => item.Name == "IndentStatus");
        await Headless.Until(() => indent.IsVisible && indent.Bounds.Width > 0, "the indentation item");

        await rig.Click(indent);
        MenuItem? link = null;
        await Headless.Until(() => (link = Item(rig, SettingsWords.Links.Indentation)) is not null, "the indentation menu");
        await rig.Click(link!);

        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "Settings to open");
        SettingsWindow window = (SettingsWindow)rig.Window.OwnedWindows[0];
        await Headless.Until(() => window.Body.Page == Pages.Saving, "the Saving page");
        window.Close();
    });

    [Fact]
    public Task Local_history_off_links_to_its_row() => Headless.Run(async () =>
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-links-").FullName;
        Settings settings = new() { KeepHistory = false };
        MainWindow main = new WindowsController(Application.Current!, settings, new Session()).Make(folder);
        main.Width = 1100;
        main.Height = 800;
        try
        {
            main.Show();
            Button stripe = main.GetVisualDescendants().OfType<Stripe>().SelectMany(s => s.GetVisualDescendants().OfType<Button>())
                .Single(button => button.GetVisualDescendants().OfType<PathIcon>().Any(icon => icon.Data == Icons.Get(IconKeys.History)));
            stripe.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Button? link = null;
            await Headless.Until(() => (link = main.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => b.IsEffectivelyVisible && Equals(b.Content, SettingsWords.Links.LocalHistory))) is not null, "the link in the empty window");
            link!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            await Headless.Until(() => main.OwnedWindows.Count == 1, "Settings to open");
            SettingsWindow window = (SettingsWindow)main.OwnedWindows[0];
            await Headless.Until(() => window.Body.Page == Pages.General, "the General page");
            OptionRow row = window.Body.RowOf(Declared.KeepHistory)!;
            await Headless.Until(() => row.Editor.IsFocused, "the row's editor to take focus");
            window.Close();
        }
        finally
        {
            main.Close();
            try
            {
                Directory.Delete(folder, true);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                // The folder's watcher may hold it a moment longer; it is a temporary folder.
            }
        }
    });

    private static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .SingleOrDefault(item => item.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetName(item) == name);
}
