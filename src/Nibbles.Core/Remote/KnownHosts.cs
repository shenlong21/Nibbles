using System.Security.Cryptography;
using System.Text;
using Nibbles.Core.Files;

namespace Nibbles.Core.Remote;

/// <summary>What the known hosts say of a server's key.</summary>
public enum HostKeyStatus
{
    /// <summary>A line holds this very key for the host.</summary>
    Known,

    /// <summary>No line holds a key of this type for the host.</summary>
    Unknown,

    /// <summary>A line holds another key of this type for the host: what ssh refuses with its loud warning.</summary>
    Changed,

    /// <summary>A line marks this key revoked.</summary>
    Revoked,
}

/// <param name="Status">What was found.</param>
/// <param name="File">For <see cref="HostKeyStatus.Changed"/> and <see cref="HostKeyStatus.Revoked"/>: the file with the line.</param>
/// <param name="Line">Its number, counted from 1.</param>
public readonly record struct HostKeyCheck(HostKeyStatus Status, string? File = null, int Line = 0);

/// <summary>
/// The servers the user trusts, read as <c>ssh</c> reads them: <c>~/.ssh/known_hosts</c> and <c>known_hosts2</c> and the
/// system's (read only), so the terminal and the explorer trust the same servers. A line is plain names, <c>[host]:port</c>,
/// hashed (<c>|1|salt|hash</c>, HMAC-SHA1) or patterns with <c>*</c>, <c>?</c> and <c>!</c>; <c>@revoked</c> is honoured and
/// <c>@cert-authority</c> is passed over (no certificate is checked here). This is the one place of Core's remote code that
/// reads local files, as <c>RemotePathRulesTests</c> names.
/// </summary>
public sealed class KnownHosts
{
    private const string Hashed = "|1|";
    private const string Revoked = "@revoked";
    private const int DefaultPort = 22;

    private readonly IReadOnlyList<string> userFiles;
    private readonly IReadOnlyList<string> systemFiles;

    /// <param name="userFiles">The user's files; the first is the one a new host is added to.</param>
    /// <param name="systemFiles">The system's, never written.</param>
    public KnownHosts(IEnumerable<string> userFiles, IEnumerable<string> systemFiles)
    {
        this.userFiles = [.. userFiles];
        this.systemFiles = [.. systemFiles];
        if (this.userFiles.Count == 0)
        {
            throw new ArgumentException("A new host needs a file of the user's to go in.", nameof(userFiles));
        }
    }

    /// <summary>The files <c>ssh</c> reads on this machine.</summary>
    public static KnownHosts ForUser()
    {
        string ssh = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");
        string system = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ssh")
            : "/etc/ssh";
        return new KnownHosts(
            [Path.Combine(ssh, "known_hosts"), Path.Combine(ssh, "known_hosts2")],
            [Path.Combine(system, "ssh_known_hosts"), Path.Combine(system, "ssh_known_hosts2")]);
    }

    /// <summary>The file a new host is added to.</summary>
    public string UserFile => userFiles[0];

    /// <summary>"SHA256:" and the key's SHA-256 in base 64 without its padding, as <c>ssh</c> shows a fingerprint.</summary>
    public static string Fingerprint(ReadOnlySpan<byte> key) =>
        "SHA256:" + Convert.ToBase64String(SHA256.HashData(key)).TrimEnd('=');

    /// <summary>What the files say of the key a server showed.</summary>
    public HostKeyCheck Check(string host, int port, string type, ReadOnlySpan<byte> key)
    {
        bool known = false;
        HostKeyCheck? changed = null;
        foreach (Line line in Matching(host, port))
        {
            bool same = string.Equals(line.Type, type, StringComparison.Ordinal) && key.SequenceEqual(line.Key);
            if (line.IsRevoked)
            {
                if (same)
                {
                    return new HostKeyCheck(HostKeyStatus.Revoked, line.File, line.Number);
                }
                continue;
            }
            if (same)
            {
                known = true;
            }
            else if (string.Equals(line.Type, type, StringComparison.Ordinal))
            {
                changed ??= new HostKeyCheck(HostKeyStatus.Changed, line.File, line.Number);
            }
        }
        return known ? new HostKeyCheck(HostKeyStatus.Known) : changed ?? new HostKeyCheck(HostKeyStatus.Unknown);
    }

    /// <summary>The key types already known for the host, in the order the files give them: the types the link asks the
    /// server for first, so a known server is checked against the key on file, as <c>ssh</c> does.</summary>
    public IReadOnlyList<string> TypesFor(string host, int port) =>
        [.. Matching(host, port).Where(line => !line.IsRevoked).Select(line => line.Type).Distinct(StringComparer.Ordinal)];

    /// <summary>Adds one plain line for the host to the user's file, keeping every line already there and making
    /// <c>~/.ssh</c> if it is missing.</summary>
    public void Add(string host, int port, string type, ReadOnlySpan<byte> key)
    {
        string path = UserFile;
        string folder = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(folder))
        {
            if (OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(folder);
            }
            else
            {
                // ssh refuses a folder others may write, and keeps its own to its owner.
                Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }
        byte[] before = File.Exists(path) ? File.ReadAllBytes(path) : [];
        string line = $"{NameFor(host, port)} {type} {Convert.ToBase64String(key)}\n";
        List<byte> after = [.. before];
        if (before.Length > 0 && before[^1] != (byte)'\n')
        {
            after.Add((byte)'\n');
        }
        after.AddRange(Encoding.UTF8.GetBytes(line));
        AtomicFile.Write(path, after.ToArray());
    }

    /// <summary>How a line names a host: the name, and <c>[name]:port</c> where the port is not 22.</summary>
    private static string NameFor(string host, int port) =>
        port == DefaultPort ? host.ToLowerInvariant() : $"[{host.ToLowerInvariant()}]:{port}";

    private IEnumerable<Line> Matching(string host, int port)
    {
        string name = NameFor(host, port);
        foreach (string file in userFiles.Concat(systemFiles))
        {
            foreach (Line line in Read(file))
            {
                if (line.Matches(name))
                {
                    yield return line;
                }
            }
        }
    }

    private static IEnumerable<Line> Read(string file)
    {
        string[] lines = ReadLines(file);
        for (int at = 0; at < lines.Length; at++)
        {
            if (Line.TryRead(file, at + 1, lines[at]) is { } line)
            {
                yield return line;
            }
        }
    }

    private static string[] ReadLines(string file)
    {
        try
        {
            return File.Exists(file) ? File.ReadAllLines(file) : [];
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // A file that cannot be read says nothing, as it says nothing to ssh.
            return [];
        }
    }

    private sealed class Line(string file, int number, bool isRevoked, string hosts, string type, byte[] key)
    {
        public string File { get; } = file;

        public int Number { get; } = number;

        public bool IsRevoked { get; } = isRevoked;

        public string Type { get; } = type;

        public byte[] Key { get; } = key;

        public static Line? TryRead(string file, int number, string text)
        {
            string[] fields = text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length == 0 || fields[0][0] == '#')
            {
                return null;
            }
            bool revoked = false;
            int first = 0;
            if (fields[0][0] == '@')
            {
                // A certificate authority's key is not a host's key; any other marker is one this does not know.
                if (!string.Equals(fields[0], Revoked, StringComparison.Ordinal))
                {
                    return null;
                }
                revoked = true;
                first = 1;
            }
            if (fields.Length < first + 3)
            {
                return null;
            }
            try
            {
                return new Line(file, number, revoked, fields[first], fields[first + 1], Convert.FromBase64String(fields[first + 2]));
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public bool Matches(string name)
        {
            if (hosts.StartsWith(Hashed, StringComparison.Ordinal))
            {
                return MatchesHash(name);
            }
            bool positive = false;
            foreach (string pattern in hosts.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (pattern[0] == '!')
                {
                    if (Wild(pattern[1..], name))
                    {
                        return false;
                    }
                }
                else if (Wild(pattern, name))
                {
                    positive = true;
                }
            }
            return positive;
        }

        private bool MatchesHash(string name)
        {
            string[] parts = hosts.Split('|');
            if (parts.Length != 4)
            {
                return false;
            }
            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                byte[] actual = HMACSHA1.HashData(salt, Encoding.UTF8.GetBytes(name));
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>A pattern with <c>*</c> for any run and <c>?</c> for one character, the case ignored.</summary>
        private static bool Wild(string pattern, string text)
        {
            int p = 0;
            int t = 0;
            int star = -1;
            int resume = 0;
            while (t < text.Length)
            {
                if (p < pattern.Length && (pattern[p] == '?' || char.ToLowerInvariant(pattern[p]) == char.ToLowerInvariant(text[t])) && pattern[p] != '*')
                {
                    p++;
                    t++;
                }
                else if (p < pattern.Length && pattern[p] == '*')
                {
                    star = p++;
                    resume = t;
                }
                else if (star >= 0)
                {
                    p = star + 1;
                    t = ++resume;
                }
                else
                {
                    return false;
                }
            }
            while (p < pattern.Length && pattern[p] == '*')
            {
                p++;
            }
            return p == pattern.Length;
        }
    }
}
