using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class AtomicFileTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-save").FullName;

    public void Dispose()
    {
        foreach (string file in Directory.EnumerateFiles(folder))
        {
            File.SetAttributes(file, FileAttributes.Normal);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        Directory.Delete(folder, true);
    }

    [Theory]
    [InlineData(0b111_101_101)]
    [InlineData(0b110_000_000)]
    [InlineData(0b110_100_000)]
    public void A_save_keeps_the_files_permissions(int bits)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        UnixFileMode mode = (UnixFileMode)bits;
        string path = Path.Combine(folder, "run.sh");
        AtomicFile.Write(path, "before");
        File.SetUnixFileMode(path, mode);

        AtomicFile.Write(path, "after");

        Assert.Equal("after", File.ReadAllText(path));
        Assert.True(mode == File.GetUnixFileMode(path), $"A {mode} file became {File.GetUnixFileMode(path)} by a save");
    }

    [Fact]
    public void A_save_through_a_symbolic_link_writes_the_file_it_names_and_the_link_stays()
    {
        string target = Path.Combine(folder, "real.conf");
        string link = Path.Combine(folder, "link.conf");
        AtomicFile.Write(target, "before");
        try
        {
            File.CreateSymbolicLink(link, target);
        }
        catch (Exception refused) when (refused is UnauthorizedAccessException or IOException)
        {
            // Windows makes links only for an administrator or in Developer Mode; Linux CI holds this.
            return;
        }

        AtomicFile.Write(link, "after");

        Assert.NotNull(new FileInfo(link).LinkTarget);
        Assert.Equal("after", File.ReadAllText(target));
        Assert.Equal(2, Directory.GetFileSystemEntries(folder).Length);
    }

    [Fact]
    public void A_save_of_a_file_another_hard_link_names_is_seen_under_both_names()
    {
        string one = Path.Combine(folder, "one.txt");
        string two = Path.Combine(folder, "two.txt");
        AtomicFile.Write(one, "before");
        HardLink(two, one);
        Assert.Equal(2u, FileLinks.Count(one));

        AtomicFile.Write(one, "after, and longer than before");
        AtomicFile.Write(two, "short");

        Assert.Equal("short", File.ReadAllText(one));
        Assert.Equal(2u, FileLinks.Count(one));
        Assert.Equal(2, Directory.GetFiles(folder).Length);
    }

    [Fact]
    public void A_secret_another_hard_link_names_is_made_its_owners_alone_and_setuid_stays()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        string secret = Path.Combine(folder, "secret");
        AtomicFile.Write(secret, "before");
        File.SetUnixFileMode(secret, (UnixFileMode)0b110_100_100);
        HardLink(Path.Combine(folder, "secret-too"), secret);

        AtomicFile.Write(secret, "after"u8, ownerOnly: true);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(secret));

        string tool = Path.Combine(folder, "tool");
        AtomicFile.Write(tool, "before");
        UnixFileMode setuid = UnixFileMode.SetUser | (UnixFileMode)0b111_101_101;
        File.SetUnixFileMode(tool, setuid);

        AtomicFile.Write(tool, "after");

        Assert.Equal(setuid, File.GetUnixFileMode(tool));
    }

    [Fact]
    public void A_hard_linked_file_another_program_holds_for_a_moment_is_still_written()
    {
        string path = Path.Combine(folder, "linked.txt");
        AtomicFile.Write(path, "before");
        HardLink(Path.Combine(folder, "linked-too.txt"), path);
        // Held as a reader that lets nobody write: Windows refuses the write in place until it lets go.
        FileStream held = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        Thread released = new(() =>
        {
            Thread.Sleep(100);
            held.Dispose();
        });
        released.Start();

        AtomicFile.Write(path, "after");

        released.Join();
        Assert.Equal("after", File.ReadAllText(Path.Combine(folder, "linked-too.txt")));
    }

    [Fact]
    public void A_read_only_file_is_refused_at_once_and_left_as_it_was()
    {
        string path = Path.Combine(folder, "locked.txt");
        AtomicFile.Write(path, "before");
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(path, FileAttributes.ReadOnly);
        }
        else if (Environment.IsPrivilegedProcess)
        {
            // root may write any file.
            return;
        }
        else
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        }
        System.Diagnostics.Stopwatch took = System.Diagnostics.Stopwatch.StartNew();

        Assert.Throws<UnauthorizedAccessException>(() => AtomicFile.Write(path, "after"));

        // The attempts a held file is given add up to 450 ms of waiting; a read-only one is not held.
        Assert.True(took.ElapsedMilliseconds < 400, $"Refusing a read-only file took {took.ElapsedMilliseconds} ms");
        Assert.Equal("before", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder));
    }

    /// <summary>A second name for a file: .NET has no call for it, so the system's own command makes it.</summary>
    private static void HardLink(string link, string target)
    {
        System.Diagnostics.ProcessStartInfo start = OperatingSystem.IsWindows()
            ? new(Path.Combine(Environment.SystemDirectory, "cmd.exe")) { ArgumentList = { "/c", "mklink", "/H", link, target } }
            : new("/bin/ln") { ArgumentList = { target, link } };
        start.RedirectStandardOutput = true;
        start.UseShellExecute = false;
        using System.Diagnostics.Process made = System.Diagnostics.Process.Start(start)!;
        made.StandardOutput.ReadToEnd();
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
    }

    [Fact]
    public void A_file_another_program_holds_for_a_moment_is_still_written()
    {
        string path = Path.Combine(folder, "a.txt");
        AtomicFile.Write(path, "before");
        // Held as a reader that lets nobody remove the file holds it: Windows refuses to swap a new one in.
        FileStream held = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        // A thread of its own: one from the pool may come too late while every other test is running.
        Thread released = new(() =>
        {
            Thread.Sleep(100);
            held.Dispose();
        });
        released.Start();

        AtomicFile.Write(path, "after");

        released.Join();
        Assert.Equal("after", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder));
    }
}
