using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Testing;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class TransferTests : IDisposable
{
    private const string Dest = "/home/user/www";

    private readonly SessionRig rig = new();
    private readonly string work = Directory.CreateTempSubdirectory("nibbles-transfer-").FullName;
    private readonly LocalSide local = new();
    private readonly RemoteSide remote;

    public TransferTests()
    {
        remote = new RemoteSide(rig.Session);
        Server.AddFolder(Dest);
    }

    private FakeServer Server => rig.Server;

    public void Dispose()
    {
        rig.Dispose();
        Directory.Delete(work, recursive: true);
    }

    private static ClashPolicy Answer(ClashChoice choice, bool forRest = false, List<Clash>? asked = null) =>
        new(clash =>
        {
            asked?.Add(clash);
            return Task.FromResult(new ClashAnswer(choice, forRest));
        });

    private string Make(string name, string text)
    {
        string path = Path.Combine(work, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    private Task<TransferReport> UpAsync(string[] sources, ClashPolicy? ask = null, IProgress<TransferProgress>? progress = null, CancellationToken cancel = default) =>
        Transfer.RunAsync(local, remote, sources, Dest, ask ?? Answer(ClashChoice.Cancel), progress, cancel);

    private Task<TransferReport> DownAsync(string[] sources, string folder, ClashPolicy? ask = null, CancellationToken cancel = default) =>
        Transfer.RunAsync(remote, local, sources, folder, ask ?? Answer(ClashChoice.Cancel), null, cancel);

    private IEnumerable<string> LeftOnServer() =>
        Server.Operations.Where(line => line.StartsWith("create ", StringComparison.Ordinal)).Select(line => line[7..])
            .Where(path => Server.Exists(path) && path.Contains(".nibbles-", StringComparison.Ordinal));

    [Fact]
    public async Task Files_and_a_folder_go_up_whole_with_files_and_bytes_counted_and_nothing_left_beside()
    {
        string one = Make("one.txt", "first");
        string deep = Make("tree/sub/deep.txt", "deeper");
        Make("tree/top.txt", "top");
        List<TransferProgress> told = [];

        TransferReport report = await UpAsync([one, Path.Combine(work, "tree")], progress: new Inline<TransferProgress>(told.Add));

        Assert.Equal(3, report.Copied);
        Assert.Equal(0, report.Skipped);
        Assert.Empty(report.Failed);
        Assert.False(report.Stopped);
        Assert.Equal("first", Server.Text(Dest + "/one.txt"));
        Assert.Equal("deeper", Server.Text(Dest + "/tree/sub/deep.txt"));
        Assert.Equal("top", Server.Text(Dest + "/tree/top.txt"));
        Assert.Equal(["one.txt", "tree"], Server.Names(Dest));
        Assert.Empty(LeftOnServer());
        TransferProgress last = told[^1];
        Assert.Equal(new TransferProgress(3, 3, 14, 14, last.Current), last);
        Assert.Equal(14, report.Bytes);
        Assert.True(File.Exists(deep));
    }

    [Fact]
    public async Task Files_come_down_whole_through_the_atomic_writer()
    {
        Server.AddFile("/home/user/src/a.txt", "alpha");
        Server.AddFile("/home/user/src/inner/b.txt", new string('b', 600_000));
        string target = Path.Combine(work, "got");
        Directory.CreateDirectory(target);

        TransferReport report = await DownAsync(["/home/user/src"], target);

        Assert.Equal(2, report.Copied);
        Assert.Equal("alpha", File.ReadAllText(Path.Combine(target, "src", "a.txt")));
        Assert.Equal(600_000, new FileInfo(Path.Combine(target, "src", "inner", "b.txt")).Length);
        Assert.Empty(Directory.EnumerateFiles(target, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task A_big_file_goes_in_pieces_one_round_trip_each()
    {
        string path = Path.Combine(work, "big.bin");
        File.WriteAllBytes(path, new byte[RemoteLimits.TransferPiece * 2 + 5]);

        await UpAsync([path]);

        Assert.Equal(3, Server.Writes);
        Assert.Equal(RemoteLimits.TransferPiece * 2 + 5, Server.Bytes(Dest + "/big.bin").Length);
    }

    [Fact]
    public async Task A_clash_asks_and_Replace_swaps_in_keeping_the_files_mode_and_a_new_inode()
    {
        Server.AddFile(Dest + "/conf.txt", "old", mode: 0x1A0);
        long inode = Server.Inode(Dest + "/conf.txt");
        string source = Make("conf.txt", "new text");
        List<Clash> asked = [];

        TransferReport report = await UpAsync([source], Answer(ClashChoice.Replace, asked: asked));

        Assert.Equal(1, report.Copied);
        Assert.Equal("new text", Server.Text(Dest + "/conf.txt"));
        Assert.Equal(0x1A0, Server.ModeOf(Dest + "/conf.txt"));
        Assert.NotEqual(inode, Server.Inode(Dest + "/conf.txt"));
        Clash clash = Assert.Single(asked);
        Assert.Equal("conf.txt", clash.Name);
        Assert.Equal(Dest, clash.Folder);
        Assert.Equal(3, clash.Existing.Size);
        Assert.Equal(8, clash.Incoming.Size);
        Assert.Empty(LeftOnServer());
    }

    [Fact]
    public async Task Skip_leaves_the_file_and_says_so_and_Cancel_stops_the_rest()
    {
        Server.AddFile(Dest + "/a.txt", "old a");
        Server.AddFile(Dest + "/b.txt", "old b");
        string a = Make("a.txt", "new a");
        string b = Make("b.txt", "new b");
        string c = Make("c.txt", "new c");

        TransferReport skipped = await UpAsync([a, c], Answer(ClashChoice.Skip));
        TransferReport cancelled = await UpAsync([a, b], Answer(ClashChoice.Cancel));

        Assert.Equal(1, skipped.Copied);
        Assert.Equal(1, skipped.Skipped);
        Assert.Contains("a.txt", skipped.Skips[0].Words, StringComparison.Ordinal);
        Assert.Equal("old a", Server.Text(Dest + "/a.txt"));
        Assert.True(cancelled.Stopped);
        Assert.Equal(0, cancelled.Copied);
        Assert.Equal("old b", Server.Text(Dest + "/b.txt"));
    }

    [Fact]
    public async Task An_answer_for_the_rest_is_asked_once_and_used_for_every_clash_after()
    {
        string[] sources = [Make("a.txt", "A2"), Make("b.txt", "B2"), Make("c.txt", "C2")];
        foreach (string name in new[] { "a", "b", "c" })
        {
            Server.AddFile($"{Dest}/{name}.txt", "old");
        }
        List<Clash> asked = [];

        TransferReport report = await UpAsync(sources, Answer(ClashChoice.Replace, forRest: true, asked));

        Assert.Single(asked);
        Assert.Equal(3, report.Copied);
        Assert.Equal("C2", Server.Text(Dest + "/c.txt"));
    }

    [Fact]
    public async Task A_folder_that_is_there_is_merged_into_and_each_file_in_it_asked_about()
    {
        Server.AddFile(Dest + "/tree/same.txt", "old");
        Server.AddFile(Dest + "/tree/theirs.txt", "theirs");
        Make("tree/same.txt", "mine");
        Make("tree/fresh.txt", "fresh");
        List<Clash> asked = [];

        TransferReport report = await UpAsync([Path.Combine(work, "tree")], Answer(ClashChoice.Skip, asked: asked));

        Assert.Equal(1, report.Copied);
        Assert.Equal(["same.txt"], asked.Select(clash => clash.Name));
        Assert.Equal("old", Server.Text(Dest + "/tree/same.txt"));
        Assert.Equal("fresh", Server.Text(Dest + "/tree/fresh.txt"));
        Assert.Equal("theirs", Server.Text(Dest + "/tree/theirs.txt"));
    }

    [Fact]
    public async Task A_file_meeting_a_folder_and_a_folder_meeting_a_file_fail_with_words_and_replace_nothing()
    {
        Server.AddFile(Dest + "/thing/inner.txt", "folder");
        Server.AddFile(Dest + "/flat", "file");
        string file = Make("thing", "a file");
        Make("flat/x.txt", "x");

        TransferReport report = await UpAsync([file, Path.Combine(work, "flat")], Answer(ClashChoice.Replace));

        Assert.Equal(0, report.Copied);
        Assert.Equal(2, report.Failed.Count);
        Assert.Contains("folder", report.Failed[0].Words, StringComparison.Ordinal);
        Assert.Equal("folder", Server.Text(Dest + "/thing/inner.txt"));
        Assert.Equal("file", Server.Text(Dest + "/flat"));
        Assert.Equal(0, Server.Count("swap"));
    }

    [Fact]
    public async Task A_replace_that_cannot_keep_the_file_as_it_was_fails_saying_why_and_never_writes_in_place()
    {
        Server.AddFile(Dest + "/owned.txt", "root's", uid: 0, gid: 0);
        Server.AddFile(Dest + "/target.txt", "real");
        Server.AddLink(Dest + "/alias.txt", Dest + "/target.txt");
        string[] sources = [Make("owned.txt", "mine"), Make("alias.txt", "through")];

        TransferReport report = await UpAsync(sources, Answer(ClashChoice.Replace, forRest: true));

        Assert.Equal(0, report.Copied);
        Assert.Equal(2, report.Failed.Count);
        Assert.Contains("owned by", report.Failed[0].Words, StringComparison.Ordinal);
        Assert.Contains("not replaced", report.Failed[0].Words, StringComparison.Ordinal);
        Assert.Contains("is a link", report.Failed[1].Words, StringComparison.Ordinal);
        Assert.Equal("root's", Server.Text(Dest + "/owned.txt"));
        Assert.Equal("real", Server.Text(Dest + "/target.txt"));
        Assert.DoesNotContain(Server.Operations, line => line.StartsWith("open-nontruncating", StringComparison.Ordinal));
        Assert.Empty(LeftOnServer());
    }

    [Fact]
    public async Task A_server_without_a_one_step_swap_does_not_replace_either()
    {
        Server.NoPosixRename = true;
        Server.AddFile(Dest + "/a.txt", "old");

        TransferReport report = await UpAsync([Make("a.txt", "new")], Answer(ClashChoice.Replace));

        Assert.Single(report.Failed);
        Assert.Equal("old", Server.Text(Dest + "/a.txt"));
    }

    [Fact]
    public async Task A_file_up_to_the_read_back_limit_is_read_back_and_a_wrong_copy_fails_leaving_nothing()
    {
        string source = Make("a.txt", "right");
        Server.ReadBackDiffers(path => path.Contains(".nibbles-", StringComparison.Ordinal));

        TransferReport report = await UpAsync([source]);

        Assert.Equal(0, report.Copied);
        Assert.Single(report.Failed);
        Assert.Contains("does not hold", report.Failed[0].Words, StringComparison.Ordinal);
        Assert.False(Server.Exists(Dest + "/a.txt"));
        Assert.Empty(LeftOnServer());
    }

    [Fact]
    public async Task A_file_above_the_limit_has_its_size_checked_and_is_not_read_back()
    {
        string source = Path.Combine(work, "huge.bin");
        File.WriteAllBytes(source, new byte[RemoteLimits.LargestFile + 1]);
        Server.ReadBackDiffers(path => path.Contains(".nibbles-", StringComparison.Ordinal));

        TransferReport report = await UpAsync([source]);

        Assert.Equal(1, report.Copied);
        Assert.Equal(RemoteLimits.LargestFile + 1, Server.Bytes(Dest + "/huge.bin").Length);
        Assert.DoesNotContain(Server.Operations, line => line.StartsWith("open-read", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_link_to_a_file_copies_what_it_points_to_and_a_link_to_a_folder_is_skipped_and_said()
    {
        Server.AddFile("/home/user/src/real.txt", "the target");
        Server.AddFolder("/home/user/elsewhere");
        Server.AddFile("/home/user/elsewhere/huge.txt", "never walked");
        Server.AddLink("/home/user/src/file.link", "/home/user/src/real.txt");
        Server.AddLink("/home/user/src/dir.link", "/home/user/elsewhere");
        Server.AddLink("/home/user/src/dead.link", "/home/user/nothing");
        string target = Path.Combine(work, "got");
        Directory.CreateDirectory(target);

        TransferReport report = await DownAsync(["/home/user/src"], target);

        Assert.Equal(2, report.Copied);
        Assert.Equal("the target", File.ReadAllText(Path.Combine(target, "src", "file.link")));
        Assert.False(Directory.Exists(Path.Combine(target, "src", "dir.link")));
        Assert.Equal(2, report.Skipped);
        Assert.Contains(report.Skips, skip => skip.Words.Contains("dir.link", StringComparison.Ordinal) && skip.Words.Contains("link to a folder", StringComparison.Ordinal));
        Assert.DoesNotContain("list /home/user/elsewhere", Server.Operations);
    }

    [Fact]
    public async Task A_stopped_upload_leaves_no_half_file_and_no_file_beside()
    {
        string source = Path.Combine(work, "big.bin");
        File.WriteAllBytes(source, new byte[RemoteLimits.TransferPiece * 3]);
        Server.HoldPiece();
        using CancellationTokenSource stop = new();

        Task<TransferReport> running = UpAsync([source], cancel: stop.Token);
        Assert.True(SpinWait.SpinUntil(() => Server.PieceWaiting, TimeSpan.FromSeconds(10)), "a piece never reached the server");
        await stop.CancelAsync();
        Server.ReleasePiece();
        TransferReport report = await running;

        Assert.True(report.Stopped);
        Assert.Equal(0, report.Copied);
        Assert.Empty(Server.Names(Dest));
    }

    [Fact]
    public async Task A_stopped_download_leaves_no_half_file_and_the_file_there_is_untouched()
    {
        Server.AddFile("/home/user/big.bin", new byte[RemoteLimits.TransferPiece * 3]);
        string target = Path.Combine(work, "got");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "big.bin"), "mine");
        Server.HoldPiece();
        using CancellationTokenSource stop = new();

        Task<TransferReport> running = DownAsync(["/home/user/big.bin"], target, Answer(ClashChoice.Replace), stop.Token);
        Assert.True(SpinWait.SpinUntil(() => Server.PieceWaiting, TimeSpan.FromSeconds(10)), "a piece never reached the server");
        await stop.CancelAsync();
        Server.ReleasePiece();
        TransferReport report = await running;

        Assert.True(report.Stopped);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(target, "big.bin")));
        Assert.Equal([Path.Combine(target, "big.bin")], Directory.EnumerateFileSystemEntries(target));
    }

    [Fact]
    public async Task A_drop_ends_the_transfer_saying_disconnected_and_names_the_file_left_beside()
    {
        string source = Path.Combine(work, "big.bin");
        File.WriteAllBytes(source, new byte[RemoteLimits.TransferPiece * 3]);
        Server.DropAfterPieces(1);

        TransferReport report = await UpAsync([source]);

        Assert.NotNull(report.Disconnected);
        Assert.Equal(0, report.Copied);
        Assert.Single(report.Leftovers);
        Assert.Contains(".nibbles-", report.Leftovers[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_name_that_appeared_meanwhile_is_a_clash_and_is_asked_about()
    {
        string source = Make("late.txt", "mine");
        Server.AddFile(Dest + "/late.txt", "theirs");
        Racing racing = new(remote);
        List<Clash> asked = [];

        TransferReport report = await Transfer.RunAsync(local, racing, [source], Dest, Answer(ClashChoice.Replace, asked: asked), null);

        Assert.Equal(1, report.Copied);
        Assert.Single(asked);
        Assert.Equal("mine", Server.Text(Dest + "/late.txt"));
    }

    [Fact]
    public async Task A_file_that_is_not_there_fails_by_itself_and_the_rest_goes_on()
    {
        string good = Make("good.txt", "fine");

        TransferReport report = await UpAsync([Path.Combine(work, "missing.txt"), good]);

        Assert.Equal(1, report.Copied);
        Assert.Single(report.Failed);
    }

    [Fact]
    public async Task A_denied_folder_fails_the_file_with_the_servers_words_and_the_rest_goes_on()
    {
        string source = Make("a.txt", "x");
        Server.Unwritable(Dest);

        TransferReport report = await UpAsync([source]);

        Assert.Equal(0, report.Copied);
        Assert.Contains(FakeServer.DeniedWords, report.Failed[0].Words, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_server_folder_that_cannot_be_read_while_planning_fails_by_itself_and_the_rest_comes_down()
    {
        Server.AddFolder("/srv/log");
        Server.AddFile("/srv/log/a.txt", "fine");
        Server.AddFolder("/srv/log/secret");
        Server.AddFile("/srv/log/secret/b.txt", "hidden");
        Server.DenyRead("/srv/log/secret");
        string into = Path.Combine(work, "down");
        Directory.CreateDirectory(into);

        TransferReport report = await DownAsync(["/srv/log"], into);

        Assert.Equal(1, report.Copied);
        TransferNote note = Assert.Single(report.Failed);
        Assert.Equal("/srv/log/secret", note.Path);
        Assert.Contains(FakeServer.DeniedWords, note.Words, StringComparison.Ordinal);
        Assert.False(report.Stopped);
        Assert.Null(report.Disconnected);
        Assert.Equal("fine", File.ReadAllText(Path.Combine(into, "log", "a.txt")));
    }

    [Fact]
    public async Task A_local_folder_that_cannot_be_read_while_planning_fails_by_itself_and_the_rest_goes_up()
    {
        Make("tree/ok.txt", "fine");
        Make("tree/bad/inner.txt", "hidden");
        string bad = Path.Combine(work, "tree", "bad");
        ITransferSide unreadable = new Unreadable(local, bad);

        TransferReport report = await Transfer.RunAsync(unreadable, remote, [Path.Combine(work, "tree")], Dest, Answer(ClashChoice.Cancel), null);

        Assert.Equal(1, report.Copied);
        TransferNote note = Assert.Single(report.Failed);
        Assert.Equal(bad, note.Path);
        Assert.Contains("denied", note.Words, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("fine", Server.Text(Dest + "/tree/ok.txt"));
    }

    /// <summary>A local side whose one folder cannot be listed, as an unreadable folder is on a disk.</summary>
    private sealed class Unreadable(ITransferSide inner, string closed) : ITransferSide
    {
        public string Combine(string folder, string name) => inner.Combine(folder, name);

        public string NameOf(string path) => inner.NameOf(path);

        public Task<IReadOnlyList<SideEntry>> ListAsync(string path, CancellationToken cancel) =>
            path == closed ? throw new UnauthorizedAccessException("Access to the path is denied.") : inner.ListAsync(path, cancel);

        public Task<SideEntry?> LookAsync(string path, CancellationToken cancel) => inner.LookAsync(path, cancel);

        public Task MakeFolderAsync(string path, CancellationToken cancel) => inner.MakeFolderAsync(path, cancel);

        public Task<Stream> OpenReadAsync(string path, CancellationToken cancel) => inner.OpenReadAsync(path, cancel);

        public Task WriteAsync(string path, Stream source, bool replace, IProgress<long>? progress, CancellationToken cancel) =>
            inner.WriteAsync(path, source, replace, progress, cancel);
    }

    [Theory]
    [InlineData("a<b.txt")]
    [InlineData("name.")]
    [InlineData("CON")]
    [InlineData("con.txt")]
    [InlineData("a:b")]
    public void A_name_Windows_cannot_hold_is_refused_there_and_said(string name)
    {
        string? why = LocalSide.CheckName(name);

        if (OperatingSystem.IsWindows())
        {
            Assert.NotNull(why);
        }
        else
        {
            Assert.Null(why);
        }
    }

    [Fact]
    public async Task A_name_this_computer_cannot_hold_fails_that_file_and_not_the_others()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        Server.AddFile("/home/user/src/a:b.txt", "bad");
        Server.AddFile("/home/user/src/ok.txt", "good");
        string target = Path.Combine(work, "got");
        Directory.CreateDirectory(target);

        TransferReport report = await DownAsync(["/home/user/src"], target);

        Assert.Equal(1, report.Copied);
        Assert.Single(report.Failed);
        Assert.True(report.Failed[0].Words.Contains("a:b.txt", StringComparison.Ordinal), report.Failed[0].Words);
        Assert.Equal("good", File.ReadAllText(Path.Combine(target, "src", "ok.txt")));
    }

    [Fact]
    public async Task Bytes_of_any_value_are_copied_exactly_across_a_piece()
    {
        byte[] bytes = new byte[RemoteLimits.TransferPiece + 17];
        new Random(7).NextBytes(bytes);
        string source = Path.Combine(work, "random.bin");
        File.WriteAllBytes(source, bytes);

        await UpAsync([source]);

        Assert.Equal(bytes, Server.Bytes(Dest + "/random.bin"));
    }

    /// <summary>A progress that reports where it is called, at once.</summary>
    private sealed class Inline<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    /// <summary>A side whose first write to a new name finds the name taken: a file made after it was looked at.</summary>
    private sealed class Racing(ITransferSide inner) : ITransferSide
    {
        private bool raced;

        public string Combine(string folder, string name) => inner.Combine(folder, name);

        public string NameOf(string path) => inner.NameOf(path);

        public Task<IReadOnlyList<SideEntry>> ListAsync(string folder, CancellationToken cancel) => inner.ListAsync(folder, cancel);

        public Task MakeFolderAsync(string path, CancellationToken cancel) => inner.MakeFolderAsync(path, cancel);

        public Task<Stream> OpenReadAsync(string path, CancellationToken cancel) => inner.OpenReadAsync(path, cancel);

        public Task<SideEntry?> LookAsync(string path, CancellationToken cancel) =>
            raced ? inner.LookAsync(path, cancel) : Task.FromResult<SideEntry?>(null);

        public Task WriteAsync(string path, Stream source, bool replace, IProgress<long>? progress, CancellationToken cancel)
        {
            if (!replace && !raced)
            {
                raced = true;
                throw new SideFailure("late.txt is there already.", exists: true);
            }
            return inner.WriteAsync(path, source, replace, progress, cancel);
        }
    }
}
