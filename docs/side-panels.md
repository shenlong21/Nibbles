# Tool windows

How every side window (Explorer, Source Control, Connections, and any after them) is built. The shape is Passenger's
explorer's. A new one follows this; a change to the look is made in the shared part, so that all of them move together.

## From top to bottom

| Part | What it is | Made by |
|---|---|---|
| Header | The window's title, its own icon buttons, then ⋮ Options (the dock shows it) and Hide. A chosen mark lies along its top while the window has the keys (the host's class `toolWindow`, a `:focus-within` style). A double click maximizes. | `ToolHeader` (Ui), which the dock (`ToolPane`) and `BottomView.AddBar` build, from the `ToolWindow`'s `HeaderActions` |
| Bars | A filter (`SearchBox`), tabs with their buttons (`PanelTabs`). Each has a hairline under it. | `PanelView.AddBar` |
| List | Flat rows, a tree kept in a list, or a tree. | `ListRow.Content`, `ListRow.Tree`, `TreeView` |
| Nothing to list | A line in the middle saying why, with a link, or a button, to what to do about it. | `EmptyState` |

## Rules

1. The view is a `PanelView`. The dock refuses a view that is neither that nor a `BottomView`. Either kind can stand in any
   of the six places (Options, Move to): a `PanelView` at the foot is under its pane's header, as at a side.
2. A view makes no header, title or Hide of its own. Buttons that act on the whole window are given as `HeaderActions`.
   What the window adds to its Options menu (⋮, or a right click on its stripe button) is `ToolWindow.Options`: its own items
   only (the Explorer's Always Select Opened File, Source Control's Pull, Push, Fetch and Stash Changes…). The dock adds
   Move to, Maximize or Restore Size, Reset Layout and Hide. A window makes no ⋮ button of its own
   (`ToolWindowRulesTests.OneMenuButtonForEveryWindow`).
3. A filter or a form goes in `AddBar`. A bar with nothing to do (a filter over no items) is hidden.
4. A list has the class `rows` (`StyleClasses.Rows`). Its rows are chosen, hovered and marked by that style alone: a
   wash with the theme's row corners (`RowCorner`), inset from the list's sides by `RowInset`, the `ChosenMark` inside the
   rounding. A tree gets the same from its `TreeViewItem` style. No list or tree has a padding, background or corners of its
   own (`DesignRulesTests.RowsAreChosenOnlyByTheSharedStyle`). A scrollbar is the one look of `ScrollBars.axaml`: thin,
   rounded, no arrows, its track only under the pointer.
5. A row's content is `ListRow.Content`: icon, name, a detail set back after it, then its buttons and a mark at the end.
   A row is one line, `Size.Row` high. What does not fit is cut in the detail first; a tip says it whole.
6. A part that opens and closes is a row of the list made by `ListRow.Tree`: the tree's chevron, a tick box where the
   rows are taken or left (`ListRow.Check`), the name and a count. A form that acts on the list (the commit message and
   buttons) stands under it, with a hairline above.
7. What stands one level in (a group's files) is given `level: 1`. Nothing sets a left margin to line itself up:
   `ListRow.ContentStart(level)` is where a row's content starts.
8. A row's buttons are `ToolButtons.Small`. They show under the pointer and on the chosen row. What they do is also reachable without them: a list's keys (`ListKeys`) or a menu (`ListMenus`).
9. A single click, or Enter, does the row's main thing (open, show the changes, log in).

## The panel under the editor

Problems, the terminal, and any window after them there.

1. The view is a `BottomView`; it brings its own header (`BottomView.Header`), which the dock answers for (Options, a double
   click). In a side, it stands under a pane whose own header is hidden; its bar's parts are cut short at its buttons where
   the room is too little.
2. Its one bar is made by `AddBar`: the title, the window's own parts (tabs are `PanelTabs`), its filters and buttons at
   the end, then Hide, over a hairline. It makes no title or Hide of its own.
3. The view stands on a tool window's ground. Content with a ground of its own (a terminal) paints it under the bar only.
4. A list has the class `rows`; a row's first icon stands under the bar's title, and what describes the row (a folder, a
   place, a count) follows its words, giving way before they do.

`PanelTests` (`tests/Nibbles.Tests/Window`) holds the rows' and headings' height, the alignment of icons and the bottom
windows' shared bar. A new window adds itself there.
