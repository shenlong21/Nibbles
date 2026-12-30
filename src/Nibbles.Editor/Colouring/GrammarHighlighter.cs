using System.Diagnostics;
using Avalonia.Threading;
using Passenger.Editor;
using Passenger.Text;
using TextMateSharp.Grammars;

namespace Nibbles.Editor.Colouring;

/// <summary>Colours a document with a TextMate grammar. A grammar reads a file from its start, each line going on from the
/// state the one before ended in, so each line read is kept with the states it started and ended in. After an edit the lines
/// are read again only until one starts as it did before: it and those below it still stand. What would hold the window is
/// read in slices between its other work.</summary>
public sealed class GrammarHighlighter : IHighlighter
{
    private const int None = int.MaxValue;

    /// <summary>The longest that reading holds the window at a time.</summary>
    private static readonly TimeSpan Slice = TimeSpan.FromMilliseconds(25);

    /// <summary>A line that takes longer than this to read, twice over, is left as far as it got.</summary>
    private static readonly TimeSpan LineLimit = TimeSpan.FromMilliseconds(100);

    private readonly TextDocument document;
    private readonly IGrammar grammar;

    /// <summary>Each line as last read, null if it never was.</summary>
    private readonly List<Line?> lines;

    /// <summary>The lines from the top that are right for the text as it stands.</summary>
    private int read;

    /// <summary>The lines from <see cref="editedTo"/> to <see cref="stillRead"/> were read from the same text they hold
    /// now, one going on from the other, so they stand once one of them is come to in the state it started in.</summary>
    private int editedTo, stillRead;

    /// <summary>The last line the editor asked for, and the first it was given no colours for.</summary>
    private int wanted, missed = None;

    /// <summary>The lines whose colours changed that the editor has not been told of.</summary>
    private int changedFrom = None, changedTo = -1;

    private bool queued;

    /// <summary>Another highlighter took this one's place: it no longer follows the document nor reads on.</summary>
    private bool detached;

    internal GrammarHighlighter(TextDocument document, IGrammar grammar, string? name)
    {
        Name = name;
        this.document = document;
        this.grammar = grammar;
        lines = [.. Enumerable.Repeat<Line?>(null, document.Snapshot.LineCount)];
        document.ChangedFirst += OnChanged;
    }

    public event EventHandler? Changed;

    /// <summary>The grammar's own name for its language.</summary>
    public string? Name { get; }

    public TextRange? ChangedWithin { get; private set; }

    /// <summary>The highlighter of the document of the file at <paramref name="path"/>, or null where no grammar takes it.</summary>
    public static GrammarHighlighter? For(TextDocument document, string path)
    {
        Language? language = Grammars.Options.GetLanguageByExtension(Nibbles.Core.Files.Languages.Extension(path));
        if (language is null)
        {
            return null;
        }
        IGrammar? grammar = Grammars.Of(language.Id);
        return grammar is null ? null : new GrammarHighlighter(document, grammar, language.Aliases?.FirstOrDefault());
    }

    /// <summary>Lets go of the document once another highlighter (or none) colours it: edits are no longer read, and work
    /// already queued does nothing.</summary>
    public void Detach()
    {
        detached = true;
        document.ChangedFirst -= OnChanged;
    }

    public IReadOnlyList<SyntaxSpan> GetSpans(TextSnapshot text, int start, int length)
    {
        if (!ReferenceEquals(text, document.Snapshot))
        {
            return [];
        }
        int first = text.GetLineFromOffset(start);
        int last = text.GetLineFromOffset(Math.Min(text.Length, start + length));
        wanted = Math.Max(wanted, last);
        ReadThrough(last);
        if (read <= last)
        {
            missed = Math.Min(missed, read);
        }
        if (read <= last || changedTo >= 0)
        {
            Queue();
        }

        List<SyntaxSpan> spans = [];
        for (int i = first; i <= last && i < lines.Count; i++)
        {
            if (lines[i] is not { } line)
            {
                continue;
            }
            LineSpan place = text.GetLine(i);
            foreach (Token token in line.Tokens)
            {
                // A line not yet read again keeps its old colours, cut to what it holds now.
                int held = Math.Min(token.Length, place.Length - token.Start);
                if (held > 0)
                {
                    spans.Add(new SyntaxSpan(place.Start + token.Start, held, token.Kind));
                }
            }
        }
        return spans;
    }

    private void OnChanged(object? sender, DocumentChangedEventArgs e)
    {
        int first = e.Before.GetLineFromOffset(e.Edits[0].Start);
        int oldLast = e.Before.GetLineFromOffset(e.Edits[^1].Start + e.Edits[^1].Length);
        int added = e.After.LineCount - e.Before.LineCount;
        int newLast = oldLast + added;

        // Where a line below the edit is now.
        int Moved(int line) => line > oldLast + 1 ? line + added : newLast + 1;

        int readOnce = Math.Max(read, stillRead);
        editedTo = Moved(Math.Max(editedTo, read < stillRead ? read : 0));
        stillRead = readOnce > oldLast + 1 ? readOnce + added : 0;

        Line?[] fresh = new Line?[newLast - first + 1];
        // The first line keeps its colours until it is read, so typing does not flash.
        fresh[0] = lines[first];
        lines.RemoveRange(first, oldLast - first + 1);
        lines.InsertRange(first, fresh);
        read = Math.Min(read, first);
        changedFrom = None;
        changedTo = -1;
        missed = missed == None ? None : Math.Min(missed, first);

        // Read before the editor draws; what changes below the lines typed is told afterwards.
        ReadThrough(newLast);
        if (changedTo >= 0 || read <= Math.Min(wanted, lines.Count - 1))
        {
            missed = Math.Min(missed, Math.Max(read, newLast + 1));
            Queue();
        }
    }

    /// <summary>Reads on until line <paramref name="last"/> is right, or the slice is over.</summary>
    private void ReadThrough(int last)
    {
        long began = Stopwatch.GetTimestamp();
        while (read <= last && read < lines.Count && Stopwatch.GetElapsedTime(began) < Slice)
        {
            ReadNext();
        }
    }

    private void ReadNext()
    {
        int i = read;
        IStateStack? from = i == 0 ? null : lines[i - 1]!.End;
        Line? old = lines[i];
        if (i >= editedTo && i < stillRead && old?.From is { } was && from is not null && was.Equals(from))
        {
            read = stillRead;
            return;
        }

        string text = document.Snapshot.GetLineText(i);
        long began = Stopwatch.GetTimestamp();
        ITokenizeLineResult result = grammar.TokenizeLine(text, from, LineLimit);
        if (Stopwatch.GetElapsedTime(began) >= LineLimit)
        {
            // The limit is by the clock, so the line may be cut short for no fault of its own: the first one after a start waits
            // for the grammar's patterns to be built, any for a busy computer. Kept so, it would be wrong until it is edited.
            result = grammar.TokenizeLine(text, from, LineLimit);
        }
        List<Token> tokens = [];
        foreach (IToken token in result.Tokens)
        {
            int start = Math.Min(token.StartIndex, text.Length);
            int end = Math.Min(token.EndIndex, text.Length);
            TokenKind kind = ScopeKinds.Of(token.Scopes);
            if (end > start && kind != TokenKind.Text)
            {
                tokens.Add(new Token(start, end - start, kind));
            }
        }
        lines[i] = new Line([.. tokens], from, result.RuleStack);
        read = i + 1;
        if (i >= editedTo && old is not null && !old.Tokens.AsSpan().SequenceEqual(lines[i]!.Tokens))
        {
            changedFrom = Math.Min(changedFrom, i);
            changedTo = Math.Max(changedTo, i);
        }
    }

    private void Queue()
    {
        if (!queued)
        {
            queued = true;
            Dispatcher.UIThread.Post(Continue, DispatcherPriority.Background);
        }
    }

    private void Continue()
    {
        queued = false;
        if (detached)
        {
            return;
        }
        int through = Math.Min(wanted, lines.Count - 1);
        ReadThrough(through);
        if (missed < read)
        {
            changedFrom = Math.Min(changedFrom, missed);
            changedTo = Math.Max(changedTo, read - 1);
            missed = read <= through ? read : None;
        }
        if (changedTo >= 0)
        {
            TextSnapshot text = document.Snapshot;
            int from = Math.Min(changedFrom, lines.Count - 1);
            int to = Math.Min(changedTo, lines.Count - 1);
            changedFrom = None;
            changedTo = -1;
            ChangedWithin = TextRange.FromBounds(text.GetLineStart(from), text.GetLine(to).EndIncludingBreak);
            Changed?.Invoke(this, EventArgs.Empty);
            ChangedWithin = null;
        }
        if (read <= through)
        {
            Queue();
        }
    }

    private readonly record struct Token(int Start, int Length, TokenKind Kind);

    private sealed record Line(Token[] Tokens, IStateStack? From, IStateStack End);
}
