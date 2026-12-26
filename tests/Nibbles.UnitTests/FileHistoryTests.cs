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

    /// <summary>The list of the one file kept here.</summary>
    private string ListOnDisk => Assert.Single(Directory.GetFiles(Path.Combine(root, "kept"), "versions.json", SearchOption.AllDirectories));

    /// <summary>Everything the history has on the disk, by name, as it is.</summary>
    private Dictionary<string, string> OnDisk() => Directory.EnumerateFiles(Path.Combine(root, "kept"), "*", SearchOption.AllDirectories)
        .ToDictionary(name => name, name => Convert.ToHexString(File.ReadAllBytes(name)));

    private FileHistory WithTwoVersions()
    {
        FileHistory history = History();
        history.Keep(file, "a", VersionKind.Opened);
        Pass(120);
        history.Keep(file, "ab", VersionKind.Saved);
        Pass(120);
        return history;
    }

    /// <summary>Taken for an empty list, it would be written over with the newest version alone, and every other copy deleted.</summary>
    [Fact]
    public void A_list_another_program_holds_leaves_the_history_as_it_is()
    {
        FileHistory history = WithTwoVersions();
        Dictionary<string, string> before = OnDisk();
        int said = 0;
        history.Changed += _ => said++;

        // On Windows the holder lets the list be replaced, though not read: the one hold by which it could be written over.
        // Elsewhere .NET keeps a reader out only where nothing is shared.
        using (new FileStream(ListOnDisk, FileMode.Open, FileAccess.Read, OperatingSystem.IsWindows() ? FileShare.Delete : FileShare.None))
        {
            history.Keep(file, "abc", VersionKind.Saved);
        }

        Assert.Equal(before, OnDisk());
        Assert.Equal(0, said);
        // Once it can be read again, versions are kept as before.
        history.Keep(file, "abc", VersionKind.Saved);
        Assert.Equal([(VersionKind.Saved, "abc"), (VersionKind.Saved, "ab"), (VersionKind.Opened, "a")], Held(history));
    }

    [Fact]
    public void A_list_held_a_moment_is_waited_for_and_the_version_kept()
    {
        FileHistory history = WithTwoVersions();
        FileStream held = new(ListOnDisk, FileMode.Open, FileAccess.Read, FileShare.None);
        // A thread of its own, as one from the pool may come too late; and let go early in the half second a held file is given.
        using ManualResetEventSlim never = new();
        Thread released = new(() =>
        {
            never.Wait(20);
            held.Dispose();
        });
        released.Start();

        history.Keep(file, "abc", VersionKind.Saved);

        released.Join();
        Assert.Equal([(VersionKind.Saved, "abc"), (VersionKind.Saved, "ab"), (VersionKind.Opened, "a")], Held(history));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"File\":\"a.sh\",\"Versi")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"File\":\"a.sh\",\"Versions\":[]}")]
    [InlineData("{\"File\":\"a.sh\",\"Versions\":[null]}")]
    [InlineData("{\"File\":\"a.sh\",\"Versions\":[{}]}")]
    [InlineData("{\"File\":\"a.sh\",\"Versions\":[null,{\"Time\":\"2026-01-10T12:00:00+00:00\",\"Kind\":0,\"Hash\":\"ab\"}]}")]
    public void A_damaged_list_leaves_the_history_as_it_is(string damaged)
    {
        FileHistory history = WithTwoVersions();
        File.WriteAllText(ListOnDisk, damaged);
        Dictionary<string, string> before = OnDisk();

        history.Keep(file, "abc", VersionKind.Saved);

        Assert.Equal(before, OnDisk());
        Assert.Empty(history.Of(file));
    }

    /// <summary>Another window swapping its list in leaves the name empty for an instant on Windows: copies with no list are not
    /// a file never seen.</summary>
    [Fact]
    public void Copies_whose_list_is_away_are_left_as_they_are()
    {
        FileHistory history = WithTwoVersions();
        File.Delete(ListOnDisk);
        Dictionary<string, string> before = OnDisk();

        history.Keep(file, "abc", VersionKind.Saved);

        Assert.Equal(2, before.Count);
        Assert.Equal(before, OnDisk());
    }

    [Fact]
    public void A_list_away_for_a_moment_is_waited_for_and_the_version_kept()
    {
        FileHistory history = WithTwoVersions();
        string list = ListOnDisk;
        File.Move(list, list + ".away");
        using ManualResetEventSlim never = new();
        Thread back = new(() =>
        {
            never.Wait(20);
            File.Move(list + ".away", list, overwrite: true);
        });
        back.Start();

        history.Keep(file, "abc", VersionKind.Saved);

        back.Join();
        Assert.Equal([(VersionKind.Saved, "abc"), (VersionKind.Saved, "ab"), (VersionKind.Opened, "a")], Held(history));
    }

    [Fact]
    public void Forgetting_old_files_leaves_one_whose_list_has_only_just_gone()
    {
        FileHistory history = WithTwoVersions();
        string list = ListOnDisk;
        string folder = Path.GetDirectoryName(list)!;
        File.Delete(list);
        Directory.SetLastWriteTimeUtc(folder, now.UtcDateTime);

        history.Prune();
        Assert.Equal(2, OnDisk().Count);

        Pass(120);
        history.Prune();
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void Forgetting_an_old_file_takes_all_of_it_or_nothing()
    {
        FileHistory history = WithTwoVersions();
        File.SetLastWriteTimeUtc(ListOnDisk, now.UtcDateTime.AddDays(-FileHistory.Days - 1));
        Dictionary<string, string> before = OnDisk();
        if (OperatingSystem.IsWindows())
        {
            // Only Windows refuses to delete a file that is held.
            using (new FileStream(ListOnDisk, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                history.Prune();
            }
            Assert.Equal(before, OnDisk());
        }

        history.Prune();
        Assert.Empty(OnDisk());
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
