using Nibbles.App.Updates;
using Nibbles.Core.Updates;

namespace Nibbles.App.Shell;

/// <summary>What the window answers the updates, and where they begin and end.</summary>
internal sealed partial class MainWindow : IUpdatesHost
{
    private UpdatesController updates = null!;

    private void StartUpdateStatus()
    {
        StatusItem item = StatusBar.Add("Updates", click: () => updates.Clicked(), apart: true);
        updates = new UpdatesController(this, settings, item);
        Closed += (_, _) => updates.Closed();
    }

    /// <summary>Looks for newer releases from now on; the app's own start calls it.</summary>
    internal void StartUpdates() => StartUpdates(
        cancel => Releases.AskAsync(Releases.Listing, Product.Version, cancel),
        VelopackUpdater.OfThisCopy());

    internal void StartUpdates(Func<CancellationToken, Task<ReleaseAnswer>> releases, IUpdater? updater) => updates.Start(releases, updater);

    void IUpdatesHost.Say(string words) => StatusBar.Said = words;

    void IUpdatesHost.OpenWeb(Uri page) => OpenWeb(page);

    void IUpdatesHost.Close() => Close();
}
