using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;

namespace Nibbles.App.PathBar;

/// <summary>What the path bar asks of the window.</summary>
internal interface IPathBarHost
{
    /// <summary>The folder that is open; null with none, when a file is shown as one outside it.</summary>
    string? Folder { get; }

    void OpenFile(string path);

    void FocusEditor();
}

/// <summary>The breadcrumbs over the editor: the path from the folder to the file, each step listing what is beside it, to
/// move to.</summary>
internal sealed class PathBarController(PathCrumbs bar, IPathBarHost host)
{
    /// <summary>Shows the way to <paramref name="path"/>, or nothing.</summary>
    public void Show(string? path) => bar.Show(path is null ? [] : Steps(path));

    /// <summary>Shows where a file is on a server, from its root: the server's own POSIX path (<see cref="RemotePath"/>, never
    /// this computer's <c>Path</c>). A step lists nothing: the server's folders are the page's.</summary>
    public void ShowRemote(string remotePath) => bar.Show(RemotePath.Parts(remotePath).Select(part => new Crumb(part.Name, _ => { })).ToList());

    private List<Crumb> Steps(string path)
    {
        string? folder = host.Folder;
        string? relative = folder is null ? null : Path.GetRelativePath(folder, path);
        bool inside = relative is not null && !relative.StartsWith("..") && !Path.IsPathRooted(relative);
        string current = inside ? folder! : Path.GetDirectoryName(path)!;
        List<Crumb> steps = [];
        if (inside && folder is not null)
        {
            // The folder itself first: its menu is what it holds.
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
            steps.Add(Step(name.Length > 0 ? name : folder, folder));
        }
        foreach (string part in Path.GetRelativePath(current, path).Split(Path.DirectorySeparatorChar))
        {
            steps.Add(Step(part, current));
            current = Path.Combine(current, part);
        }
        return steps;
    }

    private Crumb Step(string name, string parent) => new(name, button =>
    {
        // Filled before it is shown: a menu filled as it opens stays an empty popup that takes the next click.
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
        Fill(menu.Items, parent);
        menu.Closed += (_, _) => Dispatcher.UIThread.Post(host.FocusEditor);
        menu.ShowAt(button);
    });

    private void Fill(ItemCollection items, string folder)
    {
        items.Clear();
        foreach (FileSystemInfo entry in Workspace.Children(folder))
        {
            if (entry is DirectoryInfo)
            {
                // A stand-in, filled as the submenu opens.
                MenuItem sub = ListMenus.Sub($"{entry.Name}{Path.DirectorySeparatorChar}", new Separator());
                sub.SubmenuOpened += (_, e) =>
                {
                    if (e.Source == sub)
                    {
                        Fill(sub.Items, entry.FullName);
                    }
                };
                items.Add(sub);
            }
            else
            {
                items.Add(ListMenus.Item(entry.Name, () => host.OpenFile(entry.FullName)));
            }
        }
    }
}
