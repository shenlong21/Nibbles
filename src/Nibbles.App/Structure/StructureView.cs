using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Nibbles.Core.Lsp;

namespace Nibbles.App.Structure;

/// <summary>The Structure window, as Passenger's: the names the file in front declares, each with its kind's badge, set in
/// as they stand inside one another, the one the caret is in chosen. A click or Enter goes to one. It does no work of its
/// own: the <see cref="StructureController"/> fills it and hears what is chosen.</summary>
internal sealed class StructureView : PanelView
{
    private readonly ListBox list = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly EmptyState empty = new();
    private IReadOnlyList<LspSymbol> symbols = [];

    public StructureView()
    {
        list.ItemTemplate = new FuncDataTemplate<LspSymbol>((symbol, _) => symbol is null ? new Panel() : Row(symbol));
        ListKeys.Act(list, new ListActs { Click = Choose, Enter = Choose });
        Children.Add(new Panel { Children = { empty, list } });
    }

    /// <summary>Raised to go to a name.</summary>
    public event Action<LspSymbol>? SymbolChosen;

    /// <summary>The names listed.</summary>
    public IReadOnlyList<LspSymbol> Symbols => symbols;

    /// <summary>Lists a file's names, keeping the list as it is where they did not change; <paramref name="emptyText"/> is
    /// said where there are none.</summary>
    public void Show(IReadOnlyList<LspSymbol> found, string emptyText)
    {
        if (!found.SequenceEqual(symbols))
        {
            symbols = found;
            list.ItemsSource = found;
        }
        empty.Say(emptyText);
        empty.IsVisible = found.Count == 0;
    }

    /// <summary>Chooses the name a line (from 0) is in: the last that starts at or before it.</summary>
    public void Choose(int line)
    {
        int found = -1;
        for (int i = 0; i < symbols.Count && symbols[i].At.Line <= line; i++)
        {
            found = i;
        }
        if (list.SelectedIndex != found)
        {
            list.SelectedIndex = found;
            if (found >= 0)
            {
                list.ScrollIntoView(found);
            }
        }
    }

    private void Choose()
    {
        if (list.SelectedItem is LspSymbol symbol)
        {
            SymbolChosen?.Invoke(symbol);
        }
    }

    private static DockPanel Row(LspSymbol symbol)
    {
        (string letter, string brush) = KindBadges.OfSymbol(symbol.Kind);
        DockPanel row = ListRow.Marked(Tags.Kind(letter, brush), symbol.Name, level: symbol.Depth);
        Tips.Text(row, $"{symbol.KindName} · line {symbol.At.Line + 1}");
        return row;
    }
}
