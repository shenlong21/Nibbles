namespace Nibbles.Core.Files;

/// <summary>What the app reads about the open folder.</summary>
public static class Workspace
{
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", "node_modules", "bin", "obj", "artifacts",
    };

    /// <summary>A folder's folders and then its files, each by name. Git's own folder is left out.</summary>
    public static IReadOnlyList<FileSystemInfo> Children(string folder)
    {
        try
        {
            return [.. new DirectoryInfo(folder).EnumerateFileSystemInfos()
                .Where(entry => entry.Name != ".git")
                .OrderBy(entry => entry is FileInfo)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Files whose path under the folder contains the filter, build and package folders left out.</summary>
    public static IEnumerable<string> Find(string folder, string filter, CancellationToken cancel = default)
    {
        EnumerationOptions options = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        Stack<string> pending = new([folder]);
        while (pending.TryPop(out string? current))
        {
            cancel.ThrowIfCancellationRequested();
            foreach (string file in Directory.EnumerateFiles(current, "*", options))
            {
                if (Path.GetRelativePath(folder, file).Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    yield return file;
                }
            }
            foreach (string child in Directory.EnumerateDirectories(current, "*", options))
            {
                if (!Skipped.Contains(Path.GetFileName(child)))
                {
                    pending.Push(child);
                }
            }
        }
    }

    /// <summary>The branch checked out in the repository holding the folder, or a short commit when none is; null
    /// outside a repository.</summary>
    public static string? Branch(string folder)
    {
        for (DirectoryInfo? current = new(folder); current is not null; current = current.Parent)
        {
            string git = Path.Combine(current.FullName, ".git");
            // A worktree or submodule has a file there, naming the real folder.
            if (File.Exists(git) && File.ReadAllText(git).Trim() is var link && link.StartsWith("gitdir: "))
            {
                git = Path.GetFullPath(link["gitdir: ".Length..], current.FullName);
            }
            string head = Path.Combine(git, "HEAD");
            if (File.Exists(head))
            {
                string value = File.ReadAllText(head).Trim();
                const string prefix = "ref: refs/heads/";
                return value.StartsWith(prefix) ? value[prefix.Length..] : value[..Math.Min(7, value.Length)];
            }
        }
        return null;
    }

    public static string LineEndings(string text)
    {
        int crlf = 0, lf = 0;
        for (int i = text.IndexOf('\n'); i >= 0; i = text.IndexOf('\n', i + 1))
        {
            if (i > 0 && text[i - 1] == '\r')
            {
                crlf++;
            }
            else
            {
                lf++;
            }
        }
        return (crlf, lf) switch
        {
            (0, 0) => OperatingSystem.IsWindows() ? "CRLF" : "LF",
            (_, 0) => "CRLF",
            (0, _) => "LF",
            _ => "Mixed",
        };
    }

    private static IEnumerable<string> FirstLines(string text, int count)
    {
        int start = 0;
        for (int i = 0; i < count && start <= text.Length; i++)
        {
            int end = text.IndexOf((char)10, start);
            end = end < 0 ? text.Length : end;
            yield return text[start..end];
            start = end + 1;
        }
    }

    /// <summary>A file's indentation as its first indented line has it: a tab, or a number of spaces.</summary>
    public static (bool Tabs, int Size) Indentation(string text)
    {
        // Only the first lines say how a file is indented; the rest of a large text is not split into lines for it.
        foreach (string line in FirstLines(text, 500))
        {
            if (line.StartsWith('\t'))
            {
                return (true, 4);
            }
            int spaces = line.Length - line.TrimStart(' ').Length;
            if (spaces is >= 2 and <= 8 && !string.IsNullOrWhiteSpace(line))
            {
                return (false, spaces);
            }
        }
        return (false, 4);
    }
}
