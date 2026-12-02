namespace Nibbles.App;

/// <summary>The type scale of the interface, and the bounds of the editor's. A FontSize or a LineHeight is one of these
/// (or the editor's own size, which the person sets), never a number of its own.</summary>
public static class TextSizes
{
    /// <summary>A secondary line, a key chip, a count.</summary>
    public const double Small = 11;

    /// <summary>A caption, a status item, a field's label.</summary>
    public const double Caption = 12;

    /// <summary>Everything else.</summary>
    public const double Body = 13;

    /// <summary>A page's section heading.</summary>
    public const double Section = 16;

    /// <summary>A tool window's title.</summary>
    public const double Title = 14;

    /// <summary>The welcome screen's name.</summary>
    public const double Display = 28;

    /// <summary>The least and most the person may set the editor's size to.</summary>
    public const double EditorLeast = 8;

    public const double EditorMost = 32;

    /// <summary>The first size of the editor's and the terminal's text.</summary>
    public const double EditorFirst = 14;

    /// <summary>The editor's line height, as a multiple of its size.</summary>
    public const double EditorLeading = 1.2;

    /// <summary>The line height of prose and of code in a document, as a multiple of its size.</summary>
    public const double ProseLeading = 1.55;

    public const double CodeLeading = 1.45;

    /// <summary>Code in a document, as a multiple of the size around it.</summary>
    public const double CodeScale = 0.95;
}
