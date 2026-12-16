using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class RemotePathTests
{
    [Theory]
    [InlineData("/", "etc", "/etc")]
    [InlineData("/etc", "nginx", "/etc/nginx")]
    [InlineData("/etc/", "nginx", "/etc/nginx")]
    public void Combine_joins_with_one_slash(string folder, string name, string expected) =>
        Assert.Equal(expected, RemotePath.Combine(folder, name));

    [Theory]
    [InlineData("/etc/nginx/nginx.conf", "/etc/nginx")]
    [InlineData("/etc", "/")]
    [InlineData("/", "/")]
    [InlineData("/etc/nginx/", "/etc")]
    public void Parent_is_the_folder_above_and_the_root_is_its_own(string path, string expected) =>
        Assert.Equal(expected, RemotePath.Parent(path));

    [Theory]
    [InlineData("/etc/nginx/nginx.conf", "nginx.conf")]
    [InlineData("/etc/", "etc")]
    [InlineData("/", "/")]
    public void Name_is_the_last_part(string path, string expected) =>
        Assert.Equal(expected, RemotePath.Name(path));

    [Fact]
    public void Parts_give_each_crumb_with_its_path()
    {
        IReadOnlyList<RemotePart> parts = RemotePath.Parts("/home/user");

        Assert.Equal([new RemotePart("/", "/"), new RemotePart("home", "/home"), new RemotePart("user", "/home/user")], parts);
        Assert.Equal([new RemotePart("/", "/")], RemotePath.Parts("/"));
    }

    [Theory]
    [InlineData("~", "/home/u", "/etc", "/home/u")]
    [InlineData("~/bin", "/home/u", "/etc", "/home/u/bin")]
    [InlineData("/var/log", "/home/u", "/etc", "/var/log")]
    [InlineData("nginx", "/home/u", "/etc", "/etc/nginx")]
    [InlineData("../var//log/./", "/home/u", "/etc", "/var/log")]
    [InlineData("  /tmp  ", "/home/u", "/etc", "/tmp")]
    [InlineData("", "/home/u", "/etc", "/etc")]
    [InlineData("/../..", "/home/u", "/etc", "/")]
    public void Expand_reads_what_a_person_typed(string typed, string home, string here, string expected) =>
        Assert.Equal(expected, RemotePath.Expand(typed, home, here));

    [Fact]
    public void A_backslash_is_a_name_not_a_separator()
    {
        Assert.Equal("a\\b", RemotePath.Name("/x/a\\b"));
        Assert.Equal("/x", RemotePath.Parent("/x/a\\b"));
    }
}
