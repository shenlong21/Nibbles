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

    [Fact]
    public void A_folder_is_saved_under_one_key_with_or_without_its_last_separator() =>
        Assert.Equal(Paths.Key("/work/project"), Paths.Key("/work/project" + Path.DirectorySeparatorChar));
}
