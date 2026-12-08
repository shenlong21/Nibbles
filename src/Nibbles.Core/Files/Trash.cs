using Microsoft.VisualBasic.FileIO;

namespace Nibbles.Core.Files;

/// <summary>Removing a file or folder the person asked to be rid of: to the Recycle Bin on Windows, where it can be taken back, and for
/// good elsewhere, which has no one way to keep it. Whoever asks first says which (<see cref="Keeps"/>).</summary>
public static class Trash
{
    /// <summary>Whether what is removed can be taken back.</summary>
    public static bool Keeps => OperatingSystem.IsWindows();

    /// <summary>Removes a file, or a folder and all it holds.</summary>
    public static void Remove(string path)
    {
        bool folder = Directory.Exists(path);
        if (!Keeps)
        {
            if (folder)
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }
        }
        else if (folder)
        {
            FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
        else
        {
            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
    }
}
