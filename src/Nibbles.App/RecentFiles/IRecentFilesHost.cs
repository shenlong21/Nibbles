using Nibbles.App.Shell;

namespace Nibbles.App.RecentFiles;

/// <summary>What Recent Files asks of the window around it.</summary>
internal interface IRecentFilesHost
{
    /// <summary>The folder being worked in, whose files the list holds; null with none, when it holds none.</summary>
    string? Folder { get; }

    /// <summary>The file in front, null where none is (the list leaves it out).</summary>
    string? FrontPath { get; }

    /// <summary>Opens a file as Go to File opens one.</summary>
    void Open(string path);

    /// <summary>Drops the list to choose from, saying <paramref name="empty"/> where there is nothing in it.</summary>
    void Offer(string title, string placeholder, IReadOnlyList<Choice> choices, string empty);
}
