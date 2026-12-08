# Tool windows

How every side window (Explorer, Source Control, Connections, and any after them) is built. The shape is Passenger's
explorer's. A new one follows this; a change to the look is made in the shared part, so that all of them move together.

## From top to bottom

| Part | What it is | Made by |
|---|---|---|
| Header | The window's title, its own icon buttons, then Hide. | the dock (`ToolPane`), from the `ToolWindow`'s `HeaderActions` |
| Bars | A filter (`SearchBox`), tabs with their buttons (`PanelTabs`). Each has a hairline under it. | `PanelView.AddBar` |
| List | Flat rows, a tree kept in a list, or a tree. | `ListRow.Content`, `ListRow.Tree`, `TreeView` |
| Nothing to list | A line in the middle saying why, with a link to what to do about it. | `EmptyState` |

## Rules

1. The view is a `PanelView`. The dock refuses a side window whose view is not one.
2. A view makes no header, title or Hide of its own. Buttons that act on the whole window are given as `HeaderActions`.
3. A filter or a form goes in `AddBar`. A bar with nothing to do (a filter over no items) is hidden.
4. A list has the class `rows` (`StyleClasses.Rows`). Its rows are chosen, hovered and marked by that style alone.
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

1. The view is a `BottomView`. The dock refuses a bottom window whose view is not one.
2. Its one bar is made by `AddBar`: the title, the window's own parts (tabs are `PanelTabs`), its filters and buttons at
   the end, then Hide, over a hairline. It makes no title or Hide of its own.
3. The view stands on a tool window's ground. Content with a ground of its own (a terminal) paints it under the bar only.
4. A list has the class `rows`; a row's first icon stands under the bar's title, and what describes the row (a folder, a
   place, a count) follows its words, giving way before they do.

`PanelTests` (`tests/Nibbles.Tests/Window`) holds the rows' and headings' height, the alignment of icons and the bottom
windows' shared bar. A new window adds itself there.
