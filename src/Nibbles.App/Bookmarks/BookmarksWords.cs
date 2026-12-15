namespace Nibbles.App.Bookmarks;

/// <summary>Every word the bookmarks say: the commands' names, the reasons one cannot run, the window's empty line and the
/// status bar's.</summary>
internal static class BookmarksWords
{
    /// <summary>The window's name, and the submenu of Navigate that holds the commands.</summary>
    public const string Title = "Bookmarks";

    public const string Toggle = "Toggle Bookmark";

    public const string Next = "Next Bookmark";

    public const string Previous = "Previous Bookmark";

    public const string Show = "Show Bookmarks";

    /// <summary>A row's menu: go to the bookmark, take it away.</summary>
    public const string GoTo = "Go to Bookmark";

    public const string Remove = "Remove Bookmark";

    /// <summary>Why Toggle Bookmark cannot run.</summary>
    public const string NeedsSavedFile = "needs a saved file";

    /// <summary>Why Next and Previous Bookmark cannot run.</summary>
    public const string NoBookmarks = "no bookmarks";

    /// <summary>What the empty window says, and the link under it.</summary>
    public const string Empty = "Bookmarks you set show here";

    public static string ToggleNumbered(int digit) => $"Toggle Bookmark {digit}";

    public static string GoToNumbered(int digit) => $"Go to Bookmark {digit}";

    /// <summary>Why Go to Bookmark N cannot run.</summary>
    public static string NoNumbered(int digit) => $"no bookmark {digit}";

    /// <summary>What the status bar says when a command's keys are pressed where it cannot run.</summary>
    public static string Cannot(string command, string why) => $"{command}: {why}";

    /// <summary>A row's title: its digit (two spaces after it) if it has one, the file's name and the line, and the folder that
    /// tells it from a file of the same name.</summary>
    public static string Row(int? digit, string name, int line, string? apart)
    {
        string place = apart is null ? $"{name}:{line}" : $"{name}:{line} ({apart})";
        return digit is { } number ? $"{number}  {place}" : place;
    }

    /// <summary>A bookmark's file is gone: its bookmarks are dropped.</summary>
    public static string Gone(string name) => $"{name} is gone: its bookmarks are dropped";
}
