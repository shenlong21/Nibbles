using Avalonia;

namespace Nibbles.Ui;

/// <summary>The room round what a control holds. Each step of <see cref="Gaps"/> on all four sides, then the few shapes
/// the styles give a control (named for what takes them). A Margin or a Padding is one of these, or a Thickness made of
/// <see cref="Gaps"/> steps, never a number of its own.</summary>
public static class Insets
{
    public static readonly Thickness Hair = new(Gaps.Hair);
    public static readonly Thickness Tight = new(Gaps.Tight);
    public static readonly Thickness Small = new(Gaps.Small);
    public static readonly Thickness Normal = new(Gaps.Normal);
    public static readonly Thickness Wide = new(Gaps.Wide);
    public static readonly Thickness Group = new(Gaps.Group);
    public static readonly Thickness Page = new(Gaps.Page);
    public static readonly Thickness Screen = new(Gaps.Screen);

    /// <summary>A button with words.</summary>
    public static readonly Thickness Button = new(Gaps.Wide, 0);

    /// <summary>A flat button: a title bar's, a crumb, a status item.</summary>
    public static readonly Thickness Flat = new(Gaps.Normal, Gaps.Tight);

    /// <summary>A text field.</summary>
    public static readonly Thickness Field = new(Gaps.Normal, Gaps.Tight, Gaps.Small, Gaps.Tight);

    /// <summary>A menu item.</summary>
    public static readonly Thickness MenuItem = new(Gaps.Wide, Gaps.Hair, Gaps.Wide, Gaps.Tight);

    /// <summary>A row of a list: its words' inset from its edges.</summary>
    public static readonly Thickness Row = new(Gaps.Normal, 0, Gaps.Tight, 0);

    /// <summary>A key chip or a small tag.</summary>
    public static readonly Thickness Chip = new(Gaps.Small, Gaps.Hair);

    /// <summary>A tab: a little room at its sides, and above and below what the strip has over the tab's height.</summary>
    public static readonly Thickness Tab = new(Gaps.Hair, (Sizes.TabStrip - Sizes.Control) / 2);

    /// <summary>What a tab holds: its words, its close mark nearer its edge.</summary>
    public static readonly Thickness TabLabel = new(Gaps.Normal + Gaps.Hair, 0, Gaps.Small, 0);

    /// <summary>The mark under the open tab: in from the tab's corners.</summary>
    public static readonly Thickness TabMark = new(Radii.Tab.TopLeft, 0);

    /// <summary>The strip the tabs stand on: a little room before the first.</summary>
    public static readonly Thickness TabStrip = new(Gaps.Small, 0, 0, 0);

    /// <summary>A tool button at the end of the tab strip.</summary>
    public static readonly Thickness TabTool = new(0, 0, Gaps.Small, 0);

    /// <summary>A filter field in its row: in from the sides, none above or below.</summary>
    public static readonly Thickness Filter = new(Gaps.Small, 0, Gaps.Tight, 0);

    /// <summary>A tree's edges.</summary>
    public static readonly Thickness Tree = new(Gaps.Tight, 0);

    /// <summary>Room below only, a page's section from the next.</summary>
    public static readonly Thickness Bottom = new(0, 0, 0, Gaps.Screen);

    /// <summary>Room after a mark, before the words beside it.</summary>
    public static readonly Thickness Mark = new(0, 0, Gaps.Page, 0);

    /// <summary>Room under a title, over its line of words.</summary>
    public static readonly Thickness Title = new(0, 0, 0, Gaps.Tight);

    /// <summary>Room after a chip or a badge, before its words.</summary>
    public static readonly Thickness Chipped = new(0, 0, Gaps.Wide, 0);

    /// <summary>A little room above only, a hint under its title.</summary>
    public static readonly Thickness Above = new(0, Gaps.Hair, 0, 0);

    /// <summary>A section's header in the source control view: its chevron in from the edge, room before the count.</summary>
    public static readonly Thickness ScmHeader = new(Gaps.Small, 0, Gaps.Normal, 0);

    /// <summary>A file's row there, in as far as the message box, so the icons stand under its words.</summary>
    public static readonly Thickness ScmRow = new(Gaps.Page, 0, Gaps.Normal, 0);

    /// <summary>The message box and the commit button: in as far as the rows, and a little above and below.</summary>
    public static readonly Thickness ScmInput = new(Gaps.Page, Gaps.Tight, Gaps.Normal, Gaps.Tight);

    /// <summary>The welcome page: in from the window's edges, less below.</summary>
    public static readonly Thickness Welcome = new(Gaps.Screen, Gaps.Screen, Gaps.Screen, Gaps.Page);

    /// <summary>A menu's item: in from the menu's frame, none above or below.</summary>
    public static readonly Thickness MenuRow = new(Gaps.Tight, 0);

    /// <summary>The room round a menu's frame that its shadow is drawn in: its reach, more below than above.</summary>
    public static readonly Thickness MenuRoom = new(Gaps.Wide, Gaps.Wide, Gaps.Wide, Gaps.Wide + Gaps.Normal);

    /// <summary>The buttons in a tool window's header: in from its end.</summary>
    public static readonly Thickness PanelActions = new(Gaps.Normal, 0, Gaps.Small, 0);

    /// <summary>A row of a list: its words' inset from the row's rounded edge.</summary>
    public static readonly Thickness TreeRow = new(Gaps.Small, 0);

    /// <summary>A tree row's chevron: the row's own inset before it, and room to make its slot as wide as an icon.</summary>
    public static readonly Thickness TreeChevron = new(Gaps.Small + (Sizes.Icon - Sizes.IconTiny) / 2, 0, (Sizes.Icon - Sizes.IconTiny) / 2, 0);

    /// <summary>The chosen mark down a row's start: in from the row's corners.</summary>
    public static readonly Thickness RowMark = new(0, Radii.Control.TopLeft);

    /// <summary>A tree row's icon: a little after its chevron's slot.</summary>
    public static readonly Thickness TreeIcon = new(Gaps.Hair, 0, 0, 0);

    /// <summary>The status bar: the room at its ends.</summary>
    public static readonly Thickness StatusBar = new(Gaps.Wide, 0);

    /// <summary>An item of the status bar.</summary>
    public static readonly Thickness StatusItem = new(Gaps.Small, 0);

    /// <summary>The last item of the status bar: its words reach the bar's end, its padding left over it.</summary>
    public static readonly Thickness StatusEnd = new(0, 0, -Gaps.Small, 0);

    /// <summary>The room after an item that stands apart from the ones beside it (the branch, the changes).</summary>
    public static readonly Thickness StatusGroup = new(0, 0, Gaps.Wide, 0);

    /// <summary>A button of the stripe: a little room above and below, centred between the sides.</summary>
    public static readonly Thickness Stripe = new(0, Gaps.Hair);

    /// <summary>The stripe's bottom group, as far up from its foot as the top group's first button is from its top.</summary>
    public static readonly Thickness StripeFoot = new(0, 0, 0, Gaps.Tight);

    /// <summary>A tool window's tab's words (PanelTabs), in from its ends.</summary>
    public static readonly Thickness PanelTab = new(Gaps.Wide, 0);

    /// <summary>A tool window's title, in from the edge.</summary>
    public static readonly Thickness ToolTitle = new(Gaps.Wide + Gaps.Hair, 0, 0, 0);

    /// <summary>A dialog's foot.</summary>
    public static readonly Thickness Footer = new(Gaps.Group, Gaps.Normal + Gaps.Hair);

    /// <summary>None: a tab that fills its strip.</summary>
    public static readonly Thickness None = new(0);

    /// <summary>Room to the left only (an icon inside a field, a tab's glyph).</summary>
    /// <summary>A card's room: more at its sides than above and below, so it covers little of the code.</summary>
    public static readonly Thickness Card = new(Gaps.Wide, Gaps.Normal);

    /// <summary>The outset of a focus ring: it stands just outside the control's edge.</summary>
    public static readonly Thickness Ring = new(-Hairlines.Thick);

    public static readonly Thickness Lead = new(Gaps.Normal, 0, 0, 0);

    /// <summary>Room above only (a popup under a bar).</summary>
    public static readonly Thickness Under = new(0, Gaps.Tight, 0, 0);

    /// <summary>The same step either side and none above or below (a heading's, a bar's).</summary>
    public static readonly Thickness Sides = new(Gaps.Normal, 0);

    /// <summary>The same step above and below and none to the sides.</summary>
    public static readonly Thickness Stacked = new(0, Gaps.Tight);
}
