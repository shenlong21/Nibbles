namespace Nibbles.App.Navigation;

/// <summary>What moving around says: the Go to Line popup's words and the notices of the moves that find nothing.</summary>
internal static class NavigationWords
{
    public const string GoToLineTitle = "Go to Line";

    public const string GoToLinePlaceholder = "Go to line";

    public const string NoEarlierEdit = "No earlier edit to go back to.";

    public const string NoUsageToStep = "No other use of this to go to.";

    /// <summary>The popup's hint: where the caret is, and what it takes.</summary>
    public static string GoToLineHint(int line, int lines) =>
        $"Line {line} of {lines}. Type a line, line:column or :column";
}
