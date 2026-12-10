namespace Nibbles.App.Docking;

/// <summary>The words of a tool window's Options menu (the header's ⋮ and a stripe button's right click), as Passenger's
/// DockingWords holds them. Options and Hide are the header's own words.</summary>
internal static class DockingWords
{
    public const string Options = ToolHeader.OptionsWord;

    public const string Hide = ToolHeader.HideWord;

    public const string MoveTo = "Move to";

    public const string Maximize = "Maximize";

    public const string RestoreSize = "Restore Size";

    public const string ResetLayout = "Reset Layout";

    /// <summary>What a place is called in Move to.</summary>
    public static string Spot(ToolSpot spot) => spot switch
    {
        ToolSpot.LeftTop => "Left Top",
        ToolSpot.LeftBottom => "Left Bottom",
        ToolSpot.RightTop => "Right Top",
        ToolSpot.RightBottom => "Right Bottom",
        ToolSpot.BottomLeft => "Bottom Left",
        _ => "Bottom Right",
    };
}
