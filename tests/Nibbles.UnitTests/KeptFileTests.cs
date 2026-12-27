using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class KeptFileTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-kept-").FullName;

    private string File_ => Path.Combine(folder, "settings.json");

    private string Bad => File_ + ".bad";

    public void Dispose() => Directory.Delete(folder, true);

    private sealed record Kept(string Name);

    [Fact]
    public void A_file_that_is_not_there_is_missing_and_can_be_written()
    {
        KeptFile file = new(Path.Combine(folder, "none", "settings.json"));

        Assert.Null(file.Read<Kept>());
        Assert.Equal(KeptState.Missing, file.State);
        Assert.True(file.Write(new Kept("first")));
        Assert.Equal(new Kept("first"), file.Read<Kept>());
        Assert.Equal(KeptState.Read, file.State);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("")]
    public void A_damaged_file_is_set_aside_in_place_of_an_older_one(string content)
    {
        File.WriteAllText(Bad, "older");
        File.WriteAllText(File_, content);
        KeptFile file = new(File_);

        Assert.Null(file.Read<Kept>());

        Assert.Equal(KeptState.Damaged, file.State);
        Assert.Equal(Bad, file.SetAside);
        Assert.Equal(content, File.ReadAllText(Bad));
        Assert.False(File.Exists(File_));
        Assert.True(file.Write(new Kept("fresh")));
    }

    [Fact]
    public void A_damaged_file_that_cannot_be_moved_is_not_written()
    {
        // A folder where the file would be set aside: no system moves a file onto one.
        Directory.CreateDirectory(Bad);
        File.WriteAllText(File_, "not json");
        KeptFile file = new(File_);

        Assert.Null(file.Read<Kept>());

        Assert.Equal(KeptState.Damaged, file.State);
        Assert.Null(file.SetAside);
        Assert.False(file.Write(new Kept("over")));
        Assert.Equal("not json", File.ReadAllText(File_));
    }

    [Fact]
    public void A_file_another_program_holds_is_never_written_over()
    {
        File.WriteAllText(File_, """{"Name":"mine"}""");
        KeptFile file = new(File_);
        using (new FileStream(File_, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Null(file.Read<Kept>());
        }

        Assert.Equal(KeptState.Held, file.State);
        // Let go now, and still not written: what it holds was never read.
        Assert.False(file.Write(new Kept("over")));
        Assert.Equal("""{"Name":"mine"}""", File.ReadAllText(File_));
    }

    [Theory]
    [InlineData("""{"Name":"mine"}""", KeptState.Read)]
    [InlineData("not json", KeptState.Damaged)]
    public void A_file_only_read_is_left_exactly_as_it_is(string content, KeptState found)
    {
        File.WriteAllText(File_, content);
        KeptFile file = new(File_, readOnly: true);

        file.Read<Kept>();

        Assert.Equal(found, file.State);
        Assert.False(file.Write(new Kept("over")));
        Assert.Null(file.SetAside);
        Assert.Equal(content, File.ReadAllText(File_));
        Assert.False(File.Exists(Bad));
    }
}
