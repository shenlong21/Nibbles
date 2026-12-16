using System.Security.Cryptography;
using System.Text;
using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class KnownHostsTests : IDisposable
{
    private static readonly byte[] KeyA = Encoding.ASCII.GetBytes("key-a");
    private static readonly byte[] KeyB = Encoding.ASCII.GetBytes("key-b");
    private const string Ed = "ssh-ed25519";
    private const string Rsa = "ssh-rsa";

    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-known-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private string Write(string name, params string[] lines)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllText(path, string.Join("\n", lines) + "\n");
        return path;
    }

    private static string B64(byte[] key) => Convert.ToBase64String(key);

    private KnownHosts Hosts(params string[] userLines) => new([Write("known_hosts", userLines)], []);

    [Fact]
    public void A_plain_name_with_the_same_key_is_known_and_a_stranger_is_unknown()
    {
        KnownHosts hosts = Hosts($"example.com {Ed} {B64(KeyA)} a comment");

        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Known, hosts.Check("EXAMPLE.com", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("other.com", 22, Ed, KeyA).Status);
    }

    [Fact]
    public void A_port_other_than_22_is_written_in_brackets()
    {
        KnownHosts hosts = Hosts($"[example.com]:2222 {Ed} {B64(KeyA)}", $"example.com {Ed} {B64(KeyB)}");

        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 2222, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 22, Ed, KeyB).Status);
        Assert.Equal(HostKeyStatus.Changed, hosts.Check("example.com", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("example.com", 2223, Ed, KeyA).Status);
    }

    [Fact]
    public void Another_key_of_the_same_type_is_changed_with_its_file_and_line()
    {
        string path = Write("known_hosts", "# first", $"other.com {Ed} {B64(KeyB)}", $"example.com {Ed} {B64(KeyA)}");
        KnownHosts hosts = new([path], []);

        HostKeyCheck check = hosts.Check("example.com", 22, Ed, KeyB);

        Assert.Equal(HostKeyStatus.Changed, check.Status);
        Assert.Equal(path, check.File);
        Assert.Equal(3, check.Line);
    }

    [Fact]
    public void A_key_of_another_type_is_unknown_not_changed()
    {
        KnownHosts hosts = Hosts($"example.com {Rsa} {B64(KeyA)}");

        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("example.com", 22, Ed, KeyB).Status);
    }

    [Fact]
    public void Several_keys_for_a_host_are_each_known()
    {
        KnownHosts hosts = Hosts($"example.com {Rsa} {B64(KeyA)}", $"example.com {Ed} {B64(KeyB)}");

        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 22, Rsa, KeyA).Status);
        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 22, Ed, KeyB).Status);
        Assert.Equal([Rsa, Ed], hosts.TypesFor("example.com", 22));
        Assert.Empty(hosts.TypesFor("nobody.com", 22));
    }

    [Fact]
    public void A_hashed_name_matches_by_its_hmac_with_the_port_form()
    {
        byte[] salt = Encoding.ASCII.GetBytes("0123456789abcdefghij");
        string Hash(string name) => $"|1|{B64(salt)}|{B64(HMACSHA1.HashData(salt, Encoding.UTF8.GetBytes(name)))}";
        KnownHosts hosts = Hosts($"{Hash("example.com")} {Ed} {B64(KeyA)}", $"{Hash("[example.com]:2200")} {Ed} {B64(KeyB)}");

        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Known, hosts.Check("example.com", 2200, Ed, KeyB).Status);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("another.com", 22, Ed, KeyA).Status);
    }

    [Fact]
    public void Patterns_match_with_wildcards_and_a_negation_takes_a_name_out()
    {
        KnownHosts hosts = Hosts($"*.example.com,!secret.example.com,10.0.0.? {Ed} {B64(KeyA)}");

        Assert.Equal(HostKeyStatus.Known, hosts.Check("web.example.com", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Known, hosts.Check("10.0.0.7", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("secret.example.com", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("10.0.0.17", 22, Ed, KeyA).Status);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("example.org", 22, Ed, KeyA).Status);
    }

    [Fact]
    public void A_revoked_key_is_refused_and_a_certificate_authority_line_is_skipped()
    {
        KnownHosts hosts = Hosts(
            $"example.com {Ed} {B64(KeyA)}",
            $"@revoked example.com {Ed} {B64(KeyA)}",
            $"@cert-authority example.com {Ed} {B64(KeyB)}");

        Assert.Equal(HostKeyStatus.Revoked, hosts.Check("example.com", 22, Ed, KeyA).Status);
        // The authority's key is not the host's key: it makes nothing known, and nothing changed.
        Assert.Equal(HostKeyStatus.Changed, hosts.Check("example.com", 22, Ed, KeyB).Status);
        Assert.Equal(HostKeyStatus.Unknown, new KnownHosts([Write("ca", $"@cert-authority example.com {Ed} {B64(KeyB)}")], []).Check("example.com", 22, Ed, KeyB).Status);
    }

    [Fact]
    public void The_systems_file_is_read_and_the_user_file_is_the_one_written()
    {
        string system = Write("ssh_known_hosts", $"corp.example {Ed} {B64(KeyA)}");
        string user = Path.Combine(folder, "user", "known_hosts");
        KnownHosts hosts = new([user], [system]);

        Assert.Equal(HostKeyStatus.Known, hosts.Check("corp.example", 22, Ed, KeyA).Status);
        hosts.Add("new.example", 22, Ed, KeyB);

        Assert.True(File.Exists(user));
        Assert.Equal(HostKeyStatus.Known, hosts.Check("new.example", 22, Ed, KeyB).Status);
        Assert.DoesNotContain("new.example", File.ReadAllText(system), StringComparison.Ordinal);
    }

    [Fact]
    public void Add_keeps_every_line_there_and_appends_one_plain_line()
    {
        string original = $"# my servers\r\nold.example {Rsa} {B64(KeyA)} home\r\n\r\n|1|c2FsdA==|aGFzaA== {Ed} {B64(KeyB)}";
        string path = Path.Combine(folder, "known_hosts");
        File.WriteAllText(path, original);
        KnownHosts hosts = new([path], []);

        hosts.Add("example.com", 2222, Ed, KeyA);

        string after = File.ReadAllText(path);
        Assert.StartsWith(original + "\n", after, StringComparison.Ordinal);
        Assert.Equal($"[example.com]:2222 {Ed} {B64(KeyA)}\n", after[(original.Length + 1)..]);
    }

    [Fact]
    public void Add_makes_the_ssh_folder_when_it_is_missing()
    {
        string user = Path.Combine(folder, ".ssh", "known_hosts");

        new KnownHosts([user], []).Add("example.com", 22, Ed, KeyA);

        Assert.Equal($"example.com {Ed} {B64(KeyA)}\n", File.ReadAllText(user));
    }

    [Fact]
    public void The_fingerprint_is_sha256_in_base64_without_padding()
    {
        string expected = "SHA256:" + Convert.ToBase64String(SHA256.HashData(KeyA)).TrimEnd('=');

        Assert.Equal(expected, KnownHosts.Fingerprint(KeyA));
        Assert.DoesNotContain('=', KnownHosts.Fingerprint(KeyA));
    }

    [Fact]
    public async Task An_unknown_key_is_asked_once_and_added_a_changed_one_is_refused_without_asking()
    {
        KnownHosts hosts = Hosts();
        Connection connection = new(Guid.NewGuid(), "box", "example.com", 22, "me");
        int asked = 0;
        RemoteLogin login = new(connection, null, _ => Task.FromResult<string?>(null), _ =>
        {
            asked++;
            return Task.FromResult(true);
        }, hosts, RemoteTiming.KeepAlive);

        await login.AcceptHostAsync(Ed, KeyA);
        await login.AcceptHostAsync(Ed, KeyA);
        RemoteFailure changed = await Assert.ThrowsAsync<RemoteFailure>(() => login.AcceptHostAsync(Ed, KeyB));

        Assert.Equal(1, asked);
        Assert.Equal(RemoteFailureKind.HostChanged, changed.Kind);
        Assert.Contains("REMOTE HOST IDENTIFICATION HAS CHANGED", changed.Message, StringComparison.Ordinal);
        Assert.Contains("known_hosts:2", changed.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_declined_unknown_key_adds_nothing()
    {
        KnownHosts hosts = Hosts();
        Connection connection = new(Guid.NewGuid(), "box", "example.com", 22, "me");
        RemoteLogin login = new(connection, null, _ => Task.FromResult<string?>(null), _ => Task.FromResult(false), hosts, RemoteTiming.KeepAlive);

        RemoteFailure declined = await Assert.ThrowsAsync<RemoteFailure>(() => login.AcceptHostAsync(Ed, KeyA));

        Assert.Equal(RemoteFailureKind.HostUnknownDeclined, declined.Kind);
        Assert.Equal(HostKeyStatus.Unknown, hosts.Check("example.com", 22, Ed, KeyA).Status);
    }
}
