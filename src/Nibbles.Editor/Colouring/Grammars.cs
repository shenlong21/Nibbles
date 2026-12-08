using TextMateSharp.Grammars;
using TextMateSharp.Registry;

namespace Nibbles.Editor.Colouring;

/// <summary>The TextMate grammars, each loaded once for everything that colours code (an editor, the sticky lines, a card),
/// all on the window's thread. Loading one reads it and builds its patterns anew: for shell scripts that takes a third of a
/// second, which made a script jerk as it was scrolled when each sticky line loaded its own.</summary>
internal static class Grammars
{
    private static readonly Dictionary<string, IGrammar?> Loaded = [];
    private static readonly Registry Registry;

    static Grammars()
    {
        Options = new RegistryOptions(ThemeName.DarkPlus);
        Registry = new Registry(Options);
    }

    /// <summary>The languages there are grammars for.</summary>
    public static RegistryOptions Options { get; }

    public static IGrammar? Of(string languageId)
    {
        if (!Loaded.TryGetValue(languageId, out IGrammar? grammar))
        {
            Loaded[languageId] = grammar = Registry.LoadGrammar(Options.GetScopeByLanguageId(languageId));
        }
        return grammar;
    }
}
