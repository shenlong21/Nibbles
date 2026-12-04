using System.Text;
using System.Text.Json;

namespace Nibbles.Core.Text;

/// <summary>What is wrong with a JSON text, and where, counted from one.</summary>
public sealed record JsonProblem(int Line, int Column, string Message);

public static class Json
{
    public static JsonProblem? Check(string text, bool allowComments)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        Utf8JsonReader reader = new(bytes, new JsonReaderOptions
        {
            CommentHandling = allowComments ? JsonCommentHandling.Skip : JsonCommentHandling.Disallow,
            MaxDepth = 1000,
        });
        try
        {
            while (reader.Read())
            {
            }
            return null;
        }
        catch (JsonException failed)
        {
            int line = (int)(failed.LineNumber ?? 0);
            // The reader counts bytes; the column wanted counts characters.
            int start = 0;
            for (int i = 0; i < line; i++)
            {
                start = Array.IndexOf(bytes, (byte)'\n', start) + 1;
            }
            int within = (int)Math.Min(failed.BytePositionInLine ?? 0, bytes.Length - start);
            int column = Encoding.UTF8.GetCharCount(bytes, start, within);
            // The place is told apart from the words.
            string message = failed.Message;
            int place = message.IndexOf(" LineNumber:", StringComparison.Ordinal);
            message = place > 0 ? message[..place] : message;
            // A hint to whoever wrote the program, not to whoever wrote the file.
            message = message.Replace(" Change the reader options.", string.Empty);
            return new JsonProblem(line + 1, column + 1, message);
        }
    }

    /// <summary>Lays a valid JSON text out afresh. Only the space between its parts changes: names, strings, numbers and
    /// comments stay exactly as written.</summary>
    public static string Format(string text, string indent, string newLine)
    {
        StringBuilder result = new(text.Length * 2);
        int depth = 0;
        // Whether a new line is owed before whatever comes next.
        bool broken = false;

        void Break()
        {
            result.Append(newLine);
            for (int i = 0; i < depth; i++)
            {
                result.Append(indent);
            }
        }

        void Settle()
        {
            if (broken)
            {
                Break();
                broken = false;
            }
        }

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsWhiteSpace(c))
            {
                continue;
            }
            if (c == '/' && i + 1 < text.Length && text[i + 1] is '/' or '*')
            {
                bool toEnd = text[i + 1] == '/';
                int end = toEnd ? text.IndexOfAny(['\r', '\n'], i) : text.IndexOf("*/", i + 2, StringComparison.Ordinal) + 2;
                if (end < i + 2)
                {
                    end = text.Length;
                }
                // A comment written after something on its line stays after it.
                int before = i - 1;
                while (before >= 0 && text[before] is ' ' or '\t')
                {
                    before--;
                }
                if (before >= 0 && text[before] is not ('\r' or '\n'))
                {
                    result.Append(' ');
                }
                else if (result.Length > 0)
                {
                    Break();
                }
                result.Append(text, i, end - i);
                broken = true;
                i = end - 1;
                continue;
            }
            switch (c)
            {
                case '"':
                    Settle();
                    int close = i + 1;
                    while (close < text.Length && text[close] != '"')
                    {
                        close += text[close] == '\\' ? 2 : 1;
                    }
                    close = Math.Min(close, text.Length - 1);
                    result.Append(text, i, close - i + 1);
                    i = close;
                    break;
                case '{' or '[':
                    Settle();
                    result.Append(c);
                    int next = i + 1;
                    while (next < text.Length && char.IsWhiteSpace(text[next]))
                    {
                        next++;
                    }
                    if (next < text.Length && text[next] == (c == '{' ? '}' : ']'))
                    {
                        result.Append(text[next]);
                        i = next;
                    }
                    else
                    {
                        depth++;
                        broken = true;
                    }
                    break;
                case '}' or ']':
                    depth = Math.Max(0, depth - 1);
                    broken = false;
                    Break();
                    result.Append(c);
                    break;
                case ',':
                    // After a line comment the comma may not join the comment's line.
                    result.Append(c);
                    broken = true;
                    break;
                case ':':
                    result.Append(": ");
                    break;
                default:
                    Settle();
                    result.Append(c);
                    break;
            }
        }
        if (text.EndsWith('\n'))
        {
            result.Append(newLine);
        }
        return result.ToString();
    }
}
