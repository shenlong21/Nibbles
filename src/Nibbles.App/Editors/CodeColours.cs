using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Styling;
using TextMateSharp.Grammars;
using TextMateSharp.Registry;

namespace Nibbles.App.Editors;

/// <summary>Colours a block of code as inline runs, with the editor's grammars and themes.</summary>
internal static class CodeColours
{
    private static readonly RegistryOptions Options = new(ThemeName.DarkPlus);

    public static IReadOnlyList<Run> Runs(string code, string? language, ThemeVariant variant)
    {
        string name = (language ?? string.Empty).Trim().ToLowerInvariant();
        Language? found = name.Length == 0 ? null : Options.GetAvailableLanguages().FirstOrDefault(candidate =>
            candidate.Id == name
            || candidate.Aliases?.Any(alias => alias.Equals(name, StringComparison.OrdinalIgnoreCase)) == true
            || candidate.Extensions?.Contains("." + name) == true);
        if (found is null)
        {
            return [new Run(code)];
        }

        Registry registry = new(Options);
        registry.SetTheme(Themes.Syntax(variant));
        var theme = registry.GetTheme();
        var grammar = registry.LoadGrammar(Options.GetScopeByLanguageId(found.Id));
        if (grammar is null)
        {
            return [new Run(code)];
        }

        List<Run> runs = [];
        IStateStack? state = null;
        string[] lines = code.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            // A line that takes too long is left plain rather than holding the window.
            ITokenizeLineResult result = grammar.TokenizeLine(line, state, TimeSpan.FromMilliseconds(100));
            state = result.RuleStack;
            foreach (IToken token in result.Tokens)
            {
                int start = Math.Min(token.StartIndex, line.Length);
                int end = Math.Min(token.EndIndex, line.Length);
                if (end <= start)
                {
                    continue;
                }
                Run run = new(line[start..end]);
                int colour = 0;
                foreach (var rule in theme.Match(token.Scopes))
                {
                    if (rule.foreground > 0)
                    {
                        colour = rule.foreground;
                        break;
                    }
                }
                if (colour > 0 && Color.TryParse(theme.GetColor(colour), out Color parsed))
                {
                    run.Foreground = new SolidColorBrush(parsed);
                }
                runs.Add(run);
            }
            if (i < lines.Length - 1)
            {
                runs.Add(new Run("\n"));
            }
        }
        return runs;
    }
}
