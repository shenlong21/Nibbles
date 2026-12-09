namespace Nibbles.Core.Files;

/// <summary>Where a typed "Save As" answer would put a file: what is typed is a file name, a path from the folder being worked
/// in, or a whole path; a folder alone (or a path ending in a separator) keeps the suggested name.</summary>
/// <param name="Path">The file's full path; null where the answer cannot be one.</param>
/// <param name="Note">What to tell the person of it.</param>
/// <param name="Replaces">Whether a file is there already.</param>
public sealed record SavePlace(string? Path, string Note, bool Replaces)
{
    public static SavePlace Of(string folder, string typed, string suggestedFile)
    {
        string text = typed.Trim();
        if (text.Length == 0)
        {
            return new(null, "Type a file name.", false);
        }
        string full;
        try
        {
            full = System.IO.Path.GetFullPath(System.IO.Path.IsPathRooted(text) ? text : System.IO.Path.Combine(folder, text));
        }
        catch (Exception failed) when (failed is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new(null, "That is not a path.", false);
        }
        bool folderOnly = text[^1] is '/' or '\\' || Directory.Exists(full);
        if (folderOnly)
        {
            full = System.IO.Path.Combine(full, suggestedFile);
        }
        string name = System.IO.Path.GetFileName(full);
        if (name.Length == 0 || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
        {
            return new(null, "That is not a file name.", false);
        }
        if (Directory.Exists(full))
        {
            return new(null, $"{name} is a folder.", false);
        }
        if (File.Exists(full))
        {
            return new(full, $"{full} is there already.", true);
        }
        string? parent = System.IO.Path.GetDirectoryName(full);
        return new(full, parent is not null && !Directory.Exists(parent) ? $"Saves as {full}; its folder is made." : $"Saves as {full}", false);
    }
}
