using System.Diagnostics;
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

    [Fact]
    public void A_file_in_the_way_that_cannot_be_opened_is_named()
    {
        string file = Target + ".lock";
        File.WriteAllText(file, string.Empty);
        File.SetAttributes(file, FileAttributes.ReadOnly);
        try
        {
            Assert.Contains(file, Assert.Throws<IOException>(() => FreshFolder.For(Target)).Message);
        }
        finally
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
    }

    [Fact]
    public void A_folder_another_Nibbles_is_filling_is_left_to_it_until_it_has_ended()
    {
        string ready = Path.Combine(folder, "ready");
        using Process other = Process.Start(Fake.Start("fill", Target, ready))!;
        try
        {
            Fake.Until(() => File.Exists(ready), "the other to begin");

            Assert.Contains("already", Assert.Throws<IOException>(() => FreshFolder.For(Target)).Message);

            string filling = Assert.Single(Directory.GetDirectories(folder));
            Assert.Equal("half", File.ReadAllText(Path.Combine(filling, "file")));
        }
        finally
        {
            other.Kill();
            other.WaitForExit();
        }

        // Killed, it holds nothing any more, and what it left is cleared.
        using (FreshFolder fresh = FreshFolder.For(Target))
        {
            Assert.Equal([fresh.Path], Directory.GetDirectories(folder));
        }
    }
}
