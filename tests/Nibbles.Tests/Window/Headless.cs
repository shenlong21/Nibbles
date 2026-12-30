using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The app with no screen: its real styles, drawing and input, on the one thread its window needs. Its files go to
/// a folder of the run's own, never the user's.</summary>
internal static class Headless
{
    private static readonly Lazy<HeadlessUnitTestSession> Session = new(() => HeadlessUnitTestSession.StartNew(typeof(Entry)));

    /// <summary>The variable by which a person asks programs for no colour (no-color.org), which PowerShell and most others
    /// honour.</summary>
    internal const string NoColour = "NO_COLOR";

    /// <summary>Keeps the run's files to a folder of its own, and the shells its terminals start to their colours: a terminal
    /// hands its environment on to its shell, as every terminal does, so a runner that set NO_COLOR for its own captured
    /// output (an agent's PowerShell does) would have every script in every test and picture print without colour.</summary>
    [ModuleInitializer]
    internal static void KeepToItsOwnFolder()
    {
        Environment.SetEnvironmentVariable(DataFolder.Variable, Directory.CreateTempSubdirectory("nibbles-window-").FullName);
        Environment.SetEnvironmentVariable(NoColour, null);
    }

    /// <summary>Runs a window test. What it left queued (a recolour, a redraw) is run before it ends: left for Avalonia's
    /// reset between tests, it lays out text after the fonts are gone, and HarfBuzz ends the test host with an access
    /// violation and a Windows error dialog on the owner's screen (seen 2026-12-17, a tab renamed to another language).
    /// Between two tests Avalonia has no UI thread, and the first to ask for it becomes it: a late word from a folder's watcher,
    /// on a thread of its own, then has the next test fail as it is set up. Nothing of the test has run, so it starts again.</summary>
    public static async Task Run(Func<Task> test)
    {
        const int Starts = 5;
        for (int start = 1; ; start++)
        {
            bool began = false;
            try
            {
                await Session.Value.Dispatch(async () =>
                {
                    began = true;
                    try
                    {
                        await test();
                    }
                    finally
                    {
                        Dispatcher.UIThread.RunJobs();
                    }
                    return true;
                }, CancellationToken.None);
                return;
            }
            catch (InvalidOperationException) when (!began && start < Starts)
            {
                // Another thread was first.
            }
        }
    }

    /// <summary>Waits for what the test is about to check, however slow the machine: it costs time only where it fails.</summary>
    public static Task Until(Func<bool> holds, string what, int seconds = 60) => UntilOrSay(holds, () => what, seconds);

    /// <summary>Waits as <see cref="Until"/> does, and says how things stood where it was in vain.</summary>
    public static async Task UntilOrSay(Func<bool> holds, Func<string> what, int seconds = 60)
    {
        DateTime end = DateTime.UtcNow.AddSeconds(seconds);
        while (!holds())
        {
            Assert.True(DateTime.UtcNow < end, $"Waited {seconds} s for {what()}.");
            await Pass(TimeSpan.FromMilliseconds(20));
        }
    }

    /// <summary>Lets time pass with the window running: its timers fire and it is drawn.</summary>
    public static async Task Pass(TimeSpan time)
    {
        await Task.Delay(time);
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    public static class Entry
    {
        public static AppBuilder BuildAvaloniaApp()
        {
            AppBuilder builder = AppBuilder.Configure<App.App>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .WithInterFont();
            Action services = builder.RuntimePlatformServicesInitializer!;
            return builder.UseRuntimePlatformSubsystem(() =>
            {
                SettingUp?.Invoke();
                services();
            });
        }
    }

    /// <summary>What <see cref="HeadlessTests"/> does as a test is set up, while there is no UI thread yet.</summary>
    internal static Action? SettingUp { get; set; }
}
