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
