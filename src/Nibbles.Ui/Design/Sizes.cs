namespace Nibbles.Ui;

/// <summary>The fixed sizes of the window's parts: bars and rows, icons, fields and the room a list or a page may take.
/// A Width, Height, MinHeight or MaxWidth is one of these, never a number of its own.</summary>
public static class Sizes
{
    /// <summary>A list's or a tree's row.</summary>
    public const double Row = 24;

    /// <summary>The width of a row's tick box.</summary>
    public const double RowCheck = 20;

    /// <summary>The least height of a commit's message.</summary>
    public const double CommitMessage = 72;

    /// <summary>A button's or a field's least height; a toolbar's button, a widget, a tab, a form row, a list's marker column.</summary>
    public const double Control = 28;

    /// <summary>A tool window's header (a side panel's, a terminal's bar).</summary>
    public const double Header = 38;

    /// <summary>The breadcrumb bar over an editor.</summary>
    public const double Breadcrumb = 32;

    /// <summary>What a level of a tree is in from the one above.</summary>
    public const double TreeIndent = 16;

    /// <summary>A submenu's lift, so its first item stands level with the item that opened it: its frame's edge and its list's top inset.</summary>
    public const double SubmenuRaise = -(Gaps.Tight + Hairlines.Width);

    /// <summary>The widest a menu is.</summary>
    public const double MenuMost = 456;

    /// <summary>A tile of the welcome page: its least height, its least width, its chip and the icon on it.</summary>
    public const double Tile = 76;

    public const double TileLeast = 200;

    public const double TileChip = 40;

    public const double TileIcon = 20;

    /// <summary>A row of the recent list on the welcome page.</summary>
    public const double RecentRow = 44;

    /// <summary>The project's initials in a recent row.</summary>
    public const double Initials = 28;

    /// <summary>The widest the welcome page is.</summary>
    public const double WelcomePage = 920;

    /// <summary>The mark on the welcome page.</summary>
    public const double WelcomeMark = 64;

    /// <summary>The least a button at a dialog's foot is wide.</summary>
    public const double ButtonLeast = 80;

    /// <summary>A count in a round badge.</summary>
    public const double Count = 18;

    /// <summary>The row a filter field stands in, under a tool window's header.</summary>
    public const double FilterRow = 32;

    /// <summary>How far the pointer moves, pressed on a row or a tab, before it is dragging and no longer clicking.</summary>
    public const double DragStart = 6;

    /// <summary>The status bar.</summary>
    public const double StatusBar = 26;

    /// <summary>An item of the status bar.</summary>
    public const double StatusItem = 22;

    /// <summary>The stripe down the window's side.</summary>
    public const double StripeBar = 40;

    /// <summary>A button of the stripe.</summary>
    public const double StripeButton = 30;

    /// <summary>The rule between a stripe's upper and lower groups of windows: its width.</summary>
    public const double StripeRule = 22;

    /// <summary>The window's title bar and a dialog's.</summary>
    public const double TitleBar = 40;

    /// <summary>The strip the tabs stand in.</summary>
    public const double TabStrip = 38;

    /// <summary>The editor's tabs where they stand in a column.</summary>
    public const double TabColumn = 200;

    /// <summary>A caption button (minimise, maximise, close).</summary>
    public const double CaptionButton = 46;

    /// <summary>An icon beside words.</summary>
    public const double Icon = 16;

    /// <summary>The icon of a strip button.</summary>
    public const double IconLarge = 18;

    /// <summary>An icon in a dense row (a changed file, a tab).</summary>
    public const double IconSmall = 14;

    /// <summary>An icon in the status bar.</summary>
    public const double IconStatus = 12;

    /// <summary>A chevron or a close mark.</summary>
    public const double IconTiny = 10;

    /// <summary>A scrollbar's breadth.</summary>
    public const double ScrollBar = 10;

    /// <summary>The editor's scrollbar, broader as it carries the error stripe's marks.</summary>
    public const double EditorScrollBar = 14;

    /// <summary>A scrollbar's thumb at rest, and under the pointer.</summary>
    public const double ScrollThumb = 6;

    public const double ScrollThumbHover = 8;

    /// <summary>The shortest a thumb is.</summary>
    public const double ScrollThumbLeast = 24;

    /// <summary>The unsaved dot on a tab.</summary>
    public const double Dot = 8;

    /// <summary>The project initials beside the folder's name.</summary>
    public const double Badge = 20;

    /// <summary>A kind's badge in a list (a completion's), wide and tall.</summary>
    public const double KindBadge = 16;

    /// <summary>The widest a completion row's detail is, at the row's end.</summary>
    public const double CompletionDetail = 200;

    /// <summary>The least a completion list is wide.</summary>
    public const double CompletionLeast = 240;

    /// <summary>The fields of the bar that finds in a file, and the room for its count of matches.</summary>
    public const double FindField = 220;
    public const double FindCount = 72;

    /// <summary>The first height of the bottom panel.</summary>
    public const double PanelFirst = 260;

    /// <summary>The monogram on the welcome screen.</summary>
    public const double Logo = 72;

    /// <summary>The widest a form's label grows before it wraps.</summary>
    public const double FormLabel = 160;

    /// <summary>The height of a tall dialog (Settings).</summary>
    public const double DialogTall = 640;

    /// <summary>The column of pages at the left of an options dialog.</summary>
    public const double PagesColumn = 220;

    /// <summary>The widest an option's editor is: a list, a line of text; its note wraps where it ends.</summary>
    public const double OptionEditor = 400;

    /// <summary>The widest a number box is: room for the longest number a setting takes, and its buttons.</summary>
    public const double NumberField = 140;

    /// <summary>The narrowest a shortened step of the breadcrumbs is: a few letters and the ellipsis.</summary>
    public const double CrumbLeast = 40;

    /// <summary>The side panel.</summary>
    public const double SidePanel = 280;

    /// <summary>The least the bottom panel is kept at when shown.</summary>
    public const double PanelLeast = 80;

    /// <summary>The least and most a box for several lines of text (a commit message) is.</summary>
    public const double TextAreaLeast = 56;

    public const double TextAreaMost = 140;

    /// <summary>Problems' filter field, on its bar.</summary>
    public const double ProblemsFilter = 200;

    /// <summary>The most a list under a search box shows before it scrolls.</summary>
    public const double ListMost = 360;

    /// <summary>The widest a row's detail is (a command's note), so the row's name keeps its room.</summary>
    public const double RowDetail = 300;

    /// <summary>The least a row's icon and name keep where columns stand before them: the columns go first.</summary>
    public const double RowNameLeast = 160;

    /// <summary>The least a banner's words keep beside its buttons: with less, the buttons go under them.</summary>
    public const double BannerWordsLeast = 200;

    /// <summary>A preview of a file under a popup's list (Find in Files).</summary>
    public const double Preview = 180;

    /// <summary>The widest a page of reading is.</summary>
    public const double Reading = 880;

    /// <summary>The widest a cell of a table in a document is.</summary>
    public const double Cell = 400;

    /// <summary>The first size of the main window, and the least it is shrunk to.</summary>
    public const double WindowWidth = 1200;

    public const double WindowHeight = 760;

    public const double WindowLeastWidth = 640;

    public const double WindowLeastHeight = 400;

    /// <summary>The least and most the side panel and the bottom panel are kept to when a saved size is read.</summary>
    public const double SideLeast = 160;

    public const double SideMost = 800;

    /// <summary>The least of the window the editor keeps however far a panel is dragged or large it was saved: this part
    /// of the room, and never less than this, in height (its tabs, its breadcrumbs and some lines) or in width.</summary>
    public const double EditorShare = 0.25;

    public const double EditorLeast = 160;

    public const double PanelMost = 1200;

    /// <summary>A menu row: the room for its words and its keys.</summary>
    public const double MenuItem = 220;

    /// <summary>The most a window the person has made may be (a bound for a saved size).</summary>
    public const double WindowMost = 10000;

    /// <summary>How far a new window stands, down and right, from the one it was opened from.</summary>
    public const double WindowStep = 28;

    /// <summary>The least the title bar's project and branch widgets narrow to, and the widest the project's name is; the
    /// least a tool window's title narrows to: a few letters and the ellipsis (ShrinkingRow).</summary>
    public const double ProjectLeast = 80;

    public const double BranchLeast = 76;

    public const double ProjectNameMost = 240;

    public const double TitleLeast = 32;

    /// <summary>The least a tool window's tab narrows to: its margins, a few letters and the ellipsis; and one that closes,
    /// which has its × and the gap before it besides.</summary>
    public const double PanelTabLeast = 56;

    public const double PanelTabClosesLeast = 78;

    /// <summary>The room the status bar's words keep beside its items: a sentence of the bar's, so an item that goes whole goes
    /// before it is cut.</summary>
    public const double StatusSaidLeast = 300;
}
