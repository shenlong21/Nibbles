using System.Security.Cryptography;
using System.Text;
using Nibbles.Core.State;

namespace Nibbles.Core.Files;

/// <summary>Where the unsaved, untitled files of a folder live: a file each in the data folder, in a folder of the workspace's
/// own, so that everything which asks a tab for its file (saving, colours, the language servers) goes on asking, and so that
/// they are there again when the workspace is opened, as in VS Code and Zed. They are the person's text until they choose where
/// to keep it.</summary>
public static class Scratch
{
    private const string Prefix = "Untitled-";
    private const string Extension = ".txt";

    /// <summary>The name an untitled file shows, as "Untitled-1".</summary>
    public static string NameOf(int number) => $"{Prefix}{number}";

    /// <summary>The folder that holds the untitled files of this workspace: named by a short hash of the workspace's path, which
    /// is compared as paths are (<see cref="Paths.Key"/>). Null is the Welcome window, which has no folder of its own and a
    /// place of its own here.</summary>
    public static string FolderOf(string? workspace)
    {
        string name = workspace is null
            ? "welcome"
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Paths.Key(workspace))), 0, 8).ToLowerInvariant();
        return DataFolder.Of(Path.Combine("untitled", name));
    }

    /// <summary>The file for the untitled file of this number in this workspace: a new, empty one. One that is there already
    /// is left as it is.</summary>
    public static string Create(string? workspace, int number)
    {
        string path = PathOf(workspace, number);
        TryCreate(path);
        return path;
    }

    /// <summary>A new, empty untitled file with the lowest number that is not in use and has no file, whoever made it.</summary>
    /// <param name="workspace">The folder, or null for the Welcome window.</param>
    /// <param name="inUse">Numbers to pass over besides those with a file.</param>
    public static (int Number, string Path) CreateNext(string? workspace, Func<int, bool>? inUse = null)
    {
        for (int number = 1; ; number++)
        {
            if (inUse?.Invoke(number) == true)
            {
                continue;
            }
            string path = PathOf(workspace, number);
            if (TryCreate(path))
            {
                return (number, path);
            }
        }
    }

    private static string PathOf(string? workspace, int number)
    {
        string folder = FolderOf(workspace);
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{NameOf(number)}{Extension}");
    }

    /// <summary>Makes an empty file, only where there is none, in one step.</summary>
    private static bool TryCreate(string path)
    {
        try
        {
            using FileStream made = new(path, FileMode.CreateNew, FileAccess.Write);
            return true;
        }
        catch (IOException) when (File.Exists(path))
        {
            return false;
        }
    }

    /// <summary>The untitled files this workspace was left with, by number.</summary>
    public static IReadOnlyList<(int Number, string Path)> Existing(string? workspace)
    {
        string folder = FolderOf(workspace);
        if (!Directory.Exists(folder))
        {
            return [];
        }
        List<(int, string)> found = [];
        foreach (string path in Directory.EnumerateFiles(folder, $"{Prefix}*{Extension}"))
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (int.TryParse(name.AsSpan(Prefix.Length), out int number) && number > 0)
            {
                found.Add((number, path));
            }
        }
        found.Sort((a, b) => a.Item1.CompareTo(b.Item1));
        return found;
    }

    /// <summary>Lets an untitled file go.</summary>
    public static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Another window may hold it; it is only a scratch file.
        }
    }
}
