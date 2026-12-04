using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Microsoft.VisualBasic.FileIO;
using Nibbles.App.Editors;
using Nibbles.Core.Files;

namespace Nibbles.App.Explorer;

/// <summary>The Explorer view: the open folder's tree, the filter that lists files by name instead, opening a file or a
/// folder with one click, and making, renaming and deleting files and folders (to the Recycle Bin), with the editors they
/// are open in following. The window keeps the folder's other concerns (its watcher, reading it again).</summary>
internal sealed class ExplorerController
{
    private const int MostMatches = 200;

    private readonly IExplorerHost host;
    private readonly TreeView tree;
    private readonly TextBox filterBox;
    private readonly ListBox matches;
    private ExplorerNode root = null!;
    private CancellationTokenSource? filtering;

    public ExplorerController(IExplorerHost host, TreeView tree, TextBox filterBox, ListBox matches)
    {
        this.host = host;
        this.tree = tree;
        this.filterBox = filterBox;
        this.matches = matches;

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
            if (matches.SelectedItem is string match)
            {
                host.OpenFile(Path.Combine(root.Path, match));
            }
        };
        // One click opens a file, or opens and closes a folder. The arrow does its own folders.
        tree.Tapped += (_, e) =>
        {
            if (e.Source is Visual source && source.FindAncestorOfType<ToggleButton>(true) is null
                && source.FindAncestorOfType<TreeViewItem>(true)?.DataContext is ExplorerNode node)
            {
                Activate(node);
            }
        };
        // The tree's own double-click toggle would undo the second click's.
        tree.AddHandler(InputElement.DoubleTappedEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);
        tree.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && tree.SelectedItem is ExplorerNode selected)
            {
                e.Handled = true;
                Activate(selected);
            }
            else if (e.Key == Key.F2)
            {
                Rename();
            }
            else if (e.Key == Key.Delete)
            {
                Delete();
            }
        };
        tree.ContextMenu = new ContextMenu
        {
            Items =
            {
                Item("New File…", () => Create(folder: false)),
                Item("New Folder…", () => Create(folder: true)),
                new Separator(),
                Item("Rename…", Rename, "F2"),
                Item("Delete", Delete, "Delete"),
            },
        };
    }

    /// <summary>The open folder.</summary>
    public string Folder => root.Path;

    /// <summary>Takes a folder as the open one, its files to be marked by what changed in them. Its tree is shown by
    /// <see cref="ShowTree"/> and the filter emptied by <see cref="ClearFilter"/>, each where the window has always done it.</summary>
    public void Open(string folder, Dictionary<string, char> decorations) =>
        root = new ExplorerNode(folder, true, decorations);

    /// <summary>Opens the folder's top level in the tree.</summary>
    public void ShowTree()
    {
        root.IsExpanded = true;
        tree.ItemsSource = root.Children;
    }

    /// <summary>Empties the filter, so the tree shows again.</summary>
    public void ClearFilter() => filterBox.Text = string.Empty;

    /// <summary>Reads the folder again, keeping what is open.</summary>
    public void Refresh() => root.Refresh();

    /// <summary>Marks the files again, after what changed in them did.</summary>
    public void Redecorate() => root.Decorate();

    /// <summary>Makes a file or a folder in the one chosen (or the chosen file's, or the open folder), asking its name.</summary>
    public async void Create(bool folder)
    {
        string parent = TargetFolder();
        string? name = await Dialogs.AskAsync(host.Owner, folder ? "New Folder" : "New File", string.Empty);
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

    private static MenuItem Item(string header, Action action, string? keys = null)
    {
        MenuItem item = new() { Header = header };
        if (keys is not null)
        {
            item.InputGesture = KeyGesture.Parse(keys);
        }
        item.Click += (_, _) => action();
        return item;
    }

    /// <summary>A click or Enter: a folder opens or closes, a file opens.</summary>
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
        string folder = root.Path;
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
    private string TargetFolder() => tree.SelectedItem is ExplorerNode node
        ? node.IsFolder ? node.Path : Path.GetDirectoryName(node.Path)!
        : root.Path;

    private async void Rename()
    {
        if (tree.SelectedItem is not ExplorerNode node)
        {
            return;
        }
        string? name = await Dialogs.AskAsync(host.Owner, "Rename", node.Name);
        if (string.IsNullOrEmpty(name) || name == node.Name || !host.CanLeave())
        {
            return;
        }
        host.Try(() =>
        {
            string path = Path.Combine(Path.GetDirectoryName(node.Path)!, name);
            // A change of letter case alone names the same file on Windows.
            if (!string.Equals(path, node.Path, StringComparison.OrdinalIgnoreCase))
            {
                path = NewPath(Path.GetDirectoryName(node.Path)!, name);
            }
            List<EditorTab> moved = TabsUnder(node.Path);
            if (node.IsFolder)
            {
                Directory.Move(node.Path, path);
            }
            else
            {
                File.Move(node.Path, path);
            }
            string? active = host.ActiveEditor?.Path;
            foreach (EditorTab tab in moved)
            {
                string now = path + tab.Path[node.Path.Length..];
                bool wasActive = tab.Path == active;
                host.CloseEditor(tab);
                host.OpenFile(now);
                active = wasActive ? now : active;
            }
            if (active is not null && File.Exists(active))
            {
                host.OpenFile(active);
            }
        });
    }

    private async void Delete()
    {
        if (tree.SelectedItem is not ExplorerNode node
            || !await Dialogs.ConfirmAsync(host.Owner, "Delete", $"Move {node.Name} to the Recycle Bin?", "Delete"))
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
            // Windows' Recycle Bin, so a delete can be taken back.
            if (node.IsFolder)
            {
                FileSystem.DeleteDirectory(node.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            }
            else
            {
                FileSystem.DeleteFile(node.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            }
            gone.ForEach(host.CloseEditor);
        });
    }

    private List<EditorTab> TabsUnder(string path) => [.. host.OpenTabs.OfType<EditorTab>().Where(tab =>
        string.Equals(tab.Path, path, StringComparison.OrdinalIgnoreCase)
        || tab.Path.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))];

    private static string NewPath(string parent, string name)
    {
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name is "." or "..")
        {
            throw new IOException($"\"{name}\" is not a valid name.");
        }
        string path = Path.Combine(parent, name);
        return Path.Exists(path) ? throw new IOException($"{name} already exists.") : path;
    }
}
