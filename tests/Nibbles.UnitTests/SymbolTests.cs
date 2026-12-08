using System.Text.Json.Nodes;
using Nibbles.Core.Lsp;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SymbolTests
{
    [Fact]
    public void A_tree_of_symbols_is_read_in_the_texts_order_with_its_depths()
    {
        JsonNode? answer = JsonNode.Parse("""
            [{"name":"b","kind":12,"selectionRange":{"start":{"line":5,"character":0},"end":{"line":5,"character":1}}},
             {"name":"A","kind":5,"selectionRange":{"start":{"line":0,"character":6},"end":{"line":0,"character":7}},
              "children":[{"name":"f","kind":6,"selectionRange":{"start":{"line":1,"character":2},"end":{"line":1,"character":3}}}]}]
            """);

        Assert.Equal(
            [new LspSymbol("A", 5, new LspPosition(0, 6), 0), new LspSymbol("f", 6, new LspPosition(1, 2), 1), new LspSymbol("b", 12, new LspPosition(5, 0), 0)],
            LspText.ReadSymbols(answer));
    }

    [Fact]
    public void A_flat_list_with_locations_is_read_too()
    {
        JsonNode? answer = JsonNode.Parse("""
            [{"name":"x","kind":13,"location":{"uri":"file:///a","range":{"start":{"line":2,"character":0},"end":{"line":2,"character":1}}}}]
            """);

        Assert.Equal([new LspSymbol("x", 13, new LspPosition(2, 0), 0)], LspText.ReadSymbols(answer));
    }

    [Fact]
    public void A_markdown_files_headings_are_its_symbols_and_code_is_not()
    {
        IReadOnlyList<LspSymbol> found = MarkdownHeadings.Of("# One\n\n```\n# not\n```\n## Two ##\n#none\n");

        Assert.Equal([("One", 0, 0), ("Two", 1, 5)], found.Select(symbol => (symbol.Name, symbol.Depth, symbol.At.Line)));
        Assert.All(found, symbol => Assert.Equal("#", KindBadges.OfSymbol(symbol.Kind).Letter));
    }
}
