using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Nibbles.App.Connections;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Updates;
using Nibbles.App.Windows;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Core.Updates;
using Nibbles.Ui;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>A Nibbles that could not hand over to the one that runs: it works, and writes nothing that is the running one's.
/// The files are those of the run's data folder, which every test shares, put back as they were.</summary>
public sealed class ApartWindowTests
{
    private static readonly string[] Kept = ["settings.json", "session.json", "connections.json", "trust.json"];

    private static byte[]? Bytes(string file) => File.Exists(file) ? File.ReadAllBytes(file) : null;

    private sealed class Installer : IUpdater
    {
        public int Asked { get; private set; }

        public Task<UpdateOutcome> DownloadAsync(Release release, Action<int> progress, CancellationToken cancel) =>
            Task.FromResult<UpdateOutcome>(new UpdateOutcome.Ready());

        public bool OtherWindowsOpen() => false;

        public bool Install(bool restart)
        {
            Asked++;
            return true;
        }

        public void Discard() => Asked++;
    }

    [Fact]
    public Task A_window_apart_writes_nothing_of_the_running_Nibbles_and_says_so() => Headless.Run(async () =>
    {
        Dictionary<string, byte[]?> before = Kept.ToDictionary(name => name, name => Bytes(DataFolder.Of(name)));
        string folder = Folder("a.txt", "b.txt");
        string untitled = Scratch.Create(folder, 1);
        File.WriteAllText(untitled, "MY NOTES");
        Connection web = new(Guid.NewGuid(), "web", "example.test", 22, "user");
        try
        {
            File.WriteAllText(DataFolder.Of("settings.json"), """{"WordWrap":false}""");
            File.Delete(DataFolder.Of("connections.json"));
            new ConnectionStore(DataFolder.Of("connections.json")).Save(folder, web);
            Session session = new();
            session.Remember(folder, new FolderState([new OpenTab(Path.Combine(folder, "a.txt"), 0)], null));
            session.SetLastFolder(folder);
            File.Delete(DataFolder.Of("session.json"));
            session.Save(DataFolder.Of("session.json"));
            File.WriteAllText(DataFolder.Of("trust.json"), """{"Trusted":[],"Refused":[]}""");
            Dictionary<string, byte[]> written = Kept.ToDictionary(name => name, name => File.ReadAllBytes(DataFolder.Of(name)));

            WindowsController owner = new(Application.Current!, apart: ApartReason.NoAnswer);
            MainWindow window = owner.Make(folder);
            window.Width = 1100;
            window.Height = 800;
            window.Show();
            window.Restore();
            await Headless.Pass(TimeSpan.FromMilliseconds(200));

            // The notice and the status bar say why.
            Banner banner = window.GetVisualDescendants().OfType<Banner>().Single(shown => shown.IsEffectivelyVisible);
            Assert.Contains(banner.GetVisualDescendants().OfType<TextBlock>(), text => text.Text?.Contains("did not answer", StringComparison.Ordinal) == true);
            StatusItem item = window.GetVisualDescendants().OfType<StatusItem>().Single(found => found.Text == WindowsWords.NotKept);
            Assert.True(item.IsEffectivelyVisible);
            Assert.Contains("did not answer", ToolTip.GetTip(item)?.ToString());

            // The folder's tabs are read; its untitled file is not brought back, and none is made.
            Assert.Equal(["a.txt"], Names(window));
            window.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Control);
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            Assert.Equal(["a.txt"], Names(window));
            Assert.Contains("keeps nothing", window.GetVisualDescendants().OfType<StatusBar>().Single().Said);
            AppAction Command(string name) => window.Commands.Single(action => action.Name == name);
            foreach (string name in new[] { "New Untitled File", "New Connection…", "Check for Updates" })
            {
                Assert.False(Command(name).Can(), $"{name} can run in a window apart");
                Assert.Contains("keeps nothing", Command(name).Why);
            }

            // The connections are there to use, and nothing changes them.
            Assert.Equal(["web"], window.ConnectionWork.Saved().Select(saved => saved.Name));
            window.ConnectionWork.Edit(null);
            window.ConnectionWork.Edit(web);
            await window.ConnectionWork.KeepRunsUnasked(web);
            Run(window, "Connections");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.Empty(window.OwnedWindows);
            ConnectionsPanel panel = window.GetVisualDescendants().OfType<ConnectionsPanel>().Single();
            Assert.False(panel.Actions.IsEnabled);
            ListBoxItem row = Assert.Single(panel.GetLogicalDescendants().OfType<ListBoxItem>());
            Button[] rowButtons = [.. row.GetLogicalDescendants().OfType<Button>()];
            Assert.Equal(2, rowButtons.Length);
            Assert.All(rowButtons, button => Assert.False(button.IsEnabled));

            // No update is looked for or installed.
            Installer installer = new();
            bool looked = false;
            owner.StartUpdates(_ =>
            {
                looked = true;
                return Task.FromResult<ReleaseAnswer>(new ReleaseAnswer.Current());
            }, installer);

            // A setting holds, and a tab, a bookmark's folder and the layout change, in this process alone.
            owner.Settings.Change(Declared.WordWrap, true);
            Assert.True(owner.Settings.WordWrap);
            Assert.NotNull(owner.Trust.Trust(folder));
            window.OpenFile(Path.Combine(folder, "b.txt"));
            owner.NewWindow(window);
            Assert.Equal(2, owner.Windows.Count);
            MainWindow second = (MainWindow)owner.Windows[0];
            Assert.Null(OwnFolder(second));
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            // The one opened from it keeps nothing either.
            Assert.Contains(second.GetVisualDescendants().OfType<StatusItem>(), found => found.Text == WindowsWords.NotKept);
            Rig.Shot(window, "window-apart");
            Assert.True(await owner.CloseAllAsync());

            Assert.False(looked, "A window apart looked for updates");
            Assert.Equal(0, installer.Asked);
            foreach (string name in Kept)
            {
                Assert.True(written[name].SequenceEqual(File.ReadAllBytes(DataFolder.Of(name))), $"A window apart wrote {name}");
                Assert.False(File.Exists(DataFolder.Of(name) + ".bad"), $"A window apart set {name} aside");
            }
            Assert.Equal("MY NOTES", File.ReadAllText(untitled));
            Assert.Equal([(1, untitled)], Scratch.Existing(folder));
        }
        finally
        {
            foreach ((string name, byte[]? held) in before)
            {
                if (held is null)
                {
                    File.Delete(DataFolder.Of(name));
                }
                else
                {
                    File.WriteAllBytes(DataFolder.Of(name), held);
                }
            }
            Scratch.Delete(untitled);
            Delete(folder);
        }
    });

    [Fact]
    public Task A_damaged_file_is_left_where_it_is_by_a_window_apart() => Headless.Run(async () =>
    {
        byte[]? before = Bytes(DataFolder.Of("settings.json"));
        try
        {
            File.WriteAllText(DataFolder.Of("settings.json"), "not json");

            WindowsController owner = new(Application.Current!, session: new Session(), apart: ApartReason.CannotWrite);
            owner.Settings.Change(Declared.TrimOnSave, true);
            MainWindow window = owner.Make(null);
            window.Show();
            await Headless.Pass(TimeSpan.FromMilliseconds(100));

            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(),
                text => text.Text?.Contains("settings.json could not be read", StringComparison.Ordinal) == true);
            window.Close();
            Assert.Equal("not json", File.ReadAllText(DataFolder.Of("settings.json")));
            Assert.False(File.Exists(DataFolder.Of("settings.json") + ".bad"));
        }
        finally
        {
            if (before is null)
            {
                File.Delete(DataFolder.Of("settings.json"));
            }
            else
            {
                File.WriteAllBytes(DataFolder.Of("settings.json"), before);
            }
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(1));
    });
}
