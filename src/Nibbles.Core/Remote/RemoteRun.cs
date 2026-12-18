using System.Text;
using Nibbles.Core.Scripts;

namespace Nibbles.Core.Remote;

/// <summary>Running a script on a server in its terminal: the line typed there, whether this login may run the file, and
/// the arithmetic of its run bits. The line is for a shell that reads sh's syntax.</summary>
public static class RemoteRun
{
    /// <summary>The three run bits (0111 in octal).</summary>
    private const int RunBits = 0x49;

    /// <summary>The three read bits (0444).</summary>
    private const int ReadBits = 0x124;

    /// <summary>Owner's read and run (0500), group's (0050) and others' (0005): what a login needs to run a file it is
    /// of that class for.</summary>
    private const int OwnerMay = 0x140, GroupMay = 0x28, OthersMay = 0x5;

    public const string LineBreakWhy = "It holds a line break.";
    public const string ControlWhy = "It holds a control character.";
    public const string QuoteWhy = "A quote is not closed.";
    public const string BackslashWhy = "It ends in a backslash.";
    public const string CommentWhy = "A # here starts a comment: quote it ('#') to pass it.";
    public const string BracketWhy = "A ( or ) is not matched: quote it ('(') to pass it.";
    public const string BacktickWhy = "A backtick is not closed: quote it ('`') to pass it.";
    public const string HereDocumentWhy = "A << starts a here-document that waits for more lines: quote it ('<<') to pass it.";

    /// <summary>What <see cref="CheckArguments"/> keeps on its stack for an open double quote and an open backtick.</summary>
    private const char DoubleQuote = '"', Backtick = '`';

    /// <summary>Text in single quotes, a <c>'</c> inside as <c>'\''</c>: one word to an sh-reading shell, whatever it holds.</summary>
    public static string Quote(string text) => "'" + text.Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    /// <summary>The line that runs a script in its folder, then says how it ended:
    /// <c>cd '/srv/app' &amp;&amp; (trap : INT; ./'deploy.sh' a "b c"; echo "[finished with exit code $?]")</c>. The arguments
    /// are typed as written, for the server's shell to expand. The script and the exit line run in a subshell that outlives
    /// Ctrl+C (<c>trap : INT</c>, which the script does not inherit): an interactive bash drops the rest of a typed line when
    /// its job dies of SIGINT, so without it a stopped script would say nothing of how it ended. The <c>cd</c> stays.</summary>
    /// <exception cref="ArgumentException">The folder, the name or the arguments are ones <see cref="CheckWord"/> or
    /// <see cref="CheckArguments"/> refuse.</exception>
    public static string Line(string folder, string name, string arguments)
    {
        string? why = CheckWord(folder) ?? CheckWord(name) ?? CheckArguments(arguments);
        if (why is not null)
        {
            throw new ArgumentException(why);
        }
        StringBuilder line = new();
        line.Append(CdLine(folder)).Append(" && (trap : INT; ./").Append(Quote(name));
        if (arguments.Trim().Length > 0)
        {
            line.Append(' ').Append(arguments.TrimStart());
        }
        return line.Append("; echo \"").Append(Shells.FinishedLine).Append("$?]\")").ToString();
    }

    /// <summary>The line that moves a shell to a folder: <c>cd '/srv/app'</c>.</summary>
    public static string CdLine(string folder) => "cd " + Quote(folder);

    /// <summary>Why a folder or a name cannot be typed (a line break or other control character would end the line), or null.</summary>
    public static string? CheckWord(string word)
    {
        if (word.Any(c => c is '\n' or '\r'))
        {
            return LineBreakWhy;
        }
        return word.Any(char.IsControl) ? ControlWhy : null;
    }

    /// <summary>Why arguments would leave the shell waiting for more or lose the exit line, or null. Only sh's quoting is
    /// read, nothing is expanded: <c>;</c>, <c>|</c>, <c>$HOME</c> and <c>*</c> pass as typed. What nests is followed:
    /// <c>'..'</c>, <c>$'..'</c> (where <c>\'</c> does not close), <c>".."</c>, <c>$(..)</c> and backticks inside double
    /// quotes too. An unmatched bracket, an open backtick and a here-document (<c>&lt;&lt;</c>) are refused: the line's
    /// subshell (<see cref="Line"/>) would end early or never, or the shell would ask for more at its <c>&gt;</c> prompt.</summary>
    public static string? CheckArguments(string arguments)
    {
        Stack<char> open = new();
        bool single = false, ansi = false, wordStart = true, dollar = false;
        for (int i = 0; i < arguments.Length; i++)
        {
            char c = arguments[i];
            if (c is '\n' or '\r')
            {
                return LineBreakWhy;
            }
            if (char.IsControl(c) && c != '\t')
            {
                return ControlWhy;
            }
            if (single || (ansi && c != '\\'))
            {
                single = single && c != '\'';
                ansi = ansi && c != '\'';
                continue;
            }
            bool dollared = dollar;
            dollar = false;
            if (c == '\\')
            {
                if (i + 1 == arguments.Length)
                {
                    return open.Contains(DoubleQuote) ? QuoteWhy : BackslashWhy;
                }
                i++;
                if (arguments[i] is '\n' or '\r')
                {
                    return LineBreakWhy;
                }
                wordStart = false;
                continue;
            }
            bool inDouble = open.Count > 0 && open.Peek() == DoubleQuote;
            if (inDouble)
            {
                if (c == '"')
                {
                    open.Pop();
                }
                else if (c == '`')
                {
                    open.Push(Backtick);
                }
                else if (c == '$' && i + 1 < arguments.Length && arguments[i + 1] == '(')
                {
                    open.Push('(');
                    i++;
                }
                continue;
            }
            switch (c)
            {
                case '\'':
                    if (dollared)
                    {
                        ansi = true;
                    }
                    else
                    {
                        single = true;
                    }
                    wordStart = false;
                    break;
                case '"':
                    open.Push(DoubleQuote);
                    wordStart = false;
                    break;
                case '`':
                    if (open.Count > 0 && open.Peek() == Backtick)
                    {
                        open.Pop();
                    }
                    else
                    {
                        open.Push(Backtick);
                    }
                    wordStart = false;
                    break;
                case '$':
                    dollar = true;
                    wordStart = false;
                    break;
                case '#' when wordStart:
                    return CommentWhy;
                case '<' when i + 1 < arguments.Length && arguments[i + 1] == '<':
                    if (i + 2 < arguments.Length && arguments[i + 2] == '<')
                    {
                        i += 2;
                        wordStart = true;
                        break;
                    }
                    return HereDocumentWhy;
                case '(':
                    open.Push('(');
                    wordStart = true;
                    break;
                case ')':
                    if (open.Count == 0 || open.Peek() != '(')
                    {
                        return BracketWhy;
                    }
                    open.Pop();
                    wordStart = true;
                    break;
                default:
                    wordStart = char.IsWhiteSpace(c) || c is ';' or '&' or '|' or '<' or '>';
                    break;
            }
        }
        if (single || ansi)
        {
            return QuoteWhy;
        }
        return open.Count == 0 ? null : open.Peek() switch
        {
            DoubleQuote => QuoteWhy,
            Backtick => BacktickWhy,
            _ => BracketWhy,
        };
    }

    /// <summary>Whether this login may run the file, as the kernel's check does: the first class that matches alone counts
    /// (owner, then group, then others), and the interpreter reads the script, so read is needed with run. Root, and a
    /// login nothing lists (null), need only some run bit.</summary>
    public static bool MayRun(RemoteEntry entry, LoginIds? login)
    {
        if (login is null || login.Uid == 0)
        {
            return IsExecutable(entry.Mode);
        }
        int need = login.Uid == entry.Uid ? OwnerMay
            : login.Groups.Contains(entry.Gid) ? GroupMay
            : OthersMay;
        return (entry.Mode & need) == need;
    }

    /// <summary>Whether any of owner, group or others may run it: whether Remove Executable has anything to take away.</summary>
    public static bool IsExecutable(int mode) => (mode & RunBits) != 0;

    /// <summary>The mode with the run bit of each class that may read, as <c>chmod +x</c> sets it: <c>rw-r--r--</c> becomes
    /// <c>rwxr-xr-x</c>. Setuid, setgid and sticky are kept.</summary>
    public static int WithRun(int mode) => mode | ((mode & ReadBits) >> 2);

    /// <summary>The mode with all three run bits taken away. Setuid, setgid and sticky are kept.</summary>
    public static int WithoutRun(int mode) => mode & ~RunBits;
}
