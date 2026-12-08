using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>What the tab bar shows of one tab (<see cref="ITab"/>): its icon, its name, and its × (a dot in its place while
/// there is something not saved), with the chosen mark along its foot. The middle button closes it too.</summary>
public sealed class TabHeader : Grid
{
    private TabHeader(Action<ITab?> close)
    {
        Background = Brushes.Transparent;
        Bind(HeightProperty, this.GetResourceObservable(ResourceKeys.TabHeight));
        Bind(ToolTip.TipProperty, CompiledBinding.Create<ITab, string>(tab => tab.Path));

        PathIcon glyph = new() { Width = Sizes.IconSmall, Height = Sizes.IconSmall };
        glyph.Bind(PathIcon.DataProperty, CompiledBinding.Create<ITab, Geometry>(tab => tab.Glyph));
        glyph.Bind(PathIcon.ForegroundProperty, CompiledBinding.Create<ITab, IBrush>(tab => tab.Tint));
        TextBlock name = new() { Classes = { StyleClasses.TabName }, VerticalAlignment = VerticalAlignment.Center };
        name.Bind(TextBlock.TextProperty, CompiledBinding.Create<ITab, string>(tab => tab.Title));

        Ellipse dot = new() { Classes = { StyleClasses.Dot }, Width = Sizes.Dot, Height = Sizes.Dot };
        dot.Bind(Shape.FillProperty, dot.GetResourceObservable(BrushKeys.Badge));
        dot.Bind(IsVisibleProperty, CompiledBinding.Create<ITab, bool>(tab => tab.IsDirty));
        PathIcon cross = new() { Classes = { StyleClasses.CloseGlyph }, Data = Icons.Get(IconKeys.Close), Width = Sizes.IconTiny, Height = Sizes.IconTiny };
        Grid marks = new() { Children = { dot, cross } };
        marks.BindClass(StyleClasses.Dirty, CompiledBinding.Create<ITab, bool>(tab => tab.IsDirty), null!);
        PathIcon pin = new() { Data = Icons.Get(IconKeys.Pin), Width = Sizes.IconTiny, Height = Sizes.IconTiny };
        pin.Bind(IsVisibleProperty, CompiledBinding.Create<ITab, bool>(tab => tab.Pinned));
        Button closer = ToolButtons.Small(IconKeys.Close, "Close", () => close(DataContext as ITab));
        closer.Classes.Add(StyleClasses.TabClose);
        closer.Content = marks;

        Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Small, Children = { glyph, name, pin, closer } });
        Children.Add(new Border { Classes = { StyleClasses.ChosenMark, StyleClasses.Foot }, Margin = Insets.TabMark });

        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
            {
                close(DataContext as ITab);
                e.Handled = true;
            }
        };
    }

    protected override Type StyleKeyOverride => typeof(Grid);

    /// <summary>The tab bar's item template.</summary>
    public static IDataTemplate Template(Action<ITab?> close) => new FuncDataTemplate<ITab>((_, _) => new TabHeader(close));
}
