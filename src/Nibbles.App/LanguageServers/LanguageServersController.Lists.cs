using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;

namespace Nibbles.App.LanguageServers;

/// <summary>Go to Symbol and Find Usages: what a server answers, as a list narrowed by typing.</summary>
internal sealed partial class LanguageServersController
{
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
            host.Choose("Go to symbol", [.. symbols.Select(symbol => new Choice(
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
            host.Choose($"Usages of {word} ({found.Count})", [.. found
                .OrderBy(place => place.Path, Paths.Comparer)
                .ThenBy(place => place.Range.Start.Line)
                .Select(place => new Choice(
                    LineOf(place, texts),
                    $"{Path.GetRelativePath(host.Folder, place.Path)}:{place.Range.Start.Line + 1}",
                    () => host.Jump(() =>
                    {
                        host.OpenFile(place.Path);
                        if (host.ActiveEditor is { } target && Paths.Same(target.Path, place.Path))
                        {
                            target.Go(place.Range.Start.Line + 1, place.Range.Start.Character + 1, 0);
                        }
                    })))]);
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"The language server could not say: {failed.Message}");
        }
    }

    private static string NothingFor(EditorTab tab, string ready) =>
        tab.Language is { State: LspState.Ready } ? ready : "No language server for this file.";

    /// <summary>The text of a place's line, from its open tab or else the file; the file's name where it cannot be read.</summary>
    private string LineOf(LspLocation place, Dictionary<string, string[]> texts)
    {
        if (!texts.TryGetValue(place.Path, out string[]? lines))
        {
            string text = host.OpenTabs.OfType<EditorTab>().FirstOrDefault(open => Paths.Same(open.Path, place.Path))?.Editor.Text
                ?? Read(place.Path);
            lines = texts[place.Path] = text.ReplaceLineEndings("\n").Split('\n');
        }
        return place.Range.Start.Line < lines.Length && lines[place.Range.Start.Line].Trim() is { Length: > 0 } line
            ? line
            : Path.GetFileName(place.Path);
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
