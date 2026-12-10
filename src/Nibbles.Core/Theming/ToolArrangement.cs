namespace Nibbles.Core.Theming;

/// <summary>Where the tool windows stand: a window's place is the person's move if it has one, else the theme's place, else
/// the first place of its kind (the caller's). The moves hold over every theme until <see cref="Reset"/>; the names of windows
/// this version does not have are kept, so that a later version that has them finds them where they were put.</summary>
public sealed class ToolArrangement
{
    private readonly Dictionary<string, ToolSpot> moved;

    /// <param name="moves">The moves kept before, by window name.</param>
    public ToolArrangement(IReadOnlyDictionary<string, ToolSpot>? moves = null) =>
        moved = moves is null ? [] : new Dictionary<string, ToolSpot>(moves);

    /// <summary>The person's moves, by window name, as they are kept in the session.</summary>
    public IReadOnlyDictionary<string, ToolSpot> Moved => moved;

    /// <summary>Where a window stands.</summary>
    /// <param name="id">The window's name.</param>
    /// <param name="theme">The places the theme gives.</param>
    /// <param name="first">The first place of the window's kind, where neither says.</param>
    public ToolSpot Spot(string id, IReadOnlyDictionary<string, ToolSpot> theme, ToolSpot first) =>
        moved.TryGetValue(id, out ToolSpot spot) || theme.TryGetValue(id, out spot) ? spot : first;

    /// <summary>The theme's places with the moves over them.</summary>
    public IReadOnlyDictionary<string, ToolSpot> Over(IReadOnlyDictionary<string, ToolSpot> theme)
    {
        Dictionary<string, ToolSpot> places = new(theme);
        foreach ((string id, ToolSpot spot) in moved)
        {
            places[id] = spot;
        }
        return places;
    }

    /// <summary>Keeps a window's move.</summary>
    public void Move(string id, ToolSpot spot) => moved[id] = spot;

    /// <summary>Brings back the theme's places.</summary>
    public void Reset() => moved.Clear();
}
