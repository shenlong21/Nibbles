using Nibbles.App.Shell;
using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.PasteHistory;

/// <summary>What the window copied lately, and pasting one of it again. The logic is Core's <see cref="CopyHistory"/>, held in
/// memory only: a copy may be a password or a key.</summary>
internal sealed class PasteHistoryController(IPasteHistoryHost host)
{
    private readonly CopyHistory history = new();

    /// <summary>The copies themselves, which a test reads.</summary>
    public CopyHistory History => history;

    /// <summary>Remembers a copy: whatever the window puts on the clipboard.</summary>
    public void Remember(string text, bool wholeLines) => history.Remember(text, wholeLines);

    /// <summary>Drops the list of copies, the clipboard's own text first where another program put it there. The one chosen
    /// is pasted into the editor that was in front as it opened.</summary>
    public async Task ShowAsync()
    {
        EditorTab? target = host.ActiveEditor;
        string? clipboard = await host.ReadClipboardAsync();
        List<Choice> choices = [.. history.Offered(clipboard, host.SecretOnClipboard).Select(copy => Row(copy, target))];
        host.Offer(PasteHistoryWords.Title, PasteHistoryWords.Placeholder, choices, PasteHistoryWords.Empty);
    }

    private static Choice Row(Copied copy, EditorTab? target)
    {
        int more = CopyHistory.MoreLines(copy.Text);
        return new Choice(CopyHistory.FirstLine(copy.Text), more > 0 ? PasteHistoryWords.MoreLines(more) : string.Empty, () => Paste(copy, target))
        {
            Code = true,
            Matched = copy.Text,
        };
    }

    private static void Paste(Copied copy, EditorTab? target)
    {
        if (target is null)
        {
            return;
        }
        target.Editor.PasteText(copy.Text, copy.WholeLines);
        target.Focus();
    }
}
