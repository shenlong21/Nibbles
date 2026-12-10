using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Nibbles.Core.Theming;

/// <summary>Where a tool window can stand: either half of a side, or either half of the panel under the editor. Written by
/// name where a session keeps a move.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ToolSpot>))]
public enum ToolSpot
{
    LeftTop,
    LeftBottom,
    RightTop,
    RightBottom,
    BottomLeft,
    BottomRight,
}

/// <summary>Where the editor's tabs stand: a row across its top, or a column down one side.</summary>
public enum TabsPlace
{
    Top,
    Left,
    Right,
}

/// <summary>How a theme arranges the window (a palette's <c>"layout"</c>): which windows stand where, which are open when the
/// theme is chosen and how large the areas are, where the editor's tabs stand, whether the tool windows are switched by
/// icons or by names, and whether a search's matches are kept in the Find window.</summary>
public sealed record ThemeLayout(
    IReadOnlyDictionary<string, ToolSpot> Places, IReadOnlyList<string> Open, double? Left, double? Right, double? Bottom,
    TabsPlace EditorTabs, bool NamedWindows, bool FindInWindow)
{
    /// <summary>The window as it is with no theme arranging it.</summary>
    public static readonly ThemeLayout None = new(new Dictionary<string, ToolSpot>(), [], null, null, null, TabsPlace.Top, false, false);

    /// <summary>Reads a palette's <c>"layout"</c>. A window's name Nibbles does not know (Passenger has more of them) is kept
    /// and does nothing; <c>commit</c> is Passenger's name for Source Control.</summary>
    /// <exception cref="PaletteException">The part is not a layout; the message says why.</exception>
    public static ThemeLayout Read(JsonNode? part)
    {
        if (part is null)
        {
            return None;
        }
        JsonObject whole = part as JsonObject ?? throw new PaletteException("\"layout\" is an object.");
        Dictionary<string, ToolSpot> places = [];
        if (whole["places"] is JsonObject spots)
        {
            foreach ((string spot, JsonNode? names) in spots)
            {
                ToolSpot at = spot switch
                {
                    "leftTop" => ToolSpot.LeftTop,
                    "leftBottom" => ToolSpot.LeftBottom,
                    "rightTop" => ToolSpot.RightTop,
                    "rightBottom" => ToolSpot.RightBottom,
                    "bottomLeft" => ToolSpot.BottomLeft,
                    "bottomRight" => ToolSpot.BottomRight,
                    _ => throw new PaletteException($"\"layout\".\"places\" has no place \"{spot}\"."),
                };
                foreach (string window in Names(names, "places"))
                {
                    places[window] = at;
                }
            }
        }
        JsonObject? sizes = whole["sizes"] as JsonObject;
        double? Size(string key) => sizes?[key] is not { } given ? null
            : given is JsonValue value && value.TryGetValue(out double pixels) && pixels is >= 100 and <= 2000 ? pixels
            : throw new PaletteException($"\"layout\".\"sizes\".\"{key}\" is a number from 100 to 2000.");
        T Word<T>(string key, T left, params (string Word, T Means)[] words)
        {
            if (whole[key] is not { } given)
            {
                return left;
            }
            foreach ((string word, T means) in words)
            {
                if (given.ToString() == word)
                {
                    return means;
                }
            }
            throw new PaletteException($"\"layout\".\"{key}\" is one of {string.Join(", ", words.Select(each => each.Word))}.");
        }
        return new ThemeLayout(places, Names(whole["open"], "open"), Size("left"), Size("right"), Size("bottom"),
            Word("editorTabs", TabsPlace.Top, ("top", TabsPlace.Top), ("left", TabsPlace.Left), ("right", TabsPlace.Right)),
            Word("toolWindows", false, ("icons", false), ("tabs", true)),
            Word("findResults", false, ("popup", false), ("window", true)));
    }

    private static List<string> Names(JsonNode? list, string where) => list switch
    {
        null => [],
        JsonArray names => [.. names.Select(name => name?.ToString() == "commit" ? "git" : name?.ToString() ?? string.Empty)],
        _ => throw new PaletteException($"\"layout\".\"{where}\" is a list of window names."),
    };
}
