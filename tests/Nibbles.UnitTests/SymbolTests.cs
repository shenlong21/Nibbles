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

        Assert.Equal(
            [new LspSymbol("x", 13, new LspPosition(2, 0), 0) { Range = new LspRange(new LspPosition(2, 0), new LspPosition(2, 1)) }],
            LspText.ReadSymbols(answer));
    }

    [Fact]
    public void A_symbols_whole_range_is_read_from_a_tree_and_a_flat_list()
    {
        JsonNode? tree = JsonNode.Parse("""
            [{"name":"f","kind":12,"range":{"start":{"line":2,"character":0},"end":{"line":6,"character":1}},
              "selectionRange":{"start":{"line":3,"character":5},"end":{"line":3,"character":6}}}]
            """);
        JsonNode? flat = JsonNode.Parse("""
            [{"name":"g","kind":12,"location":{"uri":"file:///a","range":{"start":{"line":8,"character":0},"end":{"line":9,"character":1}}}}]
            """);

        LspSymbol treeSymbol = Assert.Single(LspText.ReadSymbols(tree));
        LspSymbol flatSymbol = Assert.Single(LspText.ReadSymbols(flat));

        Assert.Equal(new LspRange(new LspPosition(2, 0), new LspPosition(6, 1)), treeSymbol.Range);
        Assert.Equal(new LspPosition(3, 5), treeSymbol.At);
        Assert.Equal(new LspPosition(2, 0), treeSymbol.Start);
        Assert.Equal(new LspPosition(8, 0), flatSymbol.Start);
    }

    [Fact]
    public void A_markdown_headings_range_is_its_section_down_to_the_next_heading_of_its_level_or_higher()
    {
        IReadOnlyList<LspSymbol> found = MarkdownHeadings.Of("# One\ntext\n## Sub\nmore\n# Two\nend");

        Assert.Equal([(0, 3), (2, 3), (4, 5)], found.Select(symbol => (symbol.Range!.Value.Start.Line, symbol.Range!.Value.End.Line)));
    }

    [Fact]
    public void Method_down_and_up_stop_at_types_members_and_headings_and_skip_variables_keys_and_fields()
    {
        LspSymbol[] symbols =
        [
            new("A", 5, new LspPosition(0, 6), 0) { Range = new LspRange(new LspPosition(0, 0), new LspPosition(20, 1)) },
            new("x", 8, new LspPosition(1, 8), 1),
            new("F", 6, new LspPosition(4, 8), 1) { Range = new LspRange(new LspPosition(3, 4), new LspPosition(9, 5)) },
            new("v", 13, new LspPosition(6, 12), 2),
            new("k", 20, new LspPosition(10, 0), 1),
            new("G", 9, new LspPosition(12, 4), 1),
        ];

        Assert.Equal(new LspPosition(3, 4), Declarations.Next(symbols, 0, down: true));
        Assert.Equal(new LspPosition(12, 4), Declarations.Next(symbols, 3, down: true));
        Assert.Null(Declarations.Next(symbols, 12, down: true));
        Assert.Equal(new LspPosition(3, 4), Declarations.Next(symbols, 12, down: false));
        Assert.Equal(new LspPosition(3, 4), Declarations.Next(symbols, 7, down: false));
        Assert.Equal(new LspPosition(0, 0), Declarations.Next(symbols, 3, down: false));
        Assert.Null(Declarations.Next(symbols, 0, down: false));
        Assert.Null(Declarations.Next([], 5, down: true));
    }

    [Fact]
    public void A_markdown_files_headings_are_its_symbols_and_code_is_not()
    {
        IReadOnlyList<LspSymbol> found = MarkdownHeadings.Of("# One\n\n```\n# not\n```\n## Two ##\n#none\n");

        Assert.Equal([("One", 0, 0), ("Two", 1, 5)], found.Select(symbol => (symbol.Name, symbol.Depth, symbol.At.Line)));
        Assert.All(found, symbol => Assert.Equal("#", KindBadges.OfSymbol(symbol.Kind).Letter));
    }
}
