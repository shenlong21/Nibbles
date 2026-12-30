using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace Nibbles.Core.State;

/// <summary>
/// The secrets this run has been given, so that <see cref="CrashLog"/> never writes one. No secret is kept: only, for it and
/// for the forms it may be written in (as typed, JSON-escaped, percent-encoded, base64), the length and a hash under a key
/// made anew each run. One is found by hashing each stretch of that length in a text, so nothing has to be let go when the
/// secret is, and a wiped <c>SudoPassword</c> stays wiped. A secret of one to three characters is hidden only where it
/// stands as a word of its own. Besides, what stands between <c>://</c> and <c>@</c> of an address is always hidden.
/// </summary>
public static class KnownSecrets
{
    /// <summary>What stands in a secret's place.</summary>
    public const string Hidden = "(hidden)";

    /// <summary>The longest stretch of one text that is searched; the rest of a longer one is left out, never written.</summary>
    private const int MostSearched = 16 * 1024;

    private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);
    private static readonly Lock Adding = new();

    /// <summary>By length, the hashes of that length, each with whether it must stand as a word. Never changed once set:
    /// a new table takes its place, so that a reader needs no lock.</summary>
    private static volatile Dictionary<int, Dictionary<Digest, bool>> known = [];

    private readonly record struct Digest(UInt128 First, UInt128 Second);

    /// <summary>Remembers a secret, to be hidden from now on. An empty one is nothing. No string is made of it, and every
    /// copy made on the way is wiped.</summary>
    public static void Add(ReadOnlySpan<char> secret)
    {
        if (secret.IsEmpty)
        {
            return;
        }
        int characters = 0;
        foreach (Rune _ in secret.EnumerateRunes())
        {
            characters++;
        }
        bool wordOnly = characters <= 3;
        byte[] utf8 = new byte[Encoding.UTF8.GetMaxByteCount(secret.Length)];
        // The longest form is JSON's, six characters for one, or percent's, nine for one of three bytes.
        char[] form = new char[(secret.Length * 12) + 4];
        try
        {
            int bytes = Encoding.UTF8.GetBytes(secret, utf8);
            lock (Adding)
            {
                Dictionary<int, Dictionary<Digest, bool>> next = new(known);
                Keep(next, secret, wordOnly);

                JavaScriptEncoder.Default.Encode(secret, form, out _, out int written);
                Keep(next, form.AsSpan(0, written), wordOnly);
                JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(secret, form, out _, out written);
                Keep(next, form.AsSpan(0, written), wordOnly);

                Keep(next, form.AsSpan(0, PercentEncode(utf8.AsSpan(0, bytes), form)), wordOnly);

                Convert.TryToBase64Chars(utf8.AsSpan(0, bytes), form, out written);
                // Without its padding, which some leave off; where it is there, it is left standing and says nothing.
                Keep(next, form.AsSpan(0, written).TrimEnd('='), wordOnly);
                known = next;
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(utf8);
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(form.AsSpan()));
        }
    }

    /// <summary>The words with every secret and every address's user and password as <see cref="Hidden"/>. A text too long
    /// to search is cut, and says how much was left out. Should the search itself fail, the words are left out.</summary>
    public static string Mask(string words) => new Masker().Mask(words);

    private static void Keep(Dictionary<int, Dictionary<Digest, bool>> table, ReadOnlySpan<char> form, bool wordOnly)
    {
        if (form.IsEmpty)
        {
            return;
        }
        Dictionary<Digest, bool> hashes = table.TryGetValue(form.Length, out Dictionary<Digest, bool>? had) ? new(had) : [];
        Digest digest = Hash(form);
        hashes[digest] = wordOnly && hashes.GetValueOrDefault(digest, true);
        table[form.Length] = hashes;
    }

    private static Digest Hash(ReadOnlySpan<char> text)
    {
        Span<byte> hash = stackalloc byte[32];
        HMACSHA256.HashData(Key, MemoryMarshal.AsBytes(text), hash);
        return MemoryMarshal.Read<Digest>(hash);
    }

    /// <summary>As <see cref="Uri.EscapeDataString(string)"/>, into a buffer that can be wiped.</summary>
    private static int PercentEncode(ReadOnlySpan<byte> utf8, Span<char> into)
    {
        const string Digits = "0123456789ABCDEF";
        int at = 0;
        foreach (byte b in utf8)
        {
            if (char.IsAsciiLetterOrDigit((char)b) || b is (byte)'-' or (byte)'.' or (byte)'_' or (byte)'~')
            {
                into[at++] = (char)b;
            }
            else
            {
                into[at++] = '%';
                into[at++] = Digits[b >> 4];
                into[at++] = Digits[b & 0xF];
            }
        }
        return at;
    }

    /// <summary>The masking of one entry's texts, which share a bound on the work, so that a long message, many of them or
    /// many secrets cannot make writing the log slow. What the bound does not reach is left out.</summary>
    internal sealed class Masker
    {
        private int hashesLeft = 600_000;
        private int charactersLeft = 64 * 1024;

        public string Mask(string? words)
        {
            if (string.IsNullOrEmpty(words))
            {
                return string.Empty;
            }
            try
            {
                return Search(words);
            }
            catch (Exception)
            {
                // Words that could not be searched are not written.
                return $"({words.Length} characters left out)";
            }
        }

        private string Search(string words)
        {
            Dictionary<int, Dictionary<Digest, bool>> secrets = known;
            int most = Math.Min(Math.Min(words.Length, MostSearched), charactersLeft);
            ReadOnlySpan<char> start = words.AsSpan(0, most);
            bool wrapped = start.IndexOfAny('\r', '\n') >= 0;
            bool encoded = start.Contains('%') || start.Contains("\\u", StringComparison.Ordinal);
            int views = (wrapped ? 2 : 1) * (encoded ? 2 : 1);
            int window = secrets.Count == 0 ? most : Math.Min(most, hashesLeft / (secrets.Count * views));
            bool cut = window < words.Length;
            // A secret that starts in the part kept must lie whole in the part searched.
            int keep = window;
            if (cut)
            {
                int margin = secrets.Count == 0 ? 0 : secrets.Keys.Max() - 1;
                while (keep > 0 && margin > 0)
                {
                    keep--;
                    if (words[keep] is not ('\r' or '\n'))
                    {
                        margin--;
                    }
                }
                if (keep > 0 && char.IsHighSurrogate(words[keep - 1]))
                {
                    keep--;
                }
            }
            charactersLeft -= window;
            if (keep == 0)
            {
                return $"({words.Length} characters left out)";
            }

            string searched = words[..window];
            bool[] hidden = new bool[window];
            if (secrets.Count > 0)
            {
                hashesLeft -= window * secrets.Count * views;
                Find(searched, null, secrets, hidden, words: true);
                if (encoded)
                {
                    Find(UpperHex(searched), null, secrets, hidden, words: true);
                }
                if (wrapped)
                {
                    // A secret broken over lines is one again without the breaks; a short one there would be no word.
                    char[] joined = new char[window];
                    int[] from = new int[window];
                    int length = 0;
                    for (int i = 0; i < window; i++)
                    {
                        if (searched[i] is not ('\r' or '\n'))
                        {
                            from[length] = i;
                            joined[length++] = searched[i];
                        }
                    }
                    string whole = new(joined, 0, length);
                    Find(whole, from, secrets, hidden, words: false);
                    if (encoded)
                    {
                        Find(UpperHex(whole), from, secrets, hidden, words: false);
                    }
                }
            }
            HideAddresses(searched, cut, hidden);

            StringBuilder masked = new(keep);
            for (int i = 0; i < keep; i++)
            {
                if (!hidden[i])
                {
                    masked.Append(searched[i]);
                }
                else if (i == 0 || !hidden[i - 1])
                {
                    masked.Append(Hidden);
                }
            }
            if (cut)
            {
                masked.Append(" (").Append(words.Length - keep).Append(" more characters left out)");
            }
            return masked.ToString();
        }

        /// <param name="text">The text as searched.</param>
        /// <param name="from">Where each of its characters stands in the text masked; null where it is that text.</param>
        /// <param name="secrets">What is looked for.</param>
        /// <param name="hidden">The characters of the text masked that are to be hidden.</param>
        /// <param name="words">Whether those that must stand as words are looked for.</param>
        private static void Find(string text, int[]? from, Dictionary<int, Dictionary<Digest, bool>> secrets, bool[] hidden, bool words)
        {
            foreach ((int length, Dictionary<Digest, bool> hashes) in secrets)
            {
                if (!words && !hashes.ContainsValue(false))
                {
                    continue;
                }
                for (int at = 0; at + length <= text.Length; at++)
                {
                    if (hashes.TryGetValue(Hash(text.AsSpan(at, length)), out bool wordOnly)
                        && (!wordOnly || (words && StandsAlone(text, at, length))))
                    {
                        int first = from is null ? at : from[at];
                        int last = from is null ? at + length - 1 : from[at + length - 1];
                        hidden.AsSpan(first, last - first + 1).Fill(true);
                    }
                }
            }
        }

        private static bool StandsAlone(string text, int at, int length) =>
            (at == 0 || !InWord(text[at - 1])) && (at + length == text.Length || !InWord(text[at + length]));

        private static bool InWord(char c) => char.IsLetterOrDigit(c) || c == '_';

        /// <summary>The text with the digits of <c>%xx</c> and <c>\uxxxx</c> in capitals, as the forms kept are.</summary>
        private static string UpperHex(string text)
        {
            char[] upper = text.ToCharArray();
            for (int i = 0; i < upper.Length; i++)
            {
                int first = upper[i] == '%' ? i + 1 : upper[i] == '\\' && i + 1 < upper.Length && upper[i + 1] == 'u' ? i + 2 : upper.Length;
                int end = Math.Min(upper.Length, first + (upper[i] == '%' ? 2 : 4));
                for (int digit = first; digit < end && char.IsAsciiHexDigit(upper[digit]); digit++)
                {
                    upper[digit] = char.ToUpperInvariant(upper[digit]);
                }
            }
            return new string(upper);
        }

        /// <summary>Hides what stands between <c>://</c> and <c>@</c>. An address ends at a space, a quote or a slash. With a
        /// colon and no <c>@</c> before that, it may be a password with a slash or a space in it, or a host and its port: they look
        /// alike, so what comes before the next <c>@</c> is hidden, looked for on the rest of the line, or after what may be a
        /// port only one word on. Where the text was cut before an address ended, all of it is hidden.</summary>
        private static void HideAddresses(string text, bool cut, bool[] hidden)
        {
            for (int scheme = text.IndexOf("://", StringComparison.Ordinal); scheme >= 0;)
            {
                int start = scheme + 3;
                int end = start;
                while (end < text.Length && !EndsAddress(text[end]) && text[end] != '/')
                {
                    end++;
                }
                ReadOnlySpan<char> authority = text.AsSpan(start, end - start);
                int at = LastAt(text, start, end);
                int colon = authority.IndexOf(':');
                if (at < 0 && colon >= 0 && authority[0] != '[')
                {
                    int most = authority[(colon + 1)..].ContainsAnyExceptInRange('0', '9') ? int.MaxValue : 1;
                    for (int spaces = 0; ; spaces++, end++)
                    {
                        int from = end;
                        while (end < text.Length && !EndsAddress(text[end]))
                        {
                            end++;
                        }
                        at = LastAt(text, from, end);
                        if (at >= 0 || spaces == most || end == text.Length || text[end] is not (' ' or '\t'))
                        {
                            break;
                        }
                    }
                }
                if (cut && end == text.Length)
                {
                    at = end;
                }
                if (at > start)
                {
                    hidden.AsSpan(start, at - start).Fill(true);
                }
                scheme = text.IndexOf("://", Math.Max(start, at), StringComparison.Ordinal);
            }
        }

        private static bool EndsAddress(char c) => char.IsWhiteSpace(c) || c is '"' or '<' or '>';

        private static int LastAt(string text, int from, int end) => end > from ? text.LastIndexOf('@', end - 1, end - from) : -1;
    }
}
