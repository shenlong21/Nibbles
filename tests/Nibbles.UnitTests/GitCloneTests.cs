using System.Diagnostics;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class GitCloneTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-clone-").FullName;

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

        await GitClone.CloneAsync(source, target, new Progress<string>(), CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(target, "a.txt")));
    }

    [Fact]
    public async Task A_clone_that_fails_leaves_nothing_and_says_why()
    {
        string target = Path.Combine(folder, "copy");

        GitException failed = await Assert.ThrowsAsync<GitException>(() =>
            GitClone.CloneAsync(Path.Combine(folder, "not-there"), target, new Progress<string>(), CancellationToken.None));

        Assert.Contains("not-there", failed.Message);
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public async Task A_folder_with_something_in_it_is_not_cloned_over()
    {
        File.WriteAllText(Path.Combine(folder, "mine.txt"), "x");

        await Assert.ThrowsAsync<GitException>(() =>
            GitClone.CloneAsync("https://example.invalid/a.git", folder, new Progress<string>(), CancellationToken.None));

        Assert.True(File.Exists(Path.Combine(folder, "mine.txt")));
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

    [Theory]
    [InlineData("12", 12, 1)]
    [InlineData(" 12:5 ", 12, 5)]
    [InlineData("12,5", 12, 5)]
    [InlineData("12:", 12, 1)]
    public void A_line_and_column_are_read(string typed, int line, int column) => Assert.Equal((line, column), LinePlace.Of(typed));

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("-1")]
    [InlineData("1:2:3")]
    public void What_names_no_place_is_none(string typed) => Assert.Null(LinePlace.Of(typed));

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
