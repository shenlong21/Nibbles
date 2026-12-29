using System.Diagnostics;
using Xunit;
using Nibbles.Core.Remote;

namespace Nibbles.Tests;

/// <summary>OpenSSH asking the built app for a passphrase: needs the app (nibbles.exe, nibbles) beside the tests, which only this project has.</summary>
public sealed class AskPassTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-askpass-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    /// <summary>The whole way round with OpenSSH itself: it runs the built app as its helper to unlock a key.</summary>
    [Theory]
    [InlineData("correct horse é", true)]
    [InlineData(null, false)]
    public async Task OpenSshGetsThePassphraseThroughTheApp(string? answer, bool unlocks)
    {
        // Beside ssh: on Windows its own folder (System32\OpenSSH) need not be on the PATH.
        string keygen = Path.Combine(Path.GetDirectoryName(Ssh.Find(folder: null))!, OperatingSystem.IsWindows() ? "ssh-keygen.exe" : "ssh-keygen");
        string key = Path.Combine(folder, "id");
        Assert.Equal(0, await Run(keygen, ["-q", "-t", "ed25519", "-N", "correct horse é", "-C", "test", "-f", key], []));
        List<string> asked = [];
        using AskPass askPass = new(prompt =>
        {
            asked.Add(prompt);
            return Task.FromResult(answer);
        });

        int exit = await Run(keygen, ["-y", "-f", key], askPass.Variables(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "nibbles.exe" : "nibbles")));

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
