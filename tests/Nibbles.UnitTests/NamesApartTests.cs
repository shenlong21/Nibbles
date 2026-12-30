using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class NamesApartTests
{
    private static string P(string path) => Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "w", path.Replace('/', Path.DirectorySeparatorChar));

    private static string Folder => P(string.Empty).TrimEnd(Path.DirectorySeparatorChar);

    [Fact]
    public void A_name_that_is_alone_needs_no_folder() =>
        Assert.Empty(NamesApart.Of([P("a/x.cs"), P("b/y.cs")], Folder));

    [Fact]
    public void Two_files_of_one_name_are_told_by_their_folder()
    {
        IReadOnlyDictionary<string, string> told = NamesApart.Of([P("src/x.cs"), P("tests/x.cs"), P("src/y.cs")], Folder);

        Assert.Equal("src", told[P("src/x.cs")]);
        Assert.Equal("tests", told[P("tests/x.cs")]);
        Assert.False(told.ContainsKey(P("src/y.cs")));
    }

    [Fact]
    public void The_shortest_end_that_differs_is_taken_and_a_file_in_the_folder_has_the_folders_name()
    {
        IReadOnlyDictionary<string, string> told = NamesApart.Of([P("a/lib/x.cs"), P("b/lib/x.cs"), P("x.cs")], Folder);

        Assert.Equal("a/lib", told[P("a/lib/x.cs")]);
        Assert.Equal("b/lib", told[P("b/lib/x.cs")]);
        Assert.Equal("w", told[P("x.cs")]);
    }

    [Fact]
    public void With_no_folder_files_are_told_by_the_ends_of_their_whole_paths()
    {
        string root = Path.GetPathRoot(Path.GetTempPath())!;
        IReadOnlyDictionary<string, string> told = NamesApart.Of([P("a/x.cs"), P("x.cs"), Path.Combine(root, "x.cs")], null);

        Assert.Equal("a", told[P("a/x.cs")]);
        Assert.Equal("w", told[P("x.cs")]);
        Assert.NotEmpty(told[Path.Combine(root, "x.cs")]);
    }

    [Fact]
    public void The_same_path_twice_is_one_file() =>
        Assert.Empty(NamesApart.Of([P("a/x.cs"), P("a/x.cs")], Folder));
}
