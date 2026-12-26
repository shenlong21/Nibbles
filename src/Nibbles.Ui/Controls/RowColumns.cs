using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Nibbles.Ui;

/// <summary>The facts a row starts with, as columns in the code's typeface, muted (<c>ls -la</c>'s). Where the row has no room
/// for them and its name (<see cref="Sizes.RowNameLeast"/>), whole columns go. What goes is worked out from the row's width and
/// the columns' alone, never from the row's own words, so every row of a list drops the same ones and they stay in line.</summary>
public sealed class RowColumns : Panel
{
    private readonly IReadOnlyList<string> columns;
    private readonly IReadOnlyList<int> goes;
    private readonly TextBlock shown;
    private double letter;

    /// <param name="columns">Each column's text, padded to the same length in every row, with the spaces that part it from the
    /// next.</param>
    /// <param name="goes">The columns' places in the order they go, the first to go first.</param>
    public RowColumns(IReadOnlyList<string> columns, IReadOnlyList<int> goes)
    {
        this.columns = columns;
        this.goes = goes;
        shown = new TextBlock
        {
            Text = Without(0),
            Classes = { StyleClasses.Code, StyleClasses.Muted },
            VerticalAlignment = VerticalAlignment.Center,
        };
        // Told here, as a row whose columns have all gone shows no words whose size could tell of another font.
        shown.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBlock.FontFamilyProperty || e.Property == TextBlock.FontSizeProperty)
            {
                letter = 0;
                InvalidateMeasure();
            }
        };
        Children.Add(shown);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        shown.Measure(Size.Infinity);
        // One width for every letter, as the code's typeface has. Read from all the columns and not from what is shown, whose
        // rounded width would have a row's columns go by what it showed before.
        if (letter <= 0)
        {
            string whole = Without(0);
            using TextLayout all = new(whole, new Typeface(shown.FontFamily, shown.FontStyle, shown.FontWeight), shown.FontSize, null);
            letter = all.WidthIncludingTrailingWhitespace / Math.Max(1, whole.Length);
        }
        double room = availableSize.Width - Sizes.RowNameLeast - Gaps.Normal;
        int gone = 0;
        while (gone < goes.Count && Without(gone).Length * letter > room)
        {
            gone++;
        }
        string fits = Without(gone);
        if (fits != shown.Text)
        {
            shown.Text = fits;
            shown.Measure(Size.Infinity);
        }
        return new Size(fits.Length == 0 ? 0 : shown.DesiredSize.Width + Gaps.Normal, shown.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        shown.Arrange(new Rect(finalSize));
        return finalSize;
    }

    /// <summary>The columns left once the first so many to go have gone.</summary>
    private string Without(int gone) => string.Concat(columns.Where((_, at) => !goes.Take(gone).Contains(at))).TrimEnd();
}
