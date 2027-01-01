using System.Diagnostics;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>The staged lines worked out from what Git itself says, against a real repository.</summary>
public sealed class StagedTextTests : IAsyncLifetime
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-staged-").FullName;
    private Git git = null!;

    private string FilePath => Path.Combine(folder, "a.txt");

    public async Task InitializeAsync()
    {
        Run("init", "-q", "--initial-branch=main");
        Run("config", "core.autocrlf", "false");
        git = (await Git.OpenAsync(Trusting.Folders().Trust(folder)))!;
    }

    public Task DisposeAsync()
    {
        // Git's objects are read-only.
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
        Directory.Delete(folder, true);
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData("one\ntwo\nthree\n", "one\n2\nthree\n")]
    [InlineData("one\ntwo\nthree\n", "zero\none\ntwo\nthree\nfour\n")]
    [InlineData("one\ntwo\nthree\n", "two\n")]
    [InlineData("one\ntwo\nthree\n", "")]
    [InlineData("", "one\ntwo\n")]
    [InlineData("one\ntwo", "one\ntwo\n")]
    [InlineData("one\ntwo\n", "one\ntwo")]
    [InlineData("one\ntwo", "one")]
    [InlineData("one\n-- two\n++ three\n\\ four\n@@ -1 +1 @@\n", "one\n-- 2\n++ 3\n\\ 4\n@@ -1 +2 @@\n")]
    [InlineData("one\r\ntwo\r\nthree\r\n", "one\r\n2\r\nthree\r\n")]
    [InlineData("one\ntwo\nthree\n", "one\r\ntwo\r\nthree\r\n")]
    [InlineData("\uFEFFone\ntwo\n", "\uFEFF1\ntwo\nthree\n")]
    [InlineData("\uFEFFone\ntwo\n", "\uFEFFzero\none\ntwo\n")]
    [InlineData("one\ntwo\n", "one\ntwo\n")]
    public async Task TheStagedLinesAreFoundFromTheDiff(string staged, string now)
    {
        await Stage(staged);
        File.WriteAllText(FilePath, now);

        StagedText found = StagedText.From(now.TrimStart('\uFEFF'), await git.FileDiffAsync(FilePath))!;

        Assert.Equal(found.LinesOf(staged.TrimStart('\uFEFF')), found.Lines);
    }

    /// <summary>Stored with one line ending and on disk with another, it differs from what is staged only where Git says so.</summary>
    [Fact]
    public async Task LineEndingsGitConvertsAreNoDifference()
    {
        Run("config", "core.autocrlf", "true");
        await Stage("one\r\ntwo\r\nthree\r\n");
        string now = "one\r\n2\r\nthree\r\nfour\r\n";
        File.WriteAllText(FilePath, now);

        StagedText found = StagedText.From(now, await git.FileDiffAsync(FilePath))!;

        Assert.Equal(["one", "two", "three"], found.Lines);
        Assert.Equal(["one", "2", "three", "four"], found.LinesOf(now));
    }

    /// <summary>Git's output is read as UTF-8, which a file in another encoding is not.</summary>
    [Fact]
    public async Task ALineInAnotherEncodingIsNoFault()
    {
        System.Text.Encoding western = TextFile.Encodings[^1];
        File.WriteAllBytes(FilePath, western.GetBytes("été\ntwo\nhiver é\n"));
        await git.StageAllAsync();
        File.WriteAllBytes(FilePath, western.GetBytes("été\ntwo é\nhiver é\n"));

        StagedText found = StagedText.From("été\ntwo é\nhiver é\n", await git.FileDiffAsync(FilePath))!;

        Assert.Equal(["été", "two", "hiver é"], found.Lines);
    }

    [Fact]
    public async Task AFileGitDoesNotKeepHasNoStagedLines()
    {
        await Stage("one\n");
        string other = Path.Combine(folder, "other.txt");
        File.WriteAllText(other, "one\n");

        Assert.Null(StagedText.From("one\n", await git.FileDiffAsync(other)));
    }

    [Fact]
    public async Task ABinaryFileAndADiffOfAnotherTextGiveNone()
    {
        await Stage("one\ntwo\n");
        File.WriteAllText(FilePath, "one\n2\n");
        Assert.Null(StagedText.From("one\nanother\n", await git.FileDiffAsync(FilePath)));
        Assert.Null(StagedText.From(string.Empty, await git.FileDiffAsync(FilePath)));

        File.WriteAllText(FilePath, "one\0\n");
        Assert.Null(StagedText.From("one\0\n", await git.FileDiffAsync(FilePath)));
    }

    private async Task Stage(string text)
    {
        File.WriteAllText(FilePath, text);
        await git.StageAllAsync();
    }

    private void Run(params string[] arguments)
    {
        using Process process = Process.Start(new ProcessStartInfo("git", arguments) { WorkingDirectory = folder, RedirectStandardError = true })!;
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error);
    }
}
