# Source Control's tabs under its buttons

status: review
branch: fix/source-control-tabs

## Asks

- A1 (2026-12-22) From the review of the site's screenshots, where "Stashes" runs into the refresh button. The owner: "what
  is app bug you are talking about?", then "fix the previous listed and the other two in separate branch".

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 In a narrow side, no tab of Source Control is drawn under the buttons beside it, and a test holds it. (A1) — evidence:
  `SourceControlTests.The_tabs_give_way_to_the_buttons_in_a_narrow_side`, at four widths: failed before the change, passes after;
  its pictures looked at (`git-tabs-217`, `git-tabs-280`)
- [x] R2 The other windows that use the same tabs (Problems, the terminal, History, Find) still answer as they did. (A1) — evidence:
  the whole suite, with `ToolWindowOptionsTests`, `StatusBarTests`, `HistoryTests` and `FindWindowTests`

## Design

**The cause.** `PanelTabs` was a `StackPanel`, which gives each tab its whole width however little room there is, so the names'
ellipsis never came and the last tab was drawn on under the buttons. With one stash ("Stashes 1") it happened at the side's
own first width, 280.

**The fix.** `PanelTabs` is a `ShrinkingRow`, the row the bars already use: its tabs give way from the last one back, each to
`Sizes.PanelTabLeast`, and what still has no room is cut at the row's edge. Nothing in Source Control itself changed, so every
window with these tabs has it.

## Audit

- Checked: the whole suite on Windows (Release).
- Not checked: Linux; the running app by hand; the other windows' tabs by eye. The `reviewer` has not looked at it yet.
- A name that is shortened has no tip with the whole of it; at the narrowest the last tab is little more than its ellipsis.
