using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.State;

namespace Nibbles.App.RecentFiles;

/// <summary>The folder's recent files: the files brought to the front lately, open or closed, kept with the folder and
/// carried when the Explorer moves or deletes one. The logic is Core's <see cref="RecentPaths"/>; this ties it to the window.
/// What Go to File puts first is the same list, so the two agree.</summary>
internal sealed class RecentFilesController(IRecentFilesHost host)
{
    private readonly RecentPaths recent = new();
    private int carrying;

    /// <summary>The files, newest first, as the session keeps them.</summary>
    public IReadOnlyList<string> Kept => recent.Kept;

    /// <summary>The list itself, which a test reads.</summary>
    public RecentPaths List => recent;

    /// <summary>Takes up the open folder's recent files from the session, the last folder's left behind. A session written
    /// before there were any seeds the list from its open tabs, the one in front first.</summary>
    public void Load(FolderState? state)
    {
        recent.Clear();
        if (state is null || host.Folder is not { } folder)
        {
            return;
        }
        IEnumerable<string> kept = state.Recent
            ?? state.Active switch
            {
                { } active => [active, .. state.Tabs.Select(tab => tab.Path)],
                null => [.. state.Tabs.Select(tab => tab.Path)],
            };
        recent.Restore(kept.Where(path => Paths.Within(path, folder) && !Paths.Same(path, folder)), File.Exists);
    }

    /// <summary>A file has come to the front.</summary>
    public void Shown(string path)
    {
        // The files a move reopens, one after another, keep the places they had.
        if (carrying == 0 && host.Folder is { } folder)
        {
            recent.Opened(path, folder);
        }
    }

    /// <summary>The Explorer moved or renamed a file or a folder: what was listed under it goes with it.</summary>
    public void Moved(string from, string to) => recent.Move(from, to);

    /// <summary>The scope in which the Explorer reopens the editors of what it moved: the files brought to the front in it
    /// are not brought to the front of the list. Ends when it is disposed.</summary>
    public IDisposable Carrying()
    {
        carrying++;
        return new Carried(this);
    }

    private sealed class Carried(RecentFilesController owner) : IDisposable
    {
        private bool ended;

        public void Dispose()
        {
            if (!ended)
            {
                ended = true;
                owner.carrying--;
            }
        }
    }

    /// <summary>The Explorer deleted a file or a folder.</summary>
    public void Removed(string path) => recent.Drop(path);

    /// <summary>The files to put first in Go to File, by their paths from the folder, the latest first.</summary>
    public IEnumerable<string> Lately() => host.Folder is { } folder
        ? recent.Shown(host.FrontPath, File.Exists).Select(path => Path.GetRelativePath(folder, path))
        : [];

    /// <summary>Drops the list: each file by its name with its folder beside it, narrowed by typing; Delete takes one off.</summary>
    public void Show()
    {
        if (host.Folder is not { } folder)
        {
            return;
        }
        List<Choice> choices = [.. recent.Shown(host.FrontPath, File.Exists).Select(path => new Choice(
            Path.GetFileName(path),
            Path.GetDirectoryName(Path.GetRelativePath(folder, path)) ?? string.Empty,
            () => host.Open(path))
        {
            Remove = () => recent.Forget(path),
            Icon = Nibbles.Ui.FileLook.File(path),
        })];
        host.Offer(RecentFilesWords.Title, RecentFilesWords.Placeholder, choices, RecentFilesWords.Empty);
    }
}
