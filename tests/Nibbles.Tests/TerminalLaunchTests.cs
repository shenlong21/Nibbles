using System.Text;
using Nibbles.Terminal;
using Porta.Pty;
using Xunit;

namespace Nibbles.Tests;

/// <summary>A program started in a terminal gets its arguments as they were given: an ssh connection, a script run, a
/// shell's options.</summary>
public sealed class TerminalLaunchTests
{
    private static readonly string[] Ssh = ["-p", "22", "-l", "admin", "-i", "/keys/a key.pem", "--", "10.0.0.5"];

    [Fact]
    public void WindowsTakesOneQuotedCommandLineAndElsewhereEachArgumentIsApart()
    {
        (string program, string[] commandLine) = TerminalSession.Launch("ssh", Ssh);

        Assert.Equal("ssh", program);
        Assert.Equal(OperatingSystem.IsWindows() ? ["-p 22 -l admin -i \"/keys/a key.pem\" -- 10.0.0.5"] : Ssh, commandLine);
    }

    /// <summary>The whole way through a pseudo-terminal, as a connection starts ssh: a shell prints each argument it was
    /// given in brackets. (On Windows the program splits its one command line itself; the test above holds that.)</summary>
    [Fact]
    public async Task AProgramStartedInAPseudoTerminalOffWindowsGetsEachArgumentWhole()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        (string program, string[] commandLine) = TerminalSession.Launch("/bin/sh", ["-c", "printf '[%s]' \"$@\"", "sh", .. Ssh]);
        using IPtyConnection pty = await PtyProvider.SpawnAsync(new PtyOptions
        {
            Name = "Nibbles tests",
            Cols = 200,
            Rows = 10,
            Cwd = Path.GetTempPath(),
            App = program,
            CommandLine = commandLine,
            Environment = new Dictionary<string, string>(),
        }, CancellationToken.None);

        string output = await Task.Run(() =>
        {
            StringBuilder read = new();
            byte[] buffer = new byte[4096];
            int count;
            while (!read.ToString().Contains("[10.0.0.5]", StringComparison.Ordinal) && (count = pty.ReaderStream.Read(buffer)) > 0)
            {
                read.Append(Encoding.UTF8.GetString(buffer, 0, count));
            }
            return read.ToString();
        }).WaitAsync(TimeSpan.FromSeconds(20));

        Assert.Contains("[-p][22][-l][admin][-i][/keys/a key.pem][--][10.0.0.5]", output, StringComparison.Ordinal);
    }
}
