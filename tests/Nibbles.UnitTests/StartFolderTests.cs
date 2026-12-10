using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Which folder a start opens: the one given, the last one left while it is reopened, else the home folder.</summary>
public sealed class StartFolderTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("nibbles-start-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string Folder(string name) => Directory.CreateDirectory(Path.Combine(root, name)).FullName;

    [Fact]
    public void With_nothing_given_the_last_folder_opens_while_reopening_is_on()
    {
        string last = Folder("last");

        Assert.Equal(last, StartFolder.Choose(null, false, last, reopen: true, Folder("home")));
    }

    [Fact]
    public void With_reopening_off_the_home_folder_opens_instead_of_the_last()
    {
        string home = Folder("home");

        Assert.Equal(home, StartFolder.Choose(null, false, Folder("last"), reopen: false, home));
    }

    [Fact]
    public void Only_a_bare_start_that_does_not_reopen_leaves_the_saved_tabs()
    {
        Assert.False(StartFolder.RestoresTabs(null, reopen: false));
        Assert.True(StartFolder.RestoresTabs(null, reopen: true));
        Assert.True(StartFolder.RestoresTabs("a-folder", reopen: false));
    }

    [Fact]
    public void A_folder_given_wins_over_the_last_whether_reopening_is_on_or_off()
    {
        string given = Folder("given");

        Assert.Equal(given, StartFolder.Choose(given, false, Folder("last"), reopen: true, Folder("home")));
        Assert.Equal(given, StartFolder.Choose(given, false, Folder("last"), reopen: false, Folder("home")));
    }

    [Fact]
    public void A_file_given_opens_its_folder()
    {
        string folder = Folder("work");

        Assert.Equal(folder, StartFolder.Choose(Path.Combine(folder, "a.txt"), isFile: true, null, reopen: false, Folder("home")));
    }

    [Fact]
    public void A_last_folder_that_is_gone_gives_way_to_the_current_folder_or_the_home_folder()
    {
        string gone = Path.Combine(root, "gone");
        string home = Folder("home");

        Assert.Equal(Environment.CurrentDirectory, StartFolder.Choose(null, false, gone, reopen: true, home));
        Assert.Equal(home, StartFolder.Choose(gone, false, null, reopen: false, home));
    }
}
