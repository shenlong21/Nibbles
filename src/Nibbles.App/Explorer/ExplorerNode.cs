using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Media;
using Nibbles.Core.Files;

namespace Nibbles.App.Explorer;

/// <summary>A file or folder in the explorer's tree. A folder reads its children when it is first expanded.</summary>
internal sealed class ExplorerNode : INotifyPropertyChanged
{
    private bool expanded;
    private bool read;
    private readonly IReadOnlyDictionary<string, char> statuses;
    private char? status;

    public ExplorerNode(string path, bool isFolder, IReadOnlyDictionary<string, char> statuses, string? name = null)
    {
        this.statuses = statuses;
        status = statuses.TryGetValue(path, out char letter) ? letter : null;
        Path = path;
        IsFolder = isFolder;
        Name = name ?? System.IO.Path.GetFileName(path);
        if (isFolder)
        {
            // A stand-in, so the folder shows its arrow before it is read.
            Children.Add(new ExplorerNode(string.Empty, false, statuses, string.Empty));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Path { get; }

    public string Name { get; }

    public bool IsFolder { get; }

    /// <summary>The file's Git status letter, or nothing.</summary>
    public string Letter => status?.ToString() ?? string.Empty;

    public IBrush? NameBrush => status is { } letter ? GitLook.Of(letter) : null;

    public bool IsChanged => status is not null;

    /// <summary>Takes up the statuses as they are now, here and in every folder already read.</summary>
    public void Decorate()
    {
        char? now = statuses.TryGetValue(Path, out char letter) ? letter : null;
        if (now != status)
        {
            status = now;
            PropertyChanged?.Invoke(this, new(nameof(Letter)));
            PropertyChanged?.Invoke(this, new(nameof(NameBrush)));
            PropertyChanged?.Invoke(this, new(nameof(IsChanged)));
        }
        foreach (ExplorerNode child in Children)
        {
            child.Decorate();
        }
    }

    public Geometry? Glyph => Path.Length == 0 ? null : Look.Glyph;

    public IBrush? Tint => Path.Length == 0 ? null : Look.Tint;

    private (Geometry Glyph, IBrush Tint) Look => IsFolder ? FileLook.Folder(expanded) : FileLook.File(Path);

    public ObservableCollection<ExplorerNode> Children { get; } = [];

    public bool IsExpanded
    {
        get => expanded;
        set
        {
            if (expanded != value)
            {
                expanded = value;
                if (value && !read)
                {
                    Refresh();
                }
                PropertyChanged?.Invoke(this, new(nameof(IsExpanded)));
                PropertyChanged?.Invoke(this, new(nameof(Glyph)));
            }
        }
    }

    /// <summary>Makes the children those given by changing only what differs. Emptying the list and filling it again would take
    /// the choice and the keys from the tree's row each time anything came or went in the folder.</summary>
    internal void TakeUp(List<ExplorerNode> now)
    {
        HashSet<ExplorerNode> stays = [.. now];
        for (int i = Children.Count - 1; i >= 0; i--)
        {
            if (!stays.Contains(Children[i]))
            {
                Children.RemoveAt(i);
            }
        }
        HashSet<ExplorerNode> there = [.. Children];
        for (int i = 0; i < now.Count; i++)
        {
            if (!there.Contains(now[i]))
            {
                Children.Insert(i, now[i]);
            }
            else if (!ReferenceEquals(Children[i], now[i]))
            {
                Children.Move(Children.IndexOf(now[i]), i);
            }
        }
    }

    /// <summary>Whether this very node is still in the tree under this one: a new node made for the same path is another.</summary>
    public bool Holds(ExplorerNode node) => Children.Any(child => ReferenceEquals(child, node)
        || (child.IsFolder && Paths.Within(node.Path, child.Path) && child.Holds(node)));

    /// <summary>Reads the folder again, keeping the nodes that are still there, with what they have expanded.</summary>
    public void Refresh()
    {
        if (!IsFolder || (!expanded && !read))
        {
            return;
        }
        Dictionary<(string, bool), ExplorerNode> before = Children
            .Where(child => child.Path.Length > 0)
            .ToDictionary(child => (child.Path, child.IsFolder));
        List<ExplorerNode> now = [.. Workspace.Children(Path).Select(entry =>
            before.GetValueOrDefault((entry.FullName, entry is DirectoryInfo))
            ?? new ExplorerNode(entry.FullName, entry is DirectoryInfo, statuses))];
        read = true;
        TakeUp(now);
        foreach (ExplorerNode child in now)
        {
            child.Refresh();
        }
    }
}
