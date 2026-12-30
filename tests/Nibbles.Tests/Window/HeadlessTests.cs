using System.Diagnostics;
using Avalonia.Threading;
using Nibbles.App.Windows;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What the window tests stand on. Run with no other test beside it, whose setting up it would disturb.</summary>
[Collection(nameof(Alone))]
public sealed class HeadlessTests
{
    [Fact]
    public async Task A_test_starts_though_another_thread_became_the_UI_thread_as_it_was_set_up()
    {
        int setUps = 0;
        Headless.SettingUp = () =>
        {
            if (++setUps == 1)
            {
                // As a folder's watcher does, when its last word comes after its window's test.
                Thread watcher = new(() => _ = Dispatcher.UIThread);
                watcher.Start();
                watcher.Join();
            }
        };
        int ran = 0;
        try
        {
            await Headless.Run(() =>
            {
                ran++;
                Dispatcher.UIThread.VerifyAccess();
                return Task.CompletedTask;
            });
        }
        finally
        {
            Headless.SettingUp = null;
        }

        Assert.Equal(2, setUps);
        Assert.Equal(1, ran);
    }

    [Fact]
    public async Task A_test_that_fails_by_itself_is_not_run_again()
    {
        int ran = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Headless.Run(() =>
        {
            ran++;
            throw new InvalidOperationException("The test's own.");
        }));

        Assert.Equal(1, ran);
    }

    [Fact]
    public async Task Files_left_are_searched_past_a_pipe_no_one_writes_to()
    {
        string own = Directory.CreateTempSubdirectory("nibbles-left-").FullName;
        string file = Path.Combine(own, "left.txt");
        File.WriteAllText(file, "a mark");
        if (!OperatingSystem.IsWindows())
        {
            using Process made = Process.Start("mkfifo", [Path.Combine(own, "pipe")]);
            made.WaitForExit();
            Assert.Equal(0, made.ExitCode);
        }

        List<string> found = await Task.Run(() => LeftFiles.In(own, null, text => text == "a mark")).WaitAsync(TimeSpan.FromSeconds(60));

        Assert.Equal([file], found);
        Directory.Delete(own, true);
    }

    /// <summary>Only Windows refuses to replace a file that is held; elsewhere the window's own save goes through.</summary>
    [Fact]
    public Task A_session_file_held_as_the_window_closes_is_saved_once_it_is_let_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        rig.Owner.Session.Save(WindowsController.SessionFile);
        using FileStream held = new(WindowsController.SessionFile, FileMode.Open, FileAccess.Read, FileShare.Read);
        rig.Window.Closed += (_, _) => held.Dispose();

        await rig.Reopen(keepSession: true);

        await Headless.Until(() => rig.Find<CodeEditor>() is not null && rig.Text == "one\n", "the tab to come back");
    });
}
