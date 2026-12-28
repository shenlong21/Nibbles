using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class FreshFolderTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-fresh-").FullName;

    private string Target => Path.Combine(folder, "server");

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static void Put(string at, string text)
    {
        Directory.CreateDirectory(at);
        File.WriteAllText(Path.Combine(at, "file"), text);
    }

    private string Read() => File.ReadAllText(Path.Combine(Target, "file"));

    [Fact]
    public async Task The_new_folder_takes_the_old_ones_place_only_when_taken()
    {
        Put(Target, "old");
        using (FreshFolder fresh = FreshFolder.For(Target))
        {
            Put(fresh.Path, "half");
        }
        Assert.Equal("old", Read());
        Assert.Equal([Target], Directory.GetFileSystemEntries(folder));

        using (FreshFolder fresh = FreshFolder.For(Target))
        {
            Put(fresh.Path, "new");
            await fresh.TakeAsync(CancellationToken.None);
        }
        Assert.Equal("new", Read());
        Assert.Equal([Target], Directory.GetFileSystemEntries(folder));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void What_a_killed_install_left_is_cleared_and_an_old_folder_moved_aside_comes_back(bool targetThere)
    {
        if (targetThere)
        {
            Put(Target, "kept");
        }
        Put(Target + ".old-1", targetThere ? "stale" : "kept");
        Put(Target + ".new-1", "half");

        using (FreshFolder.For(Target))
        {
        }

        Assert.Equal("kept", Read());
        Assert.Equal([Target], Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public void A_folder_being_filled_is_not_filled_twice()
    {
        using FreshFolder first = FreshFolder.For(Target);

        Assert.Throws<IOException>(() => FreshFolder.For(Target));

        Assert.True(Directory.Exists(first.Path), "The second cleared the first's folder away");
    }
}
