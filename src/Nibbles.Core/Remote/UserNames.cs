using System.Globalization;

namespace Nibbles.Core.Remote;

/// <summary>The names of the numbers SFTP gives for owners and groups, as the server's own <c>/etc/passwd</c> and
/// <c>/etc/group</c> tell them. A number the files do not hold (a user of a directory service) stays a number, as
/// <c>ls -n</c> shows it.</summary>
public sealed class UserNames
{
    public static readonly UserNames None = new([], []);

    private readonly Dictionary<uint, string> users;
    private readonly Dictionary<uint, string> groups;

    private UserNames(Dictionary<uint, string> users, Dictionary<uint, string> groups)
    {
        this.users = users;
        this.groups = groups;
    }

    /// <summary>Reads the two files' text: one entry a line, <c>name:x:number:...</c>. A line that is not so is passed over,
    /// and the first name for a number is the one kept, as the system finds it.</summary>
    public static UserNames Read(string? passwd, string? group) => new(Numbers(passwd), Numbers(group));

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
}
