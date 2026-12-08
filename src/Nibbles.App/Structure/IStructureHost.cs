using Nibbles.Editor;

namespace Nibbles.App.Structure;

/// <summary>What the Structure window asks of the window around it.</summary>
internal interface IStructureHost
{
    /// <summary>The editor in front, if any.</summary>
    EditorTab? Current { get; }

    /// <summary>Moves the caret by <paramref name="go"/>, as a jump Back returns from.</summary>
    void Jump(Action go);
}
