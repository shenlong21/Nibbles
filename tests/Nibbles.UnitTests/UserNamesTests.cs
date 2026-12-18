using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class UserNamesTests
{
    [Fact]
    public void Numbers_become_the_names_the_files_give()
    {
        UserNames names = UserNames.Read(
            "root:x:0:0:root:/root:/bin/bash\ndaemon:x:1:1:daemon:/usr/sbin:/usr/sbin/nologin\n",
            "root:x:0:\nstaff:x:50:alice,bob\n");

        Assert.Equal("root", names.User(0));
        Assert.Equal("daemon", names.User(1));
        Assert.Equal("root", names.Group(0));
        Assert.Equal("staff", names.Group(50));
    }

    [Fact]
    public void Login_gives_the_main_group_and_every_group_listing_it()
    {
        UserNames names = UserNames.Read(
            "root:x:0:0:root:/root:/bin/bash\nalice:x:1000:100:Alice,,,:/home/alice:/bin/bash\nbob:x:1001:1001::/home/bob:/bin/sh\n",
            "users:x:100:\nstaff:x:50:alice,bob\ndev:x:60:bob, alice\nops:x:70:bob\nalicia:x:80:alicia\n");

        LoginIds alice = names.Login("alice")!;

        Assert.Equal(1000u, alice.Uid);
        Assert.Equal(100u, alice.Gid);
        Assert.Equal(new HashSet<uint> { 100, 50, 60 }, alice.Groups);
        Assert.Equal(new HashSet<uint> { 1001, 50, 60, 70 }, names.Login("bob")!.Groups);
        Assert.Equal(new HashSet<uint> { 0 }, names.Login("root")!.Groups);
    }

    [Fact]
    public void Login_is_null_for_a_user_the_file_does_not_list_and_passes_over_bad_lines()
    {
        UserNames names = UserNames.Read("# alice:x:5:5:\nbroken\nbad:x:z:1:\nshort:x:3\nalice:x:1000:100:\nalice:x:2000:200:\n", "staff:x:50:alice\n");

        Assert.Null(names.Login("ldapuser"));
        Assert.Null(names.Login("bad"));
        Assert.Null(names.Login("short"));
        Assert.Null(UserNames.None.Login("alice"));
        Assert.Equal(1000u, names.Login("alice")!.Uid);
        Assert.Equal(new HashSet<uint> { 100, 50 }, names.Login("alice")!.Groups);
    }

    [Fact]
    public void A_number_the_files_do_not_hold_stays_a_number()
    {
        UserNames names = UserNames.Read("root:x:0:0::/root:/bin/sh\n", "root:x:0:\n");

        Assert.Equal("4294967294", names.User(4294967294));
        Assert.Equal("1000", names.Group(1000));
        Assert.Equal("7", UserNames.None.User(7));
    }

    [Fact]
    public void Lines_that_are_not_entries_are_passed_over_and_the_first_name_for_a_number_wins()
    {
        UserNames names = UserNames.Read(
            "# a comment\r\n\r\nbroken line\nroot:x:0:0:\ntoor:x:0:0:\nbad:x:notanumber:0:\n+@netgroup\n",
            null);

        Assert.Equal("root", names.User(0));
        Assert.Equal("5", names.User(5));
        Assert.Equal("9", names.Group(9));
    }
}
