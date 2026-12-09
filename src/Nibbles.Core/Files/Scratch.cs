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
    /// is compared as paths are (<see cref="Paths.Key"/>).</summary>
    public static string FolderOf(string workspace)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(Paths.Key(workspace)));
        return DataFolder.Of(Path.Combine("untitled", Convert.ToHexString(hash, 0, 8).ToLowerInvariant()));
    }

    /// <summary>The file for the untitled file of this number in this workspace, empty.</summary>
    public static string Create(string workspace, int number)
    {
        string folder = FolderOf(workspace);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"{NameOf(number)}{Extension}");
        AtomicFile.Write(path, ReadOnlySpan<byte>.Empty);
        return path;
    }

    /// <summary>The untitled files this workspace was left with, by number.</summary>
    public static IReadOnlyList<(int Number, string Path)> Existing(string workspace)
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
