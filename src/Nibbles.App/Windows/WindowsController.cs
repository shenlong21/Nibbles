using Avalonia;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Updates;
using Nibbles.Core.Preferences;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Core.Updates;

namespace Nibbles.App.Windows;

/// <summary>The owner of the windows, one a process, on the UI thread only. It holds what there is one of (the settings,
/// the session, the saved connections, the updates), makes every window and keeps their order, the one last in front first.
/// What belongs to the app is done here once; what belongs to a window is asked of it (<see cref="IAppWindow"/>).</summary>
internal sealed class WindowsController : IUpdatesHost
{
    public static readonly string SessionFile = DataFolder.Of("session.json");

    private readonly Application app;
    private readonly List<IAppWindow> windows = [];

    /// <summary>What is to be told of a file that was not read, until a window has been told it.</summary>
    private string? untold;

    /// <param name="app">The app, which the theme is put on.</param>
    /// <param name="settings">What a test gives in place of the file's.</param>
    /// <param name="session">What a test gives in place of the file's.</param>
    public WindowsController(Application app, Settings? settings = null, Session? session = null)
    {
        this.app = app;
        Themes.Load();
        Settings = settings ?? Settings.Load();
        Session = session ?? Session.Load(SessionFile);
        string[] told = [.. new[] { WindowsWords.Of(Settings.Kept), WindowsWords.Of(Session.Kept) }.OfType<string>()];
        untold = told.Length > 0 ? string.Join(' ', told) : null;
        FeatureSwitches.PutInForce(Settings);
        Settings.ApplyTheme(app);
        // Before any window listens: what is the app's is in place when a window does its part.
        Settings.Changed += SettingChanged;
        Updates = new UpdatesController(this, Settings);
    }

    public Settings Settings { get; }

    /// <summary>The one session, which windows read; replaced only by a test.</summary>
    public Session Session { get; set; }

    /// <summary>The saved connections: one, so that every Connections view hears a change.</summary>
    public ConnectionStore Connections { get; } = new(DataFolder.Of("connections.json"));

    public UpdatesController Updates { get; }

    private IAppWindow? Front => windows.Count > 0 ? windows[0] : null;

    /// <summary>The window a start opens: "nibbles &lt;folder&gt;" opens the folder; "nibbles &lt;file&gt;" opens its folder and
    /// the file; "nibbles" alone opens the folder last left while "Reopen the last folder" holds, with its tabs, else the home
    /// folder with the Welcome page in front (what that folder had open before is not brought back).</summary>
    public MainWindow Start(string? given, string home)
    {
        bool isFile = given is not null && File.Exists(given);
        string folder = StartFolder.Choose(given, isFile, Session.LastFolder, Settings.ReopenLastFolder, home);
        MainWindow window = Make(folder);
        window.Restore(StartFolder.RestoresTabs(given, Settings.ReopenLastFolder));
        if (isFile)
        {
            window.OpenFile(given!);
        }
        return window;
    }

    /// <summary>A window on a folder, not yet shown: the one place a window is made.</summary>
    public MainWindow Make(string folder)
    {
        FeatureSwitches.PutInForce(Settings);
        MainWindow window = new(this, folder);
        windows.Insert(0, window);
        window.Activated += (_, _) => ComeForward(window);
        // After the window's own handlers, which end what is its own.
        window.Closed += (_, _) => Closed(window);
        window.ShowUpdate(Updates.Words, Updates.Tip);
        if (untold is { } words)
        {
            untold = null;
            window.ShowNotice(words);
        }
        return window;
    }

    /// <summary>Keeps what a window was left with: its own folder's entry, and the layout where it has one to give (a
    /// minimized window has none). A window that has closed writes nothing, as a late answer (from Git, a timer) would
    /// write an empty state over the folder.</summary>
    public void Remember(IAppWindow window, FolderState state, WindowLayout? layout)
    {
        if (!windows.Contains(window))
        {
            return;
        }
        if (window.OwnFolder is { } folder)
        {
            Session.Remember(folder, state);
            if (window == Front)
            {
                Session.SetLastFolder(folder);
            }
        }
        if (layout is not null)
        {
            Session.Layout = layout;
        }
        try
        {
            Session.Save(SessionFile);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Another program may be writing it; the next time will do.
        }
    }

    /// <summary>Looks for newer releases from now on; the app's own start calls it.</summary>
    public void StartUpdates() => StartUpdates(
        cancel => Releases.AskAsync(Releases.Listing, Product.Version, cancel),
        VelopackUpdater.OfThisCopy());

    public void StartUpdates(Func<CancellationToken, Task<ReleaseAnswer>> releases, IUpdater? updater) => Updates.Start(releases, updater);

    /// <summary>The system turned high contrast on or off, which changes the theme that is shown.</summary>
    public void FollowContrast() => Settings.ApplyTheme(app);

    /// <summary>Says something in the front window's status bar.</summary>
    public void Say(string words) => Front?.Say(words);

    void IUpdatesHost.OpenWeb(Uri page) => Front?.OpenWeb(page);

    void IUpdatesHost.Close() => Front?.Close();

    void IUpdatesHost.Changed()
    {
        foreach (IAppWindow window in windows)
        {
            window.ShowUpdate(Updates.Words, Updates.Tip);
        }
    }

    private void ComeForward(IAppWindow window)
    {
        if (windows.Remove(window))
        {
            windows.Insert(0, window);
            if (window.OwnFolder is { } folder)
            {
                Session.SetLastFolder(folder);
            }
        }
    }

    private void Closed(IAppWindow window)
    {
        if (windows.Remove(window) && windows.Count == 0)
        {
            // An update made ready is installed as the last window goes.
            Updates.Closed();
        }
    }

    /// <summary>What is the app's, done once however many windows there are.</summary>
    private void SettingChanged(Setting<Settings> setting)
    {
        if (FeatureSwitches.IsSwitch(setting))
        {
            // Every feature's switch, whichever it is: a new one needs no case here.
            FeatureSwitches.PutInForce(Settings);
            return;
        }
        switch (setting.Member)
        {
            case nameof(Settings.Theme):
            case nameof(Settings.Appearance):
            case nameof(Settings.HighContrastWithSystem):
                Settings.ApplyTheme(app);
                break;
            case nameof(Settings.EditorFont):
            case nameof(Settings.TerminalFont):
                Themes.UseFonts(app, Settings.EditorFont, Settings.TerminalFont);
                break;
            case nameof(Settings.CheckForUpdates):
                Updates.SettingChanged();
                break;
        }
    }
}
