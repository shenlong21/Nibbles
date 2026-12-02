namespace Nibbles.App;

/// <summary>The one spacing scale. Every margin, padding and spacing between controls is one of these steps (or 0), never
/// a number of its own, so that like things stand alike in every window. <c>DesignRulesTests</c> fails the build on any
/// other number, and on a step that <c>Design/Tokens.axaml</c> does not repeat, which is what the styles and windows
/// written in XAML take theirs from.</summary>
public static class Gaps
{
    /// <summary>Between the lines of one item (a name over its detail) and between a bar's buttons.</summary>
    public const double Hair = 2;

    /// <summary>Between a field and what is its own (its label, its button), and a row's ends.</summary>
    public const double Tight = 4;

    /// <summary>Between an icon and its words, and between the rows of a list of options.</summary>
    public const double Small = 6;

    /// <summary>Between controls in a row, and a list's rows' inset from its edge.</summary>
    public const double Normal = 8;

    /// <summary>Between a form's fields; a popup's and a card's inset.</summary>
    public const double Wide = 12;

    /// <summary>Between a page's sections, and a panel page's inset.</summary>
    public const double Group = 16;

    /// <summary>A dialog's edges.</summary>
    public const double Page = 20;

    /// <summary>The edges of a screen standing alone (the welcome screen).</summary>
    public const double Screen = 32;
}
