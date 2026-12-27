using Nibbles.App.PasteHistory;
using Nibbles.Editor;
using Nibbles.Terminal;
using Passenger.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as Paste from History sees it (<see cref="IPasteHistoryHost"/>), and how it hears what every editor
/// in it copies, and puts a copy of its own on the clipboard.</summary>
internal sealed partial class MainWindow : IPasteHistoryHost
{
    private readonly PasteHistoryController pasteHistory;

    /// <summary>The window's copies, which the tests read.</summary>
    internal PasteHistoryController PasteWork => pasteHistory;

    EditorTab? IPasteHistoryHost.ActiveEditor => Active;

    // Whichever window put it there.
    IReadOnlyList<string> IPasteHistoryHost.SecretsCopied => owner.SecretsCopied;

    Task<string?> IPasteHistoryHost.ReadClipboardAsync() => ClipboardText.ReadAsync(this);

    void IPasteHistoryHost.Offer(string title, string placeholder, IReadOnlyList<Choice> choices, string empty) =>
        commandBox.Open(title, placeholder, choices, searchNote: false, empty: empty);

    /// <summary>Hears every Copy and Cut of every editor in the window, a diff's and a preview's included, with one handler.</summary>
    private void StartPasteHistory()
    {
        AddHandler(EditorCopy.CopiedEvent, (_, copied) => pasteHistory.Remember(copied.Text, copied.WholeLines));
        AddHandler(TerminalView.CopiedEvent, (_, copied) => pasteHistory.Remember(copied.Text, false));
    }

    private void ShowPasteHistory() => Passenger.Core.UnawaitedWork.Observe(pasteHistory.ShowAsync());
}
