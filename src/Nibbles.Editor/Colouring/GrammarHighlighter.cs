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

    /// <summary>A line that takes longer than this to read is left as far as it got. The limit is by the clock, so that may be no
    /// fault of the line's: the first one after a start waits for the grammar's patterns to be built, any for a busy computer.
    /// So it is read once more, after the window's other work, and is taken to be slow only if that is cut short too.</summary>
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

    /// <summary>The last line the editor asked for, where it is now, and the first it was given no colours for.</summary>
    private int wanted, missed = None;

    /// <summary>The lines whose colours changed that the editor has not been told of.</summary>
    private int changedFrom = None, changedTo = -1;

    /// <summary>No line above this one was cut short once and is still to be read again.</summary>
    private int cutFrom = None;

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
        if (read <= last || changedTo >= 0 || cutFrom < read)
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
        Unread(first, oldLast, added);

        Line?[] fresh = new Line?[newLast - first + 1];
        // The first line keeps its colours until it is read, so typing does not flash.
        fresh[0] = lines[first];
        lines.RemoveRange(first, oldLast - first + 1);
        lines.InsertRange(first, fresh);
        cutFrom = cutFrom == None ? None : Math.Min(cutFrom, first);
        changedFrom = None;
        changedTo = -1;
        missed = missed == None ? None : Math.Min(missed, first);
        if (wanted > oldLast)
        {
            // The editor keeps the lines below as it drew them, where they are now, and asks for none of them again by itself.
            // Those of the edit it does ask for, so where it reaches past what was drawn nothing more is read for it.
            wanted += added;
        }

        // Read before the editor draws; what changes below the lines typed is told afterwards.
        ReadThrough(newLast);
        if (changedTo >= 0 || read <= Math.Min(wanted, lines.Count - 1))
        {
            missed = Math.Min(missed, Math.Max(read, newLast + 1));
            Queue();
        }
        else if (cutFrom < read)
        {
            Queue();
        }
    }

    /// <summary>Lines <paramref name="first"/> to <paramref name="last"/> are to be read again, and are <paramref name="added"/>
    /// lines more (or fewer) than they were; those below stand once one is come to in the state it started in.</summary>
    private void Unread(int first, int last, int added)
    {
        // Where a line below them is now.
        int Moved(int line) => line > last + 1 ? line + added : last + added + 1;

        int readOnce = Math.Max(read, stillRead);
        editedTo = Moved(Math.Max(editedTo, read < stillRead ? read : 0));
        stillRead = readOnce > last + 1 ? readOnce + added : 0;
        read = Math.Min(read, first);
    }

    /// <summary>Reads the first line that was cut short once a second time. False if there is none.</summary>
    private bool ReadCutLine()
    {
        int i = cutFrom;
        while (i < read && lines[i]!.Cuts != 1)
        {
            i++;
        }
        if (i >= read)
        {
            // Lines further down that still stand may hold one.
            cutFrom = cutFrom < None && read < stillRead ? read : None;
            return false;
        }
        Line before = lines[i]!;
        Unread(i, i, 0);
        ReadNext();
        cutFrom = i + 1;
        if (!before.Tokens.AsSpan().SequenceEqual(lines[i]!.Tokens))
        {
            changedFrom = Math.Min(changedFrom, i);
            changedTo = Math.Max(changedTo, i);
        }
        if (read < editedTo)
        {
            // Lines read afresh without being compared with what they were.
            missed = Math.Min(missed, read);
        }
        return true;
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
        int cuts = Stopwatch.GetElapsedTime(began) < LineLimit ? 0 : Math.Min(2, (old?.Cuts ?? 0) + 1);
        if (cuts == 1)
        {
            cutFrom = Math.Min(cutFrom, i);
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
        lines[i] = new Line([.. tokens], from, result.RuleStack, cuts);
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
        if (!ReadCutLine())
        {
            ReadThrough(through);
        }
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
        if (read <= through || cutFrom < read)
        {
            Queue();
        }
    }

    private readonly record struct Token(int Start, int Length, TokenKind Kind);

    /// <param name="Tokens">Its colours.</param>
    /// <param name="From">The state it started in, null for the first line.</param>
    /// <param name="End">The state it ended in.</param>
    /// <param name="Cuts">How often in a row its reading was cut short, no more than two being counted.</param>
    private sealed record Line(Token[] Tokens, IStateStack? From, IStateStack End, int Cuts);
}
