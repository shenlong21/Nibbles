using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App.Explorer;

/// <summary>The Explorer tool window's view, as Passenger's ExplorerView: the filter over the folder's tree (Tree), and the
/// matches that stand in for the tree while the filter has words (Matches). What it does is the <see cref="ExplorerController"/>'s.</summary>
internal sealed partial class ExplorerView : PanelView
{
    public ExplorerView()
    {
        InitializeComponent();
        AddBar(Filter);
        Matches.ItemTemplate = new FuncDataTemplate<string>((match, _) =>
        {
            (Geometry glyph, IBrush tint) = FileLook.File(match);
            return ListRow.Content(glyph, tint, System.IO.Path.GetFileName(match), System.IO.Path.GetDirectoryName(match), detailIsPath: true);
        });
        Actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, Children = { Locate, CollapseAll } };
    }

    /// <summary>The filter field over the tree.</summary>
    public TextBox Filter { get; } = SearchBox.Of("Filter files");

    /// <summary>The buttons for the header above this view.</summary>
    public Control Actions { get; }

    public Button Locate { get; } = ToolButtons.Of(IconKeys.Locate, "Select opened file");

    public Button CollapseAll { get; } = ToolButtons.Of(IconKeys.CollapseAll, "Collapse all");
}
