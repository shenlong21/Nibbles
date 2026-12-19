using System.Text;
using System.Text.RegularExpressions;
using Nibbles.Core.Remote;
using Nibbles.Testing;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>A fake server, a way to log a link in to it, and a known hosts file of its own, for the tests of the remote code.</summary>
internal sealed class ServerRig : IDisposable
{
    public static readonly Connection Box = new(Guid.NewGuid(), "box", "example.com", 22, "me");

    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-rig-").FullName;

    public ServerRig() => Hosts = new KnownHosts([Path.Combine(folder, "known_hosts")], []);

    public FakeServer Server { get; } = new();

    public KnownHosts Hosts { get; }

    public RemoteLogin Login(string? secret = null, Func<HostKeyQuestion, Task<bool>>? trust = null) =>
        new(Box, secret, _ => Task.FromResult<string?>(null), trust ?? (_ => Task.FromResult(true)), Hosts, RemoteTiming.KeepAlive);

    public async Task<IRemoteLink> LinkAsync()
    {
        IRemoteLink link = Server.Make(Box);
        await link.ConnectAsync(Login());
        return link;
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}

public sealed partial class SafeSaveTests : IDisposable
{
    private const string Folder = "/home/user/app";
    private const string Path = Folder + "/nginx.conf";
    private const string OldText = "worker_processes 1;\nevents {}\n";
    private const string NewText = "worker_processes 4;\nevents {}\n";

    private static readonly UserNames Names = UserNames.Read("root:x:0:0:\nme:x:1000:1000:\nwww-data:x:33:33:\n", "root:x:0:\nme:x:1000:\nwww-data:x:33:\n");

    private readonly ServerRig rig = new();

    private FakeServer Server => rig.Server;

    public void Dispose() => rig.Dispose();

    [GeneratedRegex(@"^create /home/user/app/\.nginx\.conf\.nibbles-[0-9a-f]{12}\.tmp$")]
    private static partial Regex TemporaryCreate();

    [GeneratedRegex(@"^create /home/user/app/\.[a-z.]+\.nibbles-[0-9a-f]{12}\.bak$")]
    private static partial Regex BackupCreate();

    private async Task<SaveOutcome> SaveAsync(string path = Path, string text = NewText, IRemoteLink? link = null) =>
        await SafeSave.SaveAsync(link ?? await rig.LinkAsync(), path, Encoding.UTF8.GetBytes(text), Names);

    private static int IndexOf(IReadOnlyList<string> log, Func<string, bool> match, int from = 0)
    {
        for (int at = from; at < log.Count; at++)
        {
            if (match(log[at]))
            {
                return at;
            }
        }
        return -1;
    }

    private IReadOnlyList<string> Leftovers(string folder = Folder) => [.. Server.Names(folder).Where(name => name.Contains(".nibbles-", StringComparison.Ordinal))];

    // ---- R16: the swap ----

    [Fact]
    public async Task Swaps_a_new_file_with_the_mode_over_the_original()
    {
        // 0640 with setgid.
        Server.AddFile(Path, OldText, mode: 0x1A0 | RemoteEntry.SetGid);
        long before = Server.Inode(Path);

        SaveOutcome outcome = await SaveAsync();

        Assert.True(outcome.Swapped);
        Assert.NotEqual(before, Server.Inode(Path));
        Assert.Equal(0x1A0 | RemoteEntry.SetGid, Server.ModeOf(Path));
        Assert.Equal(NewText, Server.Text(Path));
        IReadOnlyList<string> log = Server.Operations;
        int create = IndexOf(log, line => TemporaryCreate().IsMatch(line));
        int mode = IndexOf(log, line => line.StartsWith("mode ", StringComparison.Ordinal), create);
        int write = IndexOf(log, line => line.StartsWith("write ", StringComparison.Ordinal), mode);
        int size = IndexOf(log, line => line.StartsWith("stat ", StringComparison.Ordinal) && line.Contains(".tmp", StringComparison.Ordinal), write);
        int swap = IndexOf(log, line => line.StartsWith("swap ", StringComparison.Ordinal), size);
        Assert.True(create >= 0 && mode > create && write > mode && size > write && swap > size,
            "the order is create, mode, write, size, swap, and the mode is set before a byte is written: " + string.Join(" | ", log));
        Assert.DoesNotContain(log, line => line.StartsWith("open-nontruncating", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_temporary_file_is_named_beside_and_hidden()
    {
        Server.AddFile(Path, OldText);

        await SaveAsync();

        Assert.Single(Server.Operations, line => TemporaryCreate().IsMatch(line));
        Assert.Equal(["nginx.conf"], Server.Names(Folder));
    }

    [Fact]
    public async Task A_link_is_written_in_place_and_stays_a_link()
    {
        Server.AddFile(Path, OldText);
        Server.AddLink(Folder + "/current.conf", Path);
        long inode = Server.Inode(Path);

        SaveOutcome outcome = await SaveAsync(Folder + "/current.conf");

        Assert.False(outcome.Swapped);
        Assert.Equal(InPlaceReason.Link, outcome.Reason);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Equal(inode, Server.Inode(Path));
        IRemoteLink link = await rig.LinkAsync();
        Assert.Equal(RemoteKind.Link, (await link.StatAsync(Folder + "/current.conf", follow: false, default)).Kind);
        Assert.DoesNotContain(Server.Operations, line => TemporaryCreate().IsMatch(line));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task Another_owner_writes_in_place_and_leaves_no_temporary_file()
    {
        Server.AddFile(Path, OldText, uid: 0, gid: 0);
        long inode = Server.Inode(Path);

        SaveOutcome outcome = await SaveAsync();

        Assert.Equal(InPlaceReason.Owner, outcome.Reason);
        Assert.Equal("root", outcome.Detail);
        Assert.Equal(inode, Server.Inode(Path));
        Assert.Equal(0u, Server.OwnerOf(Path));
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Contains(Server.Operations, line => TemporaryCreate().IsMatch(line));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task Another_group_is_set_or_writes_in_place()
    {
        Server.AddFile(Path, OldText, gid: 33);
        Server.OurGroups.Add(33);

        SaveOutcome swapped = await SaveAsync();

        Assert.True(swapped.Swapped);
        Assert.Equal(33u, Server.GroupOf(Path));

        Server.OurGroups.Remove(33);
        long inode = Server.Inode(Path);

        SaveOutcome inPlace = await SaveAsync(text: "again\n");

        Assert.Equal(InPlaceReason.Group, inPlace.Reason);
        Assert.Equal("www-data", inPlace.Detail);
        Assert.Equal(inode, Server.Inode(Path));
        Assert.Equal("again\n", Server.Text(Path));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_folder_not_writable_writes_in_place()
    {
        Server.AddFile(Path, OldText);
        Server.Unwritable(Folder);
        long inode = Server.Inode(Path);

        SaveOutcome outcome = await SaveAsync();

        Assert.Equal(InPlaceReason.Folder, outcome.Reason);
        Assert.Equal(Folder, outcome.Detail);
        Assert.Equal(inode, Server.Inode(Path));
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task No_posix_rename_writes_in_place_and_makes_no_temporary_file()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;

        SaveOutcome outcome = await SaveAsync();

        Assert.Equal(InPlaceReason.NoSwap, outcome.Reason);
        Assert.DoesNotContain(Server.Operations, line => TemporaryCreate().IsMatch(line));
        Assert.Equal(NewText, Server.Text(Path));
    }

    [Fact]
    public async Task A_mode_that_cannot_be_copied_writes_in_place()
    {
        Server.AddFile(Path, OldText, mode: 0x1ED | RemoteEntry.SetUid);
        Server.RefuseMode = true;

        SaveOutcome outcome = await SaveAsync();

        Assert.Equal(InPlaceReason.Mode, outcome.Reason);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Equal(0x1ED | RemoteEntry.SetUid, Server.ModeOf(Path));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_short_write_fails_and_deletes_the_temporary_file()
    {
        Server.AddFile(Path, OldText);
        Server.ShortWriteInto(3);

        RemoteFailure failed = await Assert.ThrowsAsync<RemoteFailure>(() => SaveAsync());

        // The server kept the first bytes only: said so, not swapped in.
        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Contains("kept 3 of", failed.Message, StringComparison.Ordinal);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.Empty(Leftovers());
        Assert.DoesNotContain(Server.Operations, line => line.StartsWith("swap ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_refused_swap_deletes_it_and_writes_in_place()
    {
        Server.AddFile(Path, OldText);
        Server.RefuseSwap = "Operation unsupported";

        SaveOutcome outcome = await SaveAsync();

        Assert.Equal(InPlaceReason.Swap, outcome.Reason);
        Assert.Equal("Operation unsupported", outcome.Detail);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_drop_mid_save_leaves_the_original_whole_and_names_the_temporary_file()
    {
        Server.AddFile(Path, OldText);
        Server.DropMidWrite(4);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Dropped, failed.Kind);
        Assert.NotNull(failed.Temporary);
        Assert.Matches(@"^/home/user/app/\.nginx\.conf\.nibbles-[0-9a-f]{12}\.tmp$", failed.Temporary);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.True(Server.Exists(failed.Temporary));

        // After Reconnect the controller removes it.
        await SafeSave.DeleteLeftAsync(await rig.LinkAsync(), failed.Temporary);

        Assert.False(Server.Exists(failed.Temporary));
        await SafeSave.DeleteLeftAsync(await rig.LinkAsync(), failed.Temporary);
    }

    [Fact]
    public async Task The_probe_is_made_once_a_session()
    {
        Server.AddFile(Path, OldText);
        IRemoteLink link = await rig.LinkAsync();

        await SaveAsync(link: link);
        await SaveAsync(text: "two\n", link: link);
        await SaveAsync(text: "three\n", link: link);

        Assert.Equal(1, Server.Probes);
        Assert.Equal("three\n", Server.Text(Path));
    }

    // ---- R17: no save corrupts the file ----

    [Fact]
    public async Task Every_save_is_read_back_swapped_or_in_place()
    {
        Server.AddFile(Path, OldText);

        await SaveAsync();

        IReadOnlyList<string> swapped = Server.Operations;
        int swap = IndexOf(swapped, line => line.StartsWith("swap ", StringComparison.Ordinal));
        Assert.True(IndexOf(swapped, line => line == "read " + Path, swap) > swap, "the file is read back after the swap");
        Assert.True(IndexOf(swapped, line => line.StartsWith("read ", StringComparison.Ordinal) && line.Contains(".tmp", StringComparison.Ordinal)) is >= 0 and var copy && copy < swap,
            "the new copy is read back before it is swapped in");

        Server.NoPosixRename = true;
        int mark = Server.Operations.Count;

        await SaveAsync(text: "in place\n");

        IReadOnlyList<string> inPlace = [.. Server.Operations.Skip(mark)];
        int over = IndexOf(inPlace, line => line.StartsWith("open-nontruncating", StringComparison.Ordinal));
        Assert.True(IndexOf(inPlace, line => line == "read " + Path, over) > over, "the file is read back after the write in place");
    }

    [Fact]
    public async Task A_copy_that_reads_back_wrong_is_never_swapped_in()
    {
        Server.AddFile(Path, OldText);
        Server.ReadBackDiffers(path => path.EndsWith(".tmp", StringComparison.Ordinal));

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Equal(1, failed.DiffersAt);
        Assert.DoesNotContain(Server.Operations, line => line.StartsWith("swap ", StringComparison.Ordinal));
        Assert.Equal(OldText, Server.Text(Path));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_file_that_reads_back_wrong_after_the_swap_says_so()
    {
        Server.AddFile(Path, OldText);
        Server.ReadBackDiffers(Path);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Contains("nginx.conf on the server does not hold what was saved (it differs from byte 1)", failed.Message, StringComparison.Ordinal);
        Assert.Null(failed.Backup);
    }

    [Fact]
    public async Task In_place_makes_the_backup_first_exclusively_with_the_mode()
    {
        Server.AddFile(Path, OldText, mode: 0x180);
        Server.NoPosixRename = true;

        await SaveAsync();

        IReadOnlyList<string> log = Server.Operations;
        int create = IndexOf(log, line => BackupCreate().IsMatch(line));
        int mode = IndexOf(log, line => line.StartsWith("mode ", StringComparison.Ordinal) && line.EndsWith(" 600", StringComparison.Ordinal), create);
        int write = IndexOf(log, line => line.StartsWith("write ", StringComparison.Ordinal) && line.Contains(".bak", StringComparison.Ordinal), mode);
        int over = IndexOf(log, line => line.StartsWith("open-nontruncating", StringComparison.Ordinal));
        Assert.True(create >= 0 && mode > create && write > mode && over > write,
            "the backup is created, given the mode, written and read back before the file is written: " + string.Join(" | ", log));
    }

    [Fact]
    public async Task The_backup_is_removed_only_after_the_read_back_matches()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;

        SaveOutcome outcome = await SaveAsync();

        IReadOnlyList<string> log = Server.Operations;
        int over = IndexOf(log, line => line.StartsWith("open-nontruncating", StringComparison.Ordinal));
        int back = IndexOf(log, line => line == "read " + Path, over);
        int delete = IndexOf(log, line => line.StartsWith("delete ", StringComparison.Ordinal) && line.EndsWith(".bak", StringComparison.Ordinal));
        Assert.True(over < back && back < delete, string.Join(" | ", log));
        Assert.Null(outcome.Left);
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_read_back_that_differs_keeps_the_backup_and_names_it()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;
        Server.ReadBackDiffers(Path);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.NotNull(failed.Backup);
        Assert.Equal(OldText, Server.Text(failed.Backup));
        Assert.Contains(failed.Backup, Server.Names(Folder).Select(name => Folder + "/" + name));
        Assert.Contains("kept", failed.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(NewText + "a good deal more text than before\n")]
    [InlineData("short\n")]
    public async Task In_place_never_empties_the_file(string text)
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;
        long shorter = Math.Min(OldText.Length, text.Length);

        await SaveAsync(text: text);

        IReadOnlyList<long> lengths = Server.Lengths(Path);
        Assert.Equal(text.Length, lengths[^1]);
        Assert.All(lengths.SkipLast(1), length => Assert.True(length >= shorter, "a length under the shorter of the two: " + string.Join(",", lengths)));
        Assert.DoesNotContain(Server.Operations, line => line.Contains("truncate", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(text, Server.Text(Path));
    }

    [Fact]
    public async Task A_drop_mid_write_keeps_the_backup_and_names_it()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;
        Server.DropMidWrite(5, overFile: true);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Dropped, failed.Kind);
        Assert.NotNull(failed.Backup);
        Assert.Equal(OldText, Server.Text(failed.Backup));
        // The start of the new text over the end of the old, never an empty file.
        Assert.Equal(NewText[..5] + OldText[5..], Server.Text(Path));
    }

    [Fact]
    public async Task No_backup_where_the_folder_is_not_writable_and_it_says_so()
    {
        Server.AddFile(Path, OldText);
        Server.Unwritable(Folder);

        SaveOutcome outcome = await SaveAsync();

        Assert.True(outcome.NoBackup);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.All(Server.Lengths(Path).SkipLast(1), length => Assert.True(length >= OldText.Length));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_save_with_a_backup_says_there_was_one()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;

        Assert.False((await SaveAsync()).NoBackup);
    }

    [Fact]
    public async Task A_file_the_user_may_not_write_is_denied_and_leaves_no_backup()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;
        Server.DenyWrite(Path);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Denied, failed.Kind);
        Assert.True(failed.WriteRefused);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.Empty(Leftovers());
    }

    [Fact]
    public async Task A_refused_write_is_marked_WriteRefused()
    {
        // The folder may not be written either, so the save goes in place with no backup: the write over the file is refused.
        Server.AddFile(Path, OldText);
        Server.Unwritable(Folder);
        Server.DenyWrite(Path);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.True(failed.WriteRefused);
        Assert.Null(failed.Backup);
        Assert.Equal(OldText, Server.Text(Path));
    }

    [Fact]
    public async Task Only_a_refused_write_is_marked_WriteRefused()
    {
        // A file that is not there, and a stat that is denied, are refusals of looking, not of writing.
        RemoteFailure missing = await Assert.ThrowsAsync<RemoteFailure>(() => SaveAsync(Folder + "/absent.conf"));
        Assert.False(missing is SaveFailure { WriteRefused: true });

        Server.AddFile(Path, OldText);
        Server.DenyRead(Path);
        Server.NoPosixRename = true;
        RemoteFailure unreadable = await Assert.ThrowsAsync<RemoteFailure>(() => SaveAsync());
        Assert.False(unreadable is SaveFailure { WriteRefused: true });
    }

    [Fact]
    public async Task A_links_backup_is_beside_the_link_and_holds_its_targets_text()
    {
        Server.AddFile("/home/user/other/real.conf", OldText, mode: 0x1A0);
        Server.AddLink(Folder + "/current.conf", "/home/user/other/real.conf");
        Server.DropMidWrite(3, overFile: true);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync(Folder + "/current.conf"));

        Assert.NotNull(failed.Backup);
        Assert.Matches(@"^/home/user/app/\.current\.conf\.nibbles-[0-9a-f]{12}\.bak$", failed.Backup);
        Assert.Equal(OldText, Server.Text(failed.Backup));
        Assert.Equal(0x1A0, Server.ModeOf(failed.Backup));
        Assert.Empty(Leftovers("/home/user/other"));
    }

    [Fact]
    public async Task Restore_writes_the_backup_back_reads_it_back_then_deletes_it()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;
        Server.DropMidWrite(5, overFile: true);
        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());
        string backup = failed.Backup!;
        int mark = Server.Operations.Count;

        await SafeSave.RestoreAsync(await rig.LinkAsync(), Path, backup);

        Assert.Equal(OldText, Server.Text(Path));
        Assert.False(Server.Exists(backup));
        IReadOnlyList<string> log = [.. Server.Operations.Skip(mark)];
        int read = IndexOf(log, line => line == "read " + backup);
        int over = IndexOf(log, line => line.StartsWith("open-nontruncating", StringComparison.Ordinal), read);
        int back = IndexOf(log, line => line == "read " + Path, over);
        int delete = IndexOf(log, line => line == "delete " + backup, back);
        Assert.True(read >= 0 && over > read && back > over && delete > back, string.Join(" | ", log));
        Assert.DoesNotContain(log, line => line.StartsWith("create ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_restore_that_reads_back_wrong_keeps_the_backup()
    {
        Server.AddFile(Path, OldText);
        Server.NoPosixRename = true;
        Server.DropMidWrite(5, overFile: true);
        SaveFailure dropped = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());
        string backup = dropped.Backup!;
        Server.ReadBackDiffers(Path);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(async () => await SafeSave.RestoreAsync(await rig.LinkAsync(), Path, backup));

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Equal(backup, failed.Backup);
        Assert.True(Server.Exists(backup));
        Assert.Equal(OldText, Server.Text(backup));
    }

    [Fact]
    public async Task A_prepared_swap_has_a_temporary_file_with_the_originals_mode_and_a_finished_one_is_the_file()
    {
        Server.AddFile(Path, OldText, mode: 0x1A0);
        IRemoteLink link = await rig.LinkAsync();

        SwapPlan plan = await SafeSave.PrepareSwapAsync(link, Path, Names);

        Assert.NotNull(plan.Temporary);
        Assert.Null(plan.Reason);
        Assert.Equal(0x1A0, Server.ModeOf(plan.Temporary));
        Assert.Equal(OldText, Server.Text(Path));
        byte[] bytes = Encoding.UTF8.GetBytes(NewText);
        await link.WriteNewAsync(plan.Temporary, bytes);

        SwapEnd end = await SafeSave.FinishSwapAsync(link, plan.Temporary, Path, bytes.Length, bytes);

        Assert.True(end.Swapped);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Equal(0x1A0, Server.ModeOf(Path));
        Assert.False(Server.Exists(plan.Temporary));
    }

    [Fact]
    public async Task A_link_or_a_server_without_swap_is_a_reason_and_no_file_is_made()
    {
        Server.AddFile(Path, OldText);
        Server.AddLink(Folder + "/alias", Path);
        IRemoteLink link = await rig.LinkAsync();

        SwapPlan linked = await SafeSave.PrepareSwapAsync(link, Folder + "/alias", Names);
        Server.NoPosixRename = true;
        SwapPlan noSwap = await SafeSave.PrepareSwapAsync(link, Path, Names);

        Assert.Equal(InPlaceReason.Link, linked.Reason);
        Assert.Equal(InPlaceReason.NoSwap, noSwap.Reason);
        Assert.Null(linked.Temporary);
        Assert.Null(noSwap.Temporary);
        Assert.Equal(0, Server.Count("create"));
    }

    [Fact]
    public async Task Another_owner_is_a_reason_and_the_temporary_file_is_removed()
    {
        Server.AddFile(Path, OldText, uid: 0, gid: 0);
        IRemoteLink link = await rig.LinkAsync();

        SwapPlan plan = await SafeSave.PrepareSwapAsync(link, Path, Names);

        Assert.Equal(InPlaceReason.Owner, plan.Reason);
        Assert.Equal("root", plan.Detail);
        Assert.Equal([Folder + "/nginx.conf"], Server.Names(Folder).Select(name => Folder + "/" + name));
    }

    [Fact]
    public async Task A_finish_with_the_wrong_length_removes_the_temporary_file_and_leaves_the_file()
    {
        Server.AddFile(Path, OldText);
        IRemoteLink link = await rig.LinkAsync();
        SwapPlan plan = await SafeSave.PrepareSwapAsync(link, Path, Names);
        await link.WriteNewAsync(plan.Temporary!, "short"u8.ToArray());

        RemoteFailure failed = await Assert.ThrowsAsync<RemoteFailure>(() => SafeSave.FinishSwapAsync(link, plan.Temporary!, Path, 99, null));

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.False(Server.Exists(plan.Temporary!));
    }

    [Fact]
    public async Task A_finish_where_the_server_refuses_the_swap_says_so_and_removes_the_temporary_file()
    {
        Server.AddFile(Path, OldText);
        IRemoteLink link = await rig.LinkAsync();
        SwapPlan plan = await SafeSave.PrepareSwapAsync(link, Path, Names);
        await link.WriteNewAsync(plan.Temporary!, "abc"u8.ToArray());
        Server.RefuseSwap = "no swapping today";

        SwapEnd end = await SafeSave.FinishSwapAsync(link, plan.Temporary!, Path, 3, null);

        Assert.False(end.Swapped);
        Assert.Equal("no swapping today", end.Detail);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.False(Server.Exists(plan.Temporary!));
    }

    [Fact]
    public async Task A_finish_that_reads_back_wrong_names_the_byte_and_removes_the_temporary_file()
    {
        Server.AddFile(Path, OldText);
        IRemoteLink link = await rig.LinkAsync();
        SwapPlan plan = await SafeSave.PrepareSwapAsync(link, Path, Names);
        byte[] bytes = Encoding.UTF8.GetBytes(NewText);
        Server.ReadBackDiffers(path => path == plan.Temporary);
        await link.WriteNewAsync(plan.Temporary!, bytes);

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SafeSave.FinishSwapAsync(link, plan.Temporary!, Path, bytes.Length, bytes));

        Assert.Equal(1, failed.DiffersAt);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.False(Server.Exists(plan.Temporary!));
    }
}
