using Avalonia.VisualTree;
using Nibbles.App.Results;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;

namespace Nibbles.App.LanguageServers;

/// <summary>Go to Symbol and Find Usages: what a server answers, the names as a list narrowed by typing, the usages in a popup
/// and kept in the Find window.</summary>
internal sealed partial class LanguageServersController
{
    private UsagesPopup? usages;

    public async void GoToSymbol()
    {
        if (host.ActiveEditor is not { } tab)
        {
            return;
        }
        try
        {
            IReadOnlyList<LspSymbol> symbols = await tab.SymbolsAsync();
            if (symbols.Count == 0)
            {
                host.Say(NothingFor(tab, "No symbols in this file."));
                return;
            }
            // Indented as they stand inside one another.
            host.Choose("Go to Symbol", "Go to symbol", [.. symbols.Select(symbol => new Choice(
                new string(' ', symbol.Depth * 2) + symbol.Name,
                $"{symbol.KindName} · line {symbol.At.Line + 1}",
                () => host.Jump(() => tab.Go(symbol.At.Line + 1, symbol.At.Character + 1, 0))))]);
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"The language server could not say: {failed.Message}");
        }
    }

    public async void FindUsages()
    {
        if (host.ActiveEditor is not { } tab)
        {
            return;
        }
        // Find Usages pressed again, with the popup open, keeps what it shows in the Find window.
        if (usages?.GetVisualParent() is not null)
        {
            usages!.Keep();
            return;
        }
        string word = tab.WordAtCaret();
        try
        {
            IReadOnlyList<LspLocation> found = await tab.UsagesAsync();
            if (found.Count == 0)
            {
                host.Say(NothingFor(tab, "No usages found."));
                return;
            }
            Dictionary<string, string[]> texts = new(Paths.Comparer);
            IReadOnlyList<SearchLine> lines = [.. found
                .OrderBy(place => place.Path, Paths.Comparer)
                .ThenBy(place => place.Range.Start.Line)
                .Select(place => LineOf(place, texts))];
            Present(word, lines);
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"The language server could not say: {failed.Message}");
        }
    }

    /// <summary>Shows the usages of a word in the popup under the caret; Find Usages' keys pressed again keep them.</summary>
    internal void Present(string word, IReadOnlyList<SearchLine> lines)
    {
        UsagesPopup popup = new(word, host.Folder, lines);
        popup.Chosen += line =>
        {
            host.ClosePopup();
            host.OpenAt(line.File, line.Line, line.Column, line.Length);
        };
        popup.Kept += () =>
        {
            host.ClosePopup();
            host.Keep(new Found($"Usages of {word}", host.Folder, lines));
        };
        usages = popup;
        host.ShowPopup(popup);
        popup.Begin();
    }

    private static string NothingFor(EditorTab tab, string ready) =>
        tab.Language is { State: LspState.Ready } ? ready : "No language server for this file.";

    /// <summary>A place's line as the Find window shows it, its text from the open tab or else the file, the name marked.</summary>
    private SearchLine LineOf(LspLocation place, Dictionary<string, string[]> texts)
    {
        if (!texts.TryGetValue(place.Path, out string[]? lines))
        {
            string text = host.OpenTabs.OfType<EditorTab>().FirstOrDefault(open => Paths.Same(open.Path, place.Path))?.Editor.Text
                ?? Read(place.Path);
            lines = texts[place.Path] = text.ReplaceLineEndings("\n").Split('\n');
        }
        LspPosition from = place.Range.Start, to = place.Range.End;
        string line = from.Line < lines.Length ? lines[from.Line] : string.Empty;
        int length = to.Line == from.Line ? to.Character - from.Character : line.Length - from.Character;
        return Search.At(place.Path, from.Line + 1, line, from.Character, length);
    }

    private static string Read(string path)
    {
        try
        {
            return TextFile.Load(path).Text;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return string.Empty;
        }
    }
}
