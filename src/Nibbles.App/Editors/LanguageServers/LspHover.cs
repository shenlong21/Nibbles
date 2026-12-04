using Nibbles.Core.Lsp;

namespace Nibbles.App.Editors.LanguageServers;

/// <summary>What the language server says of the word under an offset, for the hover card.</summary>
internal sealed class LspHover(LspDocument document, Func<int, (int Start, int Length)> wordAt) : IHoverSource
{
    public async Task<HoverInfo?> HoverAsync(int offset, CancellationToken cancel)
    {
        try
        {
            LspHoverResult? result = await document.HoverAsync(offset, cancel);
            if (result is null)
            {
                return null;
            }
            (int start, int length) = result.Range is { } range
                ? (document.OffsetAt(range.Start), Math.Max(1, document.OffsetAt(range.End) - document.OffsetAt(range.Start)))
                : wordAt(offset);
            return new HoverInfo(start, length, [], result.Markdown);
        }
        catch (LspException)
        {
            // The server could not say; the card has the problems alone.
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }
}
