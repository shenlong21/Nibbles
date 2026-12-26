using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>What a stripe's button shows where the windows are named: its window's name written down the stripe, or its icon
/// where the stripe has no room for every name. The name is measured either way, so the stripe knows when it would fit.</summary>
public sealed class StripeFace : Panel
{
    private readonly LayoutTransformControl name;
    private readonly PathIcon icon;
    private double told;

    internal StripeFace(PathIcon icon, string name)
    {
        this.icon = icon;
        this.name = new LayoutTransformControl
        {
            LayoutTransform = new RotateTransform(-90),
            Child = new TextBlock { Text = name, Classes = { StyleClasses.Caption } },
        };
        Children.AddRange([this.icon, this.name]);
        Named = true;
    }

    /// <summary>Raised when the name is measured to another height (a theme's font): the icon's size, which the button takes
    /// while it shows, does not tell the stripe.</summary>
    public event Action? NameHeightChanged;

    /// <summary>How tall the name is, shown or not, once measured.</summary>
    public double NameHeight => name.DesiredSize.Height;

    /// <summary>Whether the name shows, or the icon in its place.</summary>
    public bool Named
    {
        get;
        set
        {
            field = value;
            name.Opacity = value ? 1 : 0;
            icon.Opacity = value ? 0 : 1;
            InvalidateMeasure();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        name.Measure(Size.Infinity);
        // Against the height last told: the layout may have measured the name already, before this.
        if (NameHeight != told)
        {
            told = NameHeight;
            NameHeightChanged?.Invoke();
        }
        icon.Measure(Size.Infinity);
        return Named ? name.DesiredSize : icon.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (Control child in Children)
        {
            child.Arrange(new Rect(finalSize).CenterRect(new Rect(child.DesiredSize)));
        }
        return finalSize;
    }
}
