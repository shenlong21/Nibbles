using Avalonia.Threading;
using Nibbles.App.Preferences;
using Nibbles.Core.Updates;

namespace Nibbles.App.Updates;

/// <summary>What the updates ask of whoever holds them.</summary>
internal interface IUpdatesHost
{
    /// <summary>Says something in the status bar.</summary>
    void Say(string words);

    void OpenWeb(Uri page);

    /// <summary>Closes every window, as the person would, so that the update can be installed; calls
    /// <see cref="UpdatesController.StayedOpen"/> where one stays.</summary>
    void Close();

    /// <summary><see cref="UpdatesController.Words"/> or <see cref="UpdatesController.Tip"/> changed.</summary>
    void Changed();
}

/// <summary>Looks for a newer release at start and once a day, downloads it where this copy can replace itself, and installs
/// it as Nibbles closes or when asked to restart. What it has to say is one item of a window's status bar. As
/// Passenger's.</summary>
internal sealed class UpdatesController
{
    private static readonly TimeSpan Between = TimeSpan.FromDays(1);

    private readonly IUpdatesHost host;
    private readonly Settings settings;
    private readonly DispatcherTimer hourly = new() { Interval = TimeSpan.FromHours(1) };

    private Func<CancellationToken, Task<ReleaseAnswer>>? ask;
    private IUpdater? updater;
    private CancellationTokenSource? work;
    private DateTime? answered;
    private Release? newer;
    private bool ready;
    private bool restart;

    /// <summary>What the status item says; null where it says nothing and is not shown.</summary>
    public string? Words { get; private set; }

    /// <summary>The status item's tip.</summary>
    public string? Tip { get; private set; }

    public UpdatesController(IUpdatesHost host, Settings settings)
    {
        this.host = host;
        this.settings = settings;
        hourly.Tick += (_, _) =>
        {
            // By the clock, not by ticks counted: a computer that slept has missed them.
            if (answered is null || DateTime.UtcNow - answered >= Between)
            {
                _ = CheckAsync(asked: false);
            }
        };
    }

    /// <summary>Begins: says what became of an update installed on the last close, and looks for a newer one unless told not
    /// to. Only the app calls it, so a window made by a test asks nobody.</summary>
    public void Start(Func<CancellationToken, Task<ReleaseAnswer>> releases, IUpdater? ofThisCopy)
    {
        ask = releases;
        updater = ofThisCopy;
        if (settings.InstallingUpdate is { } wanted)
        {
            settings.Change(Declared.InstallingUpdate, null);
            if (wanted == Product.Version)
            {
                Show($"Updated to {wanted}", "See what changed");
            }
            else
            {
                Show($"Nibbles {wanted} was not installed", "Open the releases' page");
            }
        }
        if (settings.CheckForUpdates)
        {
            hourly.Start();
            _ = CheckAsync(asked: false);
        }
    }

    /// <summary>Help's Check for Updates: looks now and says what it found.</summary>
    public void CheckNow() => _ = CheckAsync(asked: true);

    /// <summary>The setting was turned on or off.</summary>
    public void SettingChanged()
    {
        if (settings.CheckForUpdates)
        {
            hourly.Start();
            _ = CheckAsync(asked: false);
            return;
        }
        hourly.Stop();
        work?.Cancel();
        work = null;
        updater?.Discard();
        newer = null;
        ready = false;
        Hide();
    }

    /// <summary>The status bar's item was pressed: restart where an update waits, else the release's page.</summary>
    public void Clicked()
    {
        if (!ready)
        {
            host.OpenWeb(newer?.Page ?? Product.Releases);
        }
        else if (updater!.OtherWindowsOpen())
        {
            host.Say("Close the other Nibbles windows first: the update installs when the last one closes.");
        }
        else
        {
            restart = true;
            host.Close();
        }
    }

    /// <summary>The window was not closed after all.</summary>
    public void StayedOpen() => restart = false;

    /// <summary>The last window has closed: an update made ready is installed, unless another Nibbles still runs, or
    /// <paramref name="install"/> says not now (the system is logging off).</summary>
    public void Closed(bool install = true)
    {
        hourly.Stop();
        work?.Cancel();
        if (!install || !ready || updater is null || newer is null || updater.OtherWindowsOpen())
        {
            return;
        }
        if (updater.Install(restart))
        {
            settings.Change(Declared.InstallingUpdate, newer.Version);
        }
    }

    private async Task CheckAsync(bool asked)
    {
        if (ask is null)
        {
            return;
        }
        if (ready || work is not null)
        {
            if (asked)
            {
                host.Say(ready ? $"Nibbles {newer!.Version} is ready: restart to update." : "Already checking for updates…");
            }
            return;
        }
        using CancellationTokenSource mine = new();
        work = mine;
        try
        {
            if (asked)
            {
                host.Say("Checking for updates…");
            }
            ReleaseAnswer answer = await ask(mine.Token);
            mine.Token.ThrowIfCancellationRequested();
            switch (answer)
            {
                case ReleaseAnswer.Newer found:
                    answered = DateTime.UtcNow;
                    await OfferAsync(found.Release, asked, mine.Token);
                    break;
                case ReleaseAnswer.Current:
                    answered = DateTime.UtcNow;
                    if (newer is not null)
                    {
                        newer = null;
                        Hide();
                    }
                    if (asked)
                    {
                        host.Say($"Nibbles {Product.Version} is up to date.");
                    }
                    break;
                case ReleaseAnswer.Failed failed when asked:
                    host.Say($"Could not check for updates: {failed.Why}");
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            // Turned off, or the window closed.
        }
        finally
        {
            if (work == mine)
            {
                work = null;
            }
        }
    }

    private async Task OfferAsync(Release release, bool asked, CancellationToken cancel)
    {
        newer = release;
        string name = $"Nibbles {release.Version}";
        if (updater is null)
        {
            Announce(name, asked);
            return;
        }
        bool downloading = true;
        Show($"Downloading {name}…", "Open the release's page");
        UpdateOutcome outcome = await updater.DownloadAsync(release, percent => Dispatcher.UIThread.Post(() =>
        {
            if (downloading && !cancel.IsCancellationRequested)
            {
                Words = $"Downloading {name}: {percent}%";
                host.Changed();
            }
        }), cancel);
        downloading = false;
        cancel.ThrowIfCancellationRequested();
        switch (outcome)
        {
            case UpdateOutcome.Ready:
                ready = true;
                Show($"Restart to update to {release.Version}", "It is also installed when Nibbles is closed");
                if (asked)
                {
                    host.Say($"{name} is ready: restart to update.");
                }
                break;
            case UpdateOutcome.Refused refused:
                Show($"{name} was refused", refused.Why);
                if (asked)
                {
                    host.Say(refused.Why);
                }
                break;
            case UpdateOutcome.Failed failed:
                // Tried again at the next hour.
                answered = null;
                Announce(name, asked: false);
                if (asked)
                {
                    host.Say($"{name} could not be downloaded: {failed.Why}");
                }
                break;
            default:
                Announce(name, asked);
                break;
        }
    }

    private void Announce(string name, bool asked)
    {
        Show($"{name} is available", "Open the release's page");
        if (asked)
        {
            host.Say($"{name} is available.");
        }
    }

    private void Show(string words, string tip)
    {
        Words = words;
        Tip = tip;
        host.Changed();
    }

    private void Hide()
    {
        Words = null;
        host.Changed();
    }
}
