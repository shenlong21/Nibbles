using System.Globalization;

namespace Nibbles.Core.Remote;

/// <summary>The names of the numbers SFTP gives for owners and groups, as the server's own <c>/etc/passwd</c> and
/// <c>/etc/group</c> tell them. A number the files do not hold (a user of a directory service) stays a number, as
/// <c>ls -n</c> shows it.</summary>
public sealed class UserNames
{
    public static readonly UserNames None = new([], [], [], []);

    private readonly Dictionary<uint, string> users;
    private readonly Dictionary<uint, string> groups;
    private readonly Dictionary<string, (uint Uid, uint Gid)> logins;
    private readonly List<(uint Gid, string[] Members)> memberships;

    private UserNames(Dictionary<uint, string> users, Dictionary<uint, string> groups,
        Dictionary<string, (uint Uid, uint Gid)> logins, List<(uint Gid, string[] Members)> memberships)
    {
        this.users = users;
        this.groups = groups;
        this.logins = logins;
        this.memberships = memberships;
    }

    /// <summary>Reads the two files' text: one entry a line, <c>name:x:number:...</c>. A line that is not so is passed over,
    /// and the first name for a number is the one kept, as the system finds it.</summary>
    public static UserNames Read(string? passwd, string? group) =>
        new(Numbers(passwd), Numbers(group), Logins(passwd), Memberships(group));

    /// <summary>The numbers a login runs as: its own, its main group (passwd's fourth field) and every group that lists it
    /// (group's fourth). Null where passwd does not list it (a user of a directory service).</summary>
    public LoginIds? Login(string user)
    {
        if (!logins.TryGetValue(user, out (uint Uid, uint Gid) found))
        {
            return null;
        }
        HashSet<uint> all = [found.Gid];
        foreach ((uint gid, string[] members) in memberships)
        {
            if (members.Contains(user, StringComparer.Ordinal))
            {
                all.Add(gid);
            }
        }
        return new LoginIds(found.Uid, found.Gid, all);
    }

    public string User(uint uid) => users.TryGetValue(uid, out string? name) ? name : uid.ToString(CultureInfo.InvariantCulture);

    public string Group(uint gid) => groups.TryGetValue(gid, out string? name) ? name : gid.ToString(CultureInfo.InvariantCulture);

    private static Dictionary<uint, string> Numbers(string? text)
    {
        Dictionary<uint, string> found = [];
        foreach (string line in (text ?? string.Empty).Split('\n'))
        {
            string[] fields = line.TrimEnd('\r').Split(':');
            if (fields.Length >= 3 && fields[0].Length > 0 && fields[0][0] != '#'
                && uint.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint number))
            {
                found.TryAdd(number, fields[0]);
            }
        }
        return found;
    }

    private static Dictionary<string, (uint Uid, uint Gid)> Logins(string? passwd)
    {
        Dictionary<string, (uint Uid, uint Gid)> found = new(StringComparer.Ordinal);
        foreach (string[] fields in Entries(passwd))
        {
            if (fields.Length >= 4 && uint.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint uid)
                && uint.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out uint gid))
            {
                found.TryAdd(fields[0], (uid, gid));
            }
        }
        return found;
    }

    private static List<(uint Gid, string[] Members)> Memberships(string? group)
    {
        List<(uint Gid, string[] Members)> found = [];
        foreach (string[] fields in Entries(group))
        {
            if (fields.Length >= 4 && uint.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint gid))
            {
                found.Add((gid, fields[3].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)));
            }
        }
        return found;
    }

    private static IEnumerable<string[]> Entries(string? text) =>
        (text ?? string.Empty).Split('\n')
            .Select(line => line.TrimEnd('\r').Split(':'))
            .Where(fields => fields[0].Length > 0 && fields[0][0] != '#');
}

/// <summary>The numbers a login acts as, for telling what it may run: its user, its main group and every group it is in
/// (the main one among them).</summary>
public sealed record LoginIds(uint Uid, uint Gid, IReadOnlySet<uint> Groups);
