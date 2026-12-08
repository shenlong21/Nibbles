namespace Nibbles.Core.SourceControl;

/// <summary>The groups the changed files are listed under: those in conflict; then every other change, new files among
/// them; or, while Git's index holds changes, what is staged and what is not.</summary>
public enum ChangeGroup
{
    Conflicts,
    Changes,
    Staged,
    Unstaged,
}

/// <summary>A row of the changed files' tree: a group (<see cref="Depth"/> 0), a folder, or a file.</summary>
/// <param name="Group">The group it is, or is under.</param>
/// <param name="Name">What it is called: a group's name, a folder's (or several with '/' between), a file's.</param>
/// <param name="Depth">How far in it stands.</param>
/// <param name="File">The change, for a file's row; null for a group or a folder.</param>
/// <param name="Files">Every change under it, or the file's own.</param>
/// <param name="Key">What it is told apart by as the tree is made again.</param>
/// <param name="Open">Whether a group or folder shows what is under it.</param>
public sealed record ChangeNode(
    ChangeGroup Group, string Name, int Depth, GitChange? File, IReadOnlyList<GitChange> Files, string Key, bool Open = true);

/// <summary>The changed files as the Commit page lists them.</summary>
public static class ChangeTree
{
    /// <summary>The rows that show, top to bottom: the groups with files, and under each the files, by their folders where
    /// <paramref name="byFolder"/>; what is under a key in <paramref name="closed"/> is left out.</summary>
    public static IReadOnlyList<ChangeNode> Of(GitStatus status, bool byFolder, IReadOnlySet<string> closed)
    {
        List<ChangeNode> rows = [];
        Add(ChangeGroup.Conflicts, "Merge Conflicts", status.Unstaged.Where(change => change.Letter == '!'));
        IEnumerable<GitChange> unstaged = status.Unstaged.Where(change => change.Letter != '!');
        if (status.Staged.Count > 0)
        {
            Add(ChangeGroup.Staged, "Staged", status.Staged);
            Add(ChangeGroup.Unstaged, "Unstaged", unstaged);
        }
        else
        {
            Add(ChangeGroup.Changes, "Changes", unstaged);
        }
        return rows;

        void Add(ChangeGroup group, string name, IEnumerable<GitChange> changes)
        {
            GitChange[] files = [.. changes.OrderBy(change => change.Path, StringComparer.OrdinalIgnoreCase).ThenBy(change => change.Path, StringComparer.Ordinal)];
            if (files.Length == 0)
            {
                return;
            }
            string key = group.ToString();
            bool open = !closed.Contains(key);
            rows.Add(new ChangeNode(group, name, 0, null, files, key, open));
            if (!open)
            {
                return;
            }
            if (byFolder)
            {
                Under(group, files, string.Empty, 1);
            }
            else
            {
                rows.AddRange(files.Select(file => File(group, file, 1)));
            }
        }

        // The folders and then the files right under a folder (empty for the repository's top).
        void Under(ChangeGroup group, GitChange[] files, string folder, int depth)
        {
            foreach (IGrouping<string, GitChange> within in files
                .Where(file => file.Path.IndexOf('/', folder.Length) >= 0)
                .GroupBy(file => file.Path[..(file.Path.IndexOf('/', folder.Length) + 1)], StringComparer.Ordinal))
            {
                string path = within.Key;
                GitChange[] held = [.. within];
                // A folder holding only one folder is one row with it.
                while (held.All(file => file.Path.IndexOf('/', path.Length) >= 0))
                {
                    string next = held[0].Path[..(held[0].Path.IndexOf('/', path.Length) + 1)];
                    if (!held.All(file => file.Path.StartsWith(next, StringComparison.Ordinal)))
                    {
                        break;
                    }
                    path = next;
                }
                string key = $"{group}/{path}";
                bool open = !closed.Contains(key);
                rows.Add(new ChangeNode(group, path[folder.Length..^1], depth, null, held, key, open));
                if (open)
                {
                    Under(group, held, path, depth + 1);
                }
            }
            rows.AddRange(files.Where(file => file.Path.IndexOf('/', folder.Length) < 0).Select(file => File(group, file, depth)));
        }
    }

    private static ChangeNode File(ChangeGroup group, GitChange change, int depth) =>
        new(group, change.Path[(change.Path.LastIndexOf('/') + 1)..], depth, change, [change], $"{group}:{change.Path}");
}
