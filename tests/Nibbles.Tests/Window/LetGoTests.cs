using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.Explorer;
using Nibbles.App.Shell;
using Nibbles.App.Terminals;
using Nibbles.Core.Scripts;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>The process outlives a window now: what a closed one held must not hold it.</summary>
public sealed class LetGoTests
{
    [Fact]
    public Task A_closed_window_is_let_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Folder();
        File.WriteAllText(Path.Combine(other, "b.sh"), "function f {\n  echo b\n}\n");
        File.WriteAllText(Path.Combine(other, "c.md"), "# C\n\ntext\n");

        // The terminal's list of shells is left open over the close: what it waits for outlives the window.
        using IDisposable unsearched = InstalledShells.Holding(null);
        WeakReference closed = await UsedAndClosed(rig, other);
        // A window after it takes what the platform still keeps of the last one in use: focus and the pointer.
        rig.Window.Activate();
        rig.Editor.Focus();
        await rig.PointAt(rig.MiddleOfText);

        await Headless.Until(() =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            return !closed.IsAlive;
        }, "the closed window to be collected");
        Delete(other);
    });

    /// <summary>A window with an editor, a preview, a comparison and a terminal in it, closed; nothing of it is kept here.</summary>
    private static async Task<WeakReference> UsedAndClosed(Rig rig, string folder)
    {
        MainWindow window = rig.Another(folder);
        window.OpenFile(Path.Combine(folder, "b.sh"));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        window.OpenFile(Path.Combine(folder, "c.md"));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Run(window, "Markdown Preview");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        ((IExplorerHost)window).CompareFiles(Path.Combine(folder, "b.sh"), Path.Combine(folder, "c.md"));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        window.TerminalWork.New(OperatingSystem.IsWindows() ? TerminalShells.PowerShell : TerminalShells.GitBash);
        await Headless.Until(() => window.GetVisualDescendants().OfType<TerminalPanel>().Single().Current is { Session.IsRunning: true }, "the shell to start");
        window.GetVisualDescendants().OfType<TerminalPanel>().Single().ShellsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.Close();
        Assert.Equal(0, InstalledShells.Listeners);
        return new WeakReference(window);
    }
}
