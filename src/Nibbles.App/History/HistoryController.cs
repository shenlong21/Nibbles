using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.Core.History;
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

    /// <summary>Lists the versions of the file now in front, where the window is on screen.</summary>
    public void Refresh()
    {
        if (TopLevel.GetTopLevel(view) is null || !view.IsEffectivelyVisible)
        {
            return;
        }
        // A comparison in front is of the file already listed.
        listed = host.Current?.Path ?? (host.OpenTabs.Any() ? listed : null);
        view.Show(listed is null ? [] : history.Of(listed),
            !settings.KeepHistory ? "Local history is off. Turn it on in Settings."
            : listed is null ? "Open a file to see its earlier versions."
            : "No earlier versions yet.");
    }

    private void Compare(FileVersion version)
    {
        if (listed is not { } path || host.Open(path) is not { } editor)
        {
            return;
        }
        if (history.Read(path, version) is not { } text)
        {
            host.Say("That version cannot be read any more.");
            return;
        }
        DiffTab tab = host.OpenTabs.OfType<DiffTab>().FirstOrDefault(open => open.Version == version.Hash && Paths.Same(open.Path, path))
            ?? Opened(new DiffTab(path, version.Hash, HistoryView.When(version), () => Restore(path, version), host.FontSize));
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
            settings.DiffSideBySide = side;
            settings.Save();
        };
        return tab;
    }

    private void Restore(string path, FileVersion version)
    {
        if (history.Read(path, version) is not { } text || host.Open(path) is not { } editor)
        {
            host.Say("That version cannot be restored.");
            return;
        }
        host.Say(editor.Restore(text) ? $"Restored {Path.GetFileName(path)} as it was at {HistoryView.When(version)}."
            : editor.Problem ?? "This file cannot be edited here.");
    }
}
