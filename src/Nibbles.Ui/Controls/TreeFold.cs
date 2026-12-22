using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.Core.Features;

namespace Nibbles.Ui;

/// <summary>Holds the rows under a row of a tree, which slide open or shut when <see cref="IsOpen"/> changes, clipping
/// instead of squishing rows.</summary>
public sealed class TreeFold : Decorator
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<TreeFold, bool>(nameof(IsOpen));

    private readonly Slide slide;

    /// <summary>How much of its height shows, from none (0) to all of it (1).</summary>
    private double progress;

    public TreeFold()
    {
        ClipToBounds = true;
        IsVisible = false;
        slide = new Slide(AppFeatures.FolderAnimation, share => Show(true, share), () => Show(IsOpen, IsOpen ? 1 : 0));
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Scrolls a tree to an item's row. Folders above it that are still sliding open are opened at once first: until
    /// they are, the tree is too short to scroll that far.</summary>
    public static void BringIntoView(TreeView tree, object item)
    {
        if (tree.TreeContainerFromItem(item) is not { } row)
        {
            return;
        }
        foreach (TreeFold fold in row.GetVisualAncestors().OfType<TreeFold>().Where(fold => fold.slide.Running))
        {
            fold.slide.Land();
        }
        tree.UpdateLayout();
        row.BringIntoView();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty)
        {
            slide.Land();
        }
        else if (change.Property == IsOpenProperty)
        {
            // Under a row that is itself folded away there is nothing to see move.
            TopLevel? seenIn = Child is not null && Parent is Visual { IsEffectivelyVisible: true } ? TopLevel.GetTopLevel(this) : null;
            slide.Run(seenIn, progress, IsOpen ? 1 : 0, 1);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (slide.Running)
        {
            slide.Land();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is not { } child || !child.IsVisible)
        {
            return default;
        }
        if (!slide.Running)
        {
            return base.MeasureOverride(availableSize);
        }
        child.Measure(availableSize);
        return new Size(child.DesiredSize.Width, child.DesiredSize.Height * progress);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not { } child || !child.IsVisible)
        {
            return finalSize;
        }
        if (!slide.Running)
        {
            return base.ArrangeOverride(finalSize);
        }
        child.Arrange(new Rect(0, 0, finalSize.Width, child.DesiredSize.Height));
        return finalSize;
    }

    private void Show(bool shown, double share)
    {
        progress = share;
        IsVisible = shown;
        Child?.IsVisible = shown;
        InvalidateMeasure();
    }
}
