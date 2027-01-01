using Nibbles.App.Preferences;
using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.App.SourceControl;
using Nibbles.App.FolderTrust;
using Nibbles.Core.Files;
using Nibbles.Core.History;
using Nibbles.Core.SourceControl;
using Nibbles.Core.State;
using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.History;

/// <summary>Local History's work: keeping the versions the editors and the commands hand it, listing those of the file in
/// front while its window is on screen, comparing one with the file now, and putting one back.</summary>
internal sealed class HistoryController
{
    private readonly IHistoryHost host;
    private readonly HistoryView view;
    private readonly Settings settings;
    private readonly FileHistory history = new(DataFolder.Of("history"));
    private string? listed;

    /// <summary>The file whose commits are listed, and a count that tells a late answer of Git's from the latest.</summary>
    private string? committed;
    private int reading;

    /// <summary>The commits a file's history goes back.</summary>
    private const int MostCommits = 200;

    public HistoryController(IHistoryHost host, HistoryView view, Settings settings)
    {
        this.host = host;
        this.view = view;
        this.settings = settings;
        history.Changed += path =>
        {
            if (listed is not null && Paths.Same(path, listed))
            {
                Refresh();
            }
        };
        view.AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(Refresh);
        view.TabChosen += Refresh;
        view.CommitRequested += commit => host.ShowCommit(commit);
        view.CommitCompareRequested += commit => WithText(commit, (path, text) =>
            Compare(path, commit.Hash, commit.ShortHash, text, () => RestoreText(path, text, commit.ShortHash)));
        view.CommitRestoreRequested += commit => WithText(commit, (path, text) => RestoreText(path, text, commit.ShortHash));
        view.CopyHashRequested += commit => host.CopyText(commit.Hash);
        view.CompareRequested += Compare;
        view.RestoreRequested += version =>
        {
            if (listed is { } path)
            {
                Restore(path, version);
            }
        };
        _ = Task.Run(history.Prune);
    }

    /// <summary>Keeps what an editor opens and writes.</summary>
    public void Watch(EditorTab tab)
    {
        // A file shown otherwise than it is (laid out, in pieces) is not opened as its text.
        if (tab.Notice is null)
        {
            Keep(tab.Path, tab.Editor.Text, VersionKind.Opened);
        }
        tab.Written += (text, kind) => Keep(tab.Path, text, kind);
    }

    public void Keep(string path, string text, VersionKind kind)
    {
        if (settings.KeepHistory)
        {
            history.Keep(path, text, kind);
        }
    }

    /// <summary>Keeps a file as it is on disk, before or after something changes it there.</summary>
    public void KeepFile(string path, VersionKind kind)
    {
        if (!settings.KeepHistory)
        {
            return;
        }
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length <= FileHistory.Longest)
            {
                (_, string text) = TextFile.Load(path);
                history.Keep(path, text, kind);
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Not text, or not to be read: there is nothing to keep.
        }
    }

    /// <summary>Opens the window's Git tab, with the commits of the file in front.</summary>
    public void ShowCommits()
    {
        view.ShowCommitsTab();
        Refresh();
    }

    /// <summary>Opens the window's Local tab.</summary>
    public void ShowVersions()
    {
        view.ShowVersionsTab();
        Refresh();
    }

    /// <summary>Lists the versions of the file now in front, where the window is on screen.</summary>
    public void Refresh()
    {
        if (TopLevel.GetTopLevel(view) is null || !view.IsEffectivelyVisible)
        {
            return;
        }
        // A comparison in front is of the file already listed.
        listed = host.Current?.Path ?? (host.OpenTabs.Any() ? listed : null);
        if (view.ShowsCommits)
        {
            ReadCommits();
            return;
        }
        if (!settings.KeepHistory)
        {
            view.Show([], "Local history is off.", SettingsWords.Links.LocalHistory, () => host.ShowSettings(Pages.General, Declared.KeepHistory));
            return;
        }
        view.Show(listed is null ? [] : history.Of(listed),
            listed is null ? "Open a file to see its earlier versions." : "No earlier versions yet.");
    }

    private async void ReadCommits()
    {
        int mine = ++reading;
        string? path = listed;
        if (host.Repository is not { } repository || path is null)
        {
            view.Unread(null);
            if (host.GitWaits is { } waits)
            {
                view.ShowCommits([], waits.Why, waits.Installed ? FolderTrustWords.Ask : null, host.TrustFolder);
            }
            else if (path is not null && host.GitUnread is { } why)
            {
                view.ShowCommits([], why, GitWords.TryAgain, host.RetryGit);
            }
            else
            {
                view.ShowCommits([], path is null ? "Open a file to see its commits." : "This folder is not in a Git repository.");
            }
            return;
        }
        // Another file's commits are not left under this one's name while Git reads.
        if (committed is null || !Paths.Same(committed, path))
        {
            view.Unread(null);
            view.ShowCommits([], GitWords.Reading);
        }
        IReadOnlyList<GitCommit> commits;
        try
        {
            commits = FileCopies.Inside(path, repository.Root) ? await repository.FileHistoryAsync(path, MostCommits) : [];
        }
        catch (GitException failed)
        {
            if (mine != reading)
            {
                return;
            }
            // This file's commits, where they are already listed, stay under the words.
            if (committed is not null && Paths.Same(committed, path) && view.HasCommits)
            {
                view.Unread(failed.Message, RetryCommits);
            }
            else
            {
                committed = null;
                view.Unread(null);
                view.ShowCommits([], failed.Message, GitWords.TryAgain, RetryCommits);
            }
            return;
        }
        if (mine == reading)
        {
            committed = path;
            view.Unread(null);
            view.ShowCommits(commits, "No commits of this file yet.");
        }
    }

    private void RetryCommits()
    {
        view.Unread(committed is null ? null : GitWords.Reading);
        Refresh();
    }

    /// <summary>Reads the listed file as a commit left it, in the line endings it has now.</summary>
    private async void WithText(GitCommit commit, Action<string, string> then)
    {
        if (host.Repository is not { } repository || listed is not { } path || host.Open(path) is not { } editor)
        {
            return;
        }
        try
        {
            string text = (await repository.TextAtAsync(commit)).ReplaceLineEndings(editor.Editor.Text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n");
            // Git's output is read as UTF-8: what could not be must not be written back.
            if (text.Contains('\uFFFD'))
            {
                host.Say("That version is not UTF-8 text, so it is shown only as what its commit changed.");
                return;
            }
            then(path, text);
        }
        catch (GitException failed)
        {
            host.Say(failed.Message);
        }
    }

    private void Compare(FileVersion version)
    {
        if (listed is not { } path)
        {
            return;
        }
        if (history.Read(path, version) is not { } text)
        {
            host.Say("That version cannot be read any more.");
            return;
        }
        Compare(path, version.Hash, HistoryView.When(version), text, () => Restore(path, version));
    }

    /// <summary>Puts an earlier text of a file beside it as it is now.</summary>
    private void Compare(string path, string key, string when, string text, Action restore)
    {
        if (host.Open(path) is not { } editor)
        {
            return;
        }
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.Version == key && Paths.Same(open.Path, path))
            ?? Opened(new DiffTab(path, key, when, restore, host.Look));
        string current = editor.Editor.Text;
        host.Show(tab);
        tab.Show(VersionDiff.Of(text, current), "The file is the same as this version.");
    }

    private DiffTab Opened(DiffTab tab)
    {
        tab.OpenFileRequested += (path, line) => host.Open(path)?.Go(line, 1, 0);
        tab.SideBySide = settings.DiffSideBySide;
        tab.SideBySideChosen += side =>
        {
            settings.Change(Declared.DiffSideBySide, side);
        };
        return tab;
    }

    private void Restore(string path, FileVersion version)
    {
        if (history.Read(path, version) is not { } text)
        {
            host.Say("That version cannot be restored.");
            return;
        }
        RestoreText(path, text, HistoryView.When(version));
    }

    private void RestoreText(string path, string text, string when)
    {
        if (host.Open(path) is not { } editor)
        {
            host.Say("That version cannot be restored.");
            return;
        }
        host.Say(editor.Restore(text) ? $"Restored {Path.GetFileName(path)} as it was at {when}."
            : editor.Problem ?? "This file cannot be edited here.");
    }
}
