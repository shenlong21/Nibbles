using Nibbles.App.Navigation;
using Nibbles.Core.Lsp;
using Nibbles.Editor;
using Passenger.Editor;

namespace Nibbles.App.LanguageServers;

/// <summary>Moving by what a server (or the text) says: from one use of a symbol to the next, from one declaration to the
/// next.</summary>
internal sealed partial class LanguageServersController
{
    /// <summary>Puts the caret at the next (or previous) use of the symbol at it, the uses all lit. They are the server's
    /// document highlights, else the whole word's matches in the text. Pressed again, it steps through the uses lit.</summary>
    public async Task StepUsage(bool next)
    {
        if (host.ActiveEditor is not { } tab)
        {
            return;
        }
        if (!OnLitUse(tab))
        {
            IReadOnlyList<UsageHighlight> uses = await UsesAsync(tab);
            if (uses.Count == 0)
            {
                host.Say(NavigationWords.NoUsageToStep);
                return;
            }
            tab.ShowUsages(uses);
        }
        if (tab.Usages.Count < 2)
        {
            host.Say(NavigationWords.NoUsageToStep);
            return;
        }
        tab.StepUsage(next);
    }

    /// <summary>Puts the caret at the start of the declaration below (or above) the line it is on, from the file's document
    /// symbols; nothing happens where there are none that way.</summary>
    public async Task MoveByDeclaration(bool down)
    {
        if (host.ActiveEditor is not { } tab)
        {
            return;
        }
        try
        {
            IReadOnlyList<LspSymbol> symbols = await tab.SymbolsAsync();
            if (Declarations.Next(symbols, tab.Editor.CaretPosition.Line, down) is { } start)
            {
                tab.Go(start.Line + 1, start.Character + 1, 0);
            }
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"The language server could not say: {failed.Message}");
        }
    }

    /// <summary>Whether the caret stands on one of the uses lit, as a step from one leaves it.</summary>
    private static bool OnLitUse(EditorTab tab)
    {
        int caret = tab.Editor.CaretOffset;
        return tab.Usages.Any(use => use.Range.Start <= caret && caret <= use.Range.End);
    }

    /// <summary>The uses of the symbol at the caret in this file: what the server says, else the word's matches.</summary>
    private static async Task<IReadOnlyList<UsageHighlight>> UsesAsync(EditorTab tab)
    {
        try
        {
            IReadOnlyList<UsageHighlight> found = await tab.HighlightsAsync();
            if (found.Count > 0)
            {
                return found;
            }
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            // The server could not answer: the text can.
        }
        return tab.WordMatches();
    }
}
