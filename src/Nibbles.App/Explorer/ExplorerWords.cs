namespace Nibbles.App.Explorer;

/// <summary>What the Explorer says about comparing two files: its menu's words, the file list's title and the notice.</summary>
internal static class ExplorerWords
{
    public const string CompareFiles = "Compare Files";

    public const string CompareWith = "Compare With…";

    public const string ChooseTwoToCompare = "Choose two files in the Explorer (Ctrl+click) to compare.";

    /// <summary>The title of the file list that picks the second file.</summary>
    public static string CompareWithTitle(string first) => $"Compare {first} With";
}
