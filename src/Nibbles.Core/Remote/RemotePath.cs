namespace Nibbles.Core.Remote;

/// <summary>One part of a remote path, for a breadcrumb: what it is called, and the path up to and including it.</summary>
public readonly record struct RemotePart(string Name, string Path);

/// <summary>A path on the server, which speaks POSIX whatever this machine is. It is worked out here, in its own code: a
/// remote path never goes through <c>Path</c>, <c>Paths</c>, <c>File</c> or <c>Directory</c>, which would read it by this
/// machine's rules (a backslash, a drive, a case).</summary>
public static class RemotePath
{
    public const string Root = "/";

    private const char Slash = '/';

    /// <summary>A name in a folder. The folder's own end is not doubled.</summary>
    public static string Combine(string folder, string name) =>
        folder.Length == 0 ? name : folder.EndsWith(Slash) ? folder + name : folder + Slash + name;

    /// <summary>The folder above; the root is its own parent.</summary>
    public static string Parent(string path)
    {
        string whole = Normalize(path);
        int last = whole.LastIndexOf(Slash);
        return last <= 0 ? Root : whole[..last];
    }

    /// <summary>The last name; the root has the root as its name.</summary>
    public static string Name(string path)
    {
        string whole = Normalize(path);
        return whole == Root ? Root : whole[(whole.LastIndexOf(Slash) + 1)..];
    }

    /// <summary>The parts of an absolute path, the root first (<c>/</c>, <c>home</c>, <c>user</c>), each with its path.</summary>
    public static IReadOnlyList<RemotePart> Parts(string path)
    {
        List<RemotePart> parts = [new(Root, Root)];
        string whole = Normalize(path);
        string built = string.Empty;
        foreach (string name in whole.Split(Slash, StringSplitOptions.RemoveEmptyEntries))
        {
            built = built + Slash + name;
            parts.Add(new RemotePart(name, built));
        }
        return parts;
    }

    /// <summary>What a person typed, as an absolute path: <c>~</c> is the home folder, a path not starting with a slash is
    /// under the folder shown, and <c>.</c>, <c>..</c> and doubled slashes are worked out. Nothing typed is the folder shown.</summary>
    public static string Expand(string typed, string home, string here)
    {
        string text = typed.Trim();
        if (text.Length == 0)
        {
            return Normalize(here);
        }
        if (text == "~")
        {
            return Normalize(home);
        }
        if (text.StartsWith("~/", StringComparison.Ordinal))
        {
            return Normalize(Combine(home, text[2..]));
        }
        return Normalize(text.StartsWith(Slash) ? text : Combine(here, text));
    }

    /// <summary>The path with <c>.</c>, <c>..</c> and repeated or trailing slashes worked out, never above the root. A path not
    /// absolute stays so.</summary>
    public static string Normalize(string path)
    {
        bool absolute = path.StartsWith(Slash);
        List<string> kept = [];
        foreach (string name in path.Split(Slash, StringSplitOptions.RemoveEmptyEntries))
        {
            if (name == ".")
            {
                continue;
            }
            if (name == "..")
            {
                if (kept.Count > 0 && kept[^1] != "..")
                {
                    kept.RemoveAt(kept.Count - 1);
                }
                else if (!absolute)
                {
                    kept.Add(name);
                }
                continue;
            }
            kept.Add(name);
        }
        string joined = string.Join(Slash, kept);
        return absolute ? Slash + joined : joined;
    }
}
