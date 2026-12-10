namespace Nibbles.Ui;

/// <summary>The resources that are neither a brush, an icon nor a token: the code's typeface, the shadows and the shape
/// of the window, which a theme makes.</summary>
public static class ResourceKeys
{
    public const string CodeFont = "CodeFont";

    /// <summary>The terminal's typeface: the person's own, or the code's.</summary>
    public const string TerminalFont = "TerminalFont";

    /// <summary>The same face, under the name the editor's own parts ask for.</summary>
    public const string EditorPartsFont = "Passenger.CodeFont";

    /// <summary>The window's own typeface, by the name Fluent reads it under.</summary>
    public const string WindowFont = "ContentControlThemeFontFamily";

    public const string ControlCorner = "ControlCornerRadius";
    public const string OverlayCorner = "OverlayCornerRadius";
    public const string RadiusSmall = "Radius.Small";
    public const string RadiusControl = "Radius.Control";
    public const string RadiusTool = "Radius.Tool";
    public const string RowCorner = "RowCorner";
    public const string RowInset = "RowInset";
    public const string RadiusCard = "Radius.Card";
    public const string RadiusCount = "Radius.Count";
    public const string RadiusTab = "Radius.Tab";
    public const string TabStripHeight = "Size.TabStrip";
    public const string HeaderHeight = "Size.Header";
    public const string TabLabel = "Inset.TabLabel";
    public const string ToolTitle = "Inset.ToolTitle";
    public const string PopupEdge = "Hairline.Popup";
    public const string TabHeight = "TabHeight";
    public const string TabMarkSide = "TabMarkSide";
    public const string Backdrop = "Backdrop";
    public const string PopupShadow = "PopupShadow";
    public const string TabCorner = "TabCorner";
    public const string TabInset = "TabInset";
    public const string TabShadow = "TabShadow";
}
