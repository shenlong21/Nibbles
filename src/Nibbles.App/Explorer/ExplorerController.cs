using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.App.Preferences;
using Nibbles.Editor;
using Nibbles.Core.Files;

namespace Nibbles.App.Explorer;

/// <summary>The Explorer view: the open folder's tree, the filter that lists files by name instead, opening a file or a
/// folder with one click, and making, renaming copying, moving and deleting files and folders, with the editors they
/// are open in following. The window keeps the folder's other concerns (its watcher, reading it again).</summary>
internal sealed class ExplorerController
{
    /// <summary>The name of the setting that has the Explorer follow the file in front, in its Options menu and in Settings.</summary>
    public const string AlwaysSelectOpenedFile = "Always Select Opened File";

    private const int MostMatches = 200;

    private readonly IExplorerHost host;
    private readonly TreeView tree;
    private readonly TextBox filterBox;
    private readonly ListBox matches;
    private readonly ExplorerView view;
    private ExplorerNode? root;
    private CancellationTokenSource? filtering;

    public ExplorerController(IExplorerHost host, ExplorerView view)
    {
        this.host = host;
        this.view = view;
        tree = view.Tree;
        filterBox = view.Filter;
        matches = view.Matches;
        view.Locate.Click += (_, _) => SelectOpened();
        view.CollapseAll.Click += (_, _) => CloseAll();

        filterBox.TextChanged += (_, _) => Filter();
        filterBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                filterBox.Text = string.Empty;
            }
        };
        matches.SelectionChanged += (_, _) =>
        {
            if (matches.SelectedItem is string match && root is not null)
            {
                host.OpenFile(Path.Combine(root.Path, match));
            }
        };
        // The tree's own double-click toggle would undo the second click's.
        tree.AddHandler(InputElement.DoubleTappedEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);
        // Where a click only chooses, a double click opens a file (a folder's own toggle is the tree's), handled or not.
        tree.AddHandler(InputElement.DoubleTappedEvent, (_, e) =>
        {
            if (!host.OpensOnOneClick && (e.Source as Visual)?.FindAncestorOfType<TreeViewItem>(includeSelf: true)?.DataContext is ExplorerNode { IsFolder: false } file)
            {
                host.OpenFile(file.Path);
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
        // One click (while it opens), or Enter, opens a file, or opens and closes a folder. The arrow does its own folders.
        ListKeys.Act(tree, new ListActs
        {
            Enter = ActivateChosen,
            Click = () =>
            {
                if (host.OpensOnOneClick)
                {
                    ActivateChosen();
                }
            },
            Edit = Rename,
            Remove = Delete,
            Cut = () => Take(cut: true),
            Copy = () => Take(cut: false),
            Paste = Paste,
        });
        // Rows dragged out go to a server's page (its drop target takes their paths); rows of a server's page dragged in are
        // downloaded into the folder under the pointer, which only the window can say it may take.
        DragAndDrop.Source(tree, _ => tree.SelectedItems.OfType<ExplorerNode>().Select(node => node.Path).ToList() is { Count: > 0 } paths ? new DragItems(paths) : null);
        DragAndDrop.Target(tree, WhatDropDoes, DroppedOnTree);
        // Filled as it opens, for the row it was asked on and what there is to paste.
        ContextMenu menu = new();
        menu.Opening += (_, _) => Fill(menu);
        tree.ContextMenu = menu;
    }

    /// <summary>What Cut or Copy took, until it is pasted: a path, and whether Paste moves it.</summary>
    private (string Path, bool Cut)? held;

    /// <summary>The open folder; null with none.</summary>
    public string? Folder => root?.Path;

    /// <summary>Takes a folder as the open one, its files to be marked by what changed in them, or (null) none, which the
    /// view says. Its tree is shown by <see cref="ShowTree"/> and the filter emptied by <see cref="ClearFilter"/>, each
    /// where the window has always done it.</summary>
    public void Open(string? folder, Dictionary<string, char> decorations)
    {
        root = folder is null ? null : new ExplorerNode(folder, true, decorations);
        view.NoFolder = folder is null;
    }

    /// <summary>Opens the folder's top level in the tree, with no row chosen: the tree would keep the last folder's, and a new
    /// file would go there.</summary>
    public void ShowTree()
    {
        if (root is null)
        {
            tree.ItemsSource = null;
            return;
        }
        root.IsExpanded = true;
        tree.ItemsSource = root.Children;
        tree.SelectedItems.Clear();
    }

    /// <summary>Empties the filter, so the tree shows again.</summary>
    public void ClearFilter() => filterBox.Text = string.Empty;

    /// <summary>Reads the folder again, keeping what is open and the rows chosen that are still there. The tree itself keeps a
    /// chosen row whose folder went away, and what is made or pasted next would go into that folder.</summary>
    public void Refresh()
    {
        if (root is null)
        {
            return;
        }
        root.Refresh();
        foreach (ExplorerNode gone in tree.SelectedItems.OfType<ExplorerNode>().Where(node => !root.Holds(node)).ToList())
        {
            tree.SelectedItems.Remove(gone);
        }
    }

    /// <summary>Marks the files again, after what changed in them did.</summary>
    public void Redecorate() => root?.Decorate();

    /// <summary>Closes every folder.</summary>
    private void CloseAll()
    {
        static void Close(ExplorerNode node)
        {
            foreach (ExplorerNode child in node.Children)
            {
                Close(child);
            }
            node.IsExpanded = false;
        }
        foreach (ExplorerNode node in root?.Children ?? [])
        {
            Close(node);
        }
    }

    /// <summary>The Locate button: opens the folders down to the file in the editor, and chooses it, emptying the filter so
    /// the tree shows. A file outside the folder is left.</summary>
    private void SelectOpened()
    {
        if (host.ActiveEditor is { IsUntitled: false, Path: { } path })
        {
            Reveal(path, clearFilter: true);
        }
    }

    /// <summary>The Explorer's own items in its Options menu: Always Select Opened File, ticked while it holds. Turning it on
    /// follows the file in front at once.</summary>
    public IReadOnlyList<Control?> OptionItems() =>
    [
        ListMenus.Toggle(AlwaysSelectOpenedFile, host.FollowsEditor, () => host.FollowsEditor = !host.FollowsEditor),
        null,
        ListMenus.Item(SettingsWords.Links.Explorer, () => host.ShowSettings(Pages.Explorer, Declared.OpenOnOneClick)),
    ];

    /// <summary>A file's tab has come to the front: chooses its row, with its folders open and the row in view, while
    /// <see cref="IExplorerHost.FollowsEditor"/> holds. It does nothing while the filter has words, for a file outside the
    /// folder, or when no editor is in front. Nothing is focused, so the editor keeps the keys.</summary>
    public void Follow()
    {
        if (host.FollowsEditor && root is not null && host.ActiveEditor is { IsUntitled: false, Path: { } path }
            && string.IsNullOrWhiteSpace(filterBox.Text))
        {
            Reveal(path, clearFilter: false);
        }
    }

    /// <summary>Opens the folders down to a file and chooses its row, then scrolls it into view. Choosing a row by code
    /// opens nothing: only a click or Enter on the tree does.</summary>
    private void Reveal(string path, bool clearFilter)
    {
        if (clearFilter)
        {
            filterBox.Text = string.Empty;
        }
        if (root is null)
        {
            return;
        }
        ExplorerNode node = root;
        while (node.Children.FirstOrDefault(child => child.Path.Length > 0
            && (Paths.Same(child.Path, path) || path.StartsWith(child.Path + Path.DirectorySeparatorChar, Paths.Comparison))) is { } next)
        {
            node = next;
            if (Paths.Same(node.Path, path))
            {
                tree.SelectedItem = node;
                // Its row is made once the folders above it have been laid out.
                Dispatcher.UIThread.Post(() => TreeFold.BringIntoView(tree, node), DispatcherPriority.Background);
                return;
            }
            node.IsExpanded = true;
        }
    }

    /// <summary>Makes a file or a folder in the one chosen (or the chosen file's, or the open folder), asking its name.</summary>
    public async void Create(bool folder)
    {
        if (TargetFolder() is not { } parent)
        {
            return;
        }
        string? name = await host.AskNameAsync(folder ? "New Folder" : "New File", string.Empty);
        if (string.IsNullOrEmpty(name))
        {
            return;
        }
        host.Try(() =>
        {
            string path = NewPath(parent, name);
            if (folder)
            {
                Directory.CreateDirectory(path);
            }
            else
            {
                // CreateNew never empties a file already there.
                using (new FileStream(path, FileMode.CreateNew))
                {
                }
                host.OpenFile(path);
            }
        });
    }

    /// <summary>The files of the rows chosen in the tree (Ctrl+click and Shift+click choose several), by their full paths;
    /// a folder's row is not one. Only Compare Files reads more than the first row.</summary>
    public IReadOnlyList<string> ChosenFiles => [.. tree.SelectedItems.OfType<ExplorerNode>().Where(node => !node.IsFolder).Select(node => node.Path)];

    /// <summary>Compare Files: the two files chosen; with one chosen (or none, and a file in front) the other is picked from
    /// the Go to File list, the chosen file as it was and the picked one as it is. With more than two, or none, it says what
    /// to do.</summary>
    public void CompareChosen()
    {
        IReadOnlyList<string> files = ChosenFiles;
        if (files.Count == 0 && host.ActiveEditor is { IsUntitled: false, Path: { } front })
        {
            files = [front];
        }
        switch (files.Count)
        {
            case 2:
                host.CompareFiles(files[0], files[1]);
                break;
            case 1:
                string first = files[0];
                host.PickFile(ExplorerWords.CompareWithTitle(Path.GetFileName(first)), second => host.CompareFiles(first, second));
                break;
            default:
                host.Say(ExplorerWords.ChooseTwoToCompare);
                break;
        }
    }

    /// <summary>The tree's right-click menu, for the row chosen (a right-click chooses the row under it).</summary>
    private void Fill(ContextMenu menu)
    {
        if (root is not { } open || TargetFolder() is not { } within)
        {
            return;
        }
        ExplorerNode? node = tree.SelectedItem as ExplorerNode;
        string path = node?.Path ?? open.Path;
        IReadOnlyList<string> chosen = tree.SelectedItems.Count == ChosenFiles.Count ? ChosenFiles : [];
        menu.Items.Clear();
        foreach (Control item in new Control[]
        {
            ListMenus.Item("New File…", () => Create(folder: false)),
            ListMenus.Item("New Folder…", () => Create(folder: true)),
            new Separator(),
            ListMenus.Item("Cut", () => Take(cut: true), Shortcuts.Cut, node is not null),
            ListMenus.Item("Copy", () => Take(cut: false), Shortcuts.Copy, node is not null),
            ListMenus.Item("Paste", Paste, Shortcuts.Paste, held is not null),
            new Separator(),
            ListMenus.Item("Copy Path", () => host.CopyText(path)),
            ListMenus.Item("Copy Relative Path", () => host.CopyText(Path.GetRelativePath(open.Path, path)), enabled: node is not null),
            new Separator(),
            ListMenus.Item("Find in Folder…", () => host.FindIn(within)),
            ListMenus.Item("Open Terminal Here", () => host.TerminalHere(within)),
            ListMenus.Item(FileManager.Words, () => host.ShowInFileManager(path)),
            ListMenus.Item("Add to .gitignore", () => host.Ignore(path), enabled: node is not null && host.CanIgnore(path)),
            new Separator(),
            ListMenus.Item(chosen.Count == 2 ? ExplorerWords.CompareFiles : ExplorerWords.CompareWith, CompareChosen, enabled: chosen.Count is 1 or 2),
            new Separator(),
            ListMenus.Edit("Rename…", Rename),
            ListMenus.Remove("Delete", Delete),
        })
        {
            menu.Items.Add(item);
        }
    }

    /// <summary>What a drag would do over the tree: it is taken where the host takes it; the row marked is a folder's, which
    /// the drop goes into. Over a file's row or empty room the drop goes to a folder that is not that row, so no row is marked.</summary>
    private DropTake WhatDropDoes(DropPlace place, DragItems items)
    {
        if (root is null || !host.CanTake(items))
        {
            return DropTake.None;
        }
        return place.Item is ExplorerNode { IsFolder: true } ? DragDropEffects.Copy : DropTake.Anywhere(DragDropEffects.Copy);
    }

    /// <summary>A drop on the tree: what it carries goes into the folder of the row under the pointer, a file's row meaning
    /// its folder and empty room the open folder.</summary>
    private void DroppedOnTree(DropPlace place, DragItems items)
    {
        string? folder = place.Item switch
        {
            ExplorerNode { IsFolder: true } node => node.Path,
            ExplorerNode node => Path.GetDirectoryName(node.Path)!,
            _ => root?.Path,
        };
        if (folder is not null)
        {
            host.Take(items, folder);
        }
    }

    /// <summary>Cut and Copy, by their keys and the menu: the chosen file is kept here, not on the system's clipboard, until
    /// it is pasted.</summary>
    private void Take(bool cut)
    {
        if (tree.SelectedItem is ExplorerNode node)
        {
            held = (node.Path, cut);
            host.Say(cut ? $"Cut {node.Name}: paste to move it." : $"Copied {node.Name}.");
        }
    }

    private void Paste()
    {
        if (held is not { } taken || TargetFolder() is not { } folder)
        {
            return;
        }
        host.Try(() =>
        {
            ThrowIfGone(folder);
            // Pasting a cut file where it already is leaves it there.
            if (taken.Cut && Paths.Same(Path.GetDirectoryName(taken.Path)!, folder))
            {
                held = null;
                return;
            }
            if (taken.Cut && !host.CanLeave())
            {
                return;
            }
            if (FileCopies.Inside(folder, taken.Path))
            {
                throw new IOException("A folder cannot go into itself.");
            }
            string to = FileCopies.FreeName(folder, taken.Path);
            if (taken.Cut)
            {
                Move(taken.Path, to);
                held = null;
            }
            else
            {
                FileCopies.Copy(taken.Path, to);
            }
        });
    }

    /// <summary>Moves a file or folder, the editors it is open in going with it.</summary>
    private void Move(string from, string to)
    {
        List<EditorTab> moved = TabsUnder(from);
        if (Directory.Exists(from))
        {
            Directory.Move(from, to);
        }
        else
        {
            File.Move(from, to);
        }
        host.Moved(from, to);
        using IDisposable reopening = host.Reopening();
        string? active = host.ActiveEditor?.Path;
        foreach (EditorTab tab in moved)
        {
            string now = to + tab.Path[from.Length..];
            bool wasActive = tab.Path == active;
            host.CloseEditor(tab);
            host.OpenFile(now);
            active = wasActive ? now : active;
        }
        if (active is not null && File.Exists(active))
        {
            host.OpenFile(active);
        }
    }

    /// <summary>A click or Enter: a folder opens or closes, a file opens.</summary>
    private void ActivateChosen()
    {
        if (tree.SelectedItem is ExplorerNode chosen)
        {
            Activate(chosen);
        }
    }

    private void Activate(ExplorerNode node)
    {
        if (node.IsFolder)
        {
            node.IsExpanded = !node.IsExpanded;
        }
        else
        {
            host.OpenFile(node.Path);
        }
    }

    private async void Filter()
    {
        filtering?.Cancel();
        filtering = new CancellationTokenSource();
        CancellationToken cancel = filtering.Token;
        string filter = filterBox.Text?.Trim() ?? string.Empty;
        tree.IsVisible = filter.Length == 0;
        matches.IsVisible = filter.Length > 0;
        if (filter.Length == 0)
        {
            matches.ItemsSource = null;
            return;
        }
        if (root?.Path is not { } folder)
        {
            return;
        }
        try
        {
            List<string> found = await Task.Run(() => Workspace.Find(folder, filter, cancel)
                .Take(MostMatches)
                .Select(file => Path.GetRelativePath(folder, file))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList(), cancel);
            if (!cancel.IsCancellationRequested)
            {
                matches.ItemsSource = found;
            }
        }
        catch (OperationCanceledException)
        {
            // A newer filter took over.
        }
        catch (IOException)
        {
            // A folder went away while being read.
        }
    }

    /// <summary>The folder new items go in: the selected one, the selected file's, or the open folder.</summary>
    private string? TargetFolder() => tree.SelectedItem is ExplorerNode node
        ? node.IsFolder ? node.Path : Path.GetDirectoryName(node.Path)!
        : root?.Path;

    private async void Rename()
    {
        if (tree.SelectedItem is not ExplorerNode node)
        {
            return;
        }
        string? name = await host.AskNameAsync("Rename", node.Name);
        if (string.IsNullOrEmpty(name) || name == node.Name || !host.CanLeave())
        {
            return;
        }
        host.Try(() =>
        {
            string path = Path.Combine(Path.GetDirectoryName(node.Path)!, name);
            // A change of letter case alone names the same file on Windows.
            if (!string.Equals(path, node.Path, Paths.Comparison))
            {
                path = NewPath(Path.GetDirectoryName(node.Path)!, name);
            }
            Move(node.Path, path);
        });
    }

    private async void Delete()
    {
        if (tree.SelectedItem is not ExplorerNode node || !await host.ConfirmDeleteAsync(node.Name))
        {
            return;
        }
        host.Try(() =>
        {
            List<EditorTab> gone = TabsUnder(node.Path);
            foreach (EditorTab tab in gone)
            {
                tab.Save();
            }
            host.Remove(node.Path);
            host.Removed(node.Path);
            gone.ForEach(host.CloseEditor);
        });
    }

    private List<EditorTab> TabsUnder(string path) => [.. host.OpenTabs.OfType<EditorTab>().Where(tab => Paths.Within(tab.Path, path))];

    /// <summary>A folder chosen for something new may have gone since, and making or copying a folder in it would make it
    /// again.</summary>
    private static void ThrowIfGone(string folder)
    {
        if (!Directory.Exists(folder))
        {
            throw new IOException(ExplorerWords.FolderGone(Path.GetFileName(folder)));
        }
    }

    private static string NewPath(string parent, string name)
    {
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name is "." or "..")
        {
            throw new IOException($"\"{name}\" is not a valid name.");
        }
        ThrowIfGone(parent);
        string path = Path.Combine(parent, name);
        return Path.Exists(path) ? throw new IOException($"{name} already exists.") : path;
    }
}
