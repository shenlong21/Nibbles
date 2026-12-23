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

    private async Task<SaveOutcome> SaveAsync(string path = Path, string text = NewText, SudoState? state = null, Typing? typing = null, string? place = null)
    {
        (IRemoteLink link, IRemoteCommands commands) = await LoginAsync();
        place ??= await link.CanonicalFolderAsync(RemotePath.Parent(path));
        return await SudoSave.SaveAsync(link, commands, state ?? new SudoState(), path, Encoding.UTF8.GetBytes(text), place, (typing ?? new Typing()).AskAsync);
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
        Assert.EndsWith(".tmp' '0:4' '640' '/etc/nginx'", lines[1], StringComparison.Ordinal);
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
        Assert.DoesNotContain(SudoCommand.Cat(password: false, Path), Server.CommandLines);

        Server.RootOnly(Path);
        await SaveAsync(text: "again\r\n");

        Assert.Contains(SudoCommand.Cat(password: false, Path), Server.CommandLines);
        Assert.Equal("again\r\n", Server.Text(Path));
    }

    [Fact]
    public async Task A_read_back_that_differs_keeps_the_edits_and_leaves_no_backup()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        Server.SudoReadBackDiffers = true;

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.NotNull(failed.DiffersAt);
        Assert.Null(failed.Backup);
        Assert.Empty(Leftovers(Home));
    }

    // The owner's A7: a link is never saved with sudo (each way through one was a hole in review: G1, H2, J1, J2).
    [Fact]
    public async Task A_link_is_refused_before_anything_is_made_or_asked()
    {
        Server.Sudo = FakeSudo.WithPassword("right");
        RootFile("/srv/real.conf", OldText);
        Server.AddLink("/srv/app.conf", "/srv/real.conf");
        RootFile(Sudoers, GoodSudoers, 0x120, 0);
        Server.AddLink("/srv/sudoers-link", Sudoers);
        Typing typing = new("right");

        foreach (string link in new[] { "/srv/app.conf", "/srv/sudoers-link" })
        {
            SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(link, typing: typing));
            Assert.Equal(SudoAnswer.IsLink, failed.Answer);
        }

        Assert.Empty(typing.Asked);
        Assert.Empty(Server.CommandLines);
        Assert.Equal(OldText, Server.Text("/srv/real.conf"));
        Assert.Equal(GoodSudoers, Server.Text(Sudoers));
        Assert.Empty(Leftovers(Home));
        Assert.Empty(Leftovers("/srv"));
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_wrong_password_asks_again_and_nothing_retries_by_itself(bool rust)
    {
        Server.Sudo = FakeSudo.WithPassword("right") with { Rust = rust };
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

    [Theory]
    [InlineData(false, "me is not in the sudoers file.")]
    [InlineData(true, "I'm sorry me. I'm afraid I can't do that")]
    public async Task A_login_that_may_not_use_sudo_gets_the_servers_words(bool rust, string words)
    {
        Server.Sudo = FakeSudo.NotAllowed with { Rust = rust };
        RootFile();

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync());

        Assert.Equal(SudoAnswer.NotAllowed, failed.Answer);
        Assert.Equal(words, failed.Message);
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

    // Found in the second re-review (H1): a folder above a plain file turned into a link while the password is typed.
    [Fact]
    public async Task A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing()
    {
        Server.Sudo = FakeSudo.WithPassword("right");
        RootFile("/home/bob/site/app.conf", OldText);
        // Nothing but the folder's check can stop it (J3).
        RootFile("/etc/apt/conf.d/app.conf", OldText);
        Typing typing = new("right") { WhileTyping = () => Server.TurnIntoLink("/home/bob/site", "/etc/apt/conf.d") };

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync("/home/bob/site/app.conf", typing: typing));

        Assert.Equal(SudoStep.Resolve, failed.Step);
        Assert.Equal(OldText, Server.Text("/etc/apt/conf.d/app.conf"));
        Assert.Equal(SudoAnswer.StepFailed, failed.Answer);
        Assert.Empty(Leftovers("/etc/apt/conf.d"));
    }

    // Found in the fourth review (K1): the folder was found when the save began, so one turned into a link since the tab
    // opened was taken as the file's own.
    [Fact]
    public async Task A_folder_turned_into_a_link_after_the_file_was_opened_writes_nothing()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile("/home/eve/x/README", GoodSudoers);
        RootFile("/etc/sudoers.d/README", GoodSudoers);
        string opened = await (await rig.LinkAsync()).CanonicalFolderAsync("/home/eve/x");
        Server.TurnIntoLink("/home/eve/x", "/etc/sudoers.d");

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync("/home/eve/x/README", "Defaults !lecture\n# eve\n", place: opened));

        Assert.Equal(SudoStep.Resolve, failed.Step);
        Assert.Equal(GoodSudoers, Server.Text("/etc/sudoers.d/README"));
        Assert.Empty(Server.CommandLines);
        Assert.Empty(Leftovers(Home));
    }

    // Found in the fourth review (K3): the read-back as root followed a link planted after the swap.
    [Fact]
    public async Task A_read_back_as_root_opens_only_a_plain_file()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        RootFile("/etc/shadow-ish", "root only\n");
        Server.RootOnly(Path);
        Server.RootOnly("/etc/shadow-ish");
        Server.AfterSudoSave = () => Server.AddLink(Path, "/etc/shadow-ish");

        SaveFailure failed = await Assert.ThrowsAsync<SaveFailure>(() => SaveAsync());

        Assert.Equal(RemoteFailureKind.Mismatch, failed.Kind);
        Assert.Contains("no longer a plain file", failed.Message, StringComparison.Ordinal);
        Assert.Contains(SudoCommand.Cat(password: false, Path), Server.CommandLines);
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

    // The owner's A8: a server whose mv has no -T is refused (G3 of the second re-review).
    [Fact]
    public async Task A_server_whose_mv_has_no_T_is_refused_and_nothing_changes()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile();
        Server.NoMoveOver = true;

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync());

        Assert.Equal(SudoAnswer.NoMoveOver, failed.Answer);
        Assert.Equal(SudoStep.NoMoveOver, failed.Step);
        Assert.NotEqual(NewText, Server.Text(Path));
        Assert.Empty(Leftovers(Home));
    }

    // Found in the seventh review (N3): a sudoers file asks for visudo before mv's -T, as the script does.
    [Fact]
    public async Task A_sudoers_file_on_a_server_with_neither_visudo_nor_mv_T_names_visudo()
    {
        Server.Sudo = FakeSudo.NoPassword;
        RootFile(Sudoers, GoodSudoers, 0x120, 0);
        Server.NoVisudo = true;
        Server.NoMoveOver = true;

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(Sudoers, "Defaults !lecture\n# more\n"));

        Assert.Equal(SudoAnswer.NoVisudo, failed.Answer);
        Assert.Equal(GoodSudoers, Server.Text(Sudoers));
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
