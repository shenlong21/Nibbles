using Nibbles.Core.Files;
using System.Text;
using System.Text.Json.Nodes;
using Nibbles.Core.Text;

namespace Nibbles.Core.Lsp;

/// <summary>A place in a text as a language server counts it: lines and characters (UTF-16 units) from zero.</summary>
public readonly record struct LspPosition(int Line, int Character);

public readonly record struct LspRange(LspPosition Start, LspPosition End);

/// <summary>A replacement of a range of a text.</summary>
public sealed record LspTextEdit(LspRange Range, string NewText);

/// <summary>A place in a file (the path is a local one).</summary>
public sealed record LspLocation(string Path, LspRange Range);

/// <summary>A name a file declares: what it is (the protocol's SymbolKind), where its name is, and how deep inside others.</summary>
public sealed record LspSymbol(string Name, int Kind, LspPosition At, int Depth)
{
    /// <summary>The whole declaration, where the server or the reader says it; null where only its name's place is known.</summary>
    public LspRange? Range { get; init; }

    /// <summary>Where the declaration starts: its range's start, else its name's.</summary>
    public LspPosition Start => Range?.Start ?? At;

    /// <summary>The kind in a word.</summary>
    public string KindName => Kind switch
    {
        2 or 3 or 4 => "namespace",
        5 => "class",
        6 or 9 => "method",
        7 => "property",
        8 => "field",
        10 => "enum",
        11 => "interface",
        12 => "function",
        13 => "variable",
        14 => "constant",
        15 => "heading",
        20 => "key",
        22 => "member",
        23 => "struct",
        _ => "symbol",
    };
}

/// <summary>What the completion list offers. <see cref="Edit"/> is the range the item replaces, where the server says.</summary>
public sealed record LspCompletionItem(
    string Label, string? Detail, string? Documentation, int Kind, string InsertText, LspRange? Edit, string SortText, bool Snippet)
{
    /// <summary>What the text typed since the list's start is matched against: the server's, else the label. JSON's
    /// differ: a property's label is <c>name</c>, its filter text <c>"name"</c>, as its edit starts at the quote.</summary>
    public string FilterText { get; init; } = Label;
}

/// <summary>The signature of a call being typed: its label, which parameter is current, and each parameter's label.</summary>
public sealed record LspSignature(string Label, string? Documentation, IReadOnlyList<string> Parameters, int Active);

public sealed record LspHoverResult(string Markdown, LspRange? Range);

/// <summary>Where the symbol at a place is used in a file, and whether that use writes it (the protocol's
/// DocumentHighlightKind Write; Read and Text are not writes).</summary>
public sealed record LspHighlight(LspRange Range, bool Write);

/// <summary>A stretch of lines a server says folds (lines from zero, the last included), and what it is: <c>comment</c>,
/// <c>imports</c>, <c>region</c>, or none.</summary>
public sealed record LspFoldingRange(int StartLine, int EndLine, string? Kind)
{
    /// <summary>The kind of a comment's range.</summary>
    public const string CommentKind = "comment";
}

/// <summary>Converting between what a language server says and what the editor holds.</summary>
public static class LspText
{
    public static string ToUri(string path) => new Uri(Path.GetFullPath(path)).AbsoluteUri;

    /// <summary>The local path of a file: URI, or null for another kind.</summary>
    public static string? ToPath(string uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out Uri? parsed) && parsed.IsFile ? parsed.LocalPath : null;

    public static JsonObject Position(LspPosition position) =>
        new() { ["line"] = position.Line, ["character"] = position.Character };

    public static JsonObject Range(LspRange range) =>
        new() { ["start"] = Position(range.Start), ["end"] = Position(range.End) };

    public static LspPosition ReadPosition(JsonNode? node) =>
        new(node?["line"]?.GetValue<int>() ?? 0, node?["character"]?.GetValue<int>() ?? 0);

    public static LspRange? ReadRange(JsonNode? node) =>
        node?["start"] is null || node["end"] is null ? null : new LspRange(ReadPosition(node["start"]), ReadPosition(node["end"]));

    /// <summary>The offset a position is at in a text; one past a line's end or the text's counts as the end.</summary>
    public static int OffsetOf(string text, LspPosition position)
    {
        int offset = 0;
        for (int line = 0; line < position.Line; line++)
        {
            int next = text.IndexOf('\n', offset);
            if (next < 0)
            {
                return text.Length;
            }
            offset = next + 1;
        }
        int end = text.IndexOf('\n', offset);
        int lineEnd = end < 0 ? text.Length : end;
        if (lineEnd > offset && text[lineEnd - 1] == '\r')
        {
            lineEnd--;
        }
        return Math.Min(offset + position.Character, lineEnd);
    }

    public static LspPosition PositionOf(string text, int offset)
    {
        offset = Math.Clamp(offset, 0, text.Length);
        int line = 0;
        int lineStart = 0;
        for (int i = 0; i < offset; i++)
        {
            if (text[i] == '\n')
            {
                line++;
                lineStart = i + 1;
            }
        }
        return new LspPosition(line, offset - lineStart);
    }

    /// <summary>A text with edits applied. The edits' ranges are all of the original text, so they are applied last to first.</summary>
    public static string Apply(string text, IEnumerable<LspTextEdit> edits)
    {
        StringBuilder result = new(text);
        foreach (var edit in edits
            .Select(e => (Start: OffsetOf(text, e.Range.Start), End: OffsetOf(text, e.Range.End), e.NewText))
            .OrderByDescending(e => e.Start).ThenByDescending(e => e.End))
        {
            result.Remove(edit.Start, edit.End - edit.Start);
            result.Insert(edit.Start, edit.NewText);
        }
        return result.ToString();
    }

    public static LspTextEdit? ReadEdit(JsonNode? node) =>
        ReadRange(node?["range"]) is { } range ? new LspTextEdit(range, node?["newText"]?.GetValue<string>() ?? string.Empty) : null;

    public static IReadOnlyList<LspTextEdit> ReadEdits(JsonNode? node) =>
        node is JsonArray array ? [.. array.Select(ReadEdit).OfType<LspTextEdit>()] : [];

    /// <summary>The words of a hover's contents: a Markdown or plain string, a marked string (language and code), or a list of these.</summary>
    public static string HoverMarkdown(JsonNode? contents)
    {
        switch (contents)
        {
            case null:
                return string.Empty;
            case JsonArray array:
                return string.Join("\n\n", array.Select(HoverMarkdown).Where(part => part.Length > 0));
            case JsonValue value:
                return value.GetValue<string>();
            case JsonObject obj when obj["language"] is JsonNode language:
                return $"```{language.GetValue<string>()}\n{obj["value"]?.GetValue<string>()}\n```";
            case JsonObject obj:
                return obj["value"]?.GetValue<string>() ?? string.Empty;
            default:
                return string.Empty;
        }
    }

    /// <summary>The diagnostics of a publishDiagnostics notification, as the editor holds them (lines and columns from one).
    /// A range over several lines is underlined to the end of its first.</summary>
    public static IReadOnlyList<Diagnostic> ReadDiagnostics(JsonNode? list, string text)
    {
        List<Diagnostic> found = [];
        if (list is not JsonArray array)
        {
            return found;
        }
        string[] lines = text.Split('\n');
        foreach (JsonNode? item in array)
        {
            if (ReadRange(item?["range"]) is not { } range)
            {
                continue;
            }
            int lineLength = range.Start.Line < lines.Length ? lines[range.Start.Line].TrimEnd('\r').Length : 0;
            int length = range.End.Line == range.Start.Line
                ? range.End.Character - range.Start.Character
                : lineLength - range.Start.Character;
            Severity severity = (item?["severity"]?.GetValue<int>() ?? 1) switch
            {
                1 => Severity.Error,
                2 => Severity.Warning,
                _ => Severity.Hint,
            };
            string message = item?["message"]?.GetValue<string>() ?? string.Empty;
            string? source = item?["source"]?.GetValue<string>();
            found.Add(new Diagnostic(range.Start.Line + 1, range.Start.Character + 1, Math.Max(1, length), severity, message, source)
            {
                Code = item?["code"]?.ToString(),
            });
        }
        return found;
    }

    public static IReadOnlyList<LspCompletionItem> ReadCompletions(JsonNode? result)
    {
        JsonNode? items = result is JsonArray ? result : result?["items"];
        if (items is not JsonArray array)
        {
            return [];
        }
        List<LspCompletionItem> found = [];
        foreach (JsonNode? item in array)
        {
            string? label = item?["label"]?.GetValue<string>();
            if (label is null)
            {
                continue;
            }
            JsonNode? edit = item?["textEdit"];
            LspRange? range = ReadRange(edit?["range"] ?? edit?["insert"]);
            string insert = edit?["newText"]?.GetValue<string>() ?? item?["insertText"]?.GetValue<string>() ?? label;
            string? documentation = item?["documentation"] switch
            {
                JsonValue text => text.GetValue<string>(),
                JsonObject markup => markup["value"]?.GetValue<string>(),
                _ => null,
            };
            found.Add(new LspCompletionItem(
                label,
                item?["detail"]?.GetValue<string>(),
                documentation,
                item?["kind"]?.GetValue<int>() ?? 0,
                insert,
                range,
                item?["sortText"]?.GetValue<string>() ?? label,
                item?["insertTextFormat"]?.GetValue<int>() == 2)
            {
                FilterText = item?["filterText"]?.GetValue<string>() ?? label,
            });
        }
        return found;
    }

    /// <summary>The places a definition answer names: a location, a list of them, or links with a target.</summary>
    public static IReadOnlyList<LspLocation> ReadLocations(JsonNode? result)
    {
        // A list of its own: a node taken from the answer has a parent, and cannot be put into another array.
        List<JsonNode?> items = result switch
        {
            JsonArray array => [.. array],
            null => [],
            _ => [result],
        };
        List<LspLocation> found = [];
        foreach (JsonNode? item in items)
        {
            string? uri = (item?["uri"] ?? item?["targetUri"])?.GetValue<string>();
            LspRange? range = ReadRange(item?["range"] ?? item?["targetSelectionRange"] ?? item?["targetRange"]);
            if (uri is not null && ToPath(uri) is { } path && range is { } where)
            {
                found.Add(new LspLocation(path, where));
            }
        }
        return found;
    }

    /// <summary>A document's symbols, from either shape a server answers in: a tree of symbols with their children, or a
    /// flat list with each one's location.</summary>
    public static IReadOnlyList<LspSymbol> ReadSymbols(JsonNode? result)
    {
        List<LspSymbol> found = [];
        Read(result as JsonArray, 0);
        return found;

        void Read(JsonArray? items, int depth)
        {
            // In the order of the text, which servers do not all give.
            IEnumerable<(JsonNode Item, LspRange Range)> placed = (items ?? []).OfType<JsonNode>()
                .Select(item => (item, ReadRange(item["selectionRange"] ?? item["location"]?["range"])))
                .Where(pair => pair.Item2 is not null)
                .Select(pair => (pair.item, pair.Item2!.Value))
                .OrderBy(pair => pair.Value.Start.Line)
                .ThenBy(pair => pair.Value.Start.Character);
            foreach ((JsonNode item, LspRange range) in placed)
            {
                string name = item["name"]?.GetValue<string>() ?? string.Empty;
                if (name.Length > 0)
                {
                    // A tree's symbol has its whole range; a flat one's location is its range.
                    LspRange? whole = ReadRange(item["range"] ?? item["location"]?["range"]);
                    found.Add(new LspSymbol(name, item["kind"]?.GetValue<int>() ?? 0, range.Start, depth) { Range = whole });
                }
                Read(item["children"] as JsonArray, depth + 1);
            }
        }
    }

    /// <summary>The places a documentHighlight answer lists, in the order of the text; a use that writes (kind 3) says so.</summary>
    public static IReadOnlyList<LspHighlight> ReadHighlights(JsonNode? result) =>
        result is not JsonArray array
            ? []
            : [.. array
                .Select(item => ReadRange(item?["range"]) is { } range ? new LspHighlight(range, item?["kind"]?.GetValue<int>() == 3) : null)
                .OfType<LspHighlight>()
                .OrderBy(highlight => highlight.Range.Start.Line)
                .ThenBy(highlight => highlight.Range.Start.Character)];

    /// <summary>The ranges a foldingRange answer lists, in the order of the text; one over a single line folds nothing, so
    /// it is left out.</summary>
    public static IReadOnlyList<LspFoldingRange> ReadFoldingRanges(JsonNode? result) =>
        result is not JsonArray array
            ? []
            : [.. array
                .Select(item => item?["startLine"] is { } start && item["endLine"] is { } end
                    ? new LspFoldingRange(start.GetValue<int>(), end.GetValue<int>(), item["kind"]?.GetValue<string>())
                    : null)
                .OfType<LspFoldingRange>()
                .Where(range => range.EndLine > range.StartLine)
                .OrderBy(range => range.StartLine)
                .ThenByDescending(range => range.EndLine)];

    /// <summary>The edits of a rename, by file: from a WorkspaceEdit's changes, or its document changes.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>> ReadWorkspaceEdit(JsonNode? edit)
    {
        Dictionary<string, IReadOnlyList<LspTextEdit>> byFile = new(Paths.Comparer);
        if (edit?["changes"] is JsonObject changes)
        {
            foreach (KeyValuePair<string, JsonNode?> change in changes)
            {
                if (ToPath(change.Key) is { } path)
                {
                    byFile[path] = ReadEdits(change.Value);
                }
            }
        }
        if (edit?["documentChanges"] is JsonArray documents)
        {
            foreach (JsonNode? document in documents)
            {
                string? uri = document?["textDocument"]?["uri"]?.GetValue<string>();
                if (uri is not null && ToPath(uri) is { } path)
                {
                    byFile[path] = ReadEdits(document?["edits"]);
                }
            }
        }
        return byFile;
    }

    public static LspSignature? ReadSignature(JsonNode? result)
    {
        if (result?["signatures"] is not JsonArray { Count: > 0 } signatures)
        {
            return null;
        }
        int index = Math.Clamp(result["activeSignature"]?.GetValue<int>() ?? 0, 0, signatures.Count - 1);
        JsonNode signature = signatures[index]!;
        string label = signature["label"]?.GetValue<string>() ?? string.Empty;
        List<string> parameters = [];
        if (signature["parameters"] is JsonArray array)
        {
            foreach (JsonNode? parameter in array)
            {
                parameters.Add(parameter?["label"] switch
                {
                    JsonValue text => text.GetValue<string>(),
                    JsonArray span when span.Count == 2 => label[span[0]!.GetValue<int>()..span[1]!.GetValue<int>()],
                    _ => string.Empty,
                });
            }
        }
        string? documentation = signature["documentation"] switch
        {
            JsonValue text => text.GetValue<string>(),
            JsonObject markup => markup["value"]?.GetValue<string>(),
            _ => null,
        };
        return new LspSignature(label, documentation, parameters, signature["activeParameter"]?.GetValue<int>() ?? result["activeParameter"]?.GetValue<int>() ?? 0);
    }
}
