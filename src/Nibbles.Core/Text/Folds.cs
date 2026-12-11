using Nibbles.Core.Files;
using Nibbles.Core.Lsp;

namespace Nibbles.Core.Text;

/// <summary>What a fold holds, which the fold commands choose by (<see cref="Folds.Classify"/> tells it).</summary>
public enum FoldPart
{
    /// <summary>A block of code, a heading's section: anything that folds by its indentation.</summary>
    Code,

    /// <summary>A method's, function's, constructor's or property's body.</summary>
    Body,

    /// <summary>A documentation comment: one that opens with its language's marker, or ends right above a declaration.</summary>
    DocComment,

    /// <summary>Any other run of comment lines, or a block comment.</summary>
    Comment,

    /// <summary>The comment a file begins with (a licence), which no declaration follows.</summary>
    Header,
}

/// <summary>A block that folds: the line that heads it stays, and the lines after it down to the last one go.
/// Lines count from one.</summary>
public sealed record Fold(int Start, int End, FoldPart Kind = FoldPart.Code);

/// <summary>Where a text folds, as VS Code finds it without a language server.</summary>
public static class Folds
{
    // The protocol's SymbolKind of a member whose body folds: Method, Property, Constructor, Function.
    private static readonly HashSet<int> Members = [6, 7, 9, 12];

    /// <summary>The folds with what each holds. A fold that heads a member's declaration, or whose first line is the
    /// <c>{</c> right under it, is a <see cref="FoldPart.Body"/>. A run of comment lines or a block comment (from
    /// <paramref name="commentRanges"/>, the server's, else read from the lines with the <paramref name="language"/>'s
    /// comment marks) is a <see cref="FoldPart.DocComment"/> when it opens with the language's documentation marker or ends
    /// above a declaration, a <see cref="FoldPart.Header"/> when it is the file's first lines, else a
    /// <see cref="FoldPart.Comment"/>; one of several lines that no fold covers is added. Lines count from one.</summary>
    public static IReadOnlyList<Fold> Classify(
        IReadOnlyList<Fold> folds,
        IReadOnlyList<string> lines,
        IReadOnlyList<LspSymbol>? declarations,
        IReadOnlyList<(int Start, int End)>? commentRanges,
        Language? language)
    {
        declarations ??= [];
        HashSet<int> bodies = [.. declarations.Where(symbol => Members.Contains(symbol.Kind)).Select(symbol => symbol.At.Line + 1)];
        HashSet<int> declared = [.. declarations.Where(Declarations.Counts).SelectMany(symbol => new[] { symbol.At.Line + 1, symbol.Start.Line + 1 })];
        List<Fold> result = [.. folds.Select(fold => IsBody(fold) ? fold with { Kind = FoldPart.Body } : fold)];
        foreach ((int start, int end) in commentRanges ?? CommentRuns(lines, language))
        {
            if (end <= start || start < 1 || end > lines.Count)
            {
                continue;
            }
            FoldPart kind = IsDoc(start, end) ? FoldPart.DocComment : start == 1 ? FoldPart.Header : FoldPart.Comment;
            int same = result.FindIndex(fold => fold.Start == start && fold.End == end);
            if (same >= 0)
            {
                result[same] = result[same] with { Kind = kind };
            }
            else if (!result.Exists(fold => fold.Start == start))
            {
                result.Add(new Fold(start, end, kind));
            }
        }
        return [.. result.OrderBy(fold => fold.Start).ThenByDescending(fold => fold.End)];

        bool IsBody(Fold fold) =>
            bodies.Contains(fold.Start)
            || (bodies.Contains(fold.Start - 1) && lines[fold.Start - 1].TrimStart().StartsWith('{'));

        bool IsDoc(int start, int end)
        {
            string first = lines[start - 1].TrimStart();
            if (language?.DocComment.Any(marker => first.StartsWith(marker, StringComparison.Ordinal)) == true)
            {
                return true;
            }
            // A declaration's attributes and decorators stand between its comment and its name.
            int next = end + 1;
            while (next <= lines.Count && lines[next - 1].TrimStart() is ['[' or '@', ..])
            {
                next++;
            }
            return declared.Contains(next);
        }
    }

    /// <summary>The runs of lines of one comment kind, each from its first line to its last (lines from one): consecutive
    /// lines that start with the language's line comment, and a block comment from its start to its end. Runs of one line
    /// are left in, for the caller to weigh.</summary>
    private static IEnumerable<(int Start, int End)> CommentRuns(IReadOnlyList<string> lines, Language? language)
    {
        if (language is null)
        {
            yield break;
        }
        string? line = language.LineComment, open = language.BlockComment?.Start, close = language.BlockComment?.End;
        int run = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            string text = lines[i].TrimStart();
            bool block = open is not null && text.StartsWith(open, StringComparison.Ordinal);
            if (line is not null && !block && text.StartsWith(line, StringComparison.Ordinal))
            {
                run = run == 0 ? i + 1 : run;
                continue;
            }
            if (run > 0)
            {
                yield return (run, i);
                run = 0;
            }
            if (block)
            {
                int end = i;
                while (end < lines.Count - 1 && !lines[end].Contains(close!, StringComparison.Ordinal))
                {
                    end++;
                }
                yield return (i + 1, end + 1);
                i = end;
            }
        }
        if (run > 0)
        {
            yield return (run, lines.Count);
        }
    }

    /// <summary>By indentation: a line heads the more deeply indented lines after it.</summary>
    public static IReadOnlyList<Fold> ByIndentation(IReadOnlyList<string> lines, int tabSize = 4)
    {
        List<Fold> folds = [];
        Stack<(int Indent, int Line)> open = new();
        int lastText = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            if (Indent(lines[i], tabSize) is not { } indent)
            {
                continue;
            }
            Close(indent);
            open.Push((indent, i + 1));
            lastText = i + 1;
        }
        Close(-1);
        return [.. folds.OrderBy(fold => fold.Start)];

        // Ends every block headed at this indentation or deeper, at the last line with text.
        void Close(int indent)
        {
            while (open.Count > 0 && open.Peek().Indent >= indent)
            {
                (_, int start) = open.Pop();
                if (lastText > start)
                {
                    folds.Add(new Fold(start, lastText));
                }
            }
        }
    }

    /// <summary>A Markdown document by its headings, each down to the next of its level or higher, and its code blocks.</summary>
    public static IReadOnlyList<Fold> ForMarkdown(IReadOnlyList<string> lines)
    {
        List<Fold> folds = [];
        Stack<(int Level, int Line)> headings = new();
        int lastText = 0, fence = 0;
        string marker = string.Empty;
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i].TrimStart();
            int number = i + 1;
            if (fence > 0)
            {
                if (line.StartsWith(marker, StringComparison.Ordinal))
                {
                    folds.Add(new Fold(fence, number));
                    fence = 0;
                }
            }
            else if (line.StartsWith("```", StringComparison.Ordinal) || line.StartsWith("~~~", StringComparison.Ordinal))
            {
                (fence, marker) = (number, line[..3]);
            }
            else if (line.StartsWith('#'))
            {
                int level = line.TakeWhile(c => c == '#').Count();
                if (level <= 6 && level < line.Length && line[level] == ' ')
                {
                    Close(level);
                    headings.Push((level, number));
                }
            }
            if (line.Length > 0)
            {
                lastText = number;
            }
        }
        Close(1);
        return [.. folds.OrderBy(fold => fold.Start)];

        void Close(int level)
        {
            while (headings.Count > 0 && headings.Peek().Level >= level)
            {
                (_, int start) = headings.Pop();
                if (lastText > start)
                {
                    folds.Add(new Fold(start, lastText));
                }
            }
        }
    }

    /// <summary>The blocks a line is inside, outermost first, whose heading lines are above it.</summary>
    public static IReadOnlyList<Fold> Enclosing(IReadOnlyList<Fold> folds, int line) =>
        [.. folds.Where(fold => fold.Start < line && fold.End >= line).OrderBy(fold => fold.Start)];

    private static int? Indent(string line, int tabSize)
    {
        int width = 0;
        foreach (char c in line)
        {
            if (c == ' ')
            {
                width++;
            }
            else if (c == '\t')
            {
                width += tabSize - (width % tabSize);
            }
            else if (c is not '\r')
            {
                return width;
            }
        }
        return null;
    }
}
