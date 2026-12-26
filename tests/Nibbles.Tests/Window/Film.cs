using System.Globalization;
using System.Text;

namespace Nibbles.Tests.Window;

/// <summary>A film of a window, drawn headless: each <see cref="Frame"/> is a picture of it that is held for the time given, and
/// <see cref="Finish"/> writes the list of them that ffmpeg puts together. The scene says how long each is held, so a slow
/// shell or language server makes the test wait but not the film longer. Nothing is recorded from a screen.</summary>
internal sealed class Film
{
    private readonly List<(string File, TimeSpan Hold)> frames = [];

    private Film(string folder)
    {
        Folder = folder;
    }

    /// <summary>Where the frames and <c>film.txt</c> are: <c>artifacts/pictures/frames</c>.</summary>
    public string Folder { get; }

    /// <summary>The list ffmpeg reads.</summary>
    public string List => Path.Combine(Folder, "film.txt");

    /// <summary>How long the film runs: the holds added up.</summary>
    public TimeSpan Length => frames.Aggregate(TimeSpan.Zero, (total, frame) => total + frame.Hold);

    public int Frames => frames.Count;

    /// <summary>A new film, in a folder emptied of an earlier one.</summary>
    public static Film Start()
    {
        string folder = Path.Combine(Repo.Root, "artifacts", "pictures", "frames");
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
        Directory.CreateDirectory(folder);
        return new Film(folder);
    }

    /// <summary>The window as it is now, held for a time.</summary>
    /// <param name="rig">The window filmed.</param>
    /// <param name="hold">How long the frame is held.</param>
    /// <param name="scale">How many pixels a unit is drawn with.</param>
    public void Frame(Rig rig, TimeSpan hold, double scale = 1)
    {
        string file = string.Create(CultureInfo.InvariantCulture, $"frame-{frames.Count + 1:00000}.png");
        rig.ShotTo(Path.Combine(Folder, file), scale);
        frames.Add((file, hold));
    }

    /// <summary>Writes <c>film.txt</c>. ffmpeg's list holds its last file for as long as the one before it, however long it says,
    /// so the last frame is listed twice, each time for half its hold, and is held its whole time.</summary>
    public void Finish()
    {
        StringBuilder list = new("ffconcat version 1.0\n");
        foreach ((string file, TimeSpan hold) in frames[..^1])
        {
            list.Append(CultureInfo.InvariantCulture, $"file '{file}'\nduration {hold.TotalSeconds:0.###}\n");
        }
        (string last, TimeSpan held) = frames[^1];
        list.Append(CultureInfo.InvariantCulture, $"file '{last}'\nduration {held.TotalSeconds / 2:0.###}\nfile '{last}'\n");
        File.WriteAllText(List, list.ToString());
    }
}
