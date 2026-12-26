using System.Globalization;
using System.Text;

namespace Nibbles.Core.Remote;

/// <summary>A folder's entries put in order and written as <c>ls -la</c> writes them.</summary>
public static class RemoteListing
{
    private static readonly string[] Months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    // ls shows the time of day for what changed within about six months, and the year for what is older or is to come.
    private static readonly TimeSpan Recent = TimeSpan.FromSeconds(31556952 / 2);
    private static readonly TimeSpan Skew = TimeSpan.FromHours(1);

    /// <summary>The places of <see cref="Columns"/> in the order they go where a page is too narrow for them: group, owner,
    /// permissions, size, and the date last.</summary>
    public static IReadOnlyList<int> GoOrder { get; } = [2, 1, 0, 3, 4];

    /// <summary>Folders (and links to them) first, then the rest, each by name: case ignored, then exact, so the order is the
    /// same whatever the culture.</summary>
    public static IReadOnlyList<RemoteEntry> Sorted(IEnumerable<RemoteEntry> entries) =>
        [.. entries
            .OrderBy(entry => entry.OpensAsFolder ? 0 : 1)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Name, StringComparer.Ordinal)];

    /// <summary>The columns before each name, one set for each entry in the order given: permissions, owner, group, size and
    /// modified (<see cref="GoOrder"/> names their places). Each is padded to its widest in the listing, and holds the spaces that
    /// part it from the next, so they line up in the code font and read as <c>ls -la</c> when joined.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Columns(IReadOnlyList<RemoteEntry> entries, UserNames names, DateTimeOffset now)
    {
        string[] owners = [.. entries.Select(entry => names.User(entry.Uid))];
        string[] groups = [.. entries.Select(entry => names.Group(entry.Gid))];
        string[] sizes = [.. entries.Select(entry => entry.Size.ToString(CultureInfo.InvariantCulture))];
        int ownerWidth = owners.Select(name => name.Length).DefaultIfEmpty().Max();
        int groupWidth = groups.Select(name => name.Length).DefaultIfEmpty().Max();
        int sizeWidth = sizes.Select(size => size.Length).DefaultIfEmpty().Max();
        List<IReadOnlyList<string>> lines = [];
        for (int at = 0; at < entries.Count; at++)
        {
            lines.Add([$"{Permissions(entries[at])}  ", $"{owners[at].PadRight(ownerWidth)}  ", $"{groups[at].PadRight(groupWidth)} ",
                $"{sizes[at].PadLeft(sizeWidth)} ", Modified(entries[at].Modified, now)]);
        }
        return lines;
    }

    /// <summary>The ten characters of <c>ls -l</c>: the type, then read, write and execute for the owner, the group and the
    /// others, with setuid and setgid shown as <c>s</c> and sticky as <c>t</c> (a capital where execute is not set).</summary>
    public static string Permissions(RemoteEntry entry)
    {
        int mode = entry.Mode;
        StringBuilder text = new(10);
        text.Append(entry.Kind switch { RemoteKind.Folder => 'd', RemoteKind.Link => 'l', _ => '-' });
        Triplet(text, mode >> 6, mode & RemoteEntry.SetUid, 's');
        Triplet(text, mode >> 3, mode & RemoteEntry.SetGid, 's');
        Triplet(text, mode, mode & RemoteEntry.Sticky, 't');
        return text.ToString();
    }

    /// <summary>The time as <c>ls</c> writes it: <c>Dec 16 10:20</c> for what changed within six months, <c>Dec 16  2025</c> for
    /// the rest.</summary>
    public static string Modified(DateTimeOffset modified, DateTimeOffset now)
    {
        TimeSpan age = now - modified;
        string day = $"{Months[modified.Month - 1]} {modified.Day,2}";
        return age > -Skew && age < Recent
            ? $"{day} {modified.Hour:00}:{modified.Minute:00}"
            : $"{day} {modified.Year,5}";
    }

    private static void Triplet(StringBuilder text, int bits, int special, char mark)
    {
        bool execute = (bits & 1) != 0;
        text.Append((bits & 4) != 0 ? 'r' : '-');
        text.Append((bits & 2) != 0 ? 'w' : '-');
        text.Append(special != 0 ? (execute ? mark : char.ToUpperInvariant(mark)) : execute ? 'x' : '-');
    }
}
