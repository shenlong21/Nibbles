namespace Nibbles.App.Shell;

/// <summary>Every word of a window with no folder open.</summary>
internal static class NoFolderWords
{
    /// <summary>What a panel that shows a folder says instead.</summary>
    public const string Said = "No folder is open.";

    /// <summary>The button under it.</summary>
    public const string OpenFolder = "Open Folder";

    /// <summary>Why a command that needs a folder is greyed, as a tip says it after the command's name.</summary>
    public const string Why = "no folder is open";

    /// <summary>The title bar's project button.</summary>
    public const string ProjectButton = "No Folder";

    /// <summary>The Connections window's words while its list, which no folder has, is empty.</summary>
    public const string NoConnections = "No connections are saved.";
}
