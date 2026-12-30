using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Bookmarks;

/// <summary>What the bookmarks ask of the window around them.</summary>
internal interface IBookmarksHost
{
    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Every editor tab that is open.</summary>
    IEnumerable<EditorTab> OpenEditors { get; }

    /// <summary>The folder being worked in, which a file's name is told apart from another's by; null with none.</summary>
    string? Folder { get; }

    /// <summary>Opens a file with the caret on a place in it, as a jump that Back returns from.</summary>
    void GoTo(Place place);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}
