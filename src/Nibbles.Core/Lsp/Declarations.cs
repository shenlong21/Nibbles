namespace Nibbles.Core.Lsp;

/// <summary>Where a file's declarations start, for Method Up and Method Down: the types and members its symbols name, and a
/// Markdown file's headings. Variables, constants, keys and fields (a JSON file's are its keys) are not counted.</summary>
public static class Declarations
{
    // The protocol's SymbolKind: Class, Method, Property, Constructor, Enum, Interface, Function, Struct.
    private static readonly HashSet<int> Counted = [5, 6, 7, 9, 10, 11, 12, 23, KindBadges.Heading];

    /// <summary>Whether a symbol is a declaration Method Up and Down stop at.</summary>
    public static bool Counts(LspSymbol symbol) => Counted.Contains(symbol.Kind);

    /// <summary>The start of the declaration above the line (<paramref name="down"/> false) or below it, lines from zero;
    /// null where there is none that way. A declaration starts where its range does, else where its name is.</summary>
    public static LspPosition? Next(IReadOnlyList<LspSymbol> symbols, int line, bool down)
    {
        IEnumerable<LspPosition> starts = symbols.Where(Counts).Select(symbol => symbol.Start);
        return down
            ? starts.Where(start => start.Line > line).OrderBy(start => start.Line).ThenBy(start => start.Character)
                .Select(start => (LspPosition?)start).FirstOrDefault()
            : starts.Where(start => start.Line < line).OrderByDescending(start => start.Line).ThenBy(start => start.Character)
                .Select(start => (LspPosition?)start).FirstOrDefault();
    }
}
