using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Windows;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A settings or session file that cannot be read is told of in a window's notice, and never written over.</summary>
public sealed class WindowNoticeTests
{
    private static readonly string SettingsFile = DataFolder.Of("settings.json");

    private static string? Notice(MainWindow window) => window.GetVisualDescendants().OfType<Banner>()
        .Where(banner => banner.IsEffectivelyVisible)
        .SelectMany(banner => banner.GetVisualDescendants().OfType<TextBlock>())
        .Select(text => text.Text)
        .FirstOrDefault(text => text?.Contains(".json", StringComparison.Ordinal) == true);

    private static MainWindow Show(WindowsController owner, string folder)
    {
        MainWindow window = owner.Make(folder);
        window.Width = 1100;
        window.Height = 800;
        window.Show();
        return window;
    }

    [Fact]
    public Task Damaged_files_are_set_aside_and_told_once_until_dismissed() => Headless.Run(async () =>
    {
        using Kept kept = new();
        File.WriteAllText(SettingsFile, "not json");
        File.WriteAllText(WindowsController.SessionFile, "null");
        string folder = kept.Folder;
        File.WriteAllText(Path.Combine(folder, "a.txt"), "a\n");

        WindowsController owner = new(Application.Current!);
        MainWindow window = Show(owner, folder);
        window.OpenFile(Path.Combine(folder, "a.txt"));
        await Headless.Until(() => Notice(window) is not null, "the notice");

        string words = Notice(window)!;
        Assert.Contains("settings.json was damaged and was set aside as settings.json.bad", words);
        Assert.Contains("session.json was damaged and was set aside as session.json.bad", words);
        Assert.Equal("not json", File.ReadAllText(SettingsFile + ".bad"));
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Rig.Shot(window, "window-notice");

        MainWindow second = Show(owner, folder);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Null(Notice(second));
        second.Close();

        Button dismiss = window.GetVisualDescendants().OfType<Banner>().SelectMany(banner => banner.GetVisualDescendants().OfType<Button>())
            .Single(button => Equals(button.Content, "Dismiss"));
        dismiss.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Until(() => Notice(window) is null, "the notice to go");
        window.Close();
    });

    [Fact]
    public Task A_settings_file_another_program_holds_is_told_of_and_not_written_over() => Headless.Run(async () =>
    {
        using Kept kept = new();
        File.WriteAllText(SettingsFile, """{"WordWrap":true}""");
        WindowsController owner;
        using (new FileStream(SettingsFile, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            owner = new WindowsController(Application.Current!, session: new Session());
        }
        MainWindow window = Show(owner, kept.Folder);
        await Headless.Until(() => Notice(window) is not null, "the notice");
        Assert.Contains("settings.json could not be read, so it is not written until Nibbles is started again", Notice(window));

        owner.Settings.Change(Declared.TrimOnSave, true);

        Assert.Equal("""{"WordWrap":true}""", File.ReadAllText(SettingsFile));
        window.Close();
    });

    [Theory]
    [InlineData(false, "trust.json was damaged and was set aside as trust.json.bad. Nothing in it is trusted.")]
    [InlineData(true, "trust.json could not be read, so it is not written until Nibbles is started again. Nothing in it is trusted.")]
    public Task A_list_of_trusted_folders_that_cannot_be_read_is_told_of(bool held, string told) => Headless.Run(async () =>
    {
        using Kept kept = new();
        string file = Path.Combine(kept.Folder, "trust.json");
        File.WriteAllText(file, "not json");
        TrustedFolders trust;
        using (held ? new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None) : null)
        {
            trust = new TrustedFolders(new KeptFile(file), () => kept.Folder);
        }

        MainWindow window = Show(new WindowsController(Application.Current!, session: new Session(), trust: trust), kept.Folder);
        await Headless.Until(() => Notice(window) is not null, "the notice");

        Assert.Contains(told, Notice(window));
        Assert.Equal(held, File.Exists(file));
        window.Close();
        trust.LetGo();
    });

    /// <summary>The run's settings and session files, which every test shares, put back as they were.</summary>
    private sealed class Kept : IDisposable
    {
        private readonly string? settings = File.Exists(SettingsFile) ? File.ReadAllText(SettingsFile) : null;
        private readonly string? session = File.Exists(WindowsController.SessionFile) ? File.ReadAllText(WindowsController.SessionFile) : null;

        public string Folder { get; } = Directory.CreateTempSubdirectory("nibbles-notice-").FullName;

        public void Dispose()
        {
            Back(SettingsFile, settings);
            Back(WindowsController.SessionFile, session);
            File.Delete(SettingsFile + ".bad");
            File.Delete(WindowsController.SessionFile + ".bad");
            try
            {
                Directory.Delete(Folder, true);
            }
            catch (IOException)
            {
                // Left for the system's clean-up.
            }
        }

        private static void Back(string file, string? held)
        {
            if (held is null)
            {
                File.Delete(file);
            }
            else
            {
                File.WriteAllText(file, held);
            }
        }
    }
}
