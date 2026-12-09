using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SavePlaceTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-save-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void A_bare_name_is_made_in_the_folder()
    {
        SavePlace place = SavePlace.Of(folder, "notes.md", "Untitled-1.txt");
        Assert.Equal(Path.Combine(folder, "notes.md"), place.Path);
        Assert.False(place.Replaces);
    }

    [Fact]
    public void The_folder_alone_keeps_the_suggested_name()
    {
        Assert.Equal(Path.Combine(folder, "Untitled-1.txt"), SavePlace.Of(folder, folder + Path.DirectorySeparatorChar, "Untitled-1.txt").Path);
        Assert.Equal(Path.Combine(folder, "Untitled-1.txt"), SavePlace.Of(folder, folder, "Untitled-1.txt").Path);
    }

    [Fact]
    public void A_path_from_the_folder_or_a_whole_one_is_read_and_a_folder_not_yet_there_is_said()
    {
        SavePlace inside = SavePlace.Of(folder, Path.Combine("sub", "a.sh"), "x.txt");
        Assert.Equal(Path.Combine(folder, "sub", "a.sh"), inside.Path);
        Assert.Contains("folder is made", inside.Note);

        string whole = Path.Combine(folder, "b.sh");
        Assert.Equal(whole, SavePlace.Of("elsewhere", whole, "x.txt").Path);
    }

    [Fact]
    public void A_file_that_is_there_is_said_to_be_replaced()
    {
        File.WriteAllText(Path.Combine(folder, "a.txt"), "old");
        SavePlace place = SavePlace.Of(folder, "a.txt", "x.txt");
        Assert.True(place.Replaces);
        Assert.Contains("there already", place.Note);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad\0name")]
    public void Nothing_or_a_name_that_cannot_be_one_gives_no_path(string typed) =>
        Assert.Null(SavePlace.Of(folder, typed, "x.txt").Path);

    /// <summary>What a name may hold is the system's to say: Windows refuses a bar, Linux and macOS take it.</summary>
    [Fact]
    public void A_bar_is_refused_only_where_the_system_refuses_it()
    {
        string? path = SavePlace.Of(folder, "bad|name", "x.txt").Path;
        if (OperatingSystem.IsWindows())
        {
            Assert.Null(path);
        }
        else
        {
            Assert.Equal(Path.Combine(folder, "bad|name"), path);
        }
    }
}
