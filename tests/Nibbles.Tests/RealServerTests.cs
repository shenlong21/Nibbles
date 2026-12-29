using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text;
using Nibbles.Core.Programs;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Remote;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Skips a test, saying why, where no OpenSSH server can be started (xUnit has no skip from inside a test).</summary>
public sealed class SshdFactAttribute : FactAttribute
{
    public SshdFactAttribute()
    {
        if (Sshd.Problem() is { } why)
        {
            Skip = why;
        }
    }
}

/// <summary>Where OpenSSH's own server and key tool are, and why a real server cannot be had here.</summary>
internal static class Sshd
{
    private static readonly string[] Places = ["/usr/sbin", "/usr/local/sbin", "/usr/bin", "/usr/local/bin", "/opt/homebrew/sbin"];

    public static string? Server => Find("sshd");

    public static string? KeyTool => Find("ssh-keygen");

    /// <summary>Why there is no real server to test against, or null. Windows' own OpenSSH server is not installed by default
    /// and is run as a service, so it is not used.</summary>
    public static string? Problem()
    {
        if (OperatingSystem.IsWindows())
        {
            return "A real server is only started where OpenSSH's sshd can run as the user (Linux, macOS); this is Windows.";
        }
        return Server is null || KeyTool is null
            ? "sshd or ssh-keygen was not found (install openssh-server to run these tests against a real server)."
            : null;
    }

    private static string? Find(string name) =>
        ProgramPaths.Find(name, folder: null) ?? Places.Select(folder => Path.Combine(folder, name)).FirstOrDefault(File.Exists);
}

/// <summary>An OpenSSH <c>sshd</c> started for the tests: as the current user (no root), on a free port, with a host key made
/// for it, one authorised key (which has a passphrase), its own config with <c>internal-sftp</c>, and its verbose log kept so
/// the logins it accepted can be counted.</summary>
[UnsupportedOSPlatform("windows")]
public sealed class SshdFixture : IDisposable
{
    public const string Passphrase = "correct horse";

    private readonly ConcurrentQueue<string> log = new();
    private readonly Process server;

    public SshdFixture()
    {
        Folder = Directory.CreateTempSubdirectory("nibbles-sshd-").FullName;
        string hostKey = Path.Combine(Folder, "host_key");
        KeyFile = Path.Combine(Folder, "client_key");
        Generate(hostKey, string.Empty);
        Generate(KeyFile, Passphrase);
        string authorized = Path.Combine(Folder, "authorized_keys");
        File.Copy(KeyFile + ".pub", authorized);
        Port = FreePort();
        Connection = new Connection(Guid.NewGuid(), "real", "127.0.0.1", Port, Environment.UserName, KeyFile);
        string config = Path.Combine(Folder, "sshd_config");
        File.WriteAllLines(config,
        [
            $"Port {Port}",
            "ListenAddress 127.0.0.1",
            $"HostKey {hostKey}",
            $"PidFile {Path.Combine(Folder, "sshd.pid")}",
            $"AuthorizedKeysFile {authorized}",
            "PasswordAuthentication no",
            "KbdInteractiveAuthentication no",
            "PubkeyAuthentication yes",
            "UsePAM no",
            "StrictModes no",
            "LogLevel VERBOSE",
            $"AllowUsers {Environment.UserName}",
            "Subsystem sftp internal-sftp",
        ]);
        HostKeyPublic = File.ReadAllText(hostKey + ".pub").Trim();
        ProcessStartInfo start = new(Sshd.Server!) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in new[] { "-D", "-e", "-f", config })
        {
            start.ArgumentList.Add(argument);
        }
        server = Process.Start(start) ?? throw new InvalidOperationException("sshd did not start");
        server.ErrorDataReceived += OnLine;
        server.OutputDataReceived += OnLine;
        server.BeginErrorReadLine();
        server.BeginOutputReadLine();
        if (!SpinWait.SpinUntil(Listening, TimeSpan.FromSeconds(20)))
        {
            Dispose();
            throw new InvalidOperationException("sshd did not listen. Its log:" + Environment.NewLine + string.Join(Environment.NewLine, log));
        }
    }

    public string Folder { get; }

    public string KeyFile { get; }

    public int Port { get; }

    /// <summary>The host's public key as a known hosts line holds it after the name: type and base 64.</summary>
    public string HostKeyPublic { get; }

    /// <summary>The one connection to it: sessions are one a connection, by its id.</summary>
    public Connection Connection { get; private set; } = null!;

    /// <summary>How many logins by key sshd has accepted.</summary>
    public int Accepted => log.Count(line => line.Contains("Accepted publickey", StringComparison.Ordinal));

    public string Log => string.Join(Environment.NewLine, log);

    public void Dispose()
    {
        if (!server.HasExited)
        {
            server.Kill(entireProcessTree: true);
            server.WaitForExit();
        }
        server.Dispose();
        Directory.Delete(Folder, recursive: true);
    }

    private static void Generate(string path, string passphrase)
    {
        ProcessStartInfo start = new(Sshd.KeyTool!) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in new[] { "-q", "-t", "ed25519", "-N", passphrase, "-f", path })
        {
            start.ArgumentList.Add(argument);
        }
        using Process made = Process.Start(start)!;
        made.WaitForExit();
        Assert.True(made.ExitCode == 0, "ssh-keygen failed: " + made.StandardError.ReadToEnd());
    }

    private static int FreePort()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private bool Listening()
    {
        if (server.HasExited)
        {
            throw new InvalidOperationException("sshd ended. Its log:" + Environment.NewLine + string.Join(Environment.NewLine, log));
        }
        try
        {
            using TcpClient probe = new();
            probe.Connect(IPAddress.Loopback, Port);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private void OnLine(object sender, DataReceivedEventArgs line)
    {
        if (line.Data is not null)
        {
            log.Enqueue(line.Data);
        }
    }
}

/// <summary>What the in-memory server cannot prove: the same steps through <see cref="SshNetLink"/> against OpenSSH's own
/// <c>sshd</c>, which logs every login it accepts. Each test works in a folder of its own, which is the server's folder too:
/// the server runs as the user on this machine.</summary>
[UnsupportedOSPlatform("windows")]
public sealed class RealServerTests : IClassFixture<SshdFixture>, IDisposable
{
    private static readonly byte[] Mark = [0xEF, 0xBB, 0xBF];
    private static readonly UserNames NoNames = UserNames.None;

    private readonly SshdFixture sshd;
    private readonly string work = Directory.CreateTempSubdirectory("nibbles-real-").FullName;
    private readonly string known;

    public RealServerTests(SshdFixture sshd)
    {
        this.sshd = sshd;
        known = Path.Combine(work, "known_hosts");
    }

    public void Dispose()
    {
        // A folder a test made read-only is made writable again so it can go.
        foreach (string folder in Directory.EnumerateDirectories(work, "*", SearchOption.AllDirectories).Append(work))
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        Directory.Delete(work, recursive: true);
    }

    private RemoteLogin Login(Func<HostKeyQuestion, Task<bool>>? trust = null) =>
        new(sshd.Connection, SshdFixture.Passphrase, _ => Task.FromResult<string?>(null), trust ?? (_ => Task.FromResult(true)),
            new KnownHosts([known], []), RemoteTiming.KeepAlive);

    private async Task<IRemoteLink> LinkAsync()
    {
        IRemoteLink link = new SshNetLinks().Make(sshd.Connection);
        await link.ConnectAsync(Login());
        return link;
    }

    private static async Task<SaveOutcome> SaveAsync(IRemoteLink link, string path, byte[] bytes) =>
        await SafeSave.SaveAsync(link, path, bytes, NoNames);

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

    private static void Hard(string existing, string made)
    {
        ProcessStartInfo start = new("ln") { UseShellExecute = false };
        foreach (string argument in new[] { existing, made })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    private string Make(string name, byte[] bytes, UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)
    {
        string path = Path.Combine(work, name);
        File.WriteAllBytes(path, bytes);
        File.SetUnixFileMode(path, mode);
        return path;
    }

    private IEnumerable<string> Leftovers(string folder) =>
        Directory.EnumerateFileSystemEntries(folder).Where(entry => Path.GetFileName(entry).Contains(".nibbles-", StringComparison.Ordinal));

    // ---- R9: one login ----

    [SshdFact]
    public async Task One_login_for_a_page_ten_listings_two_files_and_a_save()
    {
        string first = Make("first.txt", Encoding.UTF8.GetBytes("one\n"));
        string second = Make("second.txt", Encoding.UTF8.GetBytes("two\n"));
        int before = sshd.Accepted;
        using RemoteSessions sessions = new(new SshNetLinks(), _ => Task.FromResult<RemoteLogin?>(Login()));

        RemoteSession page = sessions.Acquire(sshd.Connection);
        RemoteSession file = sessions.Acquire(sshd.Connection);
        await page.Ready;
        for (int listing = 0; listing < 10; listing++)
        {
            Assert.NotEmpty(await page.RunAsync(link => link.ListAsync(work)));
        }
        byte[] one = await file.RunAsync(link => link.ReadAsync(first, RemoteLimits.LargestFile));
        byte[] two = await file.RunAsync(link => link.ReadAsync(second, RemoteLimits.LargestFile));
        await file.RunAsync(link => SafeSave.SaveAsync(link, first, "one, saved\n"u8.ToArray(), NoNames));

        Assert.Equal(RemoteState.Connected, page.State);
        Assert.Equal("one\n", Encoding.UTF8.GetString(one));
        Assert.Equal("two\n", Encoding.UTF8.GetString(two));
        Assert.Equal("one, saved\n", File.ReadAllText(first));
        Assert.True(SpinWait.SpinUntil(() => sshd.Accepted > before, TimeSpan.FromSeconds(10)), "sshd's log: " + sshd.Log);
        Assert.True(sshd.Accepted - before == 1, $"{sshd.Accepted - before} logins accepted, not 1. sshd's log: {sshd.Log}");
        Assert.StartsWith("/", page.Home, StringComparison.Ordinal);
    }

    // ---- R12: the secret is held only for the login ----

    [SshdFact]
    public async Task The_link_holds_no_secret_once_it_is_connected_and_still_lists()
    {
        using IRemoteLink link = await LinkAsync();

        // The link keeps the login only to check a host's key again, and that copy has no secret.
        foreach (System.Reflection.FieldInfo field in link.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
        {
            Assert.False(field.GetValue(link) is RemoteLogin { Secret: not null }, $"{field.Name} holds the login's secret");
        }
        Assert.NotEmpty(await link.ListAsync(work));
    }

    // ---- the link, as SSH.NET gives it ----

    [SshdFact]
    public async Task A_listing_and_stat_tell_files_folders_and_links_as_the_server_has_them()
    {
        string target = Make("target.txt", "x"u8.ToArray());
        string folder = Path.Combine(work, "inner");
        Directory.CreateDirectory(folder);
        File.CreateSymbolicLink(Path.Combine(work, "to-file"), target);
        File.CreateSymbolicLink(Path.Combine(work, "to-folder"), folder);
        File.CreateSymbolicLink(Path.Combine(work, "dangling"), Path.Combine(work, "nothing"));
        using IRemoteLink link = await LinkAsync();

        IReadOnlyList<RemoteEntry> listing = await link.ListAsync(work);

        Dictionary<string, RemoteEntry> byName = listing.ToDictionary(entry => entry.Name);
        Assert.Equal(RemoteKind.File, byName["target.txt"].Kind);
        Assert.Equal(RemoteKind.Folder, byName["inner"].Kind);
        Assert.Equal(RemoteKind.Link, byName["to-file"].Kind);
        Assert.False(byName["to-file"].LeadsToFolder);
        Assert.Equal(RemoteKind.Link, byName["to-folder"].Kind);
        Assert.True(byName["to-folder"].LeadsToFolder);
        Assert.False(byName["dangling"].LeadsToFolder);
        Assert.DoesNotContain(listing, entry => entry.Name is "." or "..");
        Assert.Equal(Convert.ToInt32(Stat("%a", target), 8), byName["target.txt"].Mode);
        Assert.Equal(uint.Parse(Stat("%u", target)), byName["target.txt"].Uid);
        Assert.Equal(RemoteKind.Link, (await link.StatAsync(Path.Combine(work, "to-file"), follow: false)).Kind);
        Assert.Equal(RemoteKind.File, (await link.StatAsync(Path.Combine(work, "to-file"), follow: true)).Kind);
        Assert.Equal(Path.GetFullPath(folder), await link.CanonicalFolderAsync(Path.Combine(work, "to-folder")));
        Assert.True(await link.HasPosixRenameAsync());
    }

    [SshdFact]
    public async Task A_file_too_long_is_refused_before_it_is_read_and_a_missing_one_is_not_found()
    {
        string big = Make("big.bin", new byte[2048]);
        using IRemoteLink link = await LinkAsync();

        RemoteFailure tooLarge = await Assert.ThrowsAsync<RemoteFailure>(() => link.ReadAsync(big, 1024));
        RemoteFailure missing = await Assert.ThrowsAsync<RemoteFailure>(() => link.ReadAsync(Path.Combine(work, "nope"), 1024));

        Assert.Equal(RemoteFailureKind.TooLarge, tooLarge.Kind);
        Assert.Equal(RemoteFailureKind.NotFound, missing.Kind);
    }

    // ---- R12: the host key ----

    [SshdFact]
    public async Task An_unknown_key_is_asked_once_and_remembered_and_a_changed_one_is_refused()
    {
        int asked = 0;
        Func<HostKeyQuestion, Task<bool>> trust = _ =>
        {
            asked++;
            return Task.FromResult(true);
        };
        using (IRemoteLink first = new SshNetLinks().Make(sshd.Connection))
        {
            await first.ConnectAsync(Login(trust));
        }
        using (IRemoteLink second = new SshNetLinks().Make(sshd.Connection))
        {
            await second.ConnectAsync(Login(trust));
        }

        Assert.Equal(1, asked);
        Assert.Contains(sshd.HostKeyPublic.Split(' ')[1], File.ReadAllText(known), StringComparison.Ordinal);

        // The same server now shows a key that is not the one on file.
        string type = sshd.HostKeyPublic.Split(' ')[0];
        File.WriteAllText(known, $"[127.0.0.1]:{sshd.Port} {type} {Convert.ToBase64String(Encoding.ASCII.GetBytes("another key"))}\n");
        using IRemoteLink changed = new SshNetLinks().Make(sshd.Connection);

        RemoteFailure refused = await Assert.ThrowsAsync<RemoteFailure>(() => changed.ConnectAsync(Login(trust)));

        Assert.Equal(RemoteFailureKind.HostChanged, refused.Kind);
        Assert.Equal(1, asked);
    }

    [SshdFact]
    public async Task An_unknown_key_that_is_declined_stops_the_login()
    {
        using IRemoteLink link = new SshNetLinks().Make(sshd.Connection);

        RemoteFailure refused = await Assert.ThrowsAsync<RemoteFailure>(() => link.ConnectAsync(Login(_ => Task.FromResult(false))));

        Assert.Equal(RemoteFailureKind.HostUnknownDeclined, refused.Kind);
        Assert.False(File.Exists(known));
    }

    [SshdFact]
    public async Task A_wrong_passphrase_is_refused_and_says_why()
    {
        using IRemoteLink link = new SshNetLinks().Make(sshd.Connection);
        RemoteLogin wrong = Login() with { Secret = "not the passphrase" };

        RemoteFailure refused = await Assert.ThrowsAsync<RemoteFailure>(() => link.ConnectAsync(wrong));

        Assert.Equal(RemoteFailureKind.Refused, refused.Kind);
        Assert.NotEmpty(refused.Message);
    }

    // ---- R16: the swap ----

    [SshdFact]
    public async Task A_save_swaps_a_new_inode_keeps_the_mode_and_leaves_the_text_whole()
    {
        // 0640 with setgid: the special bit is copied too, which the library can set.
        string path = Make("swap.txt", Encoding.UTF8.GetBytes("old\n"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.SetGroup);
        string inode = Stat("%i", path);
        Assert.Equal("2640", Stat("%a", path));
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, path, Encoding.UTF8.GetBytes("new text\n"));

        Assert.True(outcome.Swapped, $"in place because {outcome.Reason}: {outcome.Detail}");
        Assert.NotEqual(inode, Stat("%i", path));
        Assert.Equal("2640", Stat("%a", path));
        Assert.Equal("new text\n", File.ReadAllText(path));
        Assert.Empty(Leftovers(work));
    }

    [SshdFact]
    public async Task A_link_is_written_in_place_and_still_points_where_it_did()
    {
        string target = Make("real.txt", Encoding.UTF8.GetBytes("old\n"));
        string linked = Path.Combine(work, "alias.txt");
        File.CreateSymbolicLink(linked, target);
        string inode = Stat("%i", target);
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, linked, Encoding.UTF8.GetBytes("through the link\n"));

        Assert.False(outcome.Swapped);
        Assert.Equal(InPlaceReason.Link, outcome.Reason);
        Assert.Equal(target, new FileInfo(linked).LinkTarget);
        Assert.Equal(inode, Stat("%i", target));
        Assert.Equal("through the link\n", File.ReadAllText(target));
        Assert.Empty(Leftovers(work));
    }

    [SshdFact]
    public async Task A_folder_made_read_only_writes_in_place_and_leaves_no_nibbles_file()
    {
        string folder = Path.Combine(work, "locked");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "file.txt");
        File.WriteAllText(path, "old\n");
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        string inode = Stat("%i", path);
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, path, Encoding.UTF8.GetBytes("new\n"));

        Assert.False(outcome.Swapped);
        Assert.Equal(InPlaceReason.Folder, outcome.Reason);
        Assert.True(outcome.NoBackup);
        Assert.Equal(inode, Stat("%i", path));
        Assert.Equal("new\n", File.ReadAllText(path));
        Assert.Empty(Leftovers(folder));
    }

    [SshdFact]
    public async Task A_second_hard_link_is_split_by_the_swap()
    {
        // Q13's accepted cost: SFTP shows no link count, so the swap cannot see the second name and leaves it the old file.
        string path = Make("one.txt", Encoding.UTF8.GetBytes("old\n"));
        string other = Path.Combine(work, "two.txt");
        Hard(path, other);
        Assert.Equal(Stat("%i", path), Stat("%i", other));
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, path, Encoding.UTF8.GetBytes("new\n"));

        Assert.True(outcome.Swapped);
        Assert.Equal("new\n", File.ReadAllText(path));
        Assert.Equal("old\n", File.ReadAllText(other));
        Assert.NotEqual(Stat("%i", path), Stat("%i", other));
    }

    // ---- R17: no save corrupts the file ----

    private static byte[] WithMarkAndCrlf(string second) =>
        [.. Mark, .. Encoding.UTF8.GetBytes($"line one\r\n{second}\r\nline three  \r\nno final newline")];

    [SshdFact]
    public async Task A_file_with_a_mark_and_crlf_comes_back_the_same_but_the_edited_line_swapped()
    {
        string path = Make("bom.txt", WithMarkAndCrlf("line two"));
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, path, WithMarkAndCrlf("line 2, edited"));

        Assert.True(outcome.Swapped);
        Assert.Equal(WithMarkAndCrlf("line 2, edited"), File.ReadAllBytes(path));
        Assert.Equal(Mark, File.ReadAllBytes(path)[..3]);
    }

    [SshdFact]
    public async Task A_file_with_a_mark_and_crlf_comes_back_the_same_but_the_edited_line_in_place()
    {
        string folder = Path.Combine(work, "in-place");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "bom.txt");
        File.WriteAllBytes(path, WithMarkAndCrlf("line two"));
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, path, WithMarkAndCrlf("line 2, edited"));

        Assert.False(outcome.Swapped);
        Assert.Equal(WithMarkAndCrlf("line 2, edited"), File.ReadAllBytes(path));
    }

    [SshdFact]
    public async Task In_place_through_a_link_in_a_read_only_folder_the_bytes_are_right_and_the_link_stays()
    {
        string target = Make("deep-target.txt", WithMarkAndCrlf("line two"));
        string folder = Path.Combine(work, "links");
        Directory.CreateDirectory(folder);
        string linked = Path.Combine(folder, "alias.txt");
        File.CreateSymbolicLink(linked, target);
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, linked, WithMarkAndCrlf("line 2, edited"));

        Assert.Equal(InPlaceReason.Link, outcome.Reason);
        Assert.True(outcome.NoBackup);
        Assert.Equal(WithMarkAndCrlf("line 2, edited"), File.ReadAllBytes(target));
        Assert.Equal(target, new FileInfo(linked).LinkTarget);
        Assert.Empty(Leftovers(folder));
        Assert.Empty(Leftovers(work));
    }

    [SshdFact]
    public async Task A_file_that_got_shorter_is_cut_to_length_and_keeps_its_owner_and_mode()
    {
        string folder = Path.Combine(work, "short");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "long.txt");
        File.WriteAllText(path, new string('x', 5000));
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        string owner = Stat("%u:%g", path);
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, path, Encoding.UTF8.GetBytes("short\n"));

        Assert.False(outcome.Swapped);
        Assert.Equal("short\n", File.ReadAllText(path));
        Assert.Equal(6, new FileInfo(path).Length);
        Assert.Equal(owner, Stat("%u:%g", path));
        Assert.Equal("604", Stat("%a", path));
    }

    [SshdFact]
    public async Task In_place_with_a_backup_beside_the_file_leaves_none_after_a_good_save_and_never_empties_the_file()
    {
        // The folder is writable (so there is a backup) and the swap is not tried: the file is a link to it.
        string target = Make("backed.txt", Encoding.UTF8.GetBytes("old text that is longer than the new\n"));
        string linked = Path.Combine(work, "alias-backed.txt");
        File.CreateSymbolicLink(linked, target);
        using IRemoteLink link = await LinkAsync();

        SaveOutcome outcome = await SaveAsync(link, linked, Encoding.UTF8.GetBytes("new\n"));

        Assert.False(outcome.NoBackup);
        Assert.Null(outcome.Left);
        Assert.Equal("new\n", File.ReadAllText(target));
        Assert.Empty(Leftovers(work));
    }

    // ---- changing files: rename, delete, upload, download ----

    private RemoteSessions Sessions() =>
        new(new SshNetLinks(), _ => Task.FromResult<RemoteLogin?>(Login()));

    private static ClashPolicy Answer(ClashChoice choice) => new(_ => Task.FromResult(new ClashAnswer(choice)));

    [SshdFact]
    public async Task Rename_refuses_a_taken_name()
    {
        string one = Make("one.txt", Encoding.UTF8.GetBytes("one"));
        string two = Make("two.txt", Encoding.UTF8.GetBytes("two"));
        string alias = Path.Combine(work, "alias.txt");
        File.CreateSymbolicLink(alias, two);
        using IRemoteLink link = await LinkAsync();

        RemoteFailure taken = await Assert.ThrowsAsync<RemoteFailure>(() => link.RenameAsync(one, two));
        RemoteFailure gone = await Assert.ThrowsAsync<RemoteFailure>(() => link.RenameAsync(Path.Combine(work, "nothing"), Path.Combine(work, "free")));
        await link.RenameAsync(one, Path.Combine(work, "free.txt"));

        Assert.Equal(RemoteFailureKind.Exists, taken.Kind);
        Assert.Equal(RemoteFailureKind.NotFound, gone.Kind);
        Assert.Equal("two", File.ReadAllText(two));
        Assert.Equal("one", File.ReadAllText(Path.Combine(work, "free.txt")));
        Assert.False(File.Exists(one));

        // A link is renamed as a link: what it leads to stays where it is.
        await link.RenameAsync(alias, Path.Combine(work, "alias-moved.txt"));

        Assert.Equal(two, new FileInfo(Path.Combine(work, "alias-moved.txt")).LinkTarget);
        Assert.False(File.Exists(alias) || new FileInfo(alias).LinkTarget is not null);
        Assert.Equal("two", File.ReadAllText(two));
    }

    [SshdFact]
    public async Task A_folder_and_what_it_holds_is_deleted_and_a_links_target_is_kept()
    {
        string kept = Path.Combine(work, "kept");
        Directory.CreateDirectory(kept);
        File.WriteAllText(Path.Combine(kept, "stays.txt"), "stays");
        string tree = Path.Combine(work, "tree");
        Directory.CreateDirectory(Path.Combine(tree, "deep"));
        File.WriteAllText(Path.Combine(tree, "a.txt"), "a");
        File.WriteAllText(Path.Combine(tree, "deep", "b.txt"), "b");
        File.CreateSymbolicLink(Path.Combine(tree, "alias"), kept);
        File.CreateSymbolicLink(Path.Combine(tree, "file-link"), Path.Combine(kept, "stays.txt"));
        using RemoteSessions sessions = Sessions();
        RemoteSession session = sessions.Acquire(sshd.Connection);

        TreeCount count = await RemoteTree.CountAsync(session, tree);
        int deleted = await RemoteTree.DeleteAsync(session, [tree], null);

        Assert.Equal(new TreeCount(4, 1), count);
        Assert.Equal(6, deleted);
        Assert.False(Directory.Exists(tree));
        Assert.True(File.Exists(Path.Combine(kept, "stays.txt")));
    }

    [SshdFact]
    public async Task An_upload_is_swapped_in_whole_and_a_stopped_one_leaves_nothing()
    {
        string source = Path.Combine(work, "source.bin");
        byte[] bytes = new byte[RemoteLimits.TransferPiece * 40];
        new Random(3).NextBytes(bytes);
        File.WriteAllBytes(source, bytes);
        string whole = Path.Combine(work, "whole");
        string stopped = Path.Combine(work, "stopped");
        Directory.CreateDirectory(whole);
        Directory.CreateDirectory(stopped);
        using RemoteSessions sessions = Sessions();
        RemoteSession session = sessions.Acquire(sshd.Connection);
        using CancellationTokenSource stop = new();

        TransferReport done = await Transfer.RunAsync(new LocalSide(), new RemoteSide(session), [source], whole, Answer(ClashChoice.Cancel), null);
        TransferReport cut = await Transfer.RunAsync(new LocalSide(), new RemoteSide(session), [source], stopped, Answer(ClashChoice.Cancel),
            new Stopper(stop, RemoteLimits.TransferPiece * 3), stop.Token);

        Assert.Equal(1, done.Copied);
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(whole, "source.bin")));
        Assert.Empty(Leftovers(whole));
        Assert.True(cut.Stopped);
        Assert.Empty(Directory.EnumerateFileSystemEntries(stopped));
    }

    [SshdFact]
    public async Task A_replaced_upload_keeps_the_mode()
    {
        string target = Make("replaced.txt", Encoding.UTF8.GetBytes("old\n"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.SetGroup);
        string inode = Stat("%i", target);
        string folder = Path.Combine(work, "up");
        Directory.CreateDirectory(folder);
        string source = Path.Combine(folder, "replaced.txt");
        File.WriteAllText(source, "new text\n");
        using RemoteSessions sessions = Sessions();
        RemoteSession session = sessions.Acquire(sshd.Connection);

        TransferReport report = await Transfer.RunAsync(new LocalSide(), new RemoteSide(session), [source], work, Answer(ClashChoice.Replace), null);

        Assert.Equal(1, report.Copied);
        Assert.Equal("new text\n", File.ReadAllText(target));
        Assert.Equal("2640", Stat("%a", target));
        Assert.NotEqual(inode, Stat("%i", target));
        Assert.Empty(Leftovers(work));
    }

    [SshdFact]
    public async Task A_download_is_written_whole()
    {
        byte[] bytes = new byte[RemoteLimits.TransferPiece * 2 + 11];
        new Random(5).NextBytes(bytes);
        string remoteFile = Make("down.bin", bytes);
        string into = Path.Combine(work, "got");
        Directory.CreateDirectory(into);
        using RemoteSessions sessions = Sessions();
        RemoteSession session = sessions.Acquire(sshd.Connection);

        TransferReport report = await Transfer.RunAsync(new RemoteSide(session), new LocalSide(), [remoteFile], into, Answer(ClashChoice.Cancel), null);

        Assert.Equal(1, report.Copied);
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(into, "down.bin")));
        Assert.Equal([Path.Combine(into, "down.bin")], Directory.EnumerateFileSystemEntries(into));
    }

    // ---- running a script in the server's terminal (server scripts ledger, R1, R3, R4, R10) ----

    /// <summary>A terminal logged in to the fixture's sshd as the app logs in (<c>ssh</c> with <see cref="Ssh.Arguments"/>, no
    /// remote command), its passphrase and its host question answered by a helper script as the app's own helper does.</summary>
    private sealed class TerminalLogin : IAsyncDisposable
    {
        private readonly SshdFixture sshd;
        private readonly TerminalSession session = new(250, 50);

        private TerminalLogin(SshdFixture sshd)
        {
            this.sshd = sshd;
            session.Exited += (_, code) => ExitCode = code;
        }

        /// <summary>How the login ended, once it has.</summary>
        public int? ExitCode { get; private set; }

        public TerminalSession Session => session;

        public static async Task<TerminalLogin> OpenAsync(SshdFixture sshd, string work)
        {
            string helper = Path.Combine(work, "askpass.sh");
            File.WriteAllText(helper, $"#!/bin/sh\ncase \"$1\" in\n  *passphrase*) echo '{SshdFixture.Passphrase}' ;;\n  *yes/no*|*fingerprint*) echo yes ;;\n  *) echo ;;\nesac\n");
            File.SetUnixFileMode(helper, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            TerminalLogin login = new(sshd);
            await login.session.StartAsync(work, Ssh.Find(folder: null), Ssh.Arguments(sshd.Connection),
                new Dictionary<string, string> { ["SSH_ASKPASS"] = helper, ["SSH_ASKPASS_REQUIRE"] = "force" });
            Assert.True(await login.session.ReadyAsync(TimeSpan.FromMilliseconds(400), TimeSpan.FromSeconds(30)), "the login to be ready");
            return login;
        }

        /// <summary>Everything the terminal shows, its scrollback too.</summary>
        public string Seen() =>
            string.Join('\n', session.Screen.Scrollback.Select(line => line.Text().TrimEnd()).Concat(session.Screen.Lines.Select(line => line.Text().TrimEnd())));

        /// <summary>Waits, the window's thread free to feed the screen (the session posts its output there), until the screen
        /// shows what the pattern finds.</summary>
        public async Task<string> UntilAsync(string pattern, string what)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(30);
            System.Text.RegularExpressions.Match found = System.Text.RegularExpressions.Match.Empty;
            while (!(found = System.Text.RegularExpressions.Regex.Match(Seen(), pattern, System.Text.RegularExpressions.RegexOptions.Multiline)).Success)
            {
                Assert.True(DateTime.UtcNow < end, $"Waited 30 s for {what} (running: {session.IsRunning}, exit code: {ExitCode}). The terminal showed:\n{Seen().Trim()}");
                await Nibbles.Tests.Window.Headless.Pass(TimeSpan.FromMilliseconds(20));
            }
            return found.Value;
        }

        public async ValueTask DisposeAsync()
        {
            await session.DisposeAsync();
            // The host question was answered yes: take the entry ssh kept for this port away again.
            if (Sshd.KeyTool is { } tool)
            {
                ProcessStartInfo start = new(tool) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
                foreach (string argument in new[] { "-R", $"[127.0.0.1]:{sshd.Connection.Port}" })
                {
                    start.ArgumentList.Add(argument);
                }
                using Process? forget = Process.Start(start);
                forget?.WaitForExit();
            }
        }
    }

    private string Script(string folder, string name, string body, UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute)
    {
        string path = Path.Combine(folder, name);
        Directory.CreateDirectory(folder);
        File.WriteAllText(path, "#!/bin/sh\n" + body);
        File.SetUnixFileMode(path, mode);
        return path;
    }

    [SshdFact]
    public Task A_script_runs_in_its_folder_through_its_shebang_and_shows_its_output_and_exit_code() => Nibbles.Tests.Window.Headless.Run(async () =>
    {
        string folder = Path.Combine(work, "job folder");
        Script(folder, "show.sh", "pwd\necho \"zero=$0\"\nfor a in \"$@\"; do echo \"arg=[$a]\"; done\nexit 3\n");
        await using TerminalLogin login = await TerminalLogin.OpenAsync(sshd, work);

        login.Session.TypeLine(RemoteRun.Line(folder, "show.sh", "one \"two words\""));
        await login.UntilAsync(@"\[finished with exit code \d+\]", "the script to end");

        string seen = login.Seen();
        Assert.Contains($"\n{folder}\n", "\n" + seen + "\n", StringComparison.Ordinal);
        Assert.Contains("zero=./show.sh", seen, StringComparison.Ordinal);
        Assert.Contains("arg=[one]", seen, StringComparison.Ordinal);
        Assert.Contains("arg=[two words]", seen, StringComparison.Ordinal);
        Assert.Contains("[finished with exit code 3]", seen, StringComparison.Ordinal);
    });

    [SshdFact]
    public Task Ctrl_C_stops_the_script_and_the_shell_stays() => Nibbles.Tests.Window.Headless.Run(async () =>
    {
        string folder = Path.Combine(work, "wait");
        Script(folder, "wait.sh", "echo started\nsleep 60\n");
        await using TerminalLogin login = await TerminalLogin.OpenAsync(sshd, work);
        login.Session.TypeLine(RemoteRun.Line(folder, "wait.sh", string.Empty));
        await login.UntilAsync("^started$", "the script to start");

        login.Session.Write("\x03");
        // The script dies of SIGINT (128 + 2); the line's subshell outlives it and says so, which a bare typed line would
        // not (bash drops the rest of it), and the login stays in the script's folder.
        await login.UntilAsync(@"\[finished with exit code 130\]", "the stopped script's exit line");
        login.Session.TypeLine("echo still-here; pwd");

        await login.UntilAsync("^still-here$", "the shell to answer after Ctrl+C");
        await login.UntilAsync($"^{System.Text.RegularExpressions.Regex.Escape(folder)}$", "the shell to be in the script's folder");
        Assert.True(login.Session.IsRunning, "the login is still open");
    });

    [SshdFact]
    public Task A_prompt_is_answered_through_the_terminal() => Nibbles.Tests.Window.Headless.Run(async () =>
    {
        string folder = Path.Combine(work, "ask");
        Script(folder, "ask.sh", "printf 'name? '\nread -r name\necho \"hello=[$name]\"\n");
        await using TerminalLogin login = await TerminalLogin.OpenAsync(sshd, work);

        login.Session.TypeLine(RemoteRun.Line(folder, "ask.sh", string.Empty));
        await login.UntilAsync(@"^name\?$", "the script to ask");
        login.Session.TypeLine("web one");
        await login.UntilAsync(@"\[finished with exit code \d+\]", "the script to end");

        Assert.Contains("hello=[web one]", login.Seen(), StringComparison.Ordinal);
        Assert.Contains("[finished with exit code 0]", login.Seen(), StringComparison.Ordinal);
    });

    [SshdFact]
    public Task Arguments_are_expanded_by_the_servers_shell() => Nibbles.Tests.Window.Headless.Run(async () =>
    {
        string folder = Path.Combine(work, "args");
        Script(folder, "args.sh", "for a in \"$@\"; do echo \"arg=[$a]\"; done\n");
        File.WriteAllText(Path.Combine(folder, "f1"), "1");
        File.WriteAllText(Path.Combine(folder, "f2"), "2");
        await using TerminalLogin login = await TerminalLogin.OpenAsync(sshd, work);

        login.Session.TypeLine(RemoteRun.Line(folder, "args.sh", "$HOME \"b c\" *"));
        await login.UntilAsync(@"\[finished with exit code \d+\]", "the script to end");

        string seen = login.Seen();
        Assert.Contains($"arg=[{Environment.GetEnvironmentVariable("HOME")}]", seen, StringComparison.Ordinal);
        Assert.Contains("arg=[b c]", seen, StringComparison.Ordinal);
        foreach (string name in new[] { "args.sh", "f1", "f2" })
        {
            Assert.Contains($"arg=[{name}]", seen, StringComparison.Ordinal);
        }
        Assert.Contains("[finished with exit code 0]", seen, StringComparison.Ordinal);
    });

    [SshdFact]
    public async Task Make_Executable_is_read_back_as_the_mode()
    {
        string plain = Make("plain.sh", [0x23], UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        string mine = Make("mine.sh", [0x23], UnixFileMode.UserRead | UnixFileMode.UserWrite);
        string special = Make("special.sh", [0x23], UnixFileMode.SetUser | UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
        using IRemoteLink link = await LinkAsync();
        foreach (string path in new[] { plain, mine, special })
        {
            RemoteEntry before = await link.StatAsync(path, follow: false);
            await link.SetModeAsync(path, RemoteRun.WithRun(before.Mode));
        }

        Assert.Equal("755", Stat("%a", plain));
        Assert.Equal("700", Stat("%a", mine));
        Assert.Equal("4750", Stat("%a", special));
        Assert.Equal(0x1ED, (await link.StatAsync(plain, follow: false)).Mode);
    }

    [SshdFact]
    public Task A_second_run_is_typed_into_the_same_login() => Nibbles.Tests.Window.Headless.Run(async () =>
    {
        string folder = Path.Combine(work, "again");
        // The script's parent is the run's subshell, new each run; the login's shell is the subshell's parent.
        Script(folder, "who.sh", "echo \"parent=$(ps -o ppid= -p \"$PPID\" | tr -d ' ')\"\n");
        await using TerminalLogin login = await TerminalLogin.OpenAsync(sshd, work);
        int? process = login.Session.ProcessId;

        login.Session.TypeLine(RemoteRun.Line(folder, "who.sh", string.Empty));
        await login.UntilAsync(@"\[finished with exit code \d+\]", "the first run");
        login.Session.TypeLine(RemoteRun.Line(folder, "who.sh", string.Empty));
        await login.UntilAsync(@"(?s)\[finished with exit code 0\].*\[finished with exit code 0\]", "the second run");

        string[] parents = [.. System.Text.RegularExpressions.Regex.Matches(login.Seen(), @"^parent=(\d+)$", System.Text.RegularExpressions.RegexOptions.Multiline).Select(match => match.Groups[1].Value)];
        Assert.Equal(2, parents.Length);
        Assert.Equal(parents[0], parents[1]);
        Assert.Equal(process, login.Session.ProcessId);
        Assert.True(login.Session.IsRunning);
    });

    /// <summary>Stops the transfer once this many bytes have gone.</summary>
    private sealed class Stopper(CancellationTokenSource stop, long after) : IProgress<TransferProgress>
    {
        public void Report(TransferProgress value)
        {
            if (value.BytesDone >= after)
            {
                stop.Cancel();
            }
        }
    }
}
