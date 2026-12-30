using Nibbles.Core.Files;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PathLookTests
{
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task A_file_a_folder_and_what_is_not_there_are_told_apart()
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-look-").FullName;
        try
        {
            string file = Path.Combine(folder, "a.txt");
            File.WriteAllText(file, "x");
            PathLook look = new();

            Assert.Equal(PathFound.Folder, await look.AskAsync(folder, Soon));
            Assert.Equal(PathFound.File, await look.AskAsync(file, Soon));
            Assert.Equal(PathFound.Missing, await look.AskAsync(Path.Combine(folder, "gone"), Soon));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public async Task A_path_that_does_not_answer_is_given_up_after_the_limit_and_asked_once()
    {
        HeldTime time = new();
        using ManualResetEventSlim answers = new();
        int asked = 0;
        PathLook look = new(_ =>
        {
            Interlocked.Increment(ref asked);
            answers.Wait();
            return PathFound.Folder;
        }, time);

        Task<PathFound> first = look.AskAsync("dead", PathLook.Named);
        Task<PathFound> again = look.AskAsync("dead" + Path.DirectorySeparatorChar, PathLook.Named);
        time.Pass(PathLook.Named - TimeSpan.FromTicks(1));
        Assert.False(first.IsCompleted);
        time.Pass(TimeSpan.FromTicks(1));

        Assert.Equal(PathFound.NoAnswer, await first.WaitAsync(Soon));
        Assert.Equal(PathFound.NoAnswer, await again.WaitAsync(Soon));
        Task<PathFound> later = look.AskAsync("dead", PathLook.Named);
        answers.Set();
        Assert.Equal(PathFound.Folder, await later.WaitAsync(Soon));
        Assert.Equal(1, asked);

        // Answered, it is looked at again.
        Assert.Equal(PathFound.Folder, await look.AskAsync("dead", PathLook.Named).WaitAsync(Soon));
        Assert.Equal(2, asked);
    }
}
