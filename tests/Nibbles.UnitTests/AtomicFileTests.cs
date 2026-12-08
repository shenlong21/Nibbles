using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class AtomicFileTests
{
    [Fact]
    public void A_file_another_program_holds_for_a_moment_is_still_written()
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-held").FullName;
        try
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
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
