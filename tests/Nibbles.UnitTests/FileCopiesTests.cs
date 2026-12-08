using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class FileCopiesTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-copies-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData("a.txt", "a - copy.txt")]
    [InlineData(".gitignore", ".gitignore - copy")]
    [InlineData("Makefile", "Makefile - copy")]
    public void A_name_that_is_taken_is_not_written_over(string name, string free)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllText(path, "x");

        Assert.Equal(Path.Combine(folder, free), FileCopies.FreeName(folder, path));
    }

    [Fact]
    public void A_folder_is_copied_with_all_it_holds()
    {
        string from = Path.Combine(folder, "from");
        Directory.CreateDirectory(Path.Combine(from, "deeper"));
        File.WriteAllText(Path.Combine(from, "deeper", "a.txt"), "x");

        FileCopies.Copy(from, FileCopies.FreeName(folder, from));

        Assert.Equal("x", File.ReadAllText(Path.Combine(folder, "from - copy", "deeper", "a.txt")));
    }

    [Fact]
    public void A_folder_is_not_copied_into_itself()
    {
        string from = Directory.CreateDirectory(Path.Combine(folder, "from")).FullName;

        Assert.Throws<IOException>(() => FileCopies.Copy(from, Path.Combine(from, "again")));
    }
}
