namespace Nibbles.App;

/// <summary>The widths a popup or a dialog may have, and the room inside it, so that the palette, a search, a dialog and a
/// card are alike. A popup or a dialog takes its width from here, never a number of its own.</summary>
public static class PopupFrame
{
    /// <summary>A question, a name to type, the settings, a card of a few words.</summary>
    public const double Narrow = 400;

    /// <summary>A form of several fields (a connection).</summary>
    public const double Medium = 480;

    /// <summary>A search over the folder (the palette), and the most a card is wide.</summary>
    public const double Wide = 640;

    /// <summary>A search with a preview beside it.</summary>
    public const double Widest = 860;

    /// <summary>The widths a popup may have.</summary>
    public static IReadOnlyList<double> Widths { get; } = [Narrow, Medium, Wide, Widest];

    /// <summary>The narrowest width, up to <paramref name="most"/>, that holds <paramref name="natural"/>; else <paramref name="most"/>.</summary>
    public static double Fitting(double natural, double most = Wide) =>
        Widths.Where(width => width <= most).FirstOrDefault(width => width >= natural, most);
}
