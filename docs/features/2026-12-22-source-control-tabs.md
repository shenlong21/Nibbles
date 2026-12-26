# Source Control's tabs under its buttons

status: done
branch: fix/source-control-tabs

## Asks

- A1 (2026-12-22) From the review of the site's screenshots, where "Stashes" runs into the refresh button. The owner: "what
  is app bug you are talking about?", then "fix the previous listed and the other two in separate branch".
- A2 (2026-12-22) Of the review's findings below, told to them in short: "Fix the findings".

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 In a narrow side, no tab of Source Control is drawn under the buttons beside it, and a test holds it. (A1) — evidence:
  `SourceControlTests.The_tabs_give_way_to_the_buttons_in_a_narrow_side`, at four widths: failed before the change, passes after;
  its pictures looked at (`git-tabs-217`, `git-tabs-280`)
- [x] R2 The other windows that use the same tabs (Problems, the terminal, History, Find) still answer as they did. (A1) — evidence:
  the whole suite, with `ToolWindowOptionsTests`, `StatusBarTests`, `HistoryTests` and `FindWindowTests`; Find with many searches
  is R3's
- [x] R3 A tab with a × keeps some of its name, however many searches Find keeps (finding 2). (A2) — evidence:
  `FindWindowTests.Many_searches_keep_their_names_and_the_open_one_in_view`, with 6, 8 and 20; `find-tabs-8` and `find-tabs-20`
  looked at
- [x] R4 A shortened tab shows letters, and each can be reached at the side's least width (finding 3). (A2) — evidence:
  `SourceControlTests.The_tabs_give_way_to_the_buttons_in_a_narrow_side`, which now turns the wheel and opens Stashes by a click at
  each of its four widths; `git-tabs-160`, `git-tabs-160-stashes`, `git-tabs-217` and `git-tabs-280` looked at
- [x] R5 A shortened tab says its whole name in a tip, one shown whole has none (finding 4). (A2) — evidence: both tests above

## Design

**The cause.** `PanelTabs` was a `StackPanel`, which gives each tab its whole width however little room there is, so the names'
ellipsis never came and the last tab was drawn on under the buttons. With one stash ("Stashes 1") it happened at the side's
own first width, 280.

**The fix.** `PanelTabs` is a `ShrinkingRow`, the row the bars already use: its tabs give way from the last one back, each to
`Sizes.PanelTabLeast`, and what still has no room is cut at the row's edge. Nothing in Source Control itself changed, so every
window with these tabs has it.

## Review

2026-12-22, the `reviewer`, on 22e1933. **Verdict: fail**, on the gate alone: the suite is red as committed (finding 1). The fix
to Source Control's tabs itself holds.

**Items**
- R1 holds. At 280, 217 and 200 the test compares each tab's right edge with the first button's left; at 160 it compares only the
  row's edge and that the row clips, since a tab does lie past it there. The pictures at 280, 217 and 160 show nothing under a button.
  Run against the code before the fix (a scratch copy), the test fails at all four widths.
- R2 unticked. Its evidence is "the whole suite", which fails, and Find does not answer as it did (finding 2).

**Gates** (Windows, Release)
- Build: passed. `Nibbles.UnitTests`: 668 passed.
- `Nibbles.Tests`: 797 passed, 1 failed, 35 skipped (27 `RealServerTests`, 8 `ReadmePictures`). The failure is
  `ProcessRulesTests.Every_ledger_has_a_status_asks_and_items_that_name_their_ask_and_their_evidence`; it failed again alone.
  These counts are from before this section was written and R2 unticked.

**Findings**, most serious first
1. Holds back the push. This ledger, line 18 as committed: R2's "evidence:" is wrapped on to line 19, and `ProcessRulesTests.cs:77`
   reads an item's first line only. The merge 01a6302 has the same ledger and test, so main fails too. Put "evidence:" on R2's first line.
2. src/Nibbles.Ui/Controls/PanelTabs.cs:58: one least, 36, for a tab with a × and one without. The margins take 24 and the × with
   its gap 22, so a tab that closes has no room for its name: the name's width is 0. Seen in Find in a 1100 wide window with 6 and
   8 long-named tabs: the newest, which is the open one, shows only its ×, the closed ones beside it are blank, and their unseen ×
   fills the middle of the tab, where a click closes the search. Before the change the whole row of tabs went instead, so this is
   no worse than it was, but it is not "a few letters and the ellipsis" as the class says. A tab with a × needs a larger least,
   and a test with several searches kept; no test has more than one.
3. src/Nibbles.Ui/Design/Sizes.cs:234: 36 leaves 12 for the words, which is the ellipsis alone and not "a few letters"
   (`git-tabs-217`: Stashes is "..."). At the side's least, 160, the Stashes tab is cut away whole and cannot be clicked
   (`git-tabs-160`).
4. No tip on a shortened name: no written rule asks for one, so not a fault by the rules. It matters more here than in a title: at
   the side's first width, 280, one stash already reads "Stash...", its count gone, and at 217 nothing names the tab.

**The other users, by reading**: the terminal's tabs are in a `ScrollViewer`, which gives them endless width, so they keep their
own widths and scroll as before; Problems keeps its tabs' width (`SetKeepsWidth`), so they go whole as before; History has two short
names. `ShrinkingRow` lost only its `sealed`; its other users are unchanged. No `StackPanel` spacing was set, so none is lost.

**Not from this change**: at 160 "Sign-off" is drawn under the history button by the message box (`git-tabs-160`).

**Not checked**: Linux; the running app by hand; keyboard moves between tabs; the terminal's, Problems' and History's tabs in a
narrow place by eye; the skipped tests.

**Fixes after the review** (main session, 2026-12-22)
- Finding 1: "evidence:" is on R2's first line, and on three items of `2026-12-22-site-review.md`, which failed the same test.
- Findings 2 and 3: the least is 56 (`Sizes.PanelTabLeast`), and 78 for a tab that closes (`Sizes.PanelTabClosesLeast`). Where not
  even those have room, `PanelTabs` shows a part of its row: the open tab, or the one the keys are on, is kept in view, and the
  wheel moves the row. It tells its header it needs one tab's room, so many tabs never push the buttons away.
- Finding 4: `Tips.WhileShortened` gives the whole name as a tip while the name is shortened.

## Audit

- Merged to `main` (01a6302, and the review's fixes in df8e766) and released in 0.1.6. Closed 2026-12-25.
- Checked: the whole suite on Windows (Release), in three parts run side by side: `Nibbles.UnitTests` 669 passed;
  `Nibbles.Tests` 830 passed, 35 skipped. Two failed at first and pass now: the ledger test, before the site review's ledger was
  mended here, and `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime`, known in `tests/FLAKES.md`
  to fail under load; its part then passed three times alone.
- Not checked: Linux; the running app by hand; Problems', the terminal's and History's tabs by eye in a narrow place. The
  `reviewer` has not looked at the fixes after its review.
- At 217 the two tabs do not both fit at their least, so Changes is shortened too and Stashes is cut at the row's edge.
- Left, not from this change: at 160 "Sign-off" is drawn under the history button by the message box.
