using Xunit;
using Nibbles.Core.Files;
using Nibbles.Core.State;
using Nibbles.Core.Text;
using Nibbles.Core.Theming;

namespace Nibbles.UnitTests;

public sealed class SessionTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-session-").FullName;

    /// <summary>A path from the file system's root, as this system writes one.</summary>
    private static string Rooted(params string[] parts) => Path.Combine([Path.GetPathRoot(Path.GetTempPath())!, .. parts]);

    private string File_ => Path.Combine(folder, "state", "session.json");

    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void WhatWasOpenComesBack()
    {
        string one = Rooted("work", "one"), file = Path.Combine(one, "a.md");
        Session session = new() { Layout = new WindowLayout(Width: 900, Maximized: true) };
        session.Remember(one, new FolderState([new OpenTab(file, 12, true)], file));
        // What a folder is left with does not make it the last one.
        Assert.Null(session.LastFolder);
        session.SetLastFolder(one);
        session.Save(File_);

        Session back = Session.Load(File_);

        Assert.Equal(one, back.LastFolder);
        Assert.Equal(session.Layout, back.Layout);
        // The same folder with a separator at its end, and in other letters where the file system ignores case.
        Assert.Equal(new OpenTab(file, 12, true), Assert.Single(back.For(one + Path.DirectorySeparatorChar)!.Tabs));
        Assert.Equal(Paths.IgnoreCase, back.For(one.ToUpperInvariant()) is not null);
    }

    [Fact]
    public void The_commands_last_run_are_kept_the_newest_first_each_once_and_only_a_few()
    {
        Session session = new();
        foreach (string name in new[] { "a", "b", "c", "d", "e", "f", "c" })
        {
            session.Ran(name);
        }
        session.Save(File_);

        Assert.Equal(["c", "f", "e", "d", "b"], Session.Load(File_).Commands);
    }

    [Fact]
    public void WhereTheWindowsWereMovedIsKeptByNameAndComesBack()
    {
        Session session = new()
        {
            Layout = new WindowLayout(Moved: new Dictionary<string, ToolSpot> { ["explorer"] = ToolSpot.BottomRight, ["later"] = ToolSpot.LeftBottom }),
        };
        session.Save(File_);

        Assert.Contains("\"explorer\":\"BottomRight\"", File.ReadAllText(File_));
        Dictionary<string, ToolSpot> back = new(Session.Load(File_).Layout.Moved!);
        Assert.Equal(ToolSpot.BottomRight, back["explorer"]);
        Assert.Equal(ToolSpot.LeftBottom, back["later"]);
    }

    [Fact]
    public void ASessionKeptBeforeMovesWereKeptHasNone()
    {
        string old = Path.Combine(folder, "old.json");
        File.WriteAllText(old, "{\"Layout\":{\"Width\":900,\"SideShown\":true}}");

        Assert.Null(Session.Load(old).Layout.Moved);
    }

    [Fact]
    public void BookmarksComeBackWithTheFolderAndAnOlderSessionHasNone()
    {
        string one = Rooted("work", "one"), file = Path.Combine(one, "a.md");
        Session session = new();
        session.Remember(one, new FolderState([], null, [new KeptBookmark(file, 4), new KeptBookmark(file, 9, 3)]));
        session.Remember(Rooted("work", "two"), new FolderState([], null));
        session.Save(File_);

        Session back = Session.Load(File_);

        Assert.Equal([new KeptBookmark(file, 4), new KeptBookmark(file, 9, 3)], back.For(one)!.Bookmarks);
        Assert.Null(back.For(Rooted("work", "two"))!.Bookmarks);

        string old = Path.Combine(folder, "old.json");
        File.WriteAllText(old, "{\"Folders\":{\"K\":{\"Tabs\":[],\"Active\":null}}}");
        Assert.Null(Session.Load(old).Folders["K"].Bookmarks);
    }

    [Fact]
    public void RecentFilesComeBackWithTheFolderAndAnOlderSessionHasNone()
    {
        string one = Rooted("work", "one"), a = Path.Combine(one, "a.md"), b = Path.Combine(one, "b.md");
        Session session = new();
        session.Remember(one, new FolderState([], null, null, [a, b]));
        session.Remember(Rooted("work", "two"), new FolderState([], null));
        session.Save(File_);

        Session back = Session.Load(File_);

        Assert.Equal([a, b], back.For(one)!.Recent);
        Assert.Null(back.For(Rooted("work", "two"))!.Recent);

        string old = Path.Combine(folder, "old-recent.json");
        File.WriteAllText(old, "{\"Folders\":{\"K\":{\"Tabs\":[],\"Active\":null,\"Bookmarks\":[]}}}");
        Assert.Null(Session.Load(old).Folders["K"].Recent);
    }

    [Fact]
    public void OnlyTheMostRecentFoldersAreKept()
    {
        Session session = new();
        for (int i = 0; i < 40; i++)
        {
            session.Remember(Rooted("p", $"{i}"), new FolderState([], null));
        }
        session.Remember(Rooted("p", "10"), new FolderState([], null));
        session.Remember(Rooted("p", "new"), new FolderState([], null));

        Assert.Equal(30, session.Folders.Count);
        Assert.NotNull(session.For(Rooted("p", "10")));
        Assert.Null(session.For(Rooted("p", "11")));
    }

    [Fact]
    public void RecentFoldersAreNewestFirstWithoutRepeats()
    {
        Session session = new();
        string a = Rooted("a"), b = Rooted("b"), c = Rooted("c");
        // "a" again, with a separator at its end and in capitals: a repeat only where case is ignored.
        string again = a.ToUpperInvariant() + Path.DirectorySeparatorChar;
        foreach (string folder in new[] { a, b, c, again })
        {
            session.SetLastFolder(folder);
        }

        Assert.Equal(Paths.IgnoreCase ? [again, c, b] : [again, c, b, a], session.Recent);
    }

    /// <summary>A virus scanner or an indexer holds a file just written for a moment: a start then must not begin with nothing,
    /// which the next save would put over all that was kept.</summary>
    [Fact]
    public void ASessionHeldAMomentByAnotherProgramIsWaitedFor()
    {
        Session session = new() { LastFolder = Rooted("work") };
        session.Save(File_);
        FileStream held = new(File_, FileMode.Open, FileAccess.Read, FileShare.None);
        // A thread of its own, as one from the pool may come too late; and let go early in the half second a held file is given.
        using ManualResetEventSlim never = new();
        Thread released = new(() =>
        {
            never.Wait(20);
            held.Dispose();
        });
        released.Start();

        string? back = Session.Load(File_).LastFolder;

        released.Join();
        Assert.Equal(session.LastFolder, back);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"Folders\": null, \"Layout\": null}")]
    public void ADamagedSessionStartsAfresh(string content)
    {
        string path = Path.Combine(folder, "session.json");
        File.WriteAllText(path, content);

        Session session = Session.Load(path);

        Assert.Empty(session.Folders);
        Assert.NotNull(session.Layout);
    }

    [Fact]
    public void A_damaged_session_is_set_aside_before_anything_is_kept_in_its_place()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File_)!);
        File.WriteAllText(File_, "not json");

        Session session = Session.Load(File_);
        session.Save(File_);

        Assert.Equal(KeptState.Damaged, session.Kept!.State);
        Assert.Equal("not json", File.ReadAllText(File_ + ".bad"));
        Assert.Equal(KeptState.Read, Session.Load(File_).Kept!.State);
    }

    [Fact]
    public void A_session_that_was_held_is_not_written_over()
    {
        Session kept = new() { LastFolder = Rooted("work") };
        kept.Save(File_);
        string before = File.ReadAllText(File_);
        Session session;
        using (new FileStream(File_, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            session = Session.Load(File_);
        }

        session.Remember(Rooted("other"), new FolderState([], null));
        session.Save(File_);

        Assert.Equal(before, File.ReadAllText(File_));
    }

    [Fact]
    public void A_window_with_no_folder_keeps_nothing_of_a_folders()
    {
        Session session = new();
        string work = Rooted("work");
        session.SetLastFolder(work);

        session.Remember(null, new FolderState([new OpenTab(Path.Combine(work, "a.md"), 0)], null));
        session.SetLastFolder(null);

        Assert.Null(session.For(null));
        Assert.Empty(session.Folders);
        Assert.Equal(work, session.LastFolder);
        Assert.Equal([work], session.Recent);
    }

    [Fact]
    public void A_last_folder_that_is_home_is_forgotten_once()
    {
        string home = Rooted("home", "me");
        // As kept by a version that knew no window with no folder.
        Session old = new() { LastFolder = home };
        old.SetLastFolder(home);
        old.Remember(home, new FolderState([], null));
        old.Save(File_);
        File.WriteAllText(File_, File.ReadAllText(File_).Replace(",\"HomeForgotten\":false", string.Empty, StringComparison.Ordinal));
        Assert.DoesNotContain("HomeForgotten", File.ReadAllText(File_));
        Session session = Session.Load(File_);

        session.ForgetHomeOnce(home + Path.DirectorySeparatorChar);

        Assert.Null(session.LastFolder);
        Assert.Equal([home], session.Recent);
        Assert.NotNull(session.For(home));

        // Opened again by the person, it stays.
        session.SetLastFolder(home);
        session.Save(File_);
        Session back = Session.Load(File_);
        back.ForgetHomeOnce(home);
        Assert.Equal(home, back.LastFolder);
    }

    [Fact]
    public void A_last_folder_that_is_not_home_is_kept()
    {
        Session session = new() { LastFolder = Rooted("home", "me", "work") };

        session.ForgetHomeOnce(Rooted("home", "me"));

        Assert.Equal(Rooted("home", "me", "work"), session.LastFolder);
    }

    [Fact]
    public void The_last_folder_is_set_apart_from_what_a_folder_is_left_with()
    {
        Session session = new();
        string a = Rooted("a"), b = Rooted("b");
        session.SetLastFolder(a);
        session.SetLastFolder(b);
        session.SetLastFolder(a);
        session.Remember(a, new FolderState([], null));
        session.Remember(b, new FolderState([], null));

        Assert.Equal(a, session.LastFolder);
        Assert.Equal([a, b], session.Recent);
        Assert.Equal(2, session.Folders.Count);
    }
}
