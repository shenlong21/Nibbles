namespace Nibbles.Core.Remote;

/// <summary>What a line typed or sent to a server's shell needs that is the same for every use: quoting a word.</summary>
public static class PosixShell
{
    /// <summary>Text in single quotes, a <c>'</c> inside as <c>'\''</c>: one word to an sh-reading shell, whatever it holds.</summary>
    public static string Quote(string text) => "'" + text.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
}
