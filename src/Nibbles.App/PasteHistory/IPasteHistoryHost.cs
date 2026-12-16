using Nibbles.App.Shell;
using Nibbles.Editor;

namespace Nibbles.App.PasteHistory;

/// <summary>What Paste from History asks of the window around it.</summary>
internal interface IPasteHistoryHost
{
    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>The password the window put on the clipboard (kept out of the history), null while there is none.</summary>
    string? SecretOnClipboard { get; }

    /// <summary>The clipboard's text, null where it holds none.</summary>
    Task<string?> ReadClipboardAsync();

    /// <summary>Drops the list to choose from, saying <paramref name="empty"/> where there is nothing in it.</summary>
    void Offer(string title, string placeholder, IReadOnlyList<Choice> choices, string empty);
}
