using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PathsTests
{
    [Fact]
    public void Case_counts_in_a_path_only_where_the_file_system_minds_it()
    {
        bool ignored = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();
        Assert.Equal(ignored, Paths.Same("/work/Notes.md", "/work/notes.md"));
        Assert.True(Paths.Same("/work/notes.md", "/work/notes.md"));
        Assert.Equal(ignored, Paths.Key("/work/A") == Paths.Key("/work/a"));
    }

    private static string Sep(string path) => path.Replace('/', Path.DirectorySeparatorChar);

    [Fact]
    public void Within_is_the_folder_or_what_lies_under_it_and_not_a_name_that_only_begins_alike()
    {
        Assert.True(Paths.Within(Sep("/w/src/a.cs"), Sep("/w/src")));
        Assert.True(Paths.Within(Sep("/w/src"), Sep("/w/src/")));
        Assert.True(Paths.Within(Sep("/w/src/x/a.cs"), Sep("/w/src")));
        Assert.False(Paths.Within(Sep("/w/srcs/a.cs"), Sep("/w/src")));
        Assert.False(Paths.Within(Sep("/w/other/a.cs"), Sep("/w/src")));
        Assert.Equal(Paths.IgnoreCase, Paths.Within(Sep("/w/SRC/a.cs"), Sep("/w/src")));
    }

    [Fact]
    public void Moved_carries_a_file_or_what_is_under_a_folder_to_its_new_place()
    {
        Assert.Equal(Sep("/w/b.cs"), Paths.Moved(Sep("/w/a.cs"), Sep("/w/a.cs"), Sep("/w/b.cs")));
        Assert.Equal(Sep("/w/new/x/a.cs"), Paths.Moved(Sep("/w/old/x/a.cs"), Sep("/w/old"), Sep("/w/new/")));
        Assert.Null(Paths.Moved(Sep("/w/older/a.cs"), Sep("/w/old"), Sep("/w/new")));
        Assert.Equal(Paths.IgnoreCase ? Sep("/w/new/a.cs") : null, Paths.Moved(Sep("/w/OLD/a.cs"), Sep("/w/old"), Sep("/w/new")));
    }

    [Fact]
    public void A_folder_is_saved_under_one_key_with_or_without_its_last_separator() =>
        Assert.Equal(Paths.Key("/work/project"), Paths.Key("/work/project" + Path.DirectorySeparatorChar));
}
