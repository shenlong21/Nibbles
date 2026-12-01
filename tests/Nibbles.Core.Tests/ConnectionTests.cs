using System.Diagnostics;
using Xunit;

namespace Nibbles.Core.Tests;

public sealed class ConnectionTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-conn-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    private static Connection Server(string? key = null, string host = "10.0.0.5", string user = "admin", int port = 22) =>
        new(Guid.NewGuid(), "web", host, port, user, key);

    [Fact]
    public void ConnectionsAreKeptPerFolderWithTheSecretEncrypted()
    {
        string file = Path.Combine(folder, "store", "connections.json");
        ConnectionStore store = new(file);
        Connection saved = Server() with { Secret = Secrets.Protect("hunter2-é") };

        store.Save(@"C:\work\one", saved);

        Assert.DoesNotContain("hunter2", File.ReadAllText(file));
        Assert.Equal(saved, Assert.Single(new ConnectionStore(file).For(@"c:\WORK\one\")));
        Assert.Empty(store.For(@"C:\work\two"));
        Assert.Equal("hunter2-é", Secrets.Reveal(saved.Secret!));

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
        Connection connection = Server(port: 2222) with { Secret = Secrets.Protect("hunter2") };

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

    /// <summary>The whole way round with OpenSSH itself: it runs the built app as its helper to unlock a key.</summary>
    [Theory]
    [InlineData("correct horse é", true)]
    [InlineData(null, false)]
    public async Task OpenSshGetsThePassphraseThroughTheApp(string? answer, bool unlocks)
    {
        string keygen = Path.Combine(Path.GetDirectoryName(Ssh.Find())!, "ssh-keygen.exe");
        string key = Path.Combine(folder, "id");
        Assert.Equal(0, await Run(keygen, ["-q", "-t", "ed25519", "-N", "correct horse é", "-C", "test", "-f", key], []));
        List<string> asked = [];
        using AskPass askPass = new(prompt =>
        {
            asked.Add(prompt);
            return Task.FromResult(answer);
        });

        int exit = await Run(keygen, ["-y", "-f", key], askPass.Variables(Path.Combine(AppContext.BaseDirectory, "nibbles.exe")));

        Assert.Equal(unlocks, exit == 0);
        Assert.StartsWith("Enter passphrase", asked.First());
    }

    private static async Task<int> Run(string program, string[] arguments, Dictionary<string, string> variables)
    {
        ProcessStartInfo start = new(program) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        foreach ((string name, string value) in variables)
        {
            start.Environment[name] = value;
        }
        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(60));
        await Task.WhenAll(output, error);
        return process.ExitCode;
    }
}
