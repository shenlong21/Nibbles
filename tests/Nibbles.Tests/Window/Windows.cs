using System.Diagnostics;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What the tests of several windows share: folders of their own, the owner's windows, and dialogs answered as a
/// person would.</summary>
internal static class Windows
{
    /// <summary>A folder with a file in it for each name, deleted by the test.</summary>
    public static string Folder(params string[] files)
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-windows-").FullName;
        foreach (string file in files)
        {
            File.WriteAllText(Path.Combine(folder, file), file);
        }
        return folder;
    }

    public static MainWindow Front(Rig rig) => (MainWindow)rig.Owner.Windows[0];

    public static string? OwnFolder(MainWindow window) => ((IAppWindow)window).OwnFolder;

    public static List<EditorTab> Tabs(MainWindow window) =>
        [.. window.GetVisualDescendants().OfType<ListBox>().First(list => list.Name == "Tabs").Items.OfType<EditorTab>()];

    public static IEnumerable<string> Names(MainWindow window) => Tabs(window).Select(tab => tab.Name);

    public static void Run(MainWindow window, string command) => window.Commands.First(action => action.Name == command).Run();

    /// <summary>Asks a window for another folder through Open Folder, the system's picker answered.</summary>
    public static void OpenFolder(MainWindow window, string folder)
    {
        window.FolderPicker = () => Task.FromResult<string?>(folder);
        Run(window, "Open Folder…");
    }

    public static async Task<Avalonia.Controls.Window> Dialog(MainWindow window)
    {
        await Headless.Until(() => window.OwnedWindows.Count == 1, "a dialog");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return window.OwnedWindows[0];
    }

    public static async Task Answer(MainWindow window, string words) => await Press(await Dialog(window), words);

    /// <summary>Clicks the button with these words in a dialog.</summary>
    public static async Task Press(Avalonia.Controls.Window dialog, string words)
    {
        Button button = dialog.GetVisualDescendants().OfType<Button>().Single(found => Equals(found.Content, words));
        Point at = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), dialog)!.Value;
        dialog.MouseMove(at);
        dialog.MouseDown(at, MouseButton.Left);
        dialog.MouseUp(at, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    /// <summary>Closes a window as Avalonia does when the system logs off: it offers no public way to say so.</summary>
    public static void EndSystem(MainWindow window) =>
        typeof(Avalonia.Controls.Window).GetMethod("CloseCore", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(window, [WindowCloseReason.OSShutdown, false, false]);

    public static async Task Type(MainWindow window, string words)
    {
        window.KeyTextInput(words);
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    /// <summary>Runs a command of a window as a person does from its palette.</summary>
    public static async Task Palette(MainWindow window, string command)
    {
        window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await Type(window, command);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    public static void Delete(params string[] folders)
    {
        foreach (string folder in folders)
        {
            try
            {
                Directory.Delete(folder, true);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                // A watcher may hold it a moment longer; it is a temporary folder.
            }
        }
    }

    /// <summary>A symbolic link to a folder; on Windows a junction, which needs no administrator.</summary>
    public static void Link(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }
        ProcessStartInfo command = new("cmd.exe", ["/c", "mklink", "/J", link, target]) { RedirectStandardOutput = true, CreateNoWindow = true };
        using Process made = Process.Start(command)!;
        made.StandardOutput.ReadToEnd();
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
    }

    /// <summary>Lets the untitled files of the Welcome window, which every test of the run shares, go.</summary>
    public static void ForgetWelcomeUntitled()
    {
        foreach ((_, string path) in Scratch.Existing(null))
        {
            Scratch.Delete(path);
        }
    }
}
