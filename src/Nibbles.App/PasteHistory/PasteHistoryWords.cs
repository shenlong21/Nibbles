namespace Nibbles.App.PasteHistory;

/// <summary>Every word Paste from History says: the command's name, the box's title and field, what an empty box says, the
/// note beside a copy of several lines, and why the command cannot run.</summary>
internal static class PasteHistoryWords
{
    /// <summary>The command's name and the box's title.</summary>
    public const string Title = "Paste from History";

    public const string Placeholder = "Search copies";

    /// <summary>What the box says while nothing was copied.</summary>
    public const string Empty = "Nothing copied yet";

    /// <summary>Why the command cannot run.</summary>
    public const string NeedsEditableEditor = "needs an editor that can be changed";

    /// <summary>The note beside a copy of several lines: how many lines follow the one shown.</summary>
    public static string MoreLines(int count) => count == 1 ? "+1 line" : $"+{count} lines";
}
