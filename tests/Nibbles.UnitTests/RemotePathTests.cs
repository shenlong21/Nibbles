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

    [Theory]
    [InlineData("nginx.conf", null)]
    [InlineData(".hidden", null)]
    [InlineData("a b\\c", null)]
    [InlineData("", "empty")]
    [InlineData(".", "cannot be used")]
    [InlineData("..", "cannot be used")]
    [InlineData("a/b", "slash")]
    [InlineData("a\0b", "NUL")]
    public void CheckName_says_why_a_name_is_refused(string name, string? why)
    {
        string? words = RemotePath.CheckName(name);

        if (why is null)
        {
            Assert.Null(words);
        }
        else
        {
            Assert.Contains(why, words, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("/a/b", "/a/b", true)]
    [InlineData("/a/b/c", "/a/b", true)]
    [InlineData("/a/bc", "/a/b", false)]
    [InlineData("/a", "/a/b", false)]
    [InlineData("/a/b", "/", true)]
    [InlineData("/A/b", "/a", false)]
    public void Within_is_the_folder_itself_or_what_is_under_it(string path, string folder, bool within) =>
        Assert.Equal(within, RemotePath.Within(path, folder));

    [Theory]
    [InlineData("/a/b/c.txt", "/a/b", "/x/y", "/x/y/c.txt")]
    [InlineData("/a/b", "/a/b", "/a/z", "/a/z")]
    [InlineData("/a/bc", "/a/b", "/x", "/a/bc")]
    [InlineData("/a/b/c", "/a/b", "/", "/c")]
    public void Rebase_follows_a_renamed_folder(string path, string from, string to, string expected) =>
        Assert.Equal(expected, RemotePath.Rebase(path, from, to));

    [Theory]
    [InlineData("me@box", "/etc/nginx", "me@box:/etc/nginx")]
    [InlineData("me@box:2222", "/etc", "me@box:/etc")]
    public void ScpForm_is_user_at_host_colon_path(string address, string path, string expected) =>
        Assert.Equal(expected, RemotePath.ScpForm(address, path));
}
