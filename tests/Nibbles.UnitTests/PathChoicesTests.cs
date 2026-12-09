using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PathChoicesTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-choices-").FullName;
    private static readonly char Sep = Path.DirectorySeparatorChar;

    public PathChoicesTests()
    {
        Directory.CreateDirectory(Path.Combine(folder, "scripts"));
        Directory.CreateDirectory(Path.Combine(folder, "src"));
        File.WriteAllText(Path.Combine(folder, "notes.md"), "");
        File.WriteAllText(Path.Combine(folder, "scripts", "run.sh"), "");
        File.WriteAllText(Path.Combine(folder, "scripts", "run2.sh"), "");
    }

    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void After_a_separator_the_folders_come_first_then_the_files()
    {
        PathChoices found = PathChoices.Of(folder, folder + Sep);
        Assert.Equal(["scripts", "src", "notes.md"], found.Choices.Select(choice => choice.Name));
        Assert.Equal([true, true, false], found.Choices.Select(choice => choice.IsFolder));
    }

    [Fact]
    public void What_follows_the_last_separator_narrows_them_and_a_relative_path_starts_at_the_folder()
    {
        Assert.Equal(["scripts", "src"], PathChoices.Of(folder, "s").Choices.Select(choice => choice.Name));
        Assert.Equal(["run.sh", "run2.sh"], PathChoices.Of(folder, $"scripts{Sep}r").Choices.Select(choice => choice.Name));
    }

    [Fact]
    public void Completing_goes_as_far_as_the_names_agree_or_takes_the_only_one()
    {
        Assert.Equal($"scripts{Sep}run", PathChoices.Of(folder, $"scripts{Sep}r").Completed());
        Assert.Equal($"scripts{Sep}", PathChoices.Of(folder, "scr").Completed());
        Assert.Equal("zzz", PathChoices.Of(folder, "zzz").Completed());
    }

    [Fact]
    public void A_folder_that_is_not_there_offers_nothing() =>
        Assert.Empty(PathChoices.Of(folder, $"missing{Sep}").Choices);
}
