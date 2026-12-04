namespace Nibbles.App;

/// <summary>How a project is named in the window.</summary>
internal static class ProjectNames
{
    /// <summary>Two letters for the project's badge: of its first two words, or its first two characters.</summary>
    public static string Initials(string name)
    {
        string[] words = name.Split(['-', '_', '.', ' '], StringSplitOptions.RemoveEmptyEntries);
        return (words.Length > 1 ? $"{words[0][0]}{words[1][0]}" : name[..Math.Min(2, name.Length)]).ToUpperInvariant();
    }
}
