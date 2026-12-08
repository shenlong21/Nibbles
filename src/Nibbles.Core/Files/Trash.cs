using Microsoft.VisualBasic.FileIO;

namespace Nibbles.Core.Files;

/// <summary>Removing a file the person asked to be rid of: to the Recycle Bin on Windows, where it can be taken back, and for
/// good elsewhere, which has no one way to keep it. Whoever asks first says which (<see cref="Keeps"/>).</summary>
public static class Trash
{
    /// <summary>Whether what is removed can be taken back.</summary>
    public static bool Keeps => OperatingSystem.IsWindows();

    public static void Remove(string file)
    {
        if (Keeps)
        {
            FileSystem.DeleteFile(file, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
        else
        {
            File.Delete(file);
        }
    }
}
