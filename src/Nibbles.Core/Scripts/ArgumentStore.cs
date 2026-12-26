using Nibbles.Core.Files;

namespace Nibbles.Core.Scripts;

/// <summary>The arguments set for each script, as typed, for as long as whoever holds it lives: nothing is saved.</summary>
public sealed class ArgumentStore
{
    private readonly Dictionary<ScriptKey, string> kept = [];

    /// <summary>Raised once after a call that changed what is kept.</summary>
    public event Action? Changed;

    /// <summary>A script's arguments; null where none are set.</summary>
    public string? Of(ScriptKey key) => kept.GetValueOrDefault(key);

    /// <summary>Sets a script's arguments, trimmed; nothing or white space alone clears them.</summary>
    public void Set(ScriptKey key, string? arguments)
    {
        string set = arguments?.Trim() ?? string.Empty;
        if (set.Length == 0)
        {
            Clear(key);
            return;
        }
        if (Of(key) != set)
        {
            kept[key] = set;
            Changed?.Invoke();
        }
    }

    public void Clear(ScriptKey key)
    {
        if (kept.Remove(key))
        {
            Changed?.Invoke();
        }
    }

    /// <summary>The scripts of a server that have arguments, as they are now (a copy, safe to move while it is walked).</summary>
    public IReadOnlyList<ScriptKey> KeysOf(Guid connection) => [.. kept.Keys.Where(key => key.Connection == connection)];

    /// <summary>One script's arguments go to another's name, in place of what was there; nothing where it has none.</summary>
    public void Move(ScriptKey from, ScriptKey to)
    {
        if (kept.Remove(from, out string? set))
        {
            kept[to] = set;
            Changed?.Invoke();
        }
    }

    /// <summary>A local file or folder was renamed or moved: the arguments of it, and of every file under it, follow. What
    /// was kept for the new name before is dropped, so no file takes up a vanished one's arguments.</summary>
    public void Moved(string from, string to)
    {
        string source = Path.GetFullPath(from);
        string target = Path.GetFullPath(to);
        List<(ScriptKey Old, ScriptKey New, string Arguments)> moving = [];
        foreach ((ScriptKey key, string set) in kept)
        {
            if (key.Connection is null && Paths.Moved(key.Path, source, target) is { } moved)
            {
                moving.Add((key, ScriptKey.Local(moved), set));
            }
        }
        // Out first: a rename of case alone, where case is ignored, must not be dropped as what was under the new name.
        foreach ((ScriptKey old, _, _) in moving)
        {
            kept.Remove(old);
        }
        int dropped = Drop(target);
        foreach ((_, ScriptKey key, string set) in moving)
        {
            kept[key] = set;
        }
        if (moving.Count > 0 || dropped > 0)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>A local file or folder was deleted: its arguments, and those of every file under it, go with it.</summary>
    public void Removed(string path)
    {
        if (Drop(Path.GetFullPath(path)) > 0)
        {
            Changed?.Invoke();
        }
    }

    private int Drop(string path)
    {
        List<ScriptKey> gone = [.. kept.Keys.Where(key => key.Connection is null && Paths.Within(key.Path, path))];
        foreach (ScriptKey key in gone)
        {
            kept.Remove(key);
        }
        return gone.Count;
    }
}
