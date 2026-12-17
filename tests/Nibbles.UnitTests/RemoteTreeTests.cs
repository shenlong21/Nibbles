using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Testing;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>A fake server with one logged-in session on it, for the tests of whole trees and transfers.</summary>
internal sealed class SessionRig : IDisposable
{
    private readonly ServerRig rig = new();
    private readonly RemoteSessions sessions;

    public SessionRig()
    {
        sessions = new RemoteSessions(rig.Server, _ => Task.FromResult<RemoteLogin?>(rig.Login()));
        Session = sessions.Acquire(ServerRig.Box);
        Session.Ready.GetAwaiter().GetResult();
    }

    public FakeServer Server => rig.Server;

    public RemoteSession Session { get; }

    public void Dispose()
    {
        sessions.Dispose();
        rig.Dispose();
    }
}

public sealed class RemoteTreeTests : IDisposable
{
    private readonly SessionRig rig = new();

    private FakeServer Server => rig.Server;

    public void Dispose() => rig.Dispose();

    private static ClashPolicy Always(ClashChoice choice, bool forRest, List<Clash>? asked = null) =>
        new(clash =>
        {
            asked?.Add(clash);
            return Task.FromResult(new ClashAnswer(choice, forRest));
        });

    private void Logs()
    {
        Server.AddFile("/home/user/logs/a.log", "a");
        Server.AddFile("/home/user/logs/b.log", "bb");
        Server.AddFile("/home/user/logs/old/c.log", "ccc");
        Server.AddFile("/home/user/other/keep1.txt", "k");
        Server.AddFile("/home/user/other/keep2.txt", "k");
        Server.AddLink("/home/user/logs/alias", "/home/user/other");
        Server.AddLink("/home/user/logs/c.link", "/home/user/logs/a.log");
    }

    [Fact]
    public async Task A_count_has_the_files_and_folders_under_a_folder_and_never_follows_a_link()
    {
        Logs();

        TreeCount count = await RemoteTree.CountAsync(rig.Session, "/home/user/logs");

        Assert.Equal(new TreeCount(Files: 5, Folders: 1), count);
        Assert.DoesNotContain("list /home/user/other", Server.Operations);
    }

    [Fact]
    public async Task A_delete_goes_from_the_deepest_up_and_unlinks_a_link_leaving_what_it_points_to()
    {
        Logs();
        List<int> told = [];

        int deleted = await RemoteTree.DeleteAsync(rig.Session, ["/home/user/logs"], new Inline(told.Add));

        Assert.Equal(7, deleted);
        Assert.False(Server.Exists("/home/user/logs"));
        Assert.True(Server.Exists("/home/user/other/keep1.txt"));
        Assert.True(Server.Exists("/home/user/other/keep2.txt"));
        IReadOnlyList<string> log = Server.Operations;
        Assert.Contains("delete /home/user/logs/alias", log);
        Assert.True(log.ToList().IndexOf("delete /home/user/logs/old/c.log") < log.ToList().IndexOf("rmdir /home/user/logs/old"));
        Assert.True(log.ToList().IndexOf("rmdir /home/user/logs/old") < log.ToList().IndexOf("rmdir /home/user/logs"));
        Assert.Equal("rmdir /home/user/logs", log[^1]);
        Assert.Equal(7, told[^1]);
    }

    [Fact]
    public async Task A_delete_with_no_one_listening_still_counts_what_it_deleted()
    {
        Logs();

        int deleted = await RemoteTree.DeleteAsync(rig.Session, ["/home/user/logs", "/home/user/other/keep1.txt"], null);

        Assert.Equal(8, deleted);
    }

    [Fact]
    public async Task A_delete_stopped_half_way_leaves_what_was_not_reached_and_says_how_many_went()
    {
        Logs();
        using CancellationTokenSource stop = new();
        int last = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RemoteTree.DeleteAsync(rig.Session, ["/home/user/logs"], new Inline(count =>
        {
            last = count;
            if (count == 2)
            {
                stop.Cancel();
            }
        }), stop.Token));

        Assert.Equal(2, last);
        Assert.True(Server.Exists("/home/user/logs"));
        Assert.Equal(4, Server.Names("/home/user/logs").Count + Server.Names("/home/user/logs/old").Count);
    }

    [Fact]
    public async Task A_refused_delete_says_the_servers_words_and_keeps_the_rest()
    {
        Logs();
        Server.Unwritable("/home/user/logs");

        RemoteFailure refused = await Assert.ThrowsAsync<RemoteFailure>(() => RemoteTree.DeleteAsync(rig.Session, ["/home/user/logs"], null));

        Assert.Equal(RemoteFailureKind.Denied, refused.Kind);
        Assert.True(Server.Exists("/home/user/logs/a.log"));
    }

    [Fact]
    public async Task Move_to_a_free_name_is_one_rename()
    {
        Server.AddFile("/home/user/a.txt", "one");
        Server.AddFolder("/home/user/dest");

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/a.txt", "/home/user/dest", Always(ClashChoice.Cancel, false));

        Assert.Equal(new MoveReport(1, 0, [], false), report with { Failed = [] });
        Assert.Equal("one", Server.Text("/home/user/dest/a.txt"));
        Assert.False(Server.Exists("/home/user/a.txt"));
        Assert.Equal(1, Server.Count("rename"));
    }

    [Fact]
    public async Task Move_of_a_folder_takes_what_it_holds()
    {
        Server.AddFile("/home/user/src/x/y.txt", "deep");
        Server.AddFolder("/home/user/dest");

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/src", "/home/user/dest", Always(ClashChoice.Cancel, false));

        Assert.Equal(1, report.Moved);
        Assert.Equal("deep", Server.Text("/home/user/dest/src/x/y.txt"));
    }

    [Fact]
    public async Task Move_onto_a_file_asks_and_Replace_swaps_in_one_step()
    {
        Server.AddFile("/home/user/a.txt", "new");
        Server.AddFile("/home/user/dest/a.txt", "old");
        List<Clash> asked = [];

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/a.txt", "/home/user/dest", Always(ClashChoice.Replace, false, asked));

        Assert.Equal(1, report.Moved);
        Assert.Equal("new", Server.Text("/home/user/dest/a.txt"));
        Assert.False(Server.Exists("/home/user/a.txt"));
        Assert.Single(asked);
        Assert.Equal("a.txt", asked[0].Name);
        Assert.Equal(3, asked[0].Existing.Size);
        Assert.Equal(1, Server.Count("swap"));
    }

    [Fact]
    public async Task Move_onto_a_file_answered_Skip_changes_nothing_and_Cancel_stops()
    {
        Server.AddFile("/home/user/a.txt", "new");
        Server.AddFile("/home/user/dest/a.txt", "old");

        MoveReport skipped = await RemoteTree.MoveAsync(rig.Session, "/home/user/a.txt", "/home/user/dest", Always(ClashChoice.Skip, false));
        MoveReport stopped = await RemoteTree.MoveAsync(rig.Session, "/home/user/a.txt", "/home/user/dest", Always(ClashChoice.Cancel, false));

        Assert.Equal(1, skipped.Skipped);
        Assert.True(stopped.Stopped);
        Assert.Equal("old", Server.Text("/home/user/dest/a.txt"));
        Assert.Equal("new", Server.Text("/home/user/a.txt"));
    }

    [Fact]
    public async Task Move_of_a_folder_onto_a_folder_merges_asks_for_each_clash_and_removes_the_emptied_source()
    {
        Server.AddFile("/home/user/src/same.txt", "new");
        Server.AddFile("/home/user/src/fresh.txt", "fresh");
        Server.AddFile("/home/user/src/more.txt", "new too");
        Server.AddFile("/home/user/dest/src/same.txt", "old");
        Server.AddFile("/home/user/dest/src/more.txt", "old too");
        List<Clash> asked = [];

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/src", "/home/user/dest", Always(ClashChoice.Replace, true, asked));

        Assert.Equal(3, report.Moved);
        Assert.Single(asked);
        Assert.Equal("new", Server.Text("/home/user/dest/src/same.txt"));
        Assert.Equal("new too", Server.Text("/home/user/dest/src/more.txt"));
        Assert.Equal("fresh", Server.Text("/home/user/dest/src/fresh.txt"));
        Assert.False(Server.Exists("/home/user/src"));
    }

    [Fact]
    public async Task A_merge_with_a_skipped_file_keeps_the_source_folder_that_still_holds_it()
    {
        Server.AddFile("/home/user/src/same.txt", "new");
        Server.AddFile("/home/user/dest/src/same.txt", "old");

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/src", "/home/user/dest", Always(ClashChoice.Skip, false));

        Assert.Equal(1, report.Skipped);
        Assert.True(Server.Exists("/home/user/src/same.txt"));
    }

    [Fact]
    public async Task A_folder_cannot_go_into_itself_or_into_what_it_holds()
    {
        Server.AddFile("/home/user/src/inner/f.txt", "x");

        MoveReport itself = await RemoteTree.MoveAsync(rig.Session, "/home/user/src", "/home/user/src", Always(ClashChoice.Cancel, false));
        MoveReport inside = await RemoteTree.MoveAsync(rig.Session, "/home/user/src", "/home/user/src/inner", Always(ClashChoice.Cancel, false));

        Assert.Single(itself.Failed);
        Assert.Contains("into itself", itself.Failed[0].Words, StringComparison.Ordinal);
        Assert.Single(inside.Failed);
        Assert.Equal(0, Server.Count("rename"));
        Assert.True(Server.Exists("/home/user/src/inner/f.txt"));
    }

    [Fact]
    public async Task A_file_and_a_folder_of_one_name_are_never_swapped()
    {
        Server.AddFile("/home/user/thing", "file");
        Server.AddFile("/home/user/dest/thing/inner.txt", "folder");

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/thing", "/home/user/dest", Always(ClashChoice.Replace, false));

        Assert.Single(report.Failed);
        Assert.Equal(0, Server.Count("swap"));
        Assert.Equal("folder", Server.Text("/home/user/dest/thing/inner.txt"));
    }

    [Fact]
    public async Task A_row_moved_to_the_folder_it_is_in_is_left_as_it_is()
    {
        Server.AddFile("/home/user/a.txt", "one");

        MoveReport report = await RemoteTree.MoveAsync(rig.Session, "/home/user/a.txt", "/home/user", Always(ClashChoice.Cancel, false));

        Assert.Equal(1, report.Skipped);
        Assert.Equal(0, Server.Count("rename"));
    }

    /// <summary>A progress that calls back where it is told, at once.</summary>
    private sealed class Inline(Action<int> report) : IProgress<int>
    {
        public void Report(int value) => report(value);
    }
}
