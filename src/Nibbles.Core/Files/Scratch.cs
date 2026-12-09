namespace Nibbles.Core.Files;

/// <summary>Where an unsaved, untitled file lives while it is open: a file of its own in a folder of the run's, under the
/// system's temporary folder, so that everything which asks a tab for its file (saving, colours, the language servers) goes on
/// asking. It is the person's text until they choose where to keep it; it does not outlast the window.</summary>
public static class Scratch
{
    /// <summary>The run's folder, named once and made whenever a file is made in it, since <see cref="Clear"/> may have
    /// taken it away.</summary>
    private static readonly Lazy<string> Folder = new(() => Path.Combine(Path.GetTempPath(), $"nibbles-untitled-{Guid.NewGuid():N}"));

    /// <summary>The name an untitled file shows, as "Untitled-1".</summary>
    public static string NameOf(int number) => $"Untitled-{number}";

    /// <summary>The file for the untitled file of this number, empty.</summary>
    public static string Create(int number)
    {
        Directory.CreateDirectory(Folder.Value);
        string path = Path.Combine(Folder.Value, $"{NameOf(number)}.txt");
        AtomicFile.Write(path, ReadOnlySpan<byte>.Empty);
        return path;
    }

    /// <summary>Lets an untitled file go.</summary>
    public static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // In the temporary folder, which the system clears.
        }
    }

    /// <summary>Lets the run's folder go, as the window ends.</summary>
    public static void Clear()
    {
        if (!Folder.IsValueCreated)
        {
            return;
        }
        try
        {
            Directory.Delete(Folder.Value, recursive: true);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // In use, or already gone.
        }
    }
}
