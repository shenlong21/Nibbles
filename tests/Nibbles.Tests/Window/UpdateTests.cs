using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Updates;
using Nibbles.Core.Updates;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The status bar's word of a newer release, with a release and an installer standing in for the real ones.</summary>
public sealed class UpdateTests
{
    private static readonly Release Next = new("9.0.0", new Uri("https://example.test/v9"), []);

    private sealed class Installer(UpdateOutcome outcome) : IUpdater
    {
        public List<bool> Installed { get; } = [];

        public int Discarded { get; private set; }

        public bool Others { get; set; }

        public Task<UpdateOutcome> DownloadAsync(Release release, Action<int> progress, CancellationToken cancel) => Task.FromResult(outcome);

        public bool OtherWindowsOpen() => Others;

        public bool Install(bool restart)
        {
            Installed.Add(restart);
            return true;
        }

        public void Discard() => Discarded++;
    }

    private static Task<ReleaseAnswer> Offering(CancellationToken cancel) => Task.FromResult<ReleaseAnswer>(new ReleaseAnswer.Newer(Next));

    private static StatusItem? Item(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<StatusItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && item.Text?.Contains(words, StringComparison.Ordinal) == true);

    /// <summary>Presses "Restart to update" once it is laid out and a press lands on it: a busy machine shows it later.</summary>
    private static async Task PressRestart(Rig rig)
    {
        await Headless.Until(() => Item(rig, "Restart to update") is { Bounds.Width: > 0 } item
            && rig.Window.InputHitTest(rig.Of(item).Center) is Visual hit && item.IsVisualAncestorOf(hit), "the item to take a press");
        await rig.Click(Item(rig, "Restart to update")!);
    }

    private static string? Said(Rig rig) => rig.Window.GetVisualDescendants().OfType<StatusBar>().Single().Said;

    [Fact]
    public Task A_copy_that_cannot_replace_itself_is_told_of_the_release() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");

        rig.Owner.StartUpdates(Offering, null);

        await Headless.Until(() => Item(rig, "9.0.0 is available") is not null, "the notice");
    });

    [Fact]
    public Task A_downloaded_update_is_installed_as_the_window_closes() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready());
        using (Rig rig = await Rig.Open("a.txt", "a"))
        {
            rig.Owner.StartUpdates(Offering, installer);
            await Headless.Until(() => Item(rig, "Restart to update to 9.0.0") is not null, "the update to be ready");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            rig.Shot("update-ready");
            Assert.Empty(installer.Installed);
        }

        Assert.Equal([false], installer.Installed);
        // Kept for the next start to say how it went.
        Assert.Equal("9.0.0", Settings.Load().InstallingUpdate);
        Forget();
    });

    [Fact]
    public Task The_owner_holds_the_update_for_every_window_and_installs_as_the_last_one_closes() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready());
        using (Rig rig = await Rig.Open("a.txt", "a"))
        {
            rig.Owner.StartUpdates(Offering, installer);
            await Headless.Until(() => Item(rig, "Restart to update to 9.0.0") is not null, "the update to be ready");

            MainWindow later = rig.Owner.Make(Path.GetDirectoryName(rig.PathOf("a.txt"))!);
            later.Show();
            await Headless.Until(() => later.GetVisualDescendants().OfType<StatusItem>()
                .Any(item => item.Text?.Contains("Restart to update", StringComparison.Ordinal) == true), "the later window to say it too");

            later.Close();
            Assert.Empty(installer.Installed);
        }

        Assert.Equal([false], installer.Installed);
        Forget();
    });

    [Fact]
    public Task Restart_to_update_closes_the_window_and_asks_for_a_start() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready()) { Others = true };
        using Rig rig = await Rig.Open("a.txt", "a");
        rig.Owner.StartUpdates(Offering, installer);
        await Headless.Until(() => Item(rig, "Restart to update") is not null, "the update to be ready");

        // Another window open: nothing is closed under it.
        await PressRestart(rig);
        Assert.True(rig.Window.IsVisible);
        Assert.Contains("other Nibbles windows", Said(rig));

        installer.Others = false;
        await PressRestart(rig);

        await Headless.Until(() => installer.Installed.Count > 0, "the install");
        Assert.Equal([true], installer.Installed);
        Forget();
    });

    [Fact]
    public Task With_two_windows_it_is_asked_for_once_and_installed_once_when_both_have_closed() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready());
        int asked = 0;
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Windows.Folder("b.txt");
        MainWindow second = rig.Another(other);
        rig.Owner.StartUpdates(cancel =>
        {
            asked++;
            return Offering(cancel);
        }, installer);
        await Headless.Until(() => Item(rig, "Restart to update") is not null, "the update to be ready");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        await PressRestart(rig);

        await Headless.Until(() => installer.Installed.Count > 0, "the install");
        Assert.Equal(1, asked);
        Assert.Equal([true], installer.Installed);
        Assert.Empty(rig.Owner.Windows);
        Assert.False(second.IsVisible);
        Windows.Delete(other);
        Forget();
    });

    [Fact]
    public Task A_window_that_stays_open_stops_the_restart_and_nothing_is_installed() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready());
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Windows.Folder("b.txt");
        MainWindow second = rig.Another(other);
        rig.Owner.StartUpdates(Offering, installer);
        await Headless.Until(() => Item(rig, "Restart to update") is not null, "the update to be ready");
        rig.Owner.Open(Path.GetDirectoryName(rig.PathOf("a.txt")));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Owner.Settings.ConfirmBeforeClosing = true;
        try
        {
            await PressRestart(rig);

            // The one behind is asked first, coming forward to ask; the front one is asked last.
            Assert.Same(second, Windows.Front(rig));
            await Windows.Answer(second, "Cancel");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));

            Assert.True(second.IsVisible);
            Assert.True(rig.Window.IsVisible);
            Assert.Empty(rig.Window.OwnedWindows);

            // Closed by hand later, it is closed and not installed with a start asked for.
            rig.Owner.Settings.ConfirmBeforeClosing = false;
            second.Close();
            Assert.Empty(installer.Installed);
            rig.Window.Close();
            Assert.Equal([false], installer.Installed);
        }
        finally
        {
            rig.Owner.Settings.ConfirmBeforeClosing = false;
        }
        Windows.Delete(other);
        Forget();
    });

    [Fact]
    public Task A_window_opened_while_the_others_close_stops_the_restart() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready());
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Windows.Folder("b.txt");
        rig.Owner.StartUpdates(Offering, installer);
        await Headless.Until(() => Item(rig, "Restart to update") is not null, "the update to be ready");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Owner.Settings.ConfirmBeforeClosing = true;
        try
        {
            await PressRestart(rig);
            await Windows.Dialog(rig.Window);
            rig.Owner.Open(other);
            await Headless.Until(() => rig.Owner.Windows.Count == 2, "the folder's window");
            await Windows.Answer(rig.Window, SettingsWords.Closing.Button);
            await Headless.Until(() => rig.Owner.Windows.Count == 1, "the first window to close");
            Assert.Empty(installer.Installed);

            // Closed by hand later: installed, with no start asked for.
            rig.Owner.Settings.ConfirmBeforeClosing = false;
            Windows.Front(rig).Close();
            Assert.Equal([false], installer.Installed);
        }
        finally
        {
            rig.Owner.Settings.ConfirmBeforeClosing = false;
            Forget();
            Windows.Delete(other);
        }
    });

    [Fact]
    public Task A_log_off_asks_no_confirmation_and_installs_nothing() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Ready());
        using Rig rig = await Rig.Open("a.txt", "a");
        rig.Owner.StartUpdates(Offering, installer);
        await Headless.Until(() => Item(rig, "Restart to update") is not null, "the update to be ready");
        rig.Owner.Settings.ConfirmBeforeClosing = true;
        Assert.True(rig.Window.AsksToConfirm(WindowCloseReason.WindowClosing));
        Assert.False(rig.Window.AsksToConfirm(WindowCloseReason.OSShutdown));
        rig.Owner.Settings.ConfirmBeforeClosing = false;

        Windows.EndSystem(rig.Window);

        Assert.Empty(rig.Owner.Windows);

        Assert.Empty(installer.Installed);
        Forget();
    });

    [Fact]
    public Task A_download_that_is_not_what_the_release_says_is_not_installed() => Headless.Run(async () =>
    {
        Installer installer = new(new UpdateOutcome.Refused("The download did not match."));
        using (Rig rig = await Rig.Open("a.txt", "a"))
        {
            rig.Owner.StartUpdates(Offering, installer);
            await Headless.Until(() => Item(rig, "was refused") is not null, "the refusal");
        }

        Assert.Empty(installer.Installed);
    });

    [Fact]
    public Task The_next_start_says_what_became_of_an_update() => Headless.Run(async () =>
    {
        Settings settings = Settings.Load();
        settings.InstallingUpdate = Product.Version;
        settings.CheckForUpdates = false;
        settings.Save();
        using Rig rig = await Rig.Open("a.txt", "a");

        // Checks are off: the word of the last update is said all the same, and nobody is asked.
        rig.Owner.StartUpdates(_ => throw new InvalidOperationException("asked"), null);

        await Headless.Until(() => Item(rig, $"Updated to {Product.Version}") is not null, "the word of the update");
        Assert.Null(Settings.Load().InstallingUpdate);
        Forget();
    });

    /// <summary>The settings of this run's folder are every test's: what an update left is taken back.</summary>
    private static void Forget()
    {
        Settings settings = Settings.Load();
        settings.InstallingUpdate = null;
        settings.CheckForUpdates = true;
        settings.Save();
    }
}
