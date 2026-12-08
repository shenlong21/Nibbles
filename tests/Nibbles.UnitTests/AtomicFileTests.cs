using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class AtomicFileTests
{
    [Fact]
    public async Task A_file_another_program_holds_for_a_moment_is_still_written()
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-held").FullName;
        try
        {
            string path = Path.Combine(folder, "a.txt");
            AtomicFile.Write(path, "before");
            // Held as a reader that lets nobody remove the file holds it: Windows refuses to swap a new one in.
            FileStream held = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            Task released = Task.Run(async () =>
            {
                await Task.Delay(100);
                await held.DisposeAsync();
            });

            AtomicFile.Write(path, "after");

            await released;
            Assert.Equal("after", await File.ReadAllTextAsync(path));
            Assert.Single(Directory.GetFiles(folder));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
