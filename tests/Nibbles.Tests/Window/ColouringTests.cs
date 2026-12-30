using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Editor.Colouring;
using Passenger.Editor;
using Passenger.Text;
using TextMateSharp.Grammars;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Code coloured in Passenger's editor: by Nibbles' grammars, in Nibbles' theme.</summary>
public sealed class ColouringTests
{
    private const string Script = """
        <#
          Lists what is there.
        #>
        param([string] $Path = ".")

        # one folder at a time
        function Show-Folder($name) {
            $count = 12
            Write-Host "Folder $name has $count `t items"
        }
        """;

    [Fact]
    public Task TheKindsOfAScriptAreTold() => Headless.Run(() =>
    {
        TextDocument document = new(Script);
        GrammarHighlighter highlighter = GrammarHighlighter.For(document, "list.ps1")!;

        Assert.Equal(TokenKind.Comment, KindOf(highlighter, document, "Lists what"));
        Assert.Equal(TokenKind.Comment, KindOf(highlighter, document, "one folder"));
        Assert.Equal(TokenKind.ControlKeyword, KindOf(highlighter, document, "param"), KeywordsAlike.Instance);
        Assert.Equal(TokenKind.Method, KindOf(highlighter, document, "Show-Folder"));
        Assert.Equal(TokenKind.Local, KindOf(highlighter, document, "count"));
        Assert.Equal(TokenKind.Number, KindOf(highlighter, document, "12"));
        Assert.Equal(TokenKind.String, KindOf(highlighter, document, "Folder $"));
        return Task.CompletedTask;
    });

    [Fact]
    public Task ACommentOpenedAboveColoursWhatIsBelowAndClosedGivesItBack() => Headless.Run(async () =>
    {
        TextDocument document = new(string.Join("\n", Enumerable.Repeat("$a = 1", 50)));
        GrammarHighlighter highlighter = GrammarHighlighter.For(document, "a.ps1")!;
        Spans(highlighter, document);
        List<TextRange?> told = [];
        highlighter.Changed += (_, _) => told.Add(highlighter.ChangedWithin);

        Edit(document, new TextEdit(0, 0, "<#\n"));
        await Headless.Until(() => told.Count > 0, "the editor to be told of the lines below");
        Assert.All(Spans(highlighter, document), span => Assert.Equal(TokenKind.Comment, span.Kind));

        told.Clear();
        Edit(document, new TextEdit(0, 3, string.Empty));
        await Headless.Until(() => told.Count > 0, "the editor to be told again");
        Assert.DoesNotContain(Spans(highlighter, document), span => span.Kind == TokenKind.Comment);
    });

    /// <summary>The editor keeps the lines it drew and asks again only for those it is told of. It went on by a line or two each
    /// time, which stopped at blank lines: their colours do not change, so it was told of nothing more.</summary>
    [Theory]
    [InlineData(0, 0, "<#\n\n\n\n")]
    [InlineData(1, 0, "<#\n")]
    [InlineData(0, 9, "<#\n\n\n\n\n\n")]
    public Task EveryLineDrawnIsToldOfThoughAnEditMovedItDown(int line, int removed, string text) => Headless.Run(async () =>
    {
        TextDocument document = new("$a = 1\n$b = 2\n" + new string('\n', 6) + "$c = 3\n$d = 4");
        GrammarHighlighter highlighter = GrammarHighlighter.For(document, "a.ps1")!;
        Spans(highlighter, document);
        int told = 0;
        highlighter.Changed += (_, _) => told = Math.Max(told, highlighter.ChangedWithin!.Value.End);

        Edit(document, new TextEdit(document.Snapshot.GetLineStart(line), removed, text));

        await Headless.Until(() => told == document.Snapshot.Length, "the editor to be told of the last line");
    });

    /// <summary>A replace-all is edits from the top of a file to its end. One slice of it is read at once; nobody looks at the rest.</summary>
    [Fact]
    public Task EditsPastWhatWasDrawnDoNotHaveTheRestRead() => Headless.Run(() =>
    {
        TextDocument document = new(string.Join("\n", Enumerable.Repeat("$a = 1", 20_000)));
        Stalling grammar = new(Grammars.Of("powershell")!);
        GrammarHighlighter highlighter = new(document, grammar, null);
        Spans(highlighter, document, 10);

        document.Edit([new TextEdit(0, 0, "<#\n"), new TextEdit(document.Snapshot.Length, 0, "\n#>")], SelectionSet.Single(0), SelectionSet.Single(0));
        int atOnce = grammar.Read;
        Spans(highlighter, document, 10);

        Assert.InRange(grammar.Read - atOnce, 0, 100);
        return Task.CompletedTask;
    });

    /// <summary>The highlighter keeps what it read and reads again only what an edit may have changed: whatever is typed, it
    /// must say what one reading the whole text afresh says.</summary>
    [Fact]
    public Task AfterAnyEditsTheColoursAreThoseOfAFreshReading() => Headless.Run(() =>
    {
        string[] pieces = ["<#", "#>", "\n", "\n\n", "\"", "'", "#", "$x", " = ", "12", "function f {", "}", "@\"\n", "\n\"@", " "];
        Random random = new(7);
        TextDocument document = new(Script + "\n" + Script);
        GrammarHighlighter highlighter = GrammarHighlighter.For(document, "a.ps1")!;

        for (int step = 0; step < 300; step++)
        {
            // Some steps look only at the top, so edits come while lines below still wait to be read.
            Spans(highlighter, document, random.Next(3) == 0 ? 3 : int.MaxValue);
            int length = document.Snapshot.Length;
            int start = random.Next(length + 1);
            int removed = random.Next(4) == 0 ? Math.Min(random.Next(40), length - start) : 0;
            Edit(document, new TextEdit(start, removed, pieces[random.Next(pieces.Length)]));
            if (step % 5 != 0)
            {
                continue;
            }
            TextDocument fresh = new(document.Snapshot.ToString());
            Assert.Equal(Spans(GrammarHighlighter.For(fresh, "a.ps1")!, fresh), Spans(highlighter, document));
        }
        return Task.CompletedTask;
    });

    /// <summary>The limit on reading a line is by the clock. A line it cut short at a slow moment (the first after a start, a busy
    /// computer) was kept as it was, without its colours and with a wrong state for the lines below.</summary>
    [Fact]
    public Task ALineCutShortAtASlowMomentIsReadAgain() => Headless.Run(async () =>
    {
        TextDocument document = new(Script);
        Stalling grammar = new(Grammars.Of("powershell")!) { Stalls = 1 };
        GrammarHighlighter highlighter = new(document, grammar, null);
        bool told = false;
        highlighter.Changed += (_, _) => told |= highlighter.ChangedWithin is { Start: 0 };

        highlighter.GetSpans(document.Snapshot, 0, document.Snapshot.Length);
        Assert.Equal(1, grammar.Stalled);

        await Headless.Until(() => told, "the editor to be told of the line read again");
        Assert.Equal(Spans(GrammarHighlighter.For(document, "a.ps1")!, document), Spans(highlighter, document));
    });

    /// <summary>A long line takes the whole limit each time, and the window waits for it before the editor draws: the second
    /// reading is not made then, and a line that was slow twice is not tried a second time at every key.</summary>
    [Fact]
    public Task TypingInASlowLineReadsItOnceAKey() => Headless.Run(() =>
    {
        TextDocument document = new("$a = 1");
        Stalling grammar = new(Grammars.Of("powershell")!) { Stalls = int.MaxValue };
        GrammarHighlighter highlighter = new(document, grammar, null);

        highlighter.GetSpans(document.Snapshot, 0, document.Snapshot.Length);
        Assert.Equal(1, grammar.Stalled);
        Spans(highlighter, document);
        Assert.Equal(2, grammar.Stalled);

        for (int key = 1; key <= 3; key++)
        {
            Edit(document, new TextEdit(0, 0, "x"));
            Assert.Equal(2 + key, grammar.Stalled);
            Spans(highlighter, document);
            Assert.Equal(2 + key, grammar.Stalled);
        }
        return Task.CompletedTask;
    });

    /// <summary>Lines are cut short here and there while edits come, some before the line could be read again.</summary>
    [Fact]
    public Task LinesCutShortAmongEditsEndAsAFreshReading() => Headless.Run(() =>
    {
        string[] pieces = ["<#", "#>", "\n", "\"", "$x", "function f {", "}"];
        Random random = new(11);
        TextDocument document = new(Script + "\n" + Script);
        Stalling grammar = new(Grammars.Of("powershell")!);
        GrammarHighlighter highlighter = new(document, grammar, null);
        Spans(highlighter, document);

        for (int step = 0; step < 25; step++)
        {
            grammar.Stalls = 1;
            for (int edit = 0; edit < 3; edit++)
            {
                int start = random.Next(document.Snapshot.Length + 1);
                int removed = Math.Min(random.Next(20), document.Snapshot.Length - start);
                Edit(document, new TextEdit(start, removed, pieces[random.Next(pieces.Length)]));
            }
            TextDocument fresh = new(document.Snapshot.ToString());
            Assert.Equal(Spans(GrammarHighlighter.For(fresh, "a.ps1")!, fresh), Spans(highlighter, document));
        }
        Assert.Equal(25, grammar.Stalled);
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheNewEditorShowsAScriptInTheTheme() => Headless.Run(async () =>
    {
        FallbackFonts.Install((_, _, _, _) => null, _ => { });
        Nibbles.App.Themes.Load();
        Nibbles.App.Settings.Load().ApplyTheme(Avalonia.Application.Current!);
        TextDocument document = new(Script);
        CodeEditor editor = new() { Document = document, Highlighter = GrammarHighlighter.For(document, "list.ps1") };
        Avalonia.Controls.Window window = new() { Width = 520, Height = 260, Content = editor };
        window.Show();
        editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.NotNull(editor.FindResource("Passenger.Syntax.Keyword"));
        Assert.NotNull(editor.FindResource(Passenger.TokenKeys.Editor_Background));
        Rig.Shot(window, "new-editor");

        // The other variant: the editor takes its colours again.
        window.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Rig.Shot(window, "new-editor-dark");
        window.Close();
    });

    private static void Edit(TextDocument document, TextEdit edit) =>
        document.Edit([edit], SelectionSet.Single(edit.Start), SelectionSet.Single(edit.Start + edit.Text.Length));

    private static IReadOnlyList<SyntaxSpan> Spans(GrammarHighlighter highlighter, TextDocument document, int lines = int.MaxValue)
    {
        TextSnapshot text = document.Snapshot;
        int end = lines < text.LineCount ? text.GetLineStart(lines) : text.Length;
        // A slow machine may need more than one slice; between them the window's other work runs.
        for (int i = 0; i < 100; i++)
        {
            highlighter.GetSpans(text, 0, end);
            Dispatcher.UIThread.RunJobs();
        }
        return highlighter.GetSpans(text, 0, end);
    }

    private static TokenKind KindOf(GrammarHighlighter highlighter, TextDocument document, string words)
    {
        int at = document.Snapshot.ToString().IndexOf(words, StringComparison.Ordinal);
        return Spans(highlighter, document).FirstOrDefault(span => span.Start <= at && at < span.End).Kind;
    }

    /// <summary>A grammar whose next lines take all the time they are given and come to nothing, as one cut short does.</summary>
    private sealed class Stalling(IGrammar real) : IGrammar
    {
        /// <summary>How many of the next lines stall.</summary>
        public int Stalls { get; set; }

        /// <summary>How many have.</summary>
        public int Stalled { get; private set; }

        /// <summary>How many lines were read, stalled or not.</summary>
        public int Read { get; private set; }

        public bool IsCompiling => real.IsCompiling;

        public string GetName() => real.GetName();

        public string GetScopeName() => real.GetScopeName();

        public ICollection<string> GetFileTypes() => real.GetFileTypes();

        public ITokenizeLineResult TokenizeLine(LineText lineText) => real.TokenizeLine(lineText);

        public ITokenizeLineResult TokenizeLine(LineText lineText, IStateStack? prevState, TimeSpan timeLimit)
        {
            Read++;
            if (Stalls == 0)
            {
                return real.TokenizeLine(lineText, prevState, timeLimit);
            }
            Stalls--;
            Stalled++;
            long began = Stopwatch.GetTimestamp();
            SpinWait.SpinUntil(() => Stopwatch.GetElapsedTime(began) > timeLimit);
            return new Nothing(real.TokenizeLine(string.Empty).RuleStack);
        }

        public ITokenizeLineResult2 TokenizeLine2(LineText lineText) => real.TokenizeLine2(lineText);

        public ITokenizeLineResult2 TokenizeLine2(LineText lineText, IStateStack? prevState, TimeSpan timeLimit) =>
            real.TokenizeLine2(lineText, prevState, timeLimit);

        private sealed record Nothing(IStateStack RuleStack) : ITokenizeLineResult
        {
            public IToken[] Tokens => [];
        }
    }

    private sealed class KeywordsAlike : IEqualityComparer<TokenKind>
    {
        public static readonly KeywordsAlike Instance = new();

        public bool Equals(TokenKind x, TokenKind y) => x == y || (x, y) is (TokenKind.ControlKeyword, TokenKind.Keyword);

        public int GetHashCode(TokenKind kind) => 0;
    }
}
