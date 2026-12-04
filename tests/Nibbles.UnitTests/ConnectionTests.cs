using Xunit;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;

namespace Nibbles.UnitTests;

public sealed class ConnectionTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-conn-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    private static Connection Server(string? key = null, string host = "10.0.0.5", string user = "admin", int port = 22) =>
        new(Guid.NewGuid(), "web", host, port, user, key);

    [Fact]
    public async Task ConnectionsAreKeptPerFolderWithTheSecretOutOfTheirFile()
    {
        string file = Path.Combine(folder, "store", "connections.json");
        ConnectionStore store = new(file);
        Connection saved = Server() with { Secret = "keyring:" };
        if (OperatingSystem.IsWindows())
        {
            saved = saved with { Secret = await Secrets.SaveAsync(saved, "hunter2-é", SecretPlace.Windows) };
        }

        store.Save(@"C:\work\one", saved);

        Assert.DoesNotContain("hunter2", File.ReadAllText(file));
        Assert.Equal(saved, Assert.Single(new ConnectionStore(file).For(@"C:\work\one\")));
        Assert.Equal(Paths.IgnoreCase, new ConnectionStore(file).For(@"c:\WORK\one").Count == 1);
        Assert.Empty(store.For(@"C:\work\two"));
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal("hunter2-é", await Secrets.RevealAsync(saved));
        }

        store.Save(@"C:\work\one", saved with { Name = "renamed" });
        Assert.Equal("renamed", Assert.Single(store.For(@"C:\work\one")).Name);
        store.Delete(@"C:\work\one", saved.Id);
        Assert.Empty(store.For(@"C:\work\one"));
    }

    [Fact]
    public void ADamagedStoreIsNeverWrittenOver()
    {
        string file = Path.Combine(folder, "connections.json");
        File.WriteAllText(file, "{ not json");

        Assert.Throws<IOException>(() => new ConnectionStore(file).Save(folder, Server()));
        Assert.Equal("{ not json", File.ReadAllText(file));
    }

    [Theory]
    [InlineData("-oProxyCommand=calc", "admin")]
    [InlineData("host name", "admin")]
    [InlineData("host", "-l")]
    [InlineData("host", "a\"b")]
    [InlineData("", "admin")]
    public void ANameSshWouldReadAsSomethingElseIsRefused(string host, string user) =>
        Assert.NotNull(Server(host: host, user: user).Problem());

    [Fact]
    public void TheHostFollowsTheEndOfOptionsAndNoSecretIsAnArgument()
    {
        Connection connection = Server(port: 2222) with { Secret = "keyring:" };

        IReadOnlyList<string> arguments = Ssh.Arguments(connection);

        Assert.Equal(["-p", "2222", "-l", "admin", "-o", "PreferredAuthentications=password,keyboard-interactive", "--", "10.0.0.5"], arguments);
    }

    [Theory]
    [InlineData(false, "admin@10.0.0.5's password: ", PromptKind.SavedSecret)]
    [InlineData(false, "(admin@10.0.0.5) Password: ", PromptKind.SavedSecret)]
    [InlineData(false, "(admin@10.0.0.5) Verification code: ", PromptKind.Other)]
    [InlineData(false, "other@elsewhere's password: ", PromptKind.Other)]
    [InlineData(false, "Enter passphrase for key 'id': ", PromptKind.Other)]
    [InlineData(false, "Are you sure you want to continue connecting (yes/no/[fingerprint])? ", PromptKind.TrustHost)]
    [InlineData(false, "(admin@10.0.0.5) Continue (yes/no)? ", PromptKind.Other)]
    [InlineData(true, "Enter passphrase for key 'C:\\k\\id': ", PromptKind.SavedSecret)]
    [InlineData(true, "(admin@10.0.0.5) Enter passphrase for key 'id': ", PromptKind.Other)]
    [InlineData(true, "admin@10.0.0.5's password: ", PromptKind.Other)]
    public void TheSavedSecretGoesOnlyToItsOwnPrompt(bool key, string prompt, PromptKind expected) =>
        Assert.Equal(expected, Ssh.Classify(Server(key ? "id" : null), prompt));

    [Fact]
    public void AnUnencryptedSecretIsKeptInAFileOnlyItsOwnerCanRead()
    {
        SecretFile secrets = new(Path.Combine(folder, "secrets", "secrets.json"));
        Guid one = Guid.NewGuid(), two = Guid.NewGuid();

        secrets.Write(one, "hunter2");
        secrets.Write(two, "swordfish");
        secrets.Remove(two);

        Assert.Equal("hunter2", secrets.Read(one));
        Assert.Null(secrets.Read(two));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(secrets.Path));
        }
    }

    [Theory]
    [InlineData("keyring:", SecretPlace.Keyring)]
    [InlineData("file:", SecretPlace.File)]
    [InlineData("AQAAANCMnd8BFdERjHoAwE/Cl+s=", SecretPlace.Windows)]
    public void ASavedSecretSaysWhereItIs(string saved, SecretPlace place)
    {
        Assert.Equal(place, Secrets.PlaceOf(saved));
        Assert.Equal(place != SecretPlace.Windows || OperatingSystem.IsWindows(), Secrets.Readable(saved));
    }
}
