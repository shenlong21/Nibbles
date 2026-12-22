using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text;
using Nibbles.Core.Remote;
using Nibbles.Remote;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Skips a test, saying why, where the one-time setup of the sudo tests is not there (<c>sudo bash
/// tests/RealServer/sudo-setup.sh</c>, which CI runs itself) or no sshd can be started.</summary>
public sealed class SudoFactAttribute : FactAttribute
{
    public SudoFactAttribute()
    {
        if (SudoSetup.Problem is { } why)
        {
            Skip = why;
        }
    }
}

/// <summary>The root helper the setup installs, and whether this user may run it.</summary>
internal static class SudoSetup
{
    public const string Helper = "/usr/local/sbin/nibbles-sudo-fixture";

    private static readonly Lazy<string?> Found = new(Look);

    /// <summary>Why the real-server sudo tests cannot run here, or null.</summary>
    public static string? Problem => Found.Value;

    /// <summary>Runs one verb of the helper through sudo, with no password, and gives what it printed.</summary>
    public static string Verb(params string[] arguments)
    {
        ProcessStartInfo start = new("sudo") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in new[] { "-n", "--", Helper }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        Task<string> errors = process.StandardError.ReadToEndAsync();
        // The bytes as they are, so a byte order mark is a character of the text, not read away by a reader.
        using MemoryStream output = new();
        process.StandardOutput.BaseStream.CopyTo(output);
        process.WaitForExit();
        return process.ExitCode == 0
            ? Encoding.UTF8.GetString(output.ToArray())
            : throw new InvalidOperationException($"{Helper} {string.Join(' ', arguments)} failed: {errors.Result}");
    }

    private static string? Look()
    {
        if (Sshd.Problem() is { } why)
        {
            return why;
        }
        if (!File.Exists(Helper))
        {
            return "The sudo tests need their one-time setup, which is not done here: run `sudo bash tests/RealServer/sudo-setup.sh` once.";
        }
        try
        {
            return Verb("check").Trim() == "ok" ? null : "The sudo test helper did not answer ok.";
        }
        catch (InvalidOperationException failed)
        {
            return "This user may not run the sudo test helper (run `sudo bash tests/RealServer/sudo-setup.sh` as the user who tests): " + failed.Message;
        }
    }
}

/// <summary>One throwaway <c>sshd</c> a test user can log in to, started by the root helper, and the key to do it with.</summary>
[SupportedOSPlatform("linux")]
public sealed class SudoServers : IDisposable
{
    public const string NoPassword = "nibbles-nopw";
    public const string WithPassword = "nibbles-pw";
    public const string NoSudo = "nibbles-nosudo";

    private readonly Dictionary<string, (Connection Connection, int Port)> servers = [];
    private readonly string folder;

    public SudoServers()
    {
        folder = Directory.CreateTempSubdirectory("nibbles-sudo-").FullName;
        if (SudoSetup.Problem is not null)
        {
            return;
        }
        string key = Path.Combine(folder, "key");
        Run(Sshd.KeyTool!, "-q", "-t", "ed25519", "-N", string.Empty, "-f", key);
        string pub = File.ReadAllText(key + ".pub").Trim();
        foreach (string user in new[] { NoPassword, WithPassword, NoSudo })
        {
            int port = FreePort();
            SudoSetup.Verb("sshd", user, port.ToString(System.Globalization.CultureInfo.InvariantCulture), pub);
            servers[user] = (new Connection(Guid.NewGuid(), user, "127.0.0.1", port, user, key), port);
        }
    }

    public Connection For(string user) => servers[user].Connection;

    /// <summary>How many logins by key the server of a user has accepted. Its log is root's, so the helper counts them.</summary>
    public int Accepted(string user) =>
        int.Parse(SudoSetup.Verb("accepted", servers[user].Port.ToString(System.Globalization.CultureInfo.InvariantCulture)).Trim(), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The password of <c>nibbles-pw</c>, which the setup made and kept for this user.</summary>
    public static string Password() =>
        File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "nibbles-tests", "sudo-password")).Trim();

    public void Dispose()
    {
        foreach ((_, int port) in servers.Values)
        {
            SudoSetup.Verb("stop", port.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        Directory.Delete(folder, recursive: true);
    }

    private static void Run(string program, params string[] arguments)
    {
        ProcessStartInfo start = new(program) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process made = Process.Start(start)!;
        made.WaitForExit();
        Assert.True(made.ExitCode == 0, program + " failed: " + made.StandardError.ReadToEnd());
    }

    private static int FreePort()
    {
        for (; ; )
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            // The helper starts sshd on a port from 20000 to 65000 only.
            if (port is >= 20000 and <= 65000)
            {
                return port;
            }
        }
    }
}

/// <summary>
/// What the in-memory server cannot prove: the sudo save through <see cref="SshNetCommands"/> against OpenSSH's own sshd and
/// the machine's real sudo, as three test users the setup made (<c>tests/RealServer/sudo-setup.sh</c>). The files are the
/// setup's root-owned ones in <c>/srv/nibbles-sudo</c> and the one sudoers fragment <c>/etc/sudoers.d/nibbles-test</c>; the
/// real <c>/etc/sudoers</c> and every other file under <c>/etc</c> are never a target. Skipped, saying so, where the setup
/// has not been run.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class SudoServerTests : IClassFixture<SudoServers>, IDisposable
{
    private const string Folder = "/srv/nibbles-sudo";
    private const string App = Folder + "/app.conf";
    private const string Secret = Folder + "/secret.conf";
    private const string Link = Folder + "/link.conf";
    private const string Real = Folder + "/second/real.conf";
    private const string SudoersLink = Folder + "/sudoers-link";
    private const string Fragment = "/etc/sudoers.d/nibbles-test";
    private const string OldApp = "\uFEFFkey=old\r\nname=app\r\n";

    private readonly SudoServers servers;
    private readonly string work = Directory.CreateTempSubdirectory("nibbles-sudo-test-").FullName;
    private readonly List<RemoteSessions> opened = [];

    public SudoServerTests(SudoServers servers)
    {
        this.servers = servers;
        if (SudoSetup.Problem is null)
        {
            SudoSetup.Verb("reset");
        }
    }

    public void Dispose()
    {
        foreach (RemoteSessions sessions in opened)
        {
            sessions.Dispose();
        }
        Directory.Delete(work, recursive: true);
    }

    private static string Stat(string format, string path)
    {
        ProcessStartInfo start = new("stat") { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in new[] { "-c", format, path })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string text = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return text;
    }

    private static string Show(string name) => SudoSetup.Verb("show", name);

    private static Task<SudoPassword?> Never(bool refused) => throw new InvalidOperationException("The password was asked for.");

    private RemoteSession Open(string user)
    {
        Connection connection = servers.For(user);
        RemoteLogin Login(Connection who) =>
            new(who, null, _ => Task.FromResult<string?>(null), _ => Task.FromResult(true),
                new KnownHosts([Path.Combine(work, "known_hosts")], []), RemoteTiming.KeepAlive);
        RemoteSessions sessions = new(new SshNetLinks(), who => Task.FromResult<RemoteLogin?>(Login(who)));
        opened.Add(sessions);
        return sessions.Acquire(connection);
    }

    private static Task<SaveOutcome> SaveAsync(RemoteSession session, string path, string text, Func<bool, Task<SudoPassword?>> ask) =>
        session.RunWithCommandsAsync((link, commands) =>
            SudoSave.SaveAsync(link, commands, session.Sudo, path, Encoding.UTF8.GetBytes(text), ask));

    private static IEnumerable<string> LeftIn(string folder) =>
        Directory.EnumerateFileSystemEntries(folder).Where(entry => Path.GetFileName(entry).Contains(".nibbles-", StringComparison.Ordinal));

    /// <summary>A test may name only the setup's own files: nothing else under <c>/etc</c> is ever a target.</summary>
    private static string Guard(string path)
    {
        Assert.True(!path.StartsWith("/etc", StringComparison.Ordinal) || path == Fragment, $"{path} is not a file the sudo tests may name");
        return path;
    }

    [SudoFact]
    public async Task A_root_owned_file_is_saved_with_sudo_keeping_owner_group_mode()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        string inode = Stat("%i", Guard(App));
        string text = "\uFEFFkey=new\r\nname=app\r\nmore=1\r\n";

        SaveOutcome outcome = await SaveAsync(session, App, text, Never);

        Assert.True(outcome.Sudo);
        Assert.Equal("root adm 640", Stat("%U %G %a", App));
        Assert.NotEqual(inode, Stat("%i", App));
        Assert.Equal(text, Show("app"));
        Assert.StartsWith("\uFEFF", Show("app"), StringComparison.Ordinal);
        Assert.Contains("\r\n", Show("app"), StringComparison.Ordinal);
        Assert.Empty(LeftIn(Folder));
        Assert.Empty(LeftIn(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
    }

    [SudoFact]
    public async Task A_password_login_saves_with_the_password_on_standard_input()
    {
        RemoteSession session = Open(SudoServers.WithPassword);
        int asked = 0;

        await SaveAsync(session, App, "with a password\r\n", refused =>
        {
            asked++;
            Assert.False(refused);
            return Task.FromResult<SudoPassword?>(new SudoPassword(SudoServers.Password()));
        });
        await SaveAsync(session, App, "and again\r\n", Never);

        Assert.Equal(1, asked);
        Assert.Equal("and again\r\n", Show("app"));
        Assert.Equal("root adm 640", Stat("%U %G %a", App));
    }

    [SudoFact]
    public async Task A_wrong_password_is_refused_once()
    {
        RemoteSession session = Open(SudoServers.WithPassword);
        List<bool> asks = [];

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(session, App, "no\r\n", refused =>
        {
            asks.Add(refused);
            return Task.FromResult<SudoPassword?>(asks.Count == 1 ? new SudoPassword("not the password") : null);
        }));

        // Asked, refused by the server's own sudo, asked again, and the person said no.
        Assert.Equal([false, true], asks);
        Assert.Equal(SudoAnswer.Cancelled, failed.Answer);
        Assert.Equal(OldApp, Show("app"));
        Assert.False(session.Sudo.HasPassword);
        Assert.Empty(LeftIn(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
    }

    [SudoFact]
    public async Task A_login_with_no_sudo_says_the_servers_words()
    {
        RemoteSession session = Open(SudoServers.NoSudo);

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(session, App, "no\r\n", refused => Task.FromResult<SudoPassword?>(refused ? null : new SudoPassword("whatever"))));

        Assert.Equal(SudoAnswer.NotAllowed, failed.Answer);
        Assert.Contains("not in the sudoers file", failed.Message, StringComparison.Ordinal);
        Assert.Equal(OldApp, Show("app"));
    }

    [SudoFact]
    public async Task A_link_into_a_root_folder_is_written_in_place_and_stays_a_link()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        string inode = Stat("%i", Guard(Real));

        SaveOutcome outcome = await SaveAsync(session, Link, "r=1\n", Never);

        Assert.False(outcome.Swapped);
        Assert.Equal("r=1\n", Show("real"));
        Assert.Equal(inode, Stat("%i", Real));
        Assert.Equal("symbolic link", Stat("%F", Link));
        Assert.Empty(LeftIn(Folder));
        Assert.Empty(LeftIn(Folder + "/second"));
    }

    [SudoFact]
    public async Task A_root_only_file_is_read_back_through_sudo()
    {
        RemoteSession session = Open(SudoServers.NoPassword);

        await session.RunWithCommandsAsync(async (link, commands) =>
        {
            // The login may not read it over SFTP, so the read-back is a sudo cat; the save then holds.
            await Assert.ThrowsAsync<RemoteFailure>(() => link.ReadAsync(Secret, RemoteLimits.LargestFile));
            await SudoSave.SaveAsync(link, commands, session.Sudo, Secret, "secret=new\n"u8.ToArray(), Never);
            return true;
        });

        Assert.Equal("secret=new\n", Show("secret"));
        Assert.Equal("root root 600", Stat("%U %G %a", Secret));
    }

    [SudoFact]
    public async Task A_sudo_save_is_one_more_login_and_a_second_is_none()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        await session.Ready;
        // The servers are the class's, shared by its tests: only the logins this test makes are counted.
        int before = servers.Accepted(SudoServers.NoPassword);
        Assert.True(before >= 1, "the session's own login is counted");

        await SaveAsync(session, App, "one\r\n", Never);
        Assert.Equal(before + 1, servers.Accepted(SudoServers.NoPassword));
        await SaveAsync(session, App, "two\r\n", Never);

        Assert.Equal(before + 1, servers.Accepted(SudoServers.NoPassword));
        Assert.Equal("two\r\n", Show("app"));
    }

    [SudoFact]
    public async Task The_command_login_holds_no_secret_once_connected()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        await SaveAsync(session, App, "x\r\n", Never);

        await session.RunWithCommandsAsync((_, commands) =>
        {
            foreach (System.Reflection.FieldInfo field in commands.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
            {
                Assert.False(field.GetValue(commands) is RemoteLogin { Secret: not null }, $"{field.Name} holds the login's secret");
            }
            return Task.FromResult(true);
        });
    }

    [SudoFact]
    public async Task A_good_sudoers_fragment_is_saved_root_0440_after_visudo()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        string inode = Stat("%i", Guard(Fragment));
        const string text = "Defaults:nibbles-nosudo !lecture\nDefaults:nibbles-nosudo !mail_badpass\n";

        await SaveAsync(session, Fragment, text, Never);

        Assert.Equal("root root 440", Stat("%U %G %a", Fragment));
        Assert.NotEqual(inode, Stat("%i", Fragment));
        Assert.Equal(text, Show("sudoers"));
        Assert.Empty(LeftIn("/etc/sudoers.d"));
    }

    [SudoFact]
    public async Task A_bad_one_is_refused_with_visudos_line_and_sudo_still_works()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        string before = Show("sudoers");

        SudoFailure failed = await Assert.ThrowsAsync<SudoFailure>(() =>
            SaveAsync(session, Guard(Fragment), "Defaults:nibbles-nosudo !lecture\nthis is not a sudoers line\n", Never));

        Assert.Equal(SudoAnswer.CheckFailed, failed.Answer);
        Assert.Contains(Fragment + ":2:", failed.Message, StringComparison.Ordinal);
        Assert.Equal(before, Show("sudoers"));
        Assert.Empty(LeftIn("/etc/sudoers.d"));
        // Nothing sudo reads changed: it still lets this login by.
        await session.RunWithCommandsAsync(async (_, commands) =>
        {
            RemoteCommandResult probe = await commands.RunAsync(SudoCommand.Probe(), default, 1024);
            Assert.Equal(0, probe.Exit);
            return true;
        });
    }

    [SudoFact]
    public async Task A_link_to_the_sudoers_fragment_is_checked()
    {
        RemoteSession session = Open(SudoServers.NoPassword);
        const string good = "Defaults:nibbles-nosudo !lecture\n# through the link\n";

        await SaveAsync(session, SudoersLink, good, Never);

        Assert.Equal(good, Show("sudoers"));
        Assert.Equal("root root 440", Stat("%U %G %a", Fragment));
        Assert.Equal("symbolic link", Stat("%F", SudoersLink));

        SudoFailure bad = await Assert.ThrowsAsync<SudoFailure>(() => SaveAsync(session, SudoersLink, "nonsense nonsense\n", Never));
        Assert.Equal(SudoAnswer.CheckFailed, bad.Answer);
        Assert.Contains(Fragment + ":1:", bad.Message, StringComparison.Ordinal);
        Assert.Equal(good, Show("sudoers"));
        Assert.Empty(LeftIn("/etc/sudoers.d"));
        Assert.Empty(LeftIn(Folder));
    }
}

/// <summary>The command login over SSH.NET against OpenSSH's own sshd as the current user (no sudo setup needed): what the
/// sudo save stands on, that a command's input is closed so it sees the end of input, and that its bytes come back whole.</summary>
[UnsupportedOSPlatform("windows")]
public sealed class SshNetCommandsTests(SshdFixture sshd) : IClassFixture<SshdFixture>, IDisposable
{
    private readonly string work = Directory.CreateTempSubdirectory("nibbles-commands-").FullName;

    public void Dispose() => Directory.Delete(work, recursive: true);

    private async Task<IRemoteCommands> ConnectAsync()
    {
        IRemoteCommands commands = new SshNetLinks().MakeCommands(sshd.Connection);
        await commands.ConnectAsync(new RemoteLogin(sshd.Connection, SshdFixture.Passphrase, _ => Task.FromResult<string?>(null),
            _ => Task.FromResult(true), new KnownHosts([Path.Combine(work, "known_hosts")], []), RemoteTiming.KeepAlive));
        return commands;
    }

    private static Task<RemoteCommandResult> RunAsync(IRemoteCommands commands, string line, string input = "", long most = 1024) =>
        commands.RunAsync(line, Encoding.UTF8.GetBytes(input), most).WaitAsync(TimeSpan.FromSeconds(30));

    [SshdFact]
    public async Task Input_is_closed_so_a_command_that_reads_to_the_end_ends()
    {
        using IRemoteCommands commands = await ConnectAsync();

        RemoteCommandResult read = await RunAsync(commands, "wc -c", "hello\n");
        RemoteCommandResult none = await RunAsync(commands, "wc -c");

        Assert.Equal(0, read.Exit);
        Assert.Equal("6", Encoding.UTF8.GetString(read.Output).Trim());
        Assert.Equal("0", Encoding.UTF8.GetString(none.Output).Trim());
    }

    [SshdFact]
    public async Task Sudo_reading_a_password_from_standard_input_sees_the_end_of_it()
    {
        using IRemoteCommands commands = await ConnectAsync();

        // Whether this user needs a password or not, sudo -S with one line (and the end of input) ends and says why.
        RemoteCommandResult result = await RunAsync(commands, SudoCommand.Cat(password: true, "/etc/hostname"), "not the password\n");

        SudoReply reply = SudoCommand.Read(result.Exit, result.Errors);
        Assert.True(reply.Answer is SudoAnswer.Done or SudoAnswer.WrongPassword or SudoAnswer.NotAllowed or SudoAnswer.NoSudo, $"{reply.Answer}: {result.Errors}");
    }

    [SshdFact]
    public async Task Bytes_exit_status_and_errors_come_back_whole_and_a_long_output_is_refused()
    {
        using IRemoteCommands commands = await ConnectAsync();

        RemoteCommandResult bytes = await RunAsync(commands, "printf '\\377\\376a'");
        RemoteCommandResult failing = await RunAsync(commands, "echo oops >&2; exit 3");
        RemoteFailure tooLarge = await Assert.ThrowsAsync<RemoteFailure>(() => RunAsync(commands, "head -c 5000 /dev/zero", most: 100));

        Assert.Equal([0xFF, 0xFE, (byte)'a'], bytes.Output);
        Assert.Equal(3, failing.Exit);
        Assert.Equal("oops", failing.Errors.Trim());
        Assert.Equal(RemoteFailureKind.TooLarge, tooLarge.Kind);
    }

    [SshdFact]
    public async Task The_command_login_holds_no_secret_and_a_host_that_is_not_trusted_is_refused()
    {
        using (IRemoteCommands commands = await ConnectAsync())
        {
            foreach (System.Reflection.FieldInfo field in commands.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
            {
                Assert.False(field.GetValue(commands) is RemoteLogin { Secret: not null }, $"{field.Name} holds the login's secret");
            }
        }
        using IRemoteCommands refused = new SshNetLinks().MakeCommands(sshd.Connection);

        RemoteFailure failed = await Assert.ThrowsAsync<RemoteFailure>(() => refused.ConnectAsync(new RemoteLogin(sshd.Connection, SshdFixture.Passphrase,
            _ => Task.FromResult<string?>(null), _ => Task.FromResult(false), new KnownHosts([Path.Combine(work, "known_hosts_two")], []), RemoteTiming.KeepAlive)));

        Assert.Equal(RemoteFailureKind.HostUnknownDeclined, failed.Kind);
    }
}
