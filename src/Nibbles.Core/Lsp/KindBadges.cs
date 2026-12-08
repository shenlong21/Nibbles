using Nibbles.Core.Theming;

namespace Nibbles.Core.Lsp;

/// <summary>The one map from a language server's kind of completion item to its badge, as Passenger's: a letter on its kind's
/// colour (the theme's brush of that key), so a kind shows alike wherever a badge marks it.</summary>
public static class KindBadges
{
    /// <summary>A Markdown heading's kind, which the protocol has no number for.</summary>
    public const int Heading = 100;

    /// <summary>The letter and brush of a name of the protocol's SymbolKind (1 File … 26 TypeParameter), which numbers the
    /// kinds otherwise than a completion's are.</summary>
    public static (string Letter, string Brush) OfSymbol(int kind) => kind == Heading ? ("#", BrushKeys.KindKeyword) : Of(kind switch
    {
        2 or 3 or 4 => 9,
        5 or 19 => 7,
        6 => 2,
        7 or 20 => 10,
        8 => 5,
        9 => 4,
        10 => 13,
        11 => 8,
        12 => 3,
        13 => 6,
        14 => 21,
        22 => 20,
        23 => 22,
        24 => 23,
        25 => 24,
        26 => 25,
        _ => 0,
    });

    /// <summary>The letter and brush of an item of the protocol's CompletionItemKind (1 Text … 25 TypeParameter).</summary>
    public static (string Letter, string Brush) Of(int kind) => kind switch
    {
        2 or 3 or 4 => ("m", BrushKeys.KindMethod),
        5 => ("f", BrushKeys.KindMember),
        6 => ("v", BrushKeys.Muted),
        7 => ("C", BrushKeys.KindType),
        8 => ("I", BrushKeys.KindType),
        9 => ("N", BrushKeys.KindKeyword),
        10 => ("p", BrushKeys.KindMember),
        13 => ("E", BrushKeys.KindType),
        14 => ("k", BrushKeys.KindKeyword),
        15 => ("s", BrushKeys.Muted),
        20 => ("e", BrushKeys.KindMember),
        21 => ("c", BrushKeys.KindConstant),
        22 => ("S", BrushKeys.KindStruct),
        23 => ("e", BrushKeys.KindEvent),
        24 => ("o", BrushKeys.Muted),
        25 => ("T", BrushKeys.KindType),
        _ => ("·", BrushKeys.Muted),
    };
}
