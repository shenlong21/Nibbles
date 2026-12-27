using Nibbles.App.Shell;
using Nibbles.Editor;

namespace Nibbles.App.PasteHistory;

/// <summary>What Paste from History asks of the window around it.</summary>
internal interface IPasteHistoryHost
{
    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>The passwords put on the clipboard and not yet cleared, which are kept out of the history.</summary>
    IReadOnlyList<string> SecretsCopied { get; }

    /// <summary>The clipboard's text, null where it holds none.</summary>
    Task<string?> ReadClipboardAsync();

    /// <summary>Drops the list to choose from, saying <paramref name="empty"/> where there is nothing in it.</summary>
    void Offer(string title, string placeholder, IReadOnlyList<Choice> choices, string empty);
}
