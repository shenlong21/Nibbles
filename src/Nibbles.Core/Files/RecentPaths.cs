using Nibbles.Core.State;

namespace Nibbles.Core.Files;

/// <summary>The files of a folder opened lately, the latest first: kept with the folder, carried when a file or a folder is
/// moved or renamed, and left out where the file is gone.</summary>
public sealed class RecentPaths() : MostRecent<string>(MostKept, Paths.Comparer)
{
    /// <summary>The most files kept.</summary>
    public const int MostKept = 25;

    /// <summary>Puts a file first; only a file under the folder is kept. True when it was.</summary>
    public bool Opened(string path, string folder)
    {
        if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(folder) || Paths.Same(path, folder) || !Paths.Within(path, folder))
        {
            return false;
        }
        Use(path);
        return true;
    }

    /// <summary>Takes a file off the list.</summary>
    public bool Forget(string path) => Remove(path);

    /// <summary>Carries a file, or every file under a folder, to where it was moved or renamed to, each keeping its place.</summary>
    public void Move(string from, string to)
    {
        foreach (string path in Items.ToList())
        {
            if (Paths.Moved(path, from, to) is { } moved)
            {
                Replace(path, moved);
            }
        }
    }

    /// <summary>Takes off a file, or every file under a folder, that was deleted.</summary>
    public void Drop(string path) => RemoveWhere(held => Paths.Within(held, path));

    /// <summary>The files as the session keeps them, the latest first.</summary>
    public IReadOnlyList<string> Kept => [.. Items];

    /// <summary>Sets the files a session kept after those there are, leaving out any <paramref name="exists"/> denies.</summary>
    public void Restore(IEnumerable<string> kept, Func<string, bool> exists)
    {
        foreach (string path in kept.Where(path => !string.IsNullOrEmpty(path) && exists(path)))
        {
            Append(path);
        }
    }

    /// <summary>What to offer: the list less the file in front (null for none) and any file <paramref name="exists"/> denies.</summary>
    public IReadOnlyList<string> Shown(string? front, Func<string, bool> exists) =>
        [.. Items.Where(path => !Paths.Same(path, front) && exists(path))];
}
