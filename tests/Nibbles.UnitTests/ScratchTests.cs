using Nibbles.Core.Files;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>The home folder is the whole process', so the tests that name another run with none beside them.</summary>
[CollectionDefinition(nameof(HomeOfItsOwn), DisableParallelization = true)]
public sealed class HomeOfItsOwn;

[Collection(nameof(HomeOfItsOwn))]
public sealed class ScratchTests : IDisposable
{
    private readonly string home = Directory.CreateTempSubdirectory("nibbles-scratch-").FullName;
    private readonly string? before = Environment.GetEnvironmentVariable(DataFolder.Variable);

    public ScratchTests() => Environment.SetEnvironmentVariable(DataFolder.Variable, home);

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(DataFolder.Variable, before);
        try
        {
            Directory.Delete(home, true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            // Another program, such as a virus scanner, holds it a moment; it is a temporary folder.
        }
    }

    [Fact]
    public void Create_never_empties_a_file_that_is_there()
    {
        string path = Scratch.Create(home, 1);
        File.WriteAllText(path, "MY NOTES");

        Assert.Equal(path, Scratch.Create(home, 1));
        Assert.Equal("MY NOTES", File.ReadAllText(path));
    }

    [Fact]
    public void The_next_untitled_file_passes_over_numbers_in_use_and_files_that_are_there()
    {
        File.WriteAllText(Scratch.Create(home, 1), "MY NOTES");

        (int number, string path) = Scratch.CreateNext(home, taken => taken == 2);

        Assert.Equal(3, number);
        Assert.Equal(string.Empty, File.ReadAllText(path));
        Assert.Equal([1, 3], Scratch.Existing(home).Select(file => file.Number));
        Assert.Equal(2, Scratch.CreateNext(home).Number);
    }

    [Fact]
    public void The_Welcome_window_has_a_place_of_its_own()
    {
        string path = Scratch.CreateNext(null).Path;

        Assert.Equal(Path.Combine(home, "untitled", "welcome"), Path.GetDirectoryName(path));
        Assert.Equal([(1, path)], Scratch.Existing(null));
        Assert.Empty(Scratch.Existing(home));
    }

    /// <summary>A file of the window with no folder, holding these words.</summary>
    private static string Loose(int number, string words)
    {
        string path = Scratch.Create(null, number);
        File.WriteAllText(path, words);
        return path;
    }

    [Fact]
    public void An_untitled_file_moves_to_a_folders_place_keeping_its_number()
    {
        string from = Loose(2, "MY NOTES");

        (int number, string to) = Scratch.MoveTo(from, 2, home);

        Assert.Equal((2, Path.Combine(Scratch.FolderOf(home), "Untitled-2.txt")), (number, to));
        Assert.Equal("MY NOTES", File.ReadAllText(to));
        Assert.False(File.Exists(from));
        Assert.Equal((2, to), Scratch.MoveTo(to, 2, home));
        Assert.Equal("MY NOTES", File.ReadAllText(to));
    }

    [Fact]
    public void A_number_that_is_taken_is_never_moved_over()
    {
        File.WriteAllText(Scratch.Create(home, 1), "THE FOLDER'S");
        string from = Loose(1, "MY NOTES");

        // 2 is another tab's, with no file.
        (int number, string to) = Scratch.MoveTo(from, 1, home, taken => taken == 2);

        Assert.Equal(3, number);
        Assert.Equal("MY NOTES", File.ReadAllText(to));
        Assert.Equal("THE FOLDER'S", File.ReadAllText(Scratch.Create(home, 1)));
        Assert.False(File.Exists(from));
    }

    [Fact]
    public void Killed_between_the_steps_the_text_is_where_it_was_and_only_there()
    {
        string from = Loose(1, "MY NOTES");
        bool looked = false;

        Scratch.MoveTo(from, 1, home, null, to =>
        {
            // What the disk holds if Nibbles dies here.
            Assert.Equal("MY NOTES", File.ReadAllText(from));
            Assert.Equal(string.Empty, File.ReadAllText(to));
            looked = true;
        });

        Assert.True(looked);
    }

    [Fact]
    public void A_folder_that_cannot_be_written_leaves_the_file_where_it_was()
    {
        string from = Loose(1, "MY NOTES");
        // A file where the folder's place would be made.
        File.WriteAllText(Scratch.FolderOf(home), "in the way");

        Exception failed = Record.Exception(() => Scratch.MoveTo(from, 1, home))!;

        Assert.True(failed is IOException or UnauthorizedAccessException, $"not said: {failed}");
        Assert.Equal("MY NOTES", File.ReadAllText(from));
    }

    /// <summary>A file is moved right after it was saved, when a virus scanner or an indexer may have it open. Only Windows
    /// refuses a rename for that.</summary>
    [Fact]
    public void A_file_held_for_a_moment_is_moved_once_it_is_let_go()
    {
        string from = Loose(1, "MY NOTES");
        using FileStream held = new(from, FileMode.Open, FileAccess.Read, FileShare.Read);
        int refusals = 0;

        // Let go at the second refusal, not after a time, which a busy computer would outlast.
        (int number, string to) = Scratch.MoveTo(from, 1, home, null, null, () =>
        {
            if (++refusals == 2)
            {
                held.Dispose();
            }
        });

        Assert.True(refusals >= 2 || !OperatingSystem.IsWindows(), "The held file was not refused.");
        Assert.Equal(1, number);
        Assert.Equal("MY NOTES", File.ReadAllText(to));
        Assert.False(File.Exists(from));
    }

    [Fact]
    public void A_move_that_fails_leaves_the_file_where_it_was_and_nothing_behind()
    {
        string from = Loose(1, "MY NOTES");
        FileStream? held = null;

        // Held by another program, which on Windows stops the rename; elsewhere a held file moves, so the step itself fails.
        Exception failed = Record.Exception(() => Scratch.MoveTo(from, 1, home, null, _ =>
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new IOException("held");
            }
            held = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.Read);
        }))!;
        held?.Dispose();

        Assert.True(failed is IOException or UnauthorizedAccessException, $"not said: {failed}");
        Assert.Equal("MY NOTES", File.ReadAllText(from));
        Assert.Empty(Scratch.Existing(home));
    }
}
