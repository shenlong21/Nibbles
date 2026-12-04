using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.App.Explorer;

/// <summary>The Explorer tool window's view, as Passenger's ExplorerView: the filter over the folder's tree (Tree), and the
/// matches that stand in for the tree while the filter has words (Matches). What it does is the <see cref="ExplorerController"/>'s.</summary>
internal sealed partial class ExplorerView : UserControl
{
    public ExplorerView()
    {
        InitializeComponent();
        Filter.Margin = Insets.Filter;
        Filter.VerticalAlignment = VerticalAlignment.Center;
        FilterRow.Child = Filter;
    }

    /// <summary>The filter field over the tree.</summary>
    public TextBox Filter { get; } = SearchBox.Of("Filter files");
}
