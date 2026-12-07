using Passenger.Editor;

namespace Nibbles.Editor.Colouring;

/// <summary>What a stretch of code is, from the scopes a TextMate grammar names it by.</summary>
internal static class ScopeKinds
{
    private const string JsonKeyScope = "support.type.property-name.json";
    private const string HeadingScope = "markup.heading";

    /// <summary>A scope and what lies under it (<c>string</c> takes <c>string.quoted.double</c>). The longest that takes a
    /// scope wins.</summary>
    private static readonly Dictionary<string, TokenKind> Kinds = new(StringComparer.Ordinal)
    {
        ["keyword"] = TokenKind.Keyword,
        ["keyword.control"] = TokenKind.ControlKeyword,
        ["keyword.operator"] = TokenKind.Operator,
        ["keyword.control.directive"] = TokenKind.Preprocessor,
        ["meta.preprocessor"] = TokenKind.Preprocessor,
        ["storage"] = TokenKind.Keyword,
        ["constant.language"] = TokenKind.Keyword,
        ["constant.numeric"] = TokenKind.Number,
        ["constant.character.escape"] = TokenKind.StringEscape,
        ["constant.other"] = TokenKind.Constant,
        ["support.constant"] = TokenKind.Constant,
        ["punctuation"] = TokenKind.Punctuation,
        ["punctuation.definition.comment"] = TokenKind.Comment,
        ["punctuation.definition.string"] = TokenKind.String,
        ["punctuation.definition.variable"] = TokenKind.Local,
        ["punctuation.definition.tag"] = TokenKind.Tag,
        ["punctuation.definition.heading"] = TokenKind.Heading,
        ["comment"] = TokenKind.Comment,
        ["comment.documentation"] = TokenKind.DocComment,
        ["comment.block.documentation"] = TokenKind.DocComment,
        ["string"] = TokenKind.String,
        ["entity.name.type"] = TokenKind.Class,
        ["support.class"] = TokenKind.Class,
        ["support.type"] = TokenKind.Class,
        ["entity.name.function"] = TokenKind.Method,
        ["support.function"] = TokenKind.Method,
        ["entity.name.command"] = TokenKind.Method,
        ["variable"] = TokenKind.Local,
        ["support.variable"] = TokenKind.Local,
        ["entity.name.tag"] = TokenKind.Tag,
        ["entity.name.tag.yaml"] = TokenKind.YamlKey,
        ["entity.other.attribute-name"] = TokenKind.AttributeName,
        [JsonKeyScope] = TokenKind.JsonKey,
        [HeadingScope] = TokenKind.Heading,
        ["markup.inline.raw"] = TokenKind.Code,
        ["markup.fenced_code"] = TokenKind.Code,
        ["markup.quote"] = TokenKind.Quote,
        ["markup.underline.link"] = TokenKind.LinkDestination,
        ["markup.bold"] = TokenKind.Bold,
        ["markup.italic"] = TokenKind.Italic,
    };

    /// <summary>The kind of a token with these scopes, outermost first: the innermost scope that has a kind decides.</summary>
    public static TokenKind Of(IList<string> scopes)
    {
        for (int i = scopes.Count - 1; i >= 0; i--)
        {
            for (string scope = scopes[i]; scope.Length > 0; scope = scope[..Math.Max(0, scope.LastIndexOf('.'))])
            {
                if (Kinds.TryGetValue(scope, out TokenKind kind))
                {
                    // A key's quotes and a heading's marks are punctuation, drawn as what they belong to.
                    return kind == TokenKind.Punctuation ? Within(scopes, i) : kind;
                }
            }
        }
        return TokenKind.Text;
    }

    private static TokenKind Within(IList<string> scopes, int below)
    {
        for (int i = below - 1; i >= 0; i--)
        {
            if (scopes[i].StartsWith(JsonKeyScope, StringComparison.Ordinal))
            {
                return TokenKind.JsonKey;
            }
            if (scopes[i].StartsWith(HeadingScope, StringComparison.Ordinal))
            {
                return TokenKind.Heading;
            }
        }
        return TokenKind.Punctuation;
    }
}
