using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Trust;

namespace Nibbles.App.SourceControl;

/// <summary>Clone Repository: the address, the folder to put it in, and while Git works, how far it has come, with a way to
/// stop. It closes with the new folder's path.</summary>
internal sealed class CloneDialog : DialogWindow
{
    private readonly TextBox address = new() { PlaceholderText = "https://… or git@host:owner/name.git" };
    private readonly TextBox parent;
    private readonly TextBlock into = new() { Classes = { StyleClasses.Muted, StyleClasses.Caption }, TextWrapping = TextWrapping.Wrap };
    private readonly WorkingRing ring = new() { IsVisible = false };
    private readonly TextBlock progress = new() { Classes = { StyleClasses.Muted, StyleClasses.Caption }, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Button clone;
    private CancellationTokenSource? working;
    private readonly TrustedFolders trust;
    private readonly Func<IReadOnlyList<string>, Window, Task<bool>> askTrust;

    /// <summary>The folder open in the window that asked, where no Git is to be looked for.</summary>
    public string? OpenFolder { get; init; }

    /// <param name="startIn">The folder to put it in, until another is given.</param>
    /// <param name="trust">Which folders are trusted.</param>
    /// <param name="askTrust">Asks about the folders of this computer a clone would read, over a window; answers whether all
    /// are trusted now.</param>
    public CloneDialog(string startIn, TrustedFolders trust, Func<IReadOnlyList<string>, Window, Task<bool>> askTrust)
        : base("Clone Repository", PopupFrame.Narrow)
    {
        this.trust = trust;
        this.askTrust = askTrust;
        parent = new TextBox { Text = startIn };
        clone = Buttons.Default("Clone", Clone);
        Button browse = Buttons.Of("Browse…", Browse);
        address.TextChanged += (_, _) => Check();
        parent.TextChanged += (_, _) => Check();
        DockPanel under = new() { HorizontalSpacing = Gaps.Small };
        DockPanel.SetDock(ring, Dock.Left);
        under.Children.Add(ring);
        under.Children.Add(progress);
        Content = Dialogs.WithFooter(
            FormRows.Page(
                FormRows.Row("Address", address),
                FormRows.Row("Folder", parent),
                FormRows.Row(null, browse, into),
                FormRows.Row(null, under)),
            clone,
            Buttons.Of("Cancel", Close));
        Opened += (_, _) => address.Focus();
        // Closing stops a clone under way, which takes away what it made.
        Closing += (_, _) => working?.Cancel();
        Check();
    }

    /// <summary>The folder the clone would make, or null while the two fields do not name one.</summary>
    private string? Target
    {
        get
        {
            string name = GitClone.NameFrom(address.Text ?? string.Empty);
            string folder = parent.Text?.Trim() ?? string.Empty;
            return name.Length > 0 && Path.IsPathFullyQualified(folder) && Directory.Exists(folder) ? Path.Combine(folder, name) : null;
        }
    }

    private void Check()
    {
        clone.IsEnabled = working is null && Target is not null;
        into.Text = Target is { } target ? $"Into {target}" : "Give the address, and a folder that is there.";
    }

    private async void Browse()
    {
        IReadOnlyList<IStorageFolder> picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Clone Into" });
        if (picked is [var folder] && folder.TryGetLocalPath() is { } path)
        {
            parent.Text = path;
        }
    }

    private async void Clone()
    {
        if (working is not null || Target is not { } target)
        {
            return;
        }
        working = new CancellationTokenSource();
        Check();
        string from = address.Text!.Trim();
        Progress<string> said = new(line => Dispatcher.UIThread.Post(() =>
        {
            if (working is not null)
            {
                progress.Text = line;
            }
        }));
        try
        {
            CancellationToken stop = working.Token;
            // Git works in a folder of this computer it clones from, so that one is asked about first. One that cannot be
            // read has no question to ask: the clone says why it is refused.
            List<string> sources = await Task.Run(
                () => GitClone.SourcesOf(from, target).Where(folder => trust.Look(folder).Place is not null).ToList(), stop);
            if (sources.Count > 0 && !await askTrust(sources, this))
            {
                // Put off or refused: what was typed stays, to be tried again.
                working = null;
                Check();
                return;
            }
            stop.ThrowIfCancellationRequested();
            ring.IsVisible = true;
            progress.Text = "Cloning…";
            await GitClone.CloneAsync(from, target, said, stop, trust, openFolder: OpenFolder);
            working = null;
            Close(target);
        }
        catch (OperationCanceledException)
        {
            // The dialog was closed.
        }
        catch (GitException failed)
        {
            working = null;
            ring.IsVisible = false;
            progress.Text = string.Empty;
            Check();
            await Dialogs.TellAsync(this, "Clone failed", failed.Message);
        }
    }
}
