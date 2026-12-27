using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Explorer;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.App;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Opening another folder and coming back: what the folder had open is open again, and a command whose keys cannot run
/// says why.</summary>
public sealed class FolderSwitchTests
{
    [Fact]
    public Task A_folder_left_and_opened_again_has_its_tabs_back() => Headless.Run(async () =>
    {
        Settings settings = Settings.Load();
        string before = settings.OpenFolders;
        settings.OpenFolders = "Here";
        settings.Save();
        string other = Directory.CreateTempSubdirectory("nibbles-other-").FullName;
        try
        {
            using Rig rig = await Rig.Open("a.txt", "alpha\n");
            string first = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
            File.WriteAllText(rig.PathOf("c.txt"), "gamma\n");
            rig.Window.OpenFile(rig.PathOf("c.txt"));
            await Headless.Until(() => Titles(rig).Contains("c.txt"), "c.txt open");

            await OpenFolder(rig, other);
            await Headless.Until(() => Titles(rig).Count == 0, "the other folder to start with no tab");

            // Going to the folder where it came from (A, B, A): both of its tabs are there again.
            await OpenFolder(rig, first);
            await Headless.Until(() => Titles(rig).Contains("a.txt") && Titles(rig).Contains("c.txt"), "the first folder's tabs to come back");
        }
        finally
        {
            Directory.Delete(other, true);
            settings.OpenFolders = before;
            settings.Save();
        }
    });

    [Fact]
    public Task Another_folder_opened_lets_go_of_the_row_chosen_and_a_new_file_goes_in_it() => Headless.Run(async () =>
    {
        Settings settings = Settings.Load();
        string before = settings.OpenFolders;
        settings.OpenFolders = "Here";
        settings.Save();
        string other = Directory.CreateTempSubdirectory("nibbles-other-").FullName;
        try
        {
            using Rig rig = await Rig.Open("a.txt", "alpha\n");
            Directory.CreateDirectory(rig.PathOf("dir"));
            File.WriteAllText(rig.PathOf(Path.Combine("dir", "in.txt")), "in\n");
            TreeView tree = rig.Find<TreeView>()!;
            await Headless.Until(() => tree.Items.OfType<ExplorerNode>().Any(node => node.Name == "dir"), "the folder to be listed");
            rig.Window.OpenFile(rig.PathOf(Path.Combine("dir", "in.txt")));
            await Headless.Until(() => tree.SelectedItem is ExplorerNode { Name: "in.txt" }, "the file in the folder chosen");
            rig.Window.NameAsker = (_, _) => Task.FromResult<string?>("new");

            await OpenFolder(rig, other);
            // At once, before anything has the new folder read again.
            object? chosen = tree.SelectedItem;
            rig.Window.Commands.First(action => action.Name == "New File…").Run();

            await Headless.Until(() => File.Exists(Path.Combine(other, "new")) || File.Exists(rig.PathOf(Path.Combine("dir", "new"))), "the new file");
            Assert.True(File.Exists(Path.Combine(other, "new")), "The new file went into the folder that was left.");
            Assert.Null(chosen);
        }
        finally
        {
            Directory.Delete(other, true);
            settings.OpenFolders = before;
            settings.Save();
        }
    });

    [Fact]
    public Task Back_and_Forward_keys_say_why_where_they_cannot_run() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "alpha\n");
        StatusBar status = rig.Window.GetVisualDescendants().OfType<StatusBar>().First();

        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => status.Said == "Back: nowhere to go back to", "Back's reason");

        await rig.Press(PhysicalKey.ArrowRight, RawInputModifiers.Alt);
        await Headless.Until(() => status.Said == "Forward: nowhere to go forward to", "Forward's reason");
    });

    private static List<string> Titles(Rig rig) =>
        [.. ((ISourceControlHost)rig.Window).OpenTabs.OfType<EditorTab>().Select(tab => Path.GetFileName(tab.Path))];

    private static async Task OpenFolder(Rig rig, string folder)
    {
        rig.Window.FolderPicker = () => Task.FromResult<string?>(folder);
        rig.Window.Commands.First(action => action.Name == "Open Folder…").Run();
        await Headless.Until(() => Paths.Same(((Nibbles.App.Shell.ITabsHost)rig.Window).UntitledPlace, folder), "the folder to open");
    }
}
