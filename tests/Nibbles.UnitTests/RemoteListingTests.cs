using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class RemoteListingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private static RemoteEntry Entry(
        string name,
        RemoteKind kind = RemoteKind.File,
        int mode = 0x1A4,
        uint uid = 0,
        uint gid = 0,
        long size = 0,
        DateTimeOffset? modified = null,
        bool leadsToFolder = false) =>
        new(name, "/x/" + name, kind, mode, uid, gid, size, modified ?? new DateTimeOffset(2026, 12, 16, 10, 20, 0, TimeSpan.Zero), leadsToFolder);

    [Fact]
    public void Folders_and_links_to_them_come_first_then_by_name_ignoring_case()
    {
        RemoteEntry[] entries =
        [
            Entry("zeta"),
            Entry("Beta"),
            Entry("alpha"),
            Entry(".hidden"),
            Entry("src", RemoteKind.Folder),
            Entry("Docs", RemoteKind.Folder),
            Entry("current", RemoteKind.Link, leadsToFolder: true),
            Entry("shortcut", RemoteKind.Link, leadsToFolder: false),
        ];

        Assert.Equal(["current", "Docs", "src", ".hidden", "alpha", "Beta", "shortcut", "zeta"],
            RemoteListing.Sorted(entries).Select(entry => entry.Name));
    }

    [Fact]
    public void Names_equal_but_for_case_keep_a_fixed_order()
    {
        Assert.Equal(["B", "b"], RemoteListing.Sorted([Entry("b"), Entry("B")]).Select(entry => entry.Name));
    }

    [Theory]
    [InlineData(RemoteKind.File, 0x1ED, "-rwxr-xr-x")]
    [InlineData(RemoteKind.File, 0x1A4, "-rw-r--r--")]
    [InlineData(RemoteKind.Folder, 0x1ED, "drwxr-xr-x")]
    [InlineData(RemoteKind.Link, 0x1FF, "lrwxrwxrwx")]
    [InlineData(RemoteKind.File, 0x800 | 0x1ED, "-rwsr-xr-x")]
    [InlineData(RemoteKind.File, 0x800 | 0x1A4, "-rwSr--r--")]
    [InlineData(RemoteKind.File, 0x400 | 0x1EC, "-rwxr-sr--")]
    [InlineData(RemoteKind.File, 0x400 | 0x1E0, "-rwxr-S---")]
    [InlineData(RemoteKind.Folder, 0x200 | 0x1FF, "drwxrwxrwt")]
    [InlineData(RemoteKind.Folder, 0x200 | 0x1FC, "drwxrwxr-T")]
    [InlineData(RemoteKind.File, 0x0, "----------")]
    public void Permissions_are_written_as_ls_writes_them(RemoteKind kind, int mode, string expected) =>
        Assert.Equal(expected, RemoteListing.Permissions(Entry("x", kind, mode)));

    [Fact]
    public void Columns_are_padded_to_the_widest_so_they_line_up()
    {
        UserNames names = UserNames.Read("root:x:0:0:::\nwww-data:x:33:33:::\n", "root:x:0:\nwww-data:x:33:\n");
        RemoteEntry[] entries =
        [
            Entry("a", uid: 0, gid: 0, size: 4096),
            Entry("b", uid: 33, gid: 33, size: 12),
            Entry("c", uid: 1000, gid: 0, size: 1234567),
        ];

        string[] lines = [.. RemoteListing.Columns(entries, names, Now).Select(columns => string.Concat(columns))];

        Assert.Equal("-rw-r--r--  root      root        4096 Dec 16 10:20", lines[0]);
        Assert.Equal("-rw-r--r--  www-data  www-data      12 Dec 16 10:20", lines[1]);
        Assert.Equal("-rw-r--r--  1000      root     1234567 Dec 16 10:20", lines[2]);
        Assert.Single(lines.Select(line => line.Length).Distinct());
    }

    [Fact]
    public void An_empty_listing_has_no_lines()
    {
        Assert.Empty(RemoteListing.Columns([], UserNames.None, Now));
    }

    [Theory]
    [InlineData(2026, 12, 16, 10, 20, "Dec 16 10:20")]
    [InlineData(2026, 7, 1, 9, 5, "Jul  1 09:05")]
    [InlineData(2026, 6, 20, 9, 5, "Jun 20 09:05")]
    [InlineData(2026, 6, 10, 9, 5, "Jun 10  2026")]
    [InlineData(2026, 5, 1, 9, 5, "May  1  2026")]
    [InlineData(2025, 12, 16, 10, 20, "Dec 16  2025")]
    [InlineData(2027, 3, 1, 0, 0, "Mar  1  2027")]
    public void The_date_is_a_time_within_six_months_and_a_year_otherwise(int year, int month, int day, int hour, int minute, string expected) =>
        Assert.Equal(expected, RemoteListing.Modified(new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero), Now));

    [Fact]
    public void A_file_changed_a_moment_in_the_future_still_shows_its_time()
    {
        Assert.Equal("Dec 16 12:30", RemoteListing.Modified(Now.AddMinutes(30), Now));
    }
}
