using Avalonia.Interactivity;
using Passenger.Editor;

namespace Nibbles.Editor;

/// <summary>What an editor copied or cut, raised from the editor (<see cref="EditorCopy.CopiedEvent"/>).</summary>
public sealed class CopiedEventArgs : RoutedEventArgs
{
    internal CopiedEventArgs(object source, string text, bool wholeLines) : base(EditorCopy.CopiedEvent, source)
    {
        Text = text;
        WholeLines = wholeLines;
    }

    /// <summary>The text put on the clipboard.</summary>
    public string Text { get; }

    /// <summary>Whether it is whole lines (a copy with nothing selected), which a paste puts above the caret's line.</summary>
    public bool WholeLines { get; }
}

/// <summary>Tells the window what any editor in it copied, whichever it is, with one handler on the window: a copy and a cut
/// raise <see cref="CopiedEvent"/>, which bubbles up from the editor.</summary>
public static class EditorCopy
{
    /// <summary>Raised by an editor <see cref="CodeEditors.Create"/> made, for each Copy and Cut.</summary>
    public static readonly RoutedEvent<CopiedEventArgs> CopiedEvent =
        RoutedEvent.Register<CodeEditor, CopiedEventArgs>("Copied", RoutingStrategies.Bubble);

    /// <summary>Raises <see cref="CopiedEvent"/> from <paramref name="editor"/> whenever it copies.</summary>
    internal static void Watch(CodeEditor editor) =>
        editor.Copied += (_, copied) => editor.RaiseEvent(new CopiedEventArgs(editor, copied.Text, copied.WholeLines));
}
