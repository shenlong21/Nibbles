# Side panels

How every side window (Explorer, Source Control, Connections, and any after them) is built. The shape is Passenger's
explorer's. A new one follows this; a change to the look is made in the shared part, so that all of them move together.

## From top to bottom

| Part | What it is | Made by |
|---|---|---|
| Header | The window's title, its own icon buttons, then Hide. | the dock (`ToolPane`), from the `ToolWindow`'s `HeaderActions` |
| Bars | A filter (`SearchBox`), or a form (the commit message and button). Each has a hairline under it. | `PanelView.AddBar` |
| List | Flat rows and section headings, or a tree. | `ListRow.Content`, `PanelSection`, `TreeView` |
| Nothing to list | A line in the middle saying why, with a link to what to do about it. | `EmptyState` |

## Rules

1. The view is a `PanelView`. The dock refuses a side window whose view is not one.
2. A view makes no header, title or Hide of its own. Buttons that act on the whole window are given as `HeaderActions`.
3. A filter or a form goes in `AddBar`. A bar with nothing to do (a filter over no items) is hidden.
4. A list has the class `rows` (`StyleClasses.Rows`). Its rows are chosen, hovered and marked by that style alone.
5. A row's content is `ListRow.Content`: icon, name, a detail set back after it, then its buttons and a mark at the end.
   A row is one line, `Size.Row` high. What does not fit is cut in the detail first; a tip says it whole.
6. A part that opens and closes is headed by a `PanelSection`: the tree's chevron, the name, a count, and the buttons for
   all of it.
7. What stands one level in (a section's files) is given `level: 1`. Nothing sets a left margin to line itself up:
   `ListRow.ContentStart(level)` is where a row's content starts.
8. A row's or a heading's buttons are `ToolButtons.Small`. They show under the pointer, on the chosen row and on a heading
   with the keys. What they do is also reachable without them: a list's keys (`ListKeys`) or a menu (`ListMenus`).
9. A single click, or Enter, does the row's main thing (open, show the changes, log in).

`PanelTests` (`tests/Nibbles.Tests/Window`) holds the row's height, the headings' and the alignment of icons. A new side
window adds itself there.
