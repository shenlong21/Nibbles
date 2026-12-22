using System.Text;
using Nibbles.Core.Remote;
using Nibbles.Testing;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SudoSaveTests : IDisposable
{
    private const string Folder = "/etc/nginx";
    private const string Path = Folder + "/nginx.conf";
    private const string OldText = "worker_processes 1;\r\nevents {}\r\n";
    private const string NewText = "worker_processes 4;\r\nevents {}\r\n";
    private const string Home = "/home/user";
    private const string Sudoers = "/etc/sudoers.d/web";
    private const string GoodSudoers = "Defaults !lecture\n";
    private const string Marker = "marker-password-9f3a";

    private readonly ServerRig rig = new();

    private FakeServer Server => rig.Server;

    public void Dispose() => rig.Dispose();

    /// <summary>The answers the person gives the password dialog, one a ask, and whether each ask followed a refusal.</summary>
    private sealed class Typing(params string?[] answers)
    {
        private int next;

        /// <summary>What happens on the server while the person types the password.</summary>
        public Action? WhileTyping { get; init; }

        public List<bool> Asked { get; } = [];

        public Task<SudoPassword?> AskAsync(bool refused)
        {
            Asked.Add(refused);
            WhileTyping?.Invoke();
            string? text = next < answers.Length ? answers[next] : null;
            next++;
            return Task.FromResult(text is null ? null : new SudoPassword(text));
        }
    }

    private async Task<(IRemoteLink Link, IRemoteCommands Commands)> LoginAsync()
    {
        IRemoteLink link = await rig.LinkAsync();
        IRemoteCommands commands = Server.MakeCommands(ServerRig.Box);
        await commands.ConnectAsync(rig.Login());
        return (link, commands);
    }

    private async Task<SaveOutcome> SaveAsync(string path = Path, string text = NewText, SudoState? state = null, Typing? typing = null, (DateTimeOffset, long)? seen = null)
    {
        (IRemoteLink link, IRemoteCommands commands) = await LoginAsync();
        return await SudoSave.SaveAsync(link, commands, state ?? new SudoState(), path, Encoding.UTF8.GetBytes(text), (typing ?? new Typing()).AskAsync, seen);
    }

    private void RootFile(string path = Path, string text = OldText, int mode = 0x1A0, uint gid = 4)
    {
        Server.AddFolder(RemotePath.Parent(path), 0x1ED, 0, 0);
        Server.AddFile(path, text, mode, 0, gid);
    }

    private IReadOnlyList<string> Leftovers(string folder) => [.. Server.Names(folder).Where(name => name.Contains(".nibbles-", StringComparison.Ordinal))];

    private string CopyPath() => Server.Operations.Single(line => line.StartsWith("create " + Home + "/.nibbles-", StringComparison.Ordinal))["create ".Length..];

    // ---- R5: the swap ----

    [Fact]
    public async Task Swap_keeps_owner_group_mode_and_setuid_bytes_for_bytes_with_a_new_inode()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(mode: 0x1A0 | RemoteEntry.SetUid);
        long inode = Server.Inode(Path);

        SaveOutcome outcome = await SaveAsync();

        Assert.True(outcome.Sudo);
        Assert.True(outcome.Swapped);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.Equal(Encoding.UTF8.GetBytes(NewText), Server.Bytes(Path));
        Assert.Equal(0u, Server.OwnerOf(Path));
        Assert.Equal(4u, Server.GroupOf(Path));
        Assert.Equal(0x1A0 | RemoteEntry.SetUid, Server.ModeOf(Path));
        Assert.NotEqual(inode, Server.Inode(Path));
        Assert.Empty(Leftovers(Folder));
    }

    [Fact]
    public async Task The_script_is_the_constant_one_and_every_path_is_an_argument_in_one_sudo_command()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();

        await SaveAsync();

        string[] lines = [.. Server.CommandLines];
        Assert.Equal(SudoCommand.Probe(), lines[0]);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("env LC_ALL=C sudo -n -- sh -c " + PosixShell.Quote(SudoCommand.Script) + " nibbles-sudo '/home/user/.nibbles-", lines[1], StringComparison.Ordinal);
        Assert.Contains(" '/etc/nginx/nginx.conf' '/etc/nginx/.nginx.conf.nibbles-", lines[1], StringComparison.Ordinal);
        Assert.EndsWith(".tmp' '0:4' '640' '" + Encoding.UTF8.GetByteCount(NewText) + "' 'swap' '' '/etc/nginx'", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_private_copy_is_ours_0600_before_a_byte_and_removed_after_success_and_every_failure()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();

        await SaveAsync();

        string[] operations = [.. Server.Operations];
        string copy = CopyPath();
        int made = Array.IndexOf(operations, "create " + copy);
        int moded = Array.IndexOf(operations, $"mode {copy} 600");
        int written = Array.IndexOf(operations, "write " + copy);
        Assert.True(made >= 0 && made < moded && moded < written, "the copy is made, set to 0600, and only then written");
        Assert.Contains("delete " + copy, operations);
        Assert.Empty(Leftovers(Home));

        // Every way it fails: the copy is gone, and the file is as it was.
        foreach ((FakeSudo sudo, bool cancel) in new[] { (FakeSudo.NotAllowed, false), (FakeSudo.None, false), (FakeSudo.NeedsTty, false), (FakeSudo.WithPassword("x"), true) })
        {
            Server.Sudo = sudo;
            SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(text: "other\r\n", typing: cancel ? new Typing((string?)null) : null));
            Assert.Empty(Leftovers(Home));
            Assert.Equal(NewText, Server.Text(Path));
            Assert.NotNull(failed);
        }
    }

    [Fact]
    public async Task A_copy_that_differs_is_never_swapped_in()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        Server.ShortWriteInto(3);

        RemoteFailure failed = await Assert.ThrowsAsync<RemoteFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Empty(Server.CommandLines);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.Empty(Leftovers(Home));
    }

    [Fact]
    public async Task Read_back_over_SFTP_else_through_sudo_cat()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        await SaveAsync();
        Assert.DoesNotContain(Server.CommandLines, line => line.StartsWith("env LC_ALL=C sudo -n -- cat -- ", StringComparison.Ordinal));

        Server.RootOnly(Path);
        await SaveAsync(text: "again\r\n");

        Assert.Contains("env LC_ALL=C sudo -n -- cat -- '/etc/nginx/nginx.conf'", Server.CommandLines);
        Assert.Equal("again\r\n", Server.Text(Path));
    }

    [Fact]
    public async Task A_read_back_that_differs_keeps_the_edits_and_an_in_place_backup()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/srv/real.conf", OldText);
        Server.AddLink("/srv/app.conf", "/srv/real.conf");
        Server.SudoReadBackDiffers = true;

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync("/srv/app.conf"));

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.NotNull(failed.DiffersAt);
        Assert.True(failed.Sudo);
        Assert.NotNull(failed.Backup);
        Assert.Equal(OldText, Server.Text(failed.Backup));
        Assert.Empty(Leftovers(Home));

        // Swapped, the same mismatch has no backup to keep: the file as it was is gone, as in any swap.
        Server.SudoReadBackDiffers = true;
        SaveFailure swapped = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync("/srv/real.conf"));
        Assert.Equal(RemoteFailureKind.Mismatch, swapped.Kind);
        Assert.Null(swapped.Backup);
    }

    [Fact]
    public async Task A_link_is_written_in_place_never_emptied_with_a_backup_removed_after_the_match()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/srv/real.conf", "a long long old text of the file\n", mode: 0x1A4, gid: 0);
        Server.AddLink("/srv/app.conf", "/srv/real.conf");
        long inode = Server.Inode("/srv/real.conf");

        SaveOutcome outcome = await SaveAsync("/srv/app.conf", "short\n");

        Assert.False(outcome.Swapped);
        Assert.Equal(InPlaceReason.Link, outcome.Reason);
        Assert.True(outcome.Sudo);
        Assert.Null(outcome.Left);
        Assert.Equal("short\n", Server.Text("/srv/real.conf"));
        Assert.Equal(inode, Server.Inode("/srv/real.conf"));
        IReadOnlyList<long> lengths = Server.Lengths("/srv/real.conf");
        Assert.All(lengths, length => Assert.True(length > 0, "never emptied first"));
        Assert.Equal(6, lengths[^1]);
        Assert.Empty(Leftovers("/srv"));
        Assert.Contains(Server.CommandLines, line => line.Contains("rm -f -- '/srv/.app.conf.nibbles-", StringComparison.Ordinal));
        Assert.Equal(RemoteKind.Link, (await (await rig.LinkAsync()).StatAsync("/srv/app.conf", follow: false)).Kind);
    }

    [Fact]
    public async Task A_path_with_a_control_character_is_refused()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/srv/odd\nname.conf");

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync("/srv/odd\nname.conf"));

        Assert.Equal(SudoAnswer.Failed, failed.Answer);
        Assert.Empty(Server.CommandLines);
        Assert.Empty(Leftovers(Home));
    }

    // ---- R3, R4, R7: the password ----

    [Fact]
    public async Task A_NOPASSWD_login_is_asked_nothing_and_given_no_input()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        Typing typing = new("never");
        SudoState state = new();

        await SaveAsync(state: state, typing: typing);

        Assert.Empty(typing.Asked);
        Assert.True(state.NoPassword);
        Assert.All(Server.CommandInputs, input => Assert.Equal(string.Empty, input));
    }

    [Fact]
    public async Task The_password_goes_only_to_standard_input()
    {
        Server.Sudo = FakeSudo.WithPassword(Marker);
        RootFile();
        SudoState state = new();

        await SaveAsync(state: state, typing: new Typing(Marker));

        string[] lines = [.. Server.CommandLines];
        string[] inputs = [.. Server.CommandInputs];
        Assert.DoesNotContain(lines, line => line.Contains(Marker, StringComparison.Ordinal));
        Assert.DoesNotContain(Server.Operations, line => line.Contains(Marker, StringComparison.Ordinal));
        for (int at = 0; at < lines.Length; at++)
        {
            Assert.Equal(lines[at].Contains("sudo -S", StringComparison.Ordinal) ? Marker + "\n" : string.Empty, inputs[at]);
        }
        Assert.Equal(1, inputs.Count(input => input.Length > 0));
        Assert.Equal(1, Server.SudoAttempts);
        Assert.True(state.HasPassword);
        Assert.False(state.NoPassword);
    }

    [Fact]
    public async Task The_password_is_asked_once_for_two_saves_of_one_state()
    {
        Server.Sudo = FakeSudo.WithPassword(Marker);
        RootFile();
        SudoState state = new();
        Typing typing = new(Marker);

        await SaveAsync(state: state, typing: typing);
        await SaveAsync(text: "second\r\n", state: state, typing: typing);

        Assert.Equal([false], typing.Asked);
        Assert.Equal("second\r\n", Server.Text(Path));
    }

    [Fact]
    public async Task A_wrong_password_asks_again_and_nothing_retries_by_itself()
    {
        Server.Sudo = FakeSudo.WithPassword("right");
        RootFile();
        Typing typing = new("wrong", "right");
        SudoState state = new();

        await SaveAsync(state: state, typing: typing);

        Assert.Equal([false, true], typing.Asked);
        Assert.Equal(2, Server.SudoAttempts);
        Assert.Equal(["wrong\n", "right\n"], Server.CommandInputs.Where(input => input.Length > 0).ToArray());
        Assert.Equal(NewText, Server.Text(Path));
        // The private copy was made once for both tries.
        Assert.Single(Server.Operations, line => line.StartsWith("create " + Home + "/.nibbles-", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cancel_keeps_the_file_and_the_edits_and_tries_nothing()
    {
        Server.Sudo = FakeSudo.WithPassword("right");
        RootFile();

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(typing: new Typing((string?)null)));

        Assert.Equal(SudoAnswer.Cancelled, failed.Answer);
        Assert.Equal(0, Server.SudoAttempts);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.Empty(Leftovers(Home));
    }

    [Fact]
    public async Task A_login_that_may_not_use_sudo_gets_the_servers_words()
    {
        Server.Sudo = FakeSudo.NotAllowed;
        RootFile();

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync());

        Assert.Equal(SudoAnswer.NotAllowed, failed.Answer);
        Assert.Equal("me is not in the sudoers file.", failed.Message);
        Assert.Equal(OldText, Server.Text(Path));
    }

    [Theory]
    [InlineData(FakeSudoKind.None, SudoAnswer.NoSudo)]
    [InlineData(FakeSudoKind.NeedsTty, SudoAnswer.NeedsTty)]
    public async Task No_sudo_and_requiretty_are_named(FakeSudoKind kind, SudoAnswer answer)
    {
        Server.Sudo = new FakeSudo(kind);
        RootFile();

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync());

        Assert.Equal(answer, failed.Answer);
        Assert.Equal(OldText, Server.Text(Path));
    }

    // ---- R6: a drop ----

    [Fact]
    public async Task A_drop_before_the_command_leaves_the_file_and_names_the_copy()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        Server.DropBeforeCommand = true;

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Dropped, failed.Kind);
        Assert.Equal(OldText, Server.Text(Path));
        Assert.NotNull(failed.Temporary);
        Assert.True(Server.Exists(failed.Temporary), "the copy is named, to be swept after Reconnect");
        Assert.Equal(NewText, Server.Text(failed.Temporary));
    }

    [Fact]
    public async Task A_drop_after_the_command_started_finishes_on_the_server()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        Server.DropAfterCommand = true;

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Dropped, failed.Kind);
        Assert.Equal(NewText, Server.Text(Path));
        Assert.NotNull(failed.Temporary);
        Assert.Empty(Leftovers(Folder));
    }

    [Fact]
    public async Task A_drop_in_place_names_the_backup_as_root_owned()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/srv/real.conf");
        Server.AddLink("/srv/app.conf", "/srv/real.conf");
        Server.DropAfterCommand = true;

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync("/srv/app.conf"));

        Assert.True(failed.Sudo);
        Assert.StartsWith("/srv/.app.conf.nibbles-", failed.Backup, StringComparison.Ordinal);
    }

    // ---- restore, remove, resolve ----

    [Fact]
    public async Task A_root_backup_is_put_back_in_place_and_removed()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/srv/real.conf", "damaged\n");
        Server.AddFile("/srv/.real.conf.nibbles-aa.bak", OldText, 0x1A0, 0, 4);
        (IRemoteLink link, IRemoteCommands commands) = await LoginAsync();

        await SudoSave.RestoreAsync(link, commands, new SudoState(), "/srv/real.conf", "/srv/.real.conf.nibbles-aa.bak", new Typing().AskAsync);

        Assert.Equal(OldText, Server.Text("/srv/real.conf"));
        Assert.False(Server.Exists("/srv/.real.conf.nibbles-aa.bak"));
        Assert.Empty(Leftovers("/srv"));
    }

    [Fact]
    public async Task Resolve_gives_the_real_path_of_a_link()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x120, 0);
        Server.AddLink("/srv/sudoers-link", Sudoers);
        (_, IRemoteCommands commands) = await LoginAsync();

        string real = await SudoSave.ResolveAsync(commands, new SudoState(), "/srv/sudoers-link", new Typing().AskAsync);

        Assert.Equal(Sudoers, real);
    }

    // ---- R9: sudoers files ----

    [Fact]
    public async Task A_sudoers_file_is_checked_before_the_swap_and_given_root_0440()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x180, 5);
        Server.RootOnly(Sudoers);
        long inode = Server.Inode(Sudoers);

        SaveOutcome outcome = await SaveAsync(Sudoers, "Defaults !lecture\nDefaults timestamp_timeout=5\n");

        Assert.True(outcome.Sudo);
        Assert.Equal("Defaults !lecture\nDefaults timestamp_timeout=5\n", Server.Text(Sudoers));
        Assert.Equal(0x120, Server.ModeOf(Sudoers));
        Assert.Equal(0u, Server.OwnerOf(Sudoers));
        Assert.Equal(0u, Server.GroupOf(Sudoers));
        Assert.NotEqual(inode, Server.Inode(Sudoers));
        Assert.Empty(Leftovers("/etc/sudoers.d"));
        Assert.Empty(Leftovers(Home));
    }

    [Fact]
    public async Task A_bad_sudoers_file_is_never_moved_and_the_copy_removed()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x120, 0);
        long inode = Server.Inode(Sudoers);

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(Sudoers, "Defaults !lecture\n\n" + FakeServer.BadSudoersLine + "\n"));

        Assert.Equal(SudoAnswer.CheckFailed, failed.Answer);
        Assert.StartsWith(Sudoers + ":3:1: syntax error", failed.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(".nibbles-", failed.Message, StringComparison.Ordinal);
        Assert.Equal(GoodSudoers, Server.Text(Sudoers));
        Assert.Equal(inode, Server.Inode(Sudoers));
        Assert.Empty(Leftovers("/etc/sudoers.d"));
        Assert.Empty(Leftovers(Home));

        // Sudo still works: the next good save is made.
        await SaveAsync(Sudoers, "Defaults !lecture\n# fixed\n");
        Assert.Equal("Defaults !lecture\n# fixed\n", Server.Text(Sudoers));
    }

    [Fact]
    public async Task A_link_to_sudoers_is_resolved_and_swapped_at_its_target_after_the_check()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x120, 0);
        Server.AddFolder("/srv", 0x1ED, 0, 0);
        Server.AddLink("/srv/sudoers-link", Sudoers);

        SaveOutcome outcome = await SaveAsync("/srv/sudoers-link", "Defaults !lecture\n# via the link\n");

        Assert.True(outcome.Sudo);
        Assert.Equal("Defaults !lecture\n# via the link\n", Server.Text(Sudoers));
        Assert.Equal(0x120, Server.ModeOf(Sudoers));
        Assert.Equal(RemoteKind.Link, (await (await rig.LinkAsync()).StatAsync("/srv/sudoers-link", follow: false)).Kind);
        Assert.Empty(Leftovers("/etc/sudoers.d"));
        Assert.Empty(Leftovers("/srv"));

        // Found in review (F5): it was swapped, so it is no write in place and has no backup to offer.
        Assert.True(outcome.Swapped);
        Assert.Null(outcome.Reason);
        Assert.Null(outcome.Left);
        Server.SudoReadBackDiffers = true;
        SaveFailure differs = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync("/srv/sudoers-link", "Defaults !lecture\n# via the link\n"));
        Assert.Equal(RemoteFailureKind.Mismatch, differs.Kind);
        Assert.Null(differs.Backup);

        SudoFailure bad = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync("/srv/sudoers-link", FakeServer.BadSudoersLine + "\n"));
        Assert.StartsWith(Sudoers + ":1:1: syntax error", bad.Message, StringComparison.Ordinal);
        Assert.Equal("Defaults !lecture\n# via the link\n", Server.Text(Sudoers));
    }

    [Fact]
    public async Task A_sudoers_file_that_clashes_with_the_rest_is_put_back()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x120, 0);

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(Sudoers, FakeServer.ClashingSudoersLine + "\n"));

        Assert.Equal(SudoAnswer.CheckFailed, failed.Answer);
        Assert.StartsWith(Sudoers + ":1:1: Alias", failed.Message, StringComparison.Ordinal);
        Assert.Equal(GoodSudoers, Server.Text(Sudoers));
        Assert.Empty(Leftovers("/etc/sudoers.d"));
    }

    // Found in re-review (G1): what the script is given to check against.
    [Fact]
    public async Task A_link_is_written_only_where_root_found_it_leads_and_a_plain_file_at_its_own_name()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/srv/real.conf", OldText);
        Server.AddLink("/srv/app.conf", "/srv/real.conf");

        await SaveAsync("/srv/app.conf");
        await SaveAsync("/srv/real.conf", "plain\r\n");

        string[] puts = [.. Server.CommandLines.Where(line => line.Contains(" sh -c ", StringComparison.Ordinal))];
        Assert.EndsWith("'inplace' '/srv/real.conf' '/srv'", puts[0], StringComparison.Ordinal);
        Assert.EndsWith("'swap' '' '/srv'", puts[1], StringComparison.Ordinal);
        Assert.Contains("env LC_ALL=C sudo -n -- readlink -f -- '/srv/app.conf'", Server.CommandLines);
    }

    // Found in the second re-review (H2): where a link leads was taken after the password, and nothing checked it against
    // the file the tab opened.
    [Fact]
    public async Task A_link_turned_elsewhere_while_the_password_is_typed_writes_nothing()
    {
        Server.Sudo = FakeSudo.WithPassword("right");
        RootFile("/srv/real.conf", OldText);
        RootFile("/srv/other.conf", "root's own other text\n");
        Server.AddLink("/srv/app.conf", "/srv/real.conf");
        RemoteEntry opened = await (await rig.LinkAsync()).StatAsync("/srv/app.conf", follow: true);
        Typing typing = new("right") { WhileTyping = () => Server.AddLink("/srv/app.conf", "/srv/other.conf") };

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync("/srv/app.conf", typing: typing, seen: (opened.Modified, opened.Size)));

        Assert.Equal(SudoStep.Resolve, failed.Step);
        Assert.Equal("root's own other text\n", Server.Text("/srv/other.conf"));
        Assert.Equal(OldText, Server.Text("/srv/real.conf"));
        Assert.Empty(Leftovers("/srv"));
        Assert.Empty(Leftovers(Home));
    }

    // Found in the second re-review (H1): a folder above a plain file turned into a link while the password is typed.
    [Fact]
    public async Task A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing()
    {
        Server.Sudo = FakeSudo.WithPassword("right");
        RootFile("/home/bob/site/app.conf", OldText);
        RootFile("/etc/apt/conf.d/app.conf", "root's\n");
        RemoteEntry opened = await (await rig.LinkAsync()).StatAsync("/home/bob/site/app.conf", follow: true);
        Typing typing = new("right") { WhileTyping = () => Server.TurnIntoLink("/home/bob/site", "/etc/apt/conf.d") };

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync("/home/bob/site/app.conf", typing: typing, seen: (opened.Modified, opened.Size)));

        Assert.Equal(SudoStep.Resolve, failed.Step);
        Assert.Equal("root's\n", Server.Text("/etc/apt/conf.d/app.conf"));
        Assert.Empty(Leftovers("/etc/apt/conf.d"));
    }

    // Found in review (F1).
    [Fact]
    public async Task A_name_with_a_backslash_and_a_quote_is_saved_as_that_name()
    {
        const string odd = "/srv/a\\';id>p;#";
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(odd);

        await SaveAsync(odd);

        Assert.Equal(NewText, Server.Text(odd));
    }

    [Fact]
    public async Task No_visudo_refuses_and_changes_nothing()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x120, 0);
        Server.NoVisudo = true;

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(Sudoers, "Defaults !lecture\n# more\n"));

        Assert.Equal(SudoAnswer.NoVisudo, failed.Answer);
        Assert.Equal(GoodSudoers, Server.Text(Sudoers));
        Assert.Empty(Leftovers("/etc/sudoers.d"));
        Assert.Empty(Leftovers(Home));
    }
}
