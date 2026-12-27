using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Nibbles.App.Crashes;
using Nibbles.App.Shell;
using Nibbles.App.Windows;
using Nibbles.Core.State;
using Passenger.Core;

namespace Nibbles.App;

internal sealed class App : Application
{
    /// <summary>How this process's start came out (<see cref="Program.Main"/>): the one Nibbles, which takes later starts, or
    /// one that runs apart and keeps nothing. Null in a test.</summary>
    public StartOutcome? Start { get; init; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // The editor's own work (a paste reads the clipboard) is held through BackgroundWork, which lands on the UI thread
        // only by what the app gives it here: without it a paste throws and ends the window. Before the desktop check so
        // the headless windows of the tests have it too.
        BackgroundWork.Install(work => Dispatcher.UIThread.Post(work));
        CrashHandler.Install();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Nibbles ends with its last window, whichever that is.
            desktop.ShutdownMode = ShutdownMode.OnLastWindowClose;
            WindowsController windows = new(this, apart: Start?.Apart);
            // The system turning high contrast on or off: only that changes which theme is shown.
            bool asked = Themes.SystemAsksContrast(this);
            PlatformSettings?.ColorValuesChanged += (_, _) =>
            {
                if (asked != Themes.SystemAsksContrast(this))
                {
                    asked = !asked;
                    windows.FollowContrast();
                }
            };

            // "nibbles <folder>" opens the folder; "nibbles <file>" opens its folder and the file; "nibbles" alone
            // opens the folder last left while "Reopen the last folder" holds, else the home folder, with the Welcome page.
            string? given = desktop.Args is [{ Length: > 0 } first, ..] ? Path.GetFullPath(first) : null;
            MainWindow window = windows.Start(given, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            windows.StartUpdates();
            CrashHandler.GoOnAfterUiErrors(windows.Say);
            // The mark of an unexpected end is the one Nibbles's to take.
            if (windows.KeptNothing is null && CrashLog.TakeUnexpectedEnd())
            {
                windows.Say($"Nibbles closed unexpectedly last time; the details are in {CrashLog.Path}");
            }
            desktop.MainWindow = window;
            // Those that came while this one was starting are taken now that a window stands.
            if (Start?.Run is { } run)
            {
                windows.Receive(run);
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
