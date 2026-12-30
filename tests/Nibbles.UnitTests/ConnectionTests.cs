using Xunit;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;

namespace Nibbles.UnitTests;

public sealed class ConnectionTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-conn-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    /// <summary>A path from the file system's root, as this system writes one.</summary>
    private static string Rooted(params string[] parts) => Path.Combine([Path.GetPathRoot(Path.GetTempPath())!, .. parts]);

    private static Connection Server(string? key = null, string host = "10.0.0.5", string user = "admin", int port = 22) =>
        new(Guid.NewGuid(), "web", host, port, user, key);

    [Fact]
    public async Task ConnectionsAreKeptPerFolderWithTheSecretOutOfTheirFile()
    {
        string file = Path.Combine(folder, "store", "connections.json");
        ConnectionStore store = new(file);
        // Every view that lists them hears of a change once it is in the file.
        List<int> heard = [];
        store.Changed += () => heard.Add(store.For(Rooted("work", "one")).Count);
        Connection saved = Server() with { Secret = "keyring:" };
        if (OperatingSystem.IsWindows())
        {
            saved = saved with { Secret = await Secrets.SaveAsync(saved, "hunter2-é", SecretPlace.Windows) };
        }

        string one = Rooted("work", "one");
        store.Save(one, saved);

        Assert.DoesNotContain("hunter2", File.ReadAllText(file));
        // The same folder with a separator at its end, and in other letters where the file system ignores case.
        Assert.Equal(saved, Assert.Single(new ConnectionStore(file).For(one + Path.DirectorySeparatorChar)));
        Assert.Equal(Paths.IgnoreCase, new ConnectionStore(file).For(one.ToUpperInvariant()).Count == 1);
        Assert.Empty(store.For(Rooted("work", "two")));
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal("hunter2-é", await Secrets.RevealAsync(saved));
        }

        store.Save(one, saved with { Name = "renamed" });
        Assert.Equal("renamed", Assert.Single(store.For(one)).Name);
        store.Delete(one, saved.Id);
        Assert.Empty(store.For(one));
        Assert.Equal([1, 1, 0], heard);
    }

    [Fact]
    public void A_window_with_no_folder_has_a_list_of_its_own_and_a_change_goes_to_the_list_that_holds_it()
    {
        string file = Path.Combine(folder, "connections.json"), work = Rooted("work");
        ConnectionStore store = new(file);
        int heard = 0;
        store.Changed += () => heard++;
        Connection loose = Server(), kept = Server();
        store.Save(work, kept);
        store.Save(null, loose);

        Assert.True(store.Update(loose with { RunsUnasked = true }));
        Assert.False(store.Update(Server()));

        ConnectionStore back = new(file);
        Assert.Equal(loose with { RunsUnasked = true }, Assert.Single(back.For(null)));
        Assert.Equal(kept, Assert.Single(back.For(work)));
        Assert.Equal(3, heard);
        back.Delete(null, loose.Id);
        Assert.Empty(back.For(null));
        Assert.Single(back.For(work));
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

        Assert.Equal(["-p", "2222", "-l", "admin", "-o", "ServerAliveInterval=30", "-o", "PreferredAuthentications=password,keyboard-interactive", "--", "10.0.0.5"], arguments);
    }

    [Fact]
    public void An_old_connection_without_the_field_asks()
    {
        string file = Path.Combine(folder, "old.json");
        Guid id = Guid.NewGuid();
        string work = Rooted("work");
        File.WriteAllText(file, "{\"" + Paths.Key(work).Replace("\\", "\\\\", StringComparison.Ordinal) + "\":[{\"Id\":\"" + id
            + "\",\"Name\":\"web\",\"Host\":\"h\",\"Port\":22,\"User\":\"u\",\"KeyFile\":null,\"Secret\":null}]}");
        ConnectionStore store = new(file);

        Assert.False(Assert.Single(store.For(work)).RunsUnasked);

        store.Save(work, Server() with { RunsUnasked = true });
        Assert.Contains(new ConnectionStore(file).For(work), saved => saved.RunsUnasked);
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
