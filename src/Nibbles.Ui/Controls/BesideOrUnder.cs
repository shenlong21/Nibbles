using Avalonia;
using Avalonia.Controls;

namespace Nibbles.Ui;

/// <summary>Words with their actions beside them, at the right, while the words keep enough room to be read
/// (<see cref="Sizes.BannerWordsLeast"/>, or their own width where they are shorter); where they would not, the actions stand
/// under the words, on as many lines as they need.</summary>
public sealed class BesideOrUnder : Panel
{
    private readonly Control words;
    private readonly WrapPanel actions = new() { ItemSpacing = Gaps.Small, LineSpacing = Gaps.Small };
    private bool under;

    public BesideOrUnder(Control words)
    {
        this.words = words;
        Children.AddRange([actions, words]);
    }

    /// <summary>What can be done about what the words say, from the first.</summary>
    public Controls Actions => actions.Children;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (actions.Children.Count == 0)
        {
            under = false;
            actions.Measure(availableSize);
            words.Measure(availableSize);
            return words.DesiredSize;
        }
        actions.Measure(Size.Infinity);
        words.Measure(Size.Infinity);
        double beside = availableSize.Width - actions.DesiredSize.Width - Gaps.Wide;
        under = beside < Math.Min(words.DesiredSize.Width, Sizes.BannerWordsLeast);
        if (under)
        {
            words.Measure(availableSize);
            actions.Measure(availableSize);
            return new Size(Math.Max(words.DesiredSize.Width, actions.DesiredSize.Width),
                words.DesiredSize.Height + Gaps.Small + actions.DesiredSize.Height);
        }
        words.Measure(new Size(beside, availableSize.Height));
        return new Size(words.DesiredSize.Width + Gaps.Wide + actions.DesiredSize.Width,
            Math.Max(words.DesiredSize.Height, actions.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Size its = actions.DesiredSize;
        if (under)
        {
            words.Arrange(new Rect(0, 0, finalSize.Width, words.DesiredSize.Height));
            actions.Arrange(new Rect(0, finalSize.Height - its.Height, finalSize.Width, its.Height));
            return finalSize;
        }
        double gap = actions.Children.Count == 0 ? 0 : Gaps.Wide;
        words.Arrange(new Rect(0, 0, Math.Max(0, finalSize.Width - its.Width - gap), finalSize.Height));
        actions.Arrange(new Rect(finalSize.Width - its.Width, (finalSize.Height - its.Height) / 2, its.Width, its.Height));
        return finalSize;
    }
}
