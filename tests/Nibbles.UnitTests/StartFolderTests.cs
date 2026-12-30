using Nibbles.Core.Files;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Which folder a start opens: the one given, the last one left while it is reopened, else none.</summary>
public sealed class StartFolderTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("nibbles-start-").FullName;

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string Folder(string name) => Directory.CreateDirectory(Path.Combine(root, name)).FullName;

    private static StartChoice Choose(string? given, string? lastFolder, bool reopen) =>
        StartFolder.Choose(given, lastFolder, reopen, path => new PathLook().AskAsync(path, TimeSpan.FromSeconds(30)).GetAwaiter().GetResult());

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_first_start_opens_no_folder_and_tells_nothing(bool reopen) =>
        Assert.Equal(new StartChoice(), Choose(null, null, reopen));

    [Fact]
    public void With_nothing_given_the_last_folder_opens_while_reopening_is_on()
    {
        string last = Folder("last");

        Assert.Equal(new StartChoice(last), Choose(null, last, reopen: true));
        Assert.Equal(new StartChoice(), Choose(null, last, reopen: false));
    }

    [Fact]
    public void A_folder_given_wins_over_the_last_whether_reopening_is_on_or_off()
    {
        string given = Folder("given");

        Assert.Equal(new StartChoice(given), Choose(given, Folder("last"), reopen: true));
        Assert.Equal(new StartChoice(given), Choose(given, Folder("last"), reopen: false));
    }

    [Fact]
    public void A_file_given_opens_its_folder_and_the_file()
    {
        string folder = Folder("work");
        string file = Path.Combine(folder, "a.txt");
        File.WriteAllText(file, "a");

        Assert.Equal(new StartChoice(folder, file), Choose(file, null, reopen: false));
    }

    [Fact]
    public void A_path_that_is_not_there_opens_no_folder_and_is_named()
    {
        string gone = Path.Combine(root, "gone");

        Assert.Equal(new StartChoice(NotOpened: gone), Choose(gone, Folder("last"), reopen: true));
        Assert.Equal(new StartChoice(NotOpened: gone), Choose(null, gone, reopen: true));
        // A last folder that nobody asks for is not told of.
        Assert.Equal(new StartChoice(), Choose(null, gone, reopen: false));
    }

    [Fact]
    public void A_last_folder_that_is_a_file_by_now_is_not_there()
    {
        string file = Path.Combine(root, "was-a-folder");
        File.WriteAllText(file, "a");

        Assert.Equal(new StartChoice(NotOpened: file), Choose(null, file, reopen: true));
    }

    [Fact]
    public void A_path_that_does_not_answer_opens_no_folder_and_says_so()
    {
        StartChoice none = new(NotOpened: "far", Found: PathFound.NoAnswer);

        Assert.Equal(none, StartFolder.Choose("far", null, true, _ => PathFound.NoAnswer));
        Assert.Equal(none, StartFolder.Choose(null, "far", true, _ => PathFound.NoAnswer));
    }

    [Fact]
    public void A_last_folder_that_is_home_is_forgotten_once_and_then_opens_as_any_other()
    {
        string home = Folder("home");
        Session session = new() { LastFolder = home };

        session.ForgetHomeOnce(home);
        Assert.Equal(new StartChoice(), Choose(null, session.LastFolder, reopen: true));

        // Opened again by the person's own choice.
        session.SetLastFolder(home);
        session.ForgetHomeOnce(home);
        Assert.Equal(new StartChoice(home), Choose(null, session.LastFolder, reopen: true));
    }
}
