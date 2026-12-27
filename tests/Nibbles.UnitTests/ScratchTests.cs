using Nibbles.Core.Files;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ScratchTests : IDisposable
{
    private readonly string home = Directory.CreateTempSubdirectory("nibbles-scratch-").FullName;
    private readonly string? before = Environment.GetEnvironmentVariable(DataFolder.Variable);

    public ScratchTests() => Environment.SetEnvironmentVariable(DataFolder.Variable, home);

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(DataFolder.Variable, before);
        Directory.Delete(home, true);
    }

    [Fact]
    public void Create_never_empties_a_file_that_is_there()
    {
        string path = Scratch.Create(home, 1);
        File.WriteAllText(path, "MY NOTES");

        Assert.Equal(path, Scratch.Create(home, 1));
        Assert.Equal("MY NOTES", File.ReadAllText(path));
    }

    [Fact]
    public void The_next_untitled_file_passes_over_numbers_in_use_and_files_that_are_there()
    {
        File.WriteAllText(Scratch.Create(home, 1), "MY NOTES");

        (int number, string path) = Scratch.CreateNext(home, taken => taken == 2);

        Assert.Equal(3, number);
        Assert.Equal(string.Empty, File.ReadAllText(path));
        Assert.Equal([1, 3], Scratch.Existing(home).Select(file => file.Number));
        Assert.Equal(2, Scratch.CreateNext(home).Number);
    }

    [Fact]
    public void The_Welcome_window_has_a_place_of_its_own()
    {
        string path = Scratch.CreateNext(null).Path;

        Assert.Equal(Path.Combine(home, "untitled", "welcome"), Path.GetDirectoryName(path));
        Assert.Equal([(1, path)], Scratch.Existing(null));
        Assert.Empty(Scratch.Existing(home));
    }
}
