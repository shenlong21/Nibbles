using Avalonia.Media;

namespace Nibbles.App;

/// <summary>What lifts a thing off the window: how far down its shadow falls and how far it spreads. The colour is the
/// theme's (<c>PopupShadowBrush</c>, <c>TabShadowBrush</c>), so a shadow is made when a theme is, not written in a style.</summary>
public static class Shadows
{
    /// <summary>A popup, a card, a menu: well off the page.</summary>
    public static BoxShadows Popup(Color colour) => new(new BoxShadow { OffsetX = 0, OffsetY = 6, Blur = 20, Spread = 0, Color = colour });

    /// <summary>The open tab: hardly off its strip.</summary>
    public static BoxShadows Tab(Color colour) => new(new BoxShadow { OffsetX = 0, OffsetY = 1, Blur = 2, Spread = 0, Color = colour });
}
