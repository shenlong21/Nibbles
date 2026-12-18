using System.Diagnostics;
using Xunit;
using Nibbles.Core.Scripts;

namespace Nibbles.UnitTests;

public sealed class ShellsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-shell-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    [Theory]
    [InlineData("a.ps1", ShellType.PowerShell)]
    [InlineData("a.SH", ShellType.GitBash)]
    [InlineData("a.bash", ShellType.GitBash)]
    [InlineData("a.md", null)]
    [InlineData("a.psm1", null)]
    public void ScriptsRunInTheirShell(string name, ShellType? expected) => Assert.Equal(expected, Shells.ForScript(name));

    [Fact]
    public void ABashSelectionHasNoMarkAndNoCarriageReturns()
    {
        string path = Shells.WriteSelection(ShellType.GitBash, folder, "echo a\r\necho b");

        Assert.Equal("echo a\necho b\n"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void APowerShellSelectionHasAMark()
    {
        string path = Shells.WriteSelection(ShellType.PowerShell, folder, "'é'");

        Assert.Equal([0xEF, 0xBB, 0xBF], File.ReadAllBytes(path)[..3]);
    }

    [Fact]
    public void A_bash_run_ends_with_the_finished_line()
    {
        Assert.Equal("[finished with exit code ", Shells.FinishedLine);
        if (Shells.Run(ShellType.GitBash, "/x/a.sh") is { } command)
        {
            Assert.Contains($"echo \"{Shells.FinishedLine}$?]\"", command.Arguments[2], StringComparison.Ordinal);
        }
    }

    /// <summary>Runs the real shells (without their interactive part), on a path full of characters a shell would read.</summary>
    [Theory]
    [InlineData(ShellType.PowerShell, ".ps1", "'ran-ok'")]
    [InlineData(ShellType.GitBash, ".sh", "echo ran-ok\n")]
    public async Task AScriptWithAnAwkwardPathRuns(ShellType type, string extension, string content)
    {
        string awkward = Directory.CreateDirectory(Path.Combine(folder, "it's $x & (y) ;z")).FullName;
        string script = Path.Combine(awkward, "a b" + extension);
        File.WriteAllText(script, content);
        LaunchCommand command = Shells.Run(type, script)!;
        ProcessStartInfo start = new(command.Program) { RedirectStandardOutput = true, RedirectStandardInput = true };
        foreach (string argument in command.Arguments.Where(argument => argument != "-NoExit"))
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        string output = await process.StandardOutput.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(60));

        Assert.Contains("ran-ok", output);
    }
}
