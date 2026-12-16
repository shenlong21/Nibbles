using Nibbles.Core.History;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class FileHistoryTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "nibbles-history-" + Path.GetRandomFileName());
    private readonly string file;
    private DateTimeOffset now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    public FileHistoryTests() => file = Path.Combine(root, "a.sh");

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private FileHistory History() => new(Path.Combine(root, "kept"), () => now);

    private IEnumerable<(VersionKind, string?)> Held(FileHistory history) =>
        history.Of(file).Select(version => (version.Kind, history.Read(file, version)));

    private void Pass(double seconds) => now = now.AddSeconds(seconds);

    [Fact]
    public void Kept_copies_are_their_owners_alone()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        History().Keep(file, "a secret", VersionKind.Opened);

        string kept = Path.Combine(root, "kept");
        UnixFileMode owner = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        foreach (string copy in Directory.EnumerateFiles(kept, "*", SearchOption.AllDirectories))
        {
            Assert.True(owner == File.GetUnixFileMode(copy), $"{copy} is {File.GetUnixFileMode(copy)}: another user could read a copy of the file");
        }
        foreach (string inside in Directory.EnumerateDirectories(kept, "*", SearchOption.AllDirectories))
        {
            Assert.Equal(owner | UnixFileMode.UserExecute, File.GetUnixFileMode(inside));
        }
    }

    [Fact]
    public void Saves_close_together_are_one_version_and_what_was_there_before_them_stays()
    {
        FileHistory history = History();
        history.Keep(file, "a", VersionKind.Opened);
        Pass(5);
        history.Keep(file, "ab", VersionKind.Saved);
        Pass(30);
        history.Keep(file, "abc", VersionKind.Saved);
        Pass(45);
        history.Keep(file, "abcd", VersionKind.Saved);

        Assert.Equal([(VersionKind.Saved, "abcd"), (VersionKind.Saved, "abc"), (VersionKind.Opened, "a")], Held(History()));
    }

    [Fact]
    public void A_file_opened_unchanged_adds_nothing_and_changed_says_it_was_changed_outside()
    {
        FileHistory history = History();
        history.Keep(file, "a", VersionKind.Opened);
        history.Keep(file, "a", VersionKind.Opened);
        history.Keep(file, "b", VersionKind.Opened);

        Assert.Equal([(VersionKind.ChangedOutside, "b"), (VersionKind.Opened, "a")], Held(history));
    }

    [Fact]
    public void Old_versions_go_and_the_newest_stays()
    {
        FileHistory history = History();
        history.Keep(file, "a", VersionKind.Opened);
        Pass(TimeSpan.FromDays(FileHistory.Days + 1).TotalSeconds);
        history.Keep(file, "b", VersionKind.Saved);

        Assert.Equal([(VersionKind.Saved, "b")], Held(history));
        Assert.Single(Directory.EnumerateFiles(root, "*.gz", SearchOption.AllDirectories));
    }

    [Fact]
    public void No_more_than_the_most_are_kept()
    {
        FileHistory history = History();
        for (int i = 0; i < FileHistory.Most + 5; i++)
        {
            Pass(120);
            history.Keep(file, i.ToString(System.Globalization.CultureInfo.InvariantCulture), VersionKind.Saved);
        }

        Assert.Equal(FileHistory.Most, history.Of(file).Count);
    }
}
