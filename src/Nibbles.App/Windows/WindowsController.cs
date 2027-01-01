using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Nibbles.App.Crashes;
using Nibbles.App.FolderTrust;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Updates;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.Preferences;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Nibbles.Core.Updates;
using Passenger.Core;

namespace Nibbles.App.Windows;

/// <summary>The owner of the windows, one a process, on the UI thread only. It holds what there is one of (the settings,
/// the session, the saved connections, the updates), makes every window and keeps their order, the one last in front first.
/// What belongs to the app is done here once; what belongs to a window is asked of it (<see cref="IAppWindow"/>).</summary>
internal sealed class WindowsController : IUpdatesHost
{
    public static readonly string SessionFile = DataFolder.Of("session.json");

    /// <summary>The longest the last window's closing waits for the shells to go, or the process would go before them.</summary>
    private static readonly TimeSpan EndingLimit = TimeSpan.FromSeconds(3);

    private readonly Application app;
    private readonly List<IAppWindow> windows = [];

    /// <summary>What closed windows left to end.</summary>
    private readonly List<Task> ending = [];

    /// <summary>What is to be told of a file that was not read, until a window has been told it.</summary>
    private string? untold;

    /// <summary>All windows are being closed, one by one: the last folder is held still meanwhile.</summary>
    private bool closingAll;

    /// <summary>The list of answered folders, and what asks before trust is taken from work under way.</summary>
    private readonly TrustedList trusted;

    /// <summary>The question whether the switch may be turned on over Git's work is up.</summary>
    private bool askingToTurnOn;

    /// <summary>It was answered with a yes: this turn of the switch is not asked about again.</summary>
    private bool turningOn;

    /// <summary>The system is logging off or shutting down, which installs nothing.</summary>
    private bool systemEnding;

    /// <param name="app">The app, which the theme is put on.</param>
    /// <param name="settings">What a test gives in place of the file's.</param>
    /// <param name="session">What a test gives in place of the file's.</param>
    /// <param name="trust">What a test gives in place of the file's.</param>
    /// <param name="apart">Why this Nibbles runs apart from the one already running, and so keeps nothing: it reads the
    /// settings, the session and the connections and writes none of them, has no untitled files and looks for no updates.
    /// Null for the one Nibbles.</param>
    public WindowsController(Application app, Settings? settings = null, Session? session = null, ApartReason? apart = null,
        TrustedFolders? trust = null)
    {
        this.app = app;
        Themes.Load();
        KeptNothing = apart is { } reason ? WindowsWords.KeepsNothing(reason) : null;
        Settings = settings ?? Settings.Load(readOnly: apart is not null);
        Session = session ?? Session.Load(new KeptFile(SessionFile, readOnly: apart is not null));
        Connections = new ConnectionStore(DataFolder.Of("connections.json"), readOnly: apart is not null);
        Trust = trust ?? new TrustedFolders(new KeptFile(DataFolder.Of("trust.json"), readOnly: apart is not null), () => Home);
        FolderTrust = new FolderTrustController(Trust);
        trusted = TrustedList.Current = new TrustedList(Trust, () => windows.OfType<IFolderTrustHost>());
        string?[] tell = KeptNothing is { } why
            ? [WindowsWords.Apart(why), WindowsWords.Unread(Settings.Kept), WindowsWords.Unread(Session.Kept),
                WindowsWords.Unread(Trust.Kept, WindowsWords.NothingTrusted)]
            : [WindowsWords.Of(Settings.Kept), WindowsWords.Of(Session.Kept), WindowsWords.Of(Trust.Kept, WindowsWords.NothingTrusted)];
        string[] told = [.. tell.OfType<string>()];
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
    public ConnectionStore Connections { get; }

    /// <summary>Which folders are trusted: one, so that every window hears an answer.</summary>
    public TrustedFolders Trust { get; }

    /// <summary>The question whether a folder is trusted: one, so that windows on a folder share it.</summary>
    public FolderTrustController FolderTrust { get; }

    /// <summary>Why nothing of this Nibbles is kept, as what it has turned off says it; null for the one Nibbles, which
    /// keeps all.</summary>
    public string? KeptNothing { get; }

    public UpdatesController Updates { get; }

    /// <summary>The folder a window with none of its own stands on; a test gives one of its own.</summary>
    public string Home { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>What a path is asked about through, so that a drive that does not answer holds nothing for long; a test
    /// gives one over a disk of its own.</summary>
    public PathLook Look { get; set; } = PathLook.Shared;

    /// <summary>The open windows, the one last in front first.</summary>
    public IReadOnlyList<IAppWindow> Windows => windows;

    /// <summary>The passwords the windows have put on the clipboard and not yet cleared, which no window's Paste from History
    /// offers: all of them, as the last one copied may be any window's.</summary>
    public IReadOnlyList<string> SecretsCopied => [.. windows.Select(window => window.SecretCopied).OfType<string>()];

    private IAppWindow? Front => windows.Count > 0 ? windows[0] : null;

    /// <summary>The window a start opens: "nibbles &lt;folder&gt;" opens the folder; "nibbles &lt;file&gt;" opens its folder and
    /// the file; "nibbles" alone opens the folder last left while "Reopen the last folder" holds, with its tabs, else a
    /// window with no folder, on the Welcome page. A path that cannot be opened gives that window too, which says so. The
    /// path is waited for before the window is made, no longer than <see cref="PathLook.Named"/>. Text left in a window with
    /// no folder comes back in one of its own, behind the folder's.</summary>
    public MainWindow Start(string? given, string home)
    {
        Home = home;
        Session.ForgetHomeOnce(home);
        StartChoice start = StartFolder.Choose(given, Session.LastFolder, Settings.ReopenLastFolder, LookAt);
        if (start.NotOpened is { } path)
        {
            // The window's notice says it, after what else there is to tell.
            untold = string.Join(' ', new[] { untold, WindowsWords.NotOpened(path, start.Found) }.OfType<string>());
        }
        MainWindow window = Make(start.Folder);
        window.Restore();
        if (start.File is { } file)
        {
            window.OpenFile(file);
        }
        if (start.Folder is not null && KeptNothing is null && Scratch.HasText(null))
        {
            ShowBehind(window);
        }
        return window;
    }

    /// <summary>Shows a window with no folder, with the text it was left with, before the start's own is shown over it, and
    /// says so there.</summary>
    private void ShowBehind(MainWindow front)
    {
        MainWindow behind = Make(null);
        behind.Restore();
        behind.SitBeside(front);
        behind.ShowActivated = false;
        behind.Show();
        windows.Remove(front);
        windows.Insert(0, front);
        ((IAppWindow)front).Say(WindowsWords.TextBehind);
    }

    /// <summary>A window on a folder, or with none of its own (the Welcome window), not yet shown: the one place a window is
    /// made.</summary>
    public MainWindow Make(string? folder)
    {
        MainWindow window = new(this, folder);
        windows.Insert(0, window);
        window.Activated += (_, _) => ComeForward(window);
        window.ShowUpdate(Updates.Words, Updates.Tip);
        if (untold is { } words)
        {
            untold = null;
            window.ShowNotice(words);
        }
        return window;
    }

    /// <summary>New Window: the Welcome window that has nothing open comes forward, else a new one is made beside the window
    /// it was asked from.</summary>
    public void NewWindow(MainWindow? from)
    {
        if (windows.FirstOrDefault(window => window.IsBlank) is { } blank)
        {
            BringToFront(blank);
            return;
        }
        ShowNew(null, from);
    }

    /// <summary>Open Folder's "New Window": as a folder handed over, it goes to the window that has it, else to a blank
    /// Welcome window, else to a new one.</summary>
    public void OpenInNewWindow(string folder, MainWindow from) => UnawaitedWork.Observe(ShowFolderAsync(folder, from, null));

    /// <summary>Brings forward the other window that has this folder open; false where none does.</summary>
    public bool BringForward(IAppWindow asking, string folder)
    {
        if (Holding(folder) is not { } other || other == asking)
        {
            return false;
        }
        BringToFront(other);
        return true;
    }

    /// <summary>Takes what later starts hand over, each on the UI thread; called once the first window stands.</summary>
    public void Receive(OneRun run) => run.Receive(request => Dispatcher.UIThread.InvokeAsync(() => Take(request)).GetTask());

    /// <summary>A later start's request, on the UI thread; false where it was not taken, so that its sender goes on by
    /// itself. The answer goes before the work, which may outlast the sender's patience (a network folder that does not
    /// answer): the path would open here and there. One that fails is written to the crash log and told.</summary>
    public bool Take(StartRequest request)
    {
        // Asked again: the sender may have given up while the request waited for this thread.
        if (request.TooOld || Front is null)
        {
            return false;
        }
        // Ahead of all else that waits for this thread, so that no window closes in between.
        Dispatcher.UIThread.Post(() => TakeUp(request.Path), DispatcherPriority.Send);
        return true;
    }

    private void TakeUp(string? path)
    {
        try
        {
            Open(path);
        }
        catch (Exception failed)
        {
            // A boundary: whatever it is, the error is kept and Nibbles goes on.
            CrashHandler.Record("a start handed over", failed, endsProcess: false);
            Say(failed.Message);
        }
    }

    /// <summary>What a start hands to the Nibbles that runs: nothing brings the window last in front; a folder, or a file,
    /// goes to the window that holds it; a path that is not there, or does not answer, brings the front window, which says
    /// so. False where no window is left to take it.</summary>
    public bool Open(string? path)
    {
        if (Front is not { } front)
        {
            return false;
        }
        if (path is null)
        {
            BringToFront(front);
            return true;
        }
        PathFound found = LookAt(path);
        if (found == PathFound.Folder)
        {
            UnawaitedWork.Observe(ShowFolderAsync(path, null, null));
        }
        else if (found != PathFound.File)
        {
            BringToFront(front);
            front.Say(WindowsWords.NotOpened(path, found));
        }
        else if (HolderOf(path) is { } held)
        {
            BringToFront(held.Window);
            held.Window.OpenFile(held.Path);
        }
        else
        {
            UnawaitedWork.Observe(ShowFolderAsync(Path.GetDirectoryName(Path.GetFullPath(path))!, null, path));
        }
        return true;
    }

    /// <summary>Closes the windows one by one, the front one last, each coming forward and asking what closing asks. False
    /// where one stayed open, or came to be meanwhile; those closed before it stay closed.</summary>
    public async Task<bool> CloseAllAsync()
    {
        if (closingAll || Front is not { } front)
        {
            return false;
        }
        closingAll = true;
        try
        {
            foreach (IAppWindow window in windows.Skip(1).Append(front).ToList())
            {
                if (!windows.Contains(window))
                {
                    continue;
                }
                BringToFront(window);
                if (!await window.CloseAsync())
                {
                    return false;
                }
            }
            return windows.Count == 0;
        }
        finally
        {
            closingAll = false;
            // The one that stayed is in front now.
            SetLastFolder(Front);
        }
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
                SetLastFolder(window);
            }
        }
        if (layout is not null)
        {
            Session.Layout = layout;
        }
        try
        {
            Session.Save(SessionFile);
            SaveRefused = null;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Another program may be writing it; the next time will do.
            SaveRefused = failed.Message;
        }
    }

    /// <summary>Why the disk did not take the session when it was last saved, null if it did.</summary>
    internal string? SaveRefused { get; private set; }

    /// <summary>Whether a window is the one last in front, which alone takes up a theme's sizes and open tool windows.</summary>
    public bool IsFront(IAppWindow window) => window == Front;

    /// <summary>Whether another window than this has a file open in a tab.</summary>
    public bool HeldElsewhere(IAppWindow window, string file) => windows.Any(other => other != window && other.Holds(file));

    /// <summary>What a closing window left to end, which the last window's closing waits for.</summary>
    public void Ending(Task work)
    {
        ending.RemoveAll(done => done.IsCompleted);
        ending.Add(work);
        UnawaitedWork.Observe(work);
    }

    /// <summary>A window is closing because the system is logging off or shutting down, which closes them all.</summary>
    public void SystemEnding() => systemEnding = true;

    /// <summary>A window was asked to close and stayed: Nibbles goes on, and so does a system that was ending.</summary>
    public void StayedOpen()
    {
        if (systemEnding)
        {
            systemEnding = false;
            SetLastFolder(Front);
        }
    }

    /// <summary>Looks for newer releases from now on; the app's own start calls it.</summary>
    public void StartUpdates() => StartUpdates(
        cancel => Releases.AskAsync(Releases.Listing, Product.Version, cancel),
        VelopackUpdater.OfThisCopy());

    /// <summary>A Nibbles that keeps nothing looks for none and installs none: that is the running one's to do.</summary>
    public void StartUpdates(Func<CancellationToken, Task<ReleaseAnswer>> releases, IUpdater? updater)
    {
        if (KeptNothing is null)
        {
            Updates.Start(releases, updater);
        }
    }

    /// <summary>The system turned high contrast on or off, which changes the theme that is shown.</summary>
    public void FollowContrast() => Settings.ApplyTheme(app);

    /// <summary>Says something in the front window's status bar.</summary>
    public void Say(string words) => Front?.Say(words);

    void IUpdatesHost.OpenWeb(Uri page) => Front?.OpenWeb(page);

    /// <summary>Restart to update: every window closes, and the update is installed as the last one goes.</summary>
    void IUpdatesHost.Close() => UnawaitedWork.Observe(RestartAsync());

    void IUpdatesHost.Changed()
    {
        foreach (IAppWindow window in windows)
        {
            window.ShowUpdate(Updates.Words, Updates.Tip);
        }
    }

    private async Task RestartAsync()
    {
        if (!closingAll && !await CloseAllAsync())
        {
            Updates.StayedOpen();
        }
    }

    private MainWindow ShowNew(string? folder, MainWindow? from)
    {
        MainWindow window = Make(folder);
        window.Restore();
        if (from is not null)
        {
            window.SitBeside(from);
        }
        window.Show();
        return window;
    }

    private async Task ShowFolderAsync(string folder, MainWindow? from, string? file)
    {
        IAppWindow window;
        if (Holding(folder) is { } has)
        {
            window = has;
            BringToFront(window);
        }
        else if (windows.FirstOrDefault(open => Takes(open, handedOver: from is null && file is null)) is { } free)
        {
            window = free;
            BringToFront(window);
            await window.TakeFolderAsync(folder);
        }
        else
        {
            window = ShowNew(folder, from ?? Front as MainWindow);
        }
        if (file is not null)
        {
            // Under the window's own name for the folder, or a link would open it twice.
            window.OpenFile(HolderOf(file) is { } held && held.Window == window ? held.Path : file);
        }
    }

    /// <summary>Whether a window with no folder takes one in. A folder handed over goes to one that is asking nothing,
    /// whatever tabs it has open; a file, and Open Folder's "New Window", only to a blank one.</summary>
    private static bool Takes(IAppWindow window, bool handedOver) => handedOver
        ? window.OwnFolder is null && window is not MainWindow { OwnedWindows.Count: > 0 }
        : window.IsBlank;

    /// <summary>What is at a path, waited for on this thread, no longer than <see cref="PathLook.Named"/>: the question
    /// never comes back to it.</summary>
    private PathFound LookAt(string path) => Look.AskAsync(path, PathLook.Named).GetAwaiter().GetResult();

    /// <summary>The window whose own folder this is, whichever way it is named.</summary>
    private IAppWindow? Holding(string folder)
    {
        string real = Paths.Real(folder);
        return windows.FirstOrDefault(window => window.OwnFolder is { } own && Paths.Same(Paths.Real(own), real));
    }

    /// <summary>The window whose folder holds a file, the innermost where several do, and the file's path under that window's
    /// name for the folder.</summary>
    private (IAppWindow Window, string Path)? HolderOf(string file)
    {
        // The folders' links are followed; a file that is a link stays itself.
        string full = Path.GetFullPath(file);
        string real = Path.Combine(Paths.Real(Path.GetDirectoryName(full)!), Path.GetFileName(full));
        Dictionary<string, IAppWindow> folders = new(Paths.Comparer);
        foreach (IAppWindow window in windows)
        {
            if (window.OwnFolder is { } own)
            {
                folders.TryAdd(Paths.Real(own), window);
            }
        }
        if (Paths.Innermost(real, folders.Keys) is not { } inner)
        {
            return null;
        }
        IAppWindow holder = folders[inner];
        return (holder, Paths.Moved(real, inner, holder.OwnFolder!)!);
    }

    private void BringToFront(IAppWindow window)
    {
        ComeForward(window);
        window.ComeToFront();
    }

    private void ComeForward(IAppWindow window)
    {
        if (windows.Remove(window))
        {
            windows.Insert(0, window);
            SetLastFolder(window);
            window.CameForward();
        }
    }

    private void SetLastFolder(IAppWindow? window)
    {
        if (!closingAll && !systemEnding && window?.OwnFolder is { } folder)
        {
            Session.SetLastFolder(folder);
        }
    }

    /// <summary>A window has closed and let go of what was its own; the window itself says so.</summary>
    public void Closed(IAppWindow window)
    {
        if (!windows.Remove(window))
        {
            return;
        }
        if (windows.Count == 0)
        {
            // Shells still going would be left behind by a process that ends now. One that failed to end is told of by
            // UnawaitedWork, and holds up nothing here.
            Task.WhenAny(Task.WhenAll(ending)).Wait(EndingLimit);
            // An update made ready is installed as the last window goes.
            Updates.Closed(install: !systemEnding);
        }
        else if (app.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && Front is MainWindow front)
        {
            desktop.MainWindow = front;
        }
    }

    /// <summary>Folder trust turned on where that would cut Git's work: the switch is put back off, and the person is asked
    /// first. It stays off unless they agree.</summary>
    private bool HeldBack()
    {
        if (turningOn || !Declared.FolderTrust.Value(Settings) || AppFeatures.FolderTrust.IsOn || !trusted.TurningOnCutsWork)
        {
            return false;
        }
        Settings.Change(Declared.FolderTrust, false);
        if (!askingToTurnOn)
        {
            UnawaitedWork.Observe(AskToTurnOnAsync());
        }
        return true;
    }

    private async Task AskToTurnOnAsync()
    {
        // Over Settings, where the switch is.
        if (Front is not MainWindow front)
        {
            return;
        }
        Window owner = front.OwnedWindows.OfType<SettingsWindow>().LastOrDefault() as Window ?? front;
        askingToTurnOn = true;
        try
        {
            // Once the switch's own row has taken the click: it is then shown off again.
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Settings.Announce(Declared.FolderTrust);
            if (await trusted.AgreesToTurnOnAsync(owner))
            {
                turningOn = true;
                Settings.Change(Declared.FolderTrust, true);
            }
        }
        finally
        {
            askingToTurnOn = turningOn = false;
        }
    }

    /// <summary>What is the app's, done once however many windows there are.</summary>
    private void SettingChanged(Setting<Settings> setting)
    {
        if (FeatureSwitches.IsSwitch(setting))
        {
            if (ReferenceEquals(setting, Declared.FolderTrust) && HeldBack())
            {
                return;
            }
            // Every feature's switch, whichever it is: a new one needs no case here.
            FeatureSwitches.PutInForce(Settings);
            return;
        }
        switch (setting.Member)
        {
            case nameof(Settings.Theme):
            case nameof(Settings.Appearance):
            case nameof(Settings.Corners):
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
