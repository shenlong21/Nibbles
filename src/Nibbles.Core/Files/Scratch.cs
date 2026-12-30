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
    /// is compared as paths are (<see cref="Paths.Key"/>). Null is a window with no folder, which has a place of its own
    /// here (named "welcome", as it has been from the start).</summary>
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
    /// <param name="workspace">The folder, or null for a window with none.</param>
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

    /// <summary>Moves an untitled file to another workspace's place, in one step and never over another: it keeps its number
    /// where that is free, else takes the lowest that is. The text is in exactly one place at every moment; a kill between
    /// the steps leaves it where it was, with at most an empty file at the new place.</summary>
    /// <param name="path">The untitled file, saved.</param>
    /// <param name="number">The number it has.</param>
    /// <param name="workspace">The folder it moves to, or null for the window with none.</param>
    /// <param name="inUse">Numbers to pass over besides those with a file: those of the other tabs.</param>
    /// <returns>Its number and file now.</returns>
    /// <exception cref="IOException">It could not be moved, and is where it was.</exception>
    /// <exception cref="UnauthorizedAccessException">It could not be moved, and is where it was.</exception>
    public static (int Number, string Path) MoveTo(string path, int number, string? workspace, Func<int, bool>? inUse = null) =>
        MoveTo(path, number, workspace, inUse, null);

    /// <summary>The same, with a test's look between the two steps: <paramref name="reserved"/> is run with the new place's
    /// path, and <paramref name="refused"/> each time the disk refuses the move.</summary>
    internal static (int Number, string Path) MoveTo(string path, int number, string? workspace, Func<int, bool>? inUse,
        Action<string>? reserved, Action? refused = null)
    {
        if (Paths.Same(System.IO.Path.GetDirectoryName(path), FolderOf(workspace)))
        {
            return (number, path);
        }
        // The number is taken first, by an empty file that only this call made: the move then goes over nothing else.
        string to = PathOf(workspace, number);
        if (inUse?.Invoke(number) == true || !TryCreate(to))
        {
            (number, to) = CreateNext(workspace, inUse);
        }
        bool moved = false;
        try
        {
            reserved?.Invoke(to);
            // A rename within the data folder: whole or not at all. The file was just saved, so a scanner may have it open.
            AtomicFile.MoveOver(path, to, refused);
            moved = true;
            return (number, to);
        }
        finally
        {
            if (!moved)
            {
                Delete(to);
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

    /// <summary>Whether any untitled file this workspace was left with has something in it.</summary>
    public static bool HasText(string? workspace)
    {
        try
        {
            return Existing(workspace).Any(file => new FileInfo(file.Path).Length > 0);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // It is looked at again, and what is wrong said, as they are opened.
            return true;
        }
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
