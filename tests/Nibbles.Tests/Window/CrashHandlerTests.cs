using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.App.Crashes;
using Nibbles.App.Shell;
using Nibbles.Core.State;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>An error nothing expected is written down and the window goes on, as it must for an <c>async void</c> method's.</summary>
public sealed class CrashHandlerTests
{
    [Fact]
    public Task An_error_on_the_UI_thread_is_logged_and_told_and_the_window_stays() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept");
        CrashHandler.CountAfresh();
        string? told = null;
        using (CrashHandler.GoOnAfterUiErrors(words => told = words))
        {
            Dispatcher.UIThread.Post(() => throw new InvalidOperationException("a method nobody awaited failed"));
            // The log is the test's own to wait on: another test's unobserved task may be told first.
            await Headless.Until(() => File.Exists(CrashLog.Path) && File.ReadAllText(CrashLog.Path).Contains("a method nobody awaited failed"),
                "the error to be written");
            await Headless.Until(() => told is not null, "the error to be told");
        }

        Assert.Contains(CrashLog.FileName, told);
        string log = File.ReadAllText(CrashLog.Path);
        Assert.Contains("Caught by: the UI thread", log);
        // Still there, and still the person's text.
        Assert.Equal("kept", rig.Text);
    });

    [Fact]
    public Task The_owner_tells_an_error_in_the_window_in_front() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "kept");
        CrashHandler.CountAfresh();
        string other = Windows.Folder("b.txt");
        MainWindow second = rig.Another(other);
        StatusBar behind = rig.Window.GetVisualDescendants().OfType<StatusBar>().Single();
        StatusBar front = second.GetVisualDescendants().OfType<StatusBar>().Single();
        rig.Owner.Open(other);
        using (CrashHandler.GoOnAfterUiErrors(rig.Owner.Say))
        {
            Dispatcher.UIThread.Post(() => throw new InvalidOperationException("another method failed"));
            await Headless.Until(() => front.Said?.Contains(CrashLog.FileName, StringComparison.Ordinal) == true, "the window in front to be told");
        }

        Assert.DoesNotContain(CrashLog.FileName, behind.Said ?? string.Empty);
        Assert.True(rig.Window.IsVisible);
        Assert.True(second.IsVisible);
        second.Close();
        Windows.Delete(other);
    });
}
