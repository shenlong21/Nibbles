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

    /// <summary>Null where <paramref name="name"/> can be the name of one entry; otherwise why not: empty, <c>.</c>, <c>..</c>,
    /// a slash, or a NUL.</summary>
    public static string? CheckName(string name)
    {
        if (name.Length == 0)
        {
            return "A name cannot be empty.";
        }
        if (name is "." or "..")
        {
            return $"\"{name}\" cannot be used as a name.";
        }
        if (name.Contains(Slash))
        {
            return "A name cannot hold a slash.";
        }
        return name.Contains('\0') ? "A name cannot hold a NUL character." : null;
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="folder"/> or something under it (names compared exactly).</summary>
    public static bool Within(string path, string folder)
    {
        string whole = Normalize(path);
        string top = Normalize(folder);
        return whole == top || top == Root || whole.StartsWith(top + Slash, StringComparison.Ordinal);
    }

    /// <summary>The path as it is once <paramref name="from"/> (a path it is within) has become <paramref name="to"/>; the path
    /// itself where it is not within.</summary>
    public static string Rebase(string path, string from, string to)
    {
        if (!Within(path, from))
        {
            return path;
        }
        string whole = Normalize(path);
        string top = Normalize(from);
        if (whole == top)
        {
            return Normalize(to);
        }
        return Normalize(Combine(to, top == Root ? whole[1..] : whole[(top.Length + 1)..]));
    }

    /// <summary>A path as <c>scp</c> and <c>rsync</c> take it: <c>user@host:/path</c>. The address is a connection's
    /// (<c>user@host</c>, or <c>user@host:port</c>, whose port is dropped: scp takes it as <c>-P</c>).</summary>
    public static string ScpForm(string address, string path)
    {
        int colon = address.LastIndexOf(':');
        string who = colon > address.IndexOf('@') ? address[..colon] : address;
        return $"{who}:{path}";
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
