using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Nibbles.Core.Files;
using Nibbles.Core.Updates;
using Velopack;
using Velopack.Exceptions;
using Velopack.Locators;
using Velopack.Logging;
using Velopack.Sources;

namespace Nibbles.App.Updates;

/// <summary>Windows' update, through Velopack as the installer is (scripts/package.ps1): the full package the release's feed
/// names for this install's channel, downloaded and checked against its SHA-256. As Nibbles ends, Velopack's Update.exe
/// replaces the install. Modelled on Passenger's.</summary>
internal sealed class VelopackUpdater(IVelopackLocator locator) : IUpdater
{
    private UpdateManager? manager;
    private VelopackAsset? package;

    /// <summary>Whether this copy is one Velopack packed: it has the packer's manifest beside it.</summary>
    public static bool Installed => OperatingSystem.IsWindows() && File.Exists(Path.Combine(AppContext.BaseDirectory, "sq.version"));

    /// <summary>The updater of the running copy, or null where it is not one the installer put there.</summary>
    public static VelopackUpdater? OfThisCopy() =>
        Installed && VelopackLocator.IsCurrentSet && VelopackLocator.Current.CurrentlyInstalledVersion is not null
            ? new VelopackUpdater(VelopackLocator.Current)
            : null;

    public async Task<UpdateOutcome> DownloadAsync(Release release, Action<int> progress, CancellationToken cancel)
    {
        manager = null;
        package = null;
        // scripts/package.ps1 packs each system as a channel of its own, named by its runtime.
        string feed = $"releases.{locator.Channel}.json";
        if (release.File(feed) is null)
        {
            return new UpdateOutcome.Unavailable();
        }
        try
        {
            UpdateManager updates = new(new ReleaseSource(release, feed, cancel), new UpdateOptions(), locator);
            if (await updates.CheckForUpdatesAsync().ConfigureAwait(false) is not { } found)
            {
                return new UpdateOutcome.Unavailable();
            }
            VelopackAsset target = found.TargetFullRelease;
            if (target.Version.ToString() != release.Version)
            {
                return new UpdateOutcome.Refused($"{feed} offers {target.Version}, not the release's {release.Version}.");
            }
            // Velopack takes a package already there as downloaded; one left from before is checked again instead.
            string local = Path.Combine(locator.PackagesDir!, target.FileName);
            if (File.Exists(local) && !string.Equals(await Sha256Async(local, cancel).ConfigureAwait(false), target.SHA256, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(local);
            }
            await updates.DownloadUpdatesAsync(found, progress, cancel).ConfigureAwait(false);
            manager = updates;
            package = target;
            return new UpdateOutcome.Ready();
        }
        catch (ChecksumFailedException)
        {
            return new UpdateOutcome.Refused($"The download did not match the SHA-256 in {feed}.");
        }
        catch (InvalidDataException refused)
        {
            return new UpdateOutcome.Refused(refused.Message);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception failed) when (failed is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException or AcquireLockFailedException)
        {
            return new UpdateOutcome.Failed(failed.Message);
        }
    }

    public bool OtherWindowsOpen()
    {
        if (locator.AppContentDir is not { } content)
        {
            return false;
        }
        bool other = false;
        foreach (Process running in Process.GetProcessesByName("nibbles"))
        {
            using (running)
            {
                if (running.Id == Environment.ProcessId)
                {
                    continue;
                }
                try
                {
                    other |= Paths.Same(Path.GetDirectoryName(running.MainModule?.FileName) ?? string.Empty, Path.TrimEndingDirectorySeparator(content));
                }
                catch (Win32Exception)
                {
                    // One that may not be looked at (run as administrator) may well be of this install.
                    other = true;
                }
                catch (InvalidOperationException)
                {
                    // Ended meanwhile.
                }
            }
        }
        return other;
    }

    public bool Install(bool restart)
    {
        if (manager is null || package is null)
        {
            return false;
        }
        try
        {
            // Quiet when only closing; its progress shown while a person waits for the restart.
            manager.WaitExitThenApplyUpdates(package, silent: !restart, restart: restart);
            return true;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException or AcquireLockFailedException)
        {
            return false;
        }
    }

    public void Discard()
    {
        manager = null;
        package = null;
        if (locator.PackagesDir is not { } packages || !Directory.Exists(packages) || locator.CurrentlyInstalledVersion is not { } installed)
        {
            return;
        }
        // The package the installed version came with stays, as Velopack keeps it.
        foreach (VelopackAsset newer in locator.GetLocalPackages().Where(local => local.Version > installed))
        {
            Remove(Path.Combine(packages, newer.FileName));
        }
        foreach (string partial in Directory.EnumerateFiles(packages, "*.partial"))
        {
            Remove(partial);
        }
    }

    private static void Remove(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            // Left for the next download, which checks it again.
        }
    }

    private static async Task<string> Sha256Async(string path, CancellationToken cancel)
    {
        await using FileStream read = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(read, cancel).ConfigureAwait(false));
    }

    /// <summary>The release the check found, as Velopack's source of updates: its feed for this channel and the full packages
    /// that feed names, each downloaded from the release by its name. A feed that gives a package no SHA-256 is refused, so
    /// Velopack never settles for its SHA-1.</summary>
    private sealed class ReleaseSource(Release release, string feed, CancellationToken cancel) : IUpdateSource
    {
        public async Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string? appId, string channel, Guid? stagingId = null, VelopackAsset? latestLocalRelease = null)
        {
            string json = await Releases.ReadTextAsync(release.File(feed)!, Product.Version, cancel).ConfigureAwait(false);
            VelopackAssetFeed parsed;
            try
            {
                parsed = VelopackAssetFeed.FromJson(json);
            }
            catch (JsonException)
            {
                throw new InvalidDataException($"{feed} is not an update feed.");
            }
            // Full packages alone: one patched together from deltas is not checked against a SHA-256 of its own.
            VelopackAsset[] full = [.. parsed.Assets.Where(asset => asset.Type == VelopackAssetType.Full)];
            if (full.Any(asset => string.IsNullOrWhiteSpace(asset.SHA256)))
            {
                throw new InvalidDataException($"{feed} gives a package no SHA-256.");
            }
            return parsed with { Assets = full };
        }

        public Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset releaseEntry, string localFile, Action<int> progress, CancellationToken cancelToken = default)
        {
            ReleaseFile file = release.File(releaseEntry.FileName)
                ?? throw new InvalidDataException($"{feed} names {releaseEntry.FileName}, which the release does not carry.");
            return Releases.DownloadAsync(file, localFile, Product.Version, progress, cancelToken);
        }
    }
}
