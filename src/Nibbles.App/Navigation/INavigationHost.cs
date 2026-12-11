using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Navigation;

/// <summary>What Back and Forward, Go to Line and Last Edit Location ask of the window around them.</summary>
internal interface INavigationHost
{
    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Opens a file with the caret on a place in it.</summary>
    void GoTo(Place place);

    /// <summary>Shows a popup under the title bar, as Go to File is shown, in place of any other.</summary>
    void ShowPopup(PopupBox popup);

    /// <summary>Closes the popup, the keys going back where they were.</summary>
    void ClosePopup();

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}
