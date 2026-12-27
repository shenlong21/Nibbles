using System.Collections.ObjectModel;
using Avalonia.Controls;
using Nibbles.Editor;
using Nibbles.App.ServerFiles;
using Nibbles.App.SourceControl;
using Nibbles.App.Terminals;
using Nibbles.Core.Files;

namespace Nibbles.App.Shell;

/// <summary>The tabs over the editors: a file opened into one (or the tab it is open in brought forward), saving them all,
/// closing one (an editor, a diff, a terminal moved up from the panel) and taking it back, and the list of all of them.
/// Showing the tab in front is the window's (<see cref="ITabsHost.ShowActive"/>).</summary>
internal sealed class TabsController
{
    private const int MostClosed = 20;

    private readonly ITabsHost host;
    private readonly ListBox strip;
    private readonly Button allTabs;
    private readonly ObservableCollection<ITab> tabs = [];
    private readonly List<ClosedTab> closed = [];
    private readonly List<ITab> recent = [];

    private sealed record ClosedTab(string Path, int Caret, bool Preview);

    public TabsController(ITabsHost host, ListBox strip, Button allTabs)
    {
        this.host = host;
        this.strip = strip;
        this.allTabs = allTabs;
        strip.ItemsSource = tabs;
        tabs.CollectionChanged += (_, _) => allTabs.IsVisible = tabs.Count > 1;
        allTabs.Click += (_, _) => ShowAll();
        strip.SelectionChanged += (_, _) =>
        {
            if (strip.SelectedItem is ITab tab)
            {
                recent.Remove(tab);
                recent.Insert(0, tab);
            }
        };
    }

    /// <summary>The open tabs, the one in front first, then those in front before it.</summary>
    public IReadOnlyList<ITab> Recent => [.. recent.Where(tabs.Contains), .. tabs.Where(tab => !recent.Contains(tab))];

    /// <summary>The files closed that are still there, the last closed first.</summary>
    public IEnumerable<string> ClosedFiles => Enumerable.Reverse(closed).Select(entry => entry.Path).Where(File.Exists);

    /// <summary>Pins a tab, putting it after those already pinned, or unpins it, putting it before the rest.</summary>
    public void TogglePin(ITab tab)
    {
        int from = tabs.IndexOf(tab);
        if (from < 0)
        {
            return;
        }
        bool front = strip.SelectedItem == tab;
        tab.Pinned = !tab.Pinned;
        int to = tabs.Count(other => other != tab && other.Pinned);
        tabs.Move(from, to);
        if (front)
        {
            strip.SelectedItem = tab;
        }
        host.ShowActive();
    }

    public IReadOnlyList<ITab> All => tabs;

    public int Count => tabs.Count;

    /// <summary>The tab in front.</summary>
    public ITab? Selected
    {
        get => strip.SelectedItem as ITab;
        set => strip.SelectedItem = value;
    }

    /// <summary>The editor in front, if the tab in front is one.</summary>
    public EditorTab? ActiveEditor => strip.SelectedItem as EditorTab;

    /// <summary>Whether a closed file can be opened again.</summary>
    public bool CanReopen => closed.Count > 0;

    /// <summary>Opens a file in an editor, or brings forward the one it is open in.</summary>
    public void Open(string path)
    {
        EditorTab? tab = Editors().FirstOrDefault(open => string.Equals(open.Path, path, Paths.Comparison));
        if (tab is null)
        {
            try
            {
                tab = EditorTab.Open(path, host.FontSize);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                host.Say($"Could not open {Path.GetFileName(path)}: {failed.Message}");
                return;
            }
            // Hooked before it joins the bar, and its language server started after, as the window always did.
            host.Configure(tab);
            tabs.Add(tab);
            host.Opened(tab);
        }
        strip.SelectedItem = tab;
    }

    /// <summary>Opens an empty file that has no name yet, in front, with the lowest number not in use.</summary>
    public void OpenUntitled()
    {
        if (host.NoUntitled is { } why)
        {
            host.Say(ShellWords.CannotRun("New Untitled File", why));
            return;
        }
        // A number whose file exists is passed over too: another Nibbles may hold it.
        (int number, string path) = Scratch.CreateNext(host.UntitledPlace, taken => Editors().Any(open => open.UntitledNumber == taken));
        EditorTab tab = EditorTab.OpenUntitled(number, path, host.FontSize);
        host.Configure(tab);
        tabs.Add(tab);
        host.Opened(tab);
        strip.SelectedItem = tab;
        tab.Focus();
    }

    /// <summary>Opens again the untitled files this folder was left with; one that was left empty is let go.</summary>
    public void RestoreUntitled()
    {
        if (host.NoUntitled is not null)
        {
            return;
        }
        foreach ((int number, string path) in Scratch.Existing(host.UntitledPlace))
        {
            // Two Welcome windows share a place: what another has open is its own, an empty one too.
            if (Editors().Any(open => open.UntitledNumber == number) || host.HeldElsewhere(path))
            {
                continue;
            }
            EditorTab tab;
            try
            {
                tab = EditorTab.OpenUntitled(number, path, host.FontSize);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                host.Say($"Could not open {Scratch.NameOf(number)}: {failed.Message}");
                continue;
            }
            if (!tab.HasText)
            {
                tab.Abandon();
                continue;
            }
            host.Configure(tab);
            tabs.Add(tab);
            host.Opened(tab);
        }
    }

    /// <summary>Asks where an untitled file is to be kept and keeps it there, in its place in the bar; false where it was not
    /// (the person gave up, or the place could not be written).</summary>
    public async Task<bool> SaveUntitledAsync(EditorTab untitled)
    {
        if (await host.PickSavePath(untitled.Name) is not { } path)
        {
            return false;
        }
        untitled.Save();
        try
        {
            if (Path.GetDirectoryName(path) is { Length: > 0 } parent)
            {
                Directory.CreateDirectory(parent);
            }
            AtomicFile.Write(path, File.ReadAllBytes(untitled.Path));
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            host.Say($"Could not save {Path.GetFileName(path)}: {failed.Message}");
            return false;
        }
        int index = tabs.IndexOf(untitled);
        bool pinned = untitled.Pinned;
        Remove(untitled);
        Open(path);
        if (Editors().FirstOrDefault(open => Paths.Same(open.Path, path)) is { } saved)
        {
            saved.Pinned = pinned;
            int now = tabs.IndexOf(saved);
            if (index >= 0 && index < tabs.Count && now != index)
            {
                tabs.Move(now, index);
                strip.SelectedItem = saved;
            }
            saved.Focus();
        }
        return true;
    }


    /// <summary>Whether an untitled file with text may go: saved where the person says, or let go.</summary>
    private async Task<bool> AskAboutAsync(EditorTab tab)
    {
        switch (await Dialogs.ChooseAsync(host.Owner, "Unsaved file", $"Save {tab.Name} before closing it?", ["Save", "Don't Save"]))
        {
            case "Save":
                return await SaveUntitledAsync(tab);
            case "Don't Save":
                Remove(tab);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Settles the untitled files as the window ends or leaves the folder: one with text stays as it was last written,
    /// for the folder's next opening, and an empty one is let go. Nothing is asked.</summary>
    public void LeaveUntitled()
    {
        foreach (EditorTab tab in Editors().Where(tab => tab.IsUntitled).ToList())
        {
            tab.Abandon(keepUntitled: tab.HasText);
        }
    }

    /// <summary>Puts a tab in front, adding it first if it is not open.</summary>
    public void Show(ITab tab)
    {
        if (!tabs.Contains(tab))
        {
            tabs.Add(tab);
        }
        strip.SelectedItem = tab;
    }

    public void SaveAll()
    {
        foreach (EditorTab tab in Editors())
        {
            tab.Save();
        }
        foreach (DiffTab diff in tabs.OfType<DiffTab>())
        {
            diff.Save();
        }
    }

    /// <summary>Saves everything; false, with the first editor that could not be saved in front, when one could not.</summary>
    public bool CanLeave()
    {
        SaveAll();
        // A remote file is asked about by the one who holds it (ConfirmLeaveAsync), never saved here by the way.
        if (Editors().FirstOrDefault(tab => tab.Dirty && !tab.IsRemote) is { } unsaved)
        {
            strip.SelectedItem = unsaved;
            return false;
        }
        return true;
    }

    /// <summary>Lets every editor's unsaved edits go, as the window closes without them; an untitled file with text stays, as
    /// at any other close.</summary>
    public void AbandonAll()
    {
        foreach (EditorTab tab in Editors())
        {
            tab.Abandon(keepUntitled: tab.HasText);
        }
    }

    /// <summary>Closes a tab: an editor once saved (or once the person lets its edits go), a diff, or a terminal, ending it.</summary>
    public async void Close(ITab? closing)
    {
        switch (closing)
        {
            case TerminalTab terminal:
                Remove(terminal);
                terminal.Release();
                host.EndTerminal(terminal.Handle);
                return;
            case DiffTab diff:
                diff.Save();
                diff.Abandon();
                Remove(diff);
                return;
            case ServerPage page:
                Remove(page);
                return;
            case not EditorTab:
                return;
        }
        EditorTab tab = (EditorTab)closing!;
        if (tab.IsRemote)
        {
            // A file on a server is written only when asked: a changed one asks first, and nothing of it is remembered here.
            if (await host.Server.MayCloseAsync(tab))
            {
                Remove(tab);
            }
            return;
        }
        if (tab.IsUntitled)
        {
            // Nothing in it, nothing to ask; anything in it is the person's to keep or let go.
            if (!tab.HasText || await AskAboutAsync(tab))
            {
                Remove(tab);
            }
            return;
        }
        tab.Save();
        if (tab.Dirty && !await Dialogs.ConfirmAsync(host.Owner, "Unsaved changes",
            $"{tab.Name} could not be saved. Close it and lose the edits?", "Close anyway"))
        {
            return;
        }
        Remember(tab);
        Remove(tab);
    }

    /// <summary>Closes every file and diff; a terminal in the tab bar has a login running, which one command should not end.</summary>
    public void CloseAll()
    {
        foreach (ITab tab in tabs.Where(tab => tab is not TerminalTab && !tab.Pinned).ToList())
        {
            Close(tab);
        }
    }

    /// <summary>Closes every file and diff but this one, or only those after it (<paramref name="onlyAfter"/>) or before it
    /// (<paramref name="onlyBefore"/>); terminals and pinned tabs stay, as for <see cref="CloseAll"/>, and an unsaved tab asks
    /// as <see cref="Close"/> does.</summary>
    public void CloseOthers(ITab keep, bool onlyAfter = false, bool onlyBefore = false)
    {
        int at = tabs.IndexOf(keep);
        IEnumerable<ITab> range = onlyAfter ? tabs.Skip(at + 1) : onlyBefore ? tabs.Take(at) : tabs;
        foreach (ITab tab in range.Where(tab => tab != keep && tab is not TerminalTab && !tab.Pinned).ToList())
        {
            Close(tab);
        }
    }

    /// <summary>Takes a tab out of the bar without asking (an editor's edits let go), showing its neighbour if it was in front.</summary>
    public void Remove(ITab tab)
    {
        if (tab is EditorTab editor)
        {
            editor.Abandon();
        }
        int index = tabs.IndexOf(tab);
        bool shown = strip.SelectedItem == tab;
        tabs.Remove(tab);
        recent.Remove(tab);
        Let(tab);
        if (shown && tabs.Count > 0)
        {
            strip.SelectedIndex = Math.Min(index, tabs.Count - 1);
        }
        host.ShowActive();
    }

    /// <summary>Lets every tab go as its window closes: what watched it, its server and its timers. An untitled file with
    /// text stays for the next time; the terminals' shells are ended by whoever owns them.</summary>
    public void LetAllGo()
    {
        foreach (ITab tab in tabs.ToList())
        {
            switch (tab)
            {
                case EditorTab editor:
                    editor.Abandon(keepUntitled: editor.HasText);
                    break;
                case DiffTab diff:
                    diff.Abandon();
                    break;
                case TerminalTab terminal:
                    terminal.Release();
                    break;
            }
            Let(tab);
        }
        tabs.Clear();
        closed.Clear();
        recent.Clear();
    }

    /// <summary>Takes every tab away, and what was closed, for another folder.</summary>
    public void Clear()
    {
        // An untitled file belongs to the folder it was made in: it is kept there, and comes back with the folder.
        SaveAll();
        LeaveUntitled();
        foreach (ITab tab in tabs.ToList())
        {
            tabs.Remove(tab);
            Let(tab);
        }
        closed.Clear();
        recent.Clear();
    }

    /// <summary>What watched a tab that left the bar lets it go: an editor's watchers, a remote file's and a page's hold on its
    /// server.</summary>
    private void Let(ITab tab)
    {
        switch (tab)
        {
            case EditorTab { IsRemote: true } remote:
                host.Server.Closed(remote);
                break;
            case EditorTab local:
                host.Closed(local);
                break;
            case ServerPage page:
                host.Server.Closed(page);
                break;
        }
    }

    /// <summary>Brings forward the next tab (or the previous, with a negative step), round from the end to the start.</summary>
    public void Move(int by)
    {
        if (tabs.Count > 0)
        {
            strip.SelectedIndex = (strip.SelectedIndex + by + tabs.Count) % tabs.Count;
        }
    }

    /// <summary>Opens the file most recently closed, where its cursor was; one gone, or open again, is passed over.</summary>
    public void ReopenClosed()
    {
        while (closed.Count > 0)
        {
            ClosedTab last = closed[^1];
            closed.RemoveAt(closed.Count - 1);
            if (!File.Exists(last.Path)
                || Editors().Any(open => string.Equals(open.Path, last.Path, Paths.Comparison)))
            {
                continue;
            }
            Open(last.Path);
            if (ActiveEditor is { } tab && string.Equals(tab.Path, last.Path, Paths.Comparison))
            {
                tab.Editor.CaretOffset = last.Caret;
                tab.Previewing = last.Preview && tab.IsMarkdown;
                tab.ScrollToCaretWhenShown();
                tab.Focus();
            }
            return;
        }
    }

    private IEnumerable<EditorTab> Editors() => tabs.OfType<EditorTab>();

    private void Remember(EditorTab tab)
    {
        closed.RemoveAll(entry => string.Equals(entry.Path, tab.Path, Paths.Comparison));
        closed.Add(new ClosedTab(tab.Path, tab.Editor.CaretOffset, tab.Previewing));
        if (closed.Count > MostClosed)
        {
            closed.RemoveAt(0);
        }
    }

    private void ShowAll() => host.Drop(allTabs, "Open Tabs", "Search open tabs", [.. tabs.Select(tab => new Choice(
        tab.Title, tab == strip.SelectedItem ? "shown" : Hint(tab), () => strip.SelectedItem = tab))]);

    /// <summary>What a list of tabs says beside one: that it is unsaved, that it is on a server, or the folder it is in.</summary>
    public static string Hint(ITab tab) => tab switch
    {
        EditorTab { IsUntitled: true } => "unsaved",
        ServerPage or EditorTab { IsRemote: true } => "server",
        _ => Path.GetFileName(Path.GetDirectoryName(tab.Path)) ?? string.Empty,
    };
}
