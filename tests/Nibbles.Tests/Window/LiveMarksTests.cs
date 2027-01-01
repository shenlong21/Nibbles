using Nibbles.Core.SourceControl;
using Nibbles.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The changes an editor finds by itself against those Git finds, over texts made at random.</summary>
public sealed class LiveMarksTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task TheChangesFoundInMemoryAreGitsOwn(string newLine)
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-marks-").FullName;
        try
        {
            FakeGit.Run(folder, "init", "-q");
            FakeGit.Run(folder, "config", "core.autocrlf", "false");
            Git git = (await Git.OpenAsync(Trusting.Folders().Trust(folder)))!;
            string file = Path.Combine(folder, "a.txt");
            Random random = new(7);
            string staged = Text(random, newLine);
            await File.WriteAllTextAsync(file, staged);
            await git.StageAllAsync();
            for (int i = 0; i < 12; i++)
            {
                string first = Edited(random, staged, newLine), now = Edited(random, first, newLine);
                await File.WriteAllTextAsync(file, first);
                FileDiff before = await git.FileDiffAsync(file);
                await File.WriteAllTextAsync(file, now);
                FileDiff after = await git.FileDiffAsync(file);

                // Known from one text, and compared with the next, as where a person goes on typing.
                IReadOnlyList<ChangeHunk> found = EditorTab.Hunks(StagedText.From(first, before)!, now);

                // Which of several lines alike is the new one can be told in two ways; how many are new or gone cannot.
                Assert.Equal(Count(after.Hunks), Count(found));
                string back = now;
                foreach (ChangeHunk hunk in found.Reverse())
                {
                    (int start, int length, string lines) = hunk.Restore(back, newLine);
                    back = back.Remove(start, length).Insert(start, lines);
                }
                Assert.Equal(staged, back);
            }
        }
        finally
        {
            FakeGit.Remove(folder);
        }
    }

    private static (int Removed, int Added) Count(IReadOnlyList<ChangeHunk> hunks) => (hunks.Sum(hunk => hunk.Before.Count), hunks.Sum(hunk => hunk.Mark.Count));

    private static string Text(Random random, string newLine) => string.Concat(Enumerable.Range(0, 40).Select(_ => Line(random) + newLine));

    /// <summary>Few enough lines that many are alike, as blank ones and braces are.</summary>
    private static string Line(Random random) => random.Next(3) == 0 ? string.Empty : $"line {random.Next(12)}";

    private static string Edited(Random random, string text, string newLine)
    {
        List<string> lines = [.. text.Split(newLine)[..^1]];
        for (int i = random.Next(1, 5); i > 0; i--)
        {
            int at = random.Next(lines.Count);
            switch (random.Next(3))
            {
                case 0:
                    lines.Insert(at, Line(random));
                    break;
                case 1:
                    lines.RemoveAt(at);
                    break;
                default:
                    lines[at] = Line(random);
                    break;
            }
        }
        return string.Concat(lines.Select(line => line + newLine));
    }
}
