using System.Diagnostics;
using Nibbles.Core.Files;
using Nibbles.Core.Programs;
using Nibbles.Core.SourceControl;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class GitCloneTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-clone-").FullName;
    private readonly TrustedFolders trust = Trusting.Folders();

    public void Dispose()
    {
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("https://example.invalid/owner/name.git", "name")]
    [InlineData("git@example.invalid:owner/name", "name")]
    [InlineData("git@example.invalid:name.git/", "name")]
    [InlineData("https://example.invalid/..", "")]
    [InlineData("", "")]
    public void The_folder_is_named_after_the_address(string address, string name) => Assert.Equal(name, GitClone.NameFrom(address));

    [Fact]
    public async Task A_repository_is_cloned_into_a_new_folder()
    {
        string source = Directory.CreateDirectory(Path.Combine(folder, "source")).FullName;
        Run(source, "init", "-q");
        File.WriteAllText(Path.Combine(source, "a.txt"), "x");
        Run(source, "add", "a.txt");
        Run(source, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "first");
        string target = Path.Combine(folder, "copy");
        trust.Trust(source);

        await GitClone.CloneAsync(source, target, new Progress<string>(), CancellationToken.None, trust, openFolder: null);

        Assert.True(File.Exists(Path.Combine(target, "a.txt")));
    }

    [Fact]
    public async Task A_clone_that_fails_leaves_nothing_and_says_why()
    {
        string target = Path.Combine(folder, "copy");

        GitException failed = await Assert.ThrowsAsync<GitException>(() =>
            GitClone.CloneAsync(Path.Combine(folder, "not-there"), target, new Progress<string>(), CancellationToken.None, trust, openFolder: null));

        Assert.Contains("not-there", failed.Message);
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public async Task A_folder_with_something_in_it_is_not_cloned_over()
    {
        File.WriteAllText(Path.Combine(folder, "mine.txt"), "x");

        await Assert.ThrowsAsync<GitException>(() =>
            GitClone.CloneAsync("https://example.invalid/a.git", folder, new Progress<string>(), CancellationToken.None, trust, openFolder: null));

        Assert.True(File.Exists(Path.Combine(folder, "mine.txt")));
    }

    [Fact]
    public async Task A_clone_is_ended_only_after_10_minutes_in_which_Git_said_nothing()
    {
        HeldTime time = new();
        FakeGit fake = new(Path.Combine(folder, "fake"));
        fake.Tell("hang=clone");
        string target = Path.Combine(folder, "copy");
        Heard heard = new();

        Task running = GitClone.CloneAsync("https://example.invalid/a.git", target, heard, CancellationToken.None, trust, openFolder: null,
            new GitLimits { Clock = time, SearchPath = fake.Folder });
        await fake.Reached("clone");
        for (int line = 1; line <= 2; line++)
        {
            // Longer than the limit in all, and never silent for the whole of it.
            time.Pass(TimeSpan.FromMinutes(9));
            fake.Say();
            await Task.Run(() => Fake.Until(() => heard.Lines.Count == line, "Git's line"));
        }
        time.Pass(TimeSpan.FromMinutes(10));

        GitEndedException ended = await Assert.ThrowsAsync<GitEndedException>(() => running);
        Assert.Equal(ChildEnd.SaidNothing, ended.Why);
        Assert.Equal("Git said nothing for 10 minutes, and was ended.", ended.Message);
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public async Task A_git_planted_in_the_open_folder_does_not_clone()
    {
        FakeGit planted = new(Path.Combine(folder, "open"));

        GitException failed = await Assert.ThrowsAsync<GitException>(() => GitClone.CloneAsync("https://example.invalid/a.git",
            Path.Combine(folder, "copy"), new Heard(), CancellationToken.None, trust, planted.Folder, new GitLimits { SearchPath = planted.Folder }));

        Assert.Contains("Git was not found", failed.Message);
        Assert.False(File.Exists(Path.Combine(planted.Folder, "git.calls")));
    }

    [Fact]
    public async Task What_a_clone_starts_in_turn_is_not_looked_for_in_the_open_folder()
    {
        FakeGit fake = new(Path.Combine(folder, "fake"));
        fake.Tell("fail=clone");
        string open = Directory.CreateDirectory(Path.Combine(folder, "open")).FullName;

        using (OnThePath.With(open))
        {
            await Assert.ThrowsAsync<GitException>(() => GitClone.CloneAsync("https://example.invalid/a.git",
                Path.Combine(folder, "elsewhere", "copy"), new Heard(), CancellationToken.None, trust, open, new GitLimits { SearchPath = fake.Folder }));
        }

        Assert.DoesNotContain(open, fake.Searched(), Paths.Comparer);
        Assert.NotEmpty(fake.Searched());
    }

    [Fact]
    public async Task A_clone_that_is_cancelled_says_so_and_leaves_nothing()
    {
        FakeGit fake = new(Path.Combine(folder, "fake"));
        fake.Tell("hang=clone");
        string target = Path.Combine(folder, "copy");
        using CancellationTokenSource stop = new();

        Task running = GitClone.CloneAsync("https://example.invalid/a.git", target, new Progress<string>(), stop.Token, trust, openFolder: null,
            new GitLimits { SearchPath = fake.Folder });
        int id = await fake.Reached("clone");
        stop.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
        Assert.False(Fake.Runs(id), "Git went on after the cancel.");
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public async Task The_user_and_password_of_an_address_are_never_written_to_the_crash_log()
    {
        FakeGit fake = new(Path.Combine(folder, "fake"));
        fake.Tell("fail=clone");
        GitLimits limits = new() { SearchPath = fake.Folder };
        Heard heard = new();
        foreach (string address in new[]
        {
            "https://carol-4411:p%40ss-w0rd-7731@example.invalid/a.git",
            "https://tok3n-alone-9920@example.invalid/a.git",
            "git@example.invalid:owner/name.git",
            "https://dave:8841/9907-22@example.invalid/a.git",
        })
        {
            GitException failed = await Assert.ThrowsAsync<GitException>(() =>
                GitClone.CloneAsync(address, Path.Combine(folder, "copy"), heard, CancellationToken.None, trust, openFolder: null, limits));

            // The progress Git wrote over is no part of why it failed.
            Assert.Equal("remote: counting 100%\nfatal: told to fail clone", failed.Message);
        }
        Assert.Contains("remote: counting 1%", heard.Lines);

        CrashLog.Write("b", "test", new InvalidOperationException(
            "said carol-4411 with p%40ss-w0rd-7731, that is p@ss-w0rd-7731, then tok3n-alone-9920, or 8841/9907-22; run git again"), false, folder);

        string log = File.ReadAllText(Path.Combine(folder, CrashLog.FileName));
        Assert.Contains("said (hidden) with (hidden), that is (hidden), then (hidden), or (hidden); run git again", log);
    }

    private sealed class Heard : IProgress<string>
    {
        private readonly List<string> lines = [];

        public IReadOnlyList<string> Lines
        {
            get
            {
                lock (lines)
                {
                    return [.. lines];
                }
            }
        }

        public void Report(string value)
        {
            lock (lines)
            {
                lines.Add(value);
            }
        }
    }

    [Fact]
    public void Git_is_never_left_waiting_for_an_answer()
    {
        ProcessStartInfo start = new("git");
        start.Environment.Remove("SSH_ASKPASS");

        GitPrompts.Refuse(start);

        Assert.Equal("0", start.Environment["GIT_TERMINAL_PROMPT"]);
        Assert.Equal("force", start.Environment["SSH_ASKPASS_REQUIRE"]);
        Assert.Contains("ssh-agent", GitPrompts.Explain("git@host: Permission denied (publickey)."));
    }

    private static void Run(string folder, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = folder };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.WaitForExit();
    }
}
