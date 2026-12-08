using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Navigation;

/// <summary>What Back and Forward ask of the window around them.</summary>
internal interface INavigationHost
{
    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Opens a file with the caret on a place in it.</summary>
    void GoTo(Place place);
}
