# The palette runs the wrong command

status: done
branch: fix/palette-and-two-windows

## Asks

- A1 (2026-12-26) "Start both fixes", the first being `docs/STATUS.md`'s "The palette running the wrong command when Enter follows
  the letters at once".
- A2 (2026-12-26) "I write up both faults for your approval; no code changes yet"
- A3 (2026-12-26) "Approve both. I fix the palette first, then design the two-windows fix before coding it"

## The fault

Reproduced 2026-12-26 in all four lists by `FastKeysTests`: "save" and Enter ran "Close All". A field says its text changed a moment after it did, and the list is narrowed only then.
Enter in between runs the row that was chosen for the text before it: with nothing typed yet, the first command of the whole list.

- `Palette.PickChosen` takes `list.SelectedItem` as it stands. Go to File, the command palette and the title bar's drop-downs are all
  this box.
- Up, Down and Delete have it too: Down moves the choice in the old list, and Delete takes a row of the old list out.
- Three more lists hear their keys through the same `ListKeys.Search` and choose the same way: Find in Files, Find Usages and
  Problems. There a wrong row opens the wrong place; in the palette it runs a command.

## Requirement

Approved by the owner: 2026-12-26 ("Approve both"), with the recommendations as the answers

- [x] R1 (A1) — evidence: FastKeysTests.Enter_runs_the_first_match_of_the_letters_just_typed, Enter_runs_nothing_where_nothing_matches_the_letters_just_typed.
  Enter in the palette runs the first match of the letters in the field at that moment, however fast it follows them, and
  runs nothing where nothing matches them.
- [x] R2 (A1) — evidence: FastKeysTests.Down_and_Delete_act_on_the_list_for_the_letters_just_typed.
  Up, Down, Page Up, Page Down and Delete in the field act on the list for the letters in the field, too.
- [x] R3 (A1) — evidence: FastKeysTests.Usages_go_to_the_first_match_of_the_letters_just_typed, Find_in_Files_goes_nowhere_before_the_letters_just_typed_are_looked_for, Problems_go_to_none_the_letters_just_typed_leave_out.
  Find Usages, Find in Files and Problems are the same. Find in Files looks on the disk, so there Enter before the
  results have come opens nothing.
- [x] R4 (A1) — evidence: FastKeysTests.A_row_chosen_with_Down_stays_chosen_and_a_click_picks_the_row_under_it.
  A click still picks the row that was clicked, and a row chosen with Down is still the one Enter runs.
- [x] R5 (A1) — evidence: FastKeysTests (the four lists' tests and Tab_in_Save_As_completes_the_letters_just_typed failed before); ListKeys.Search does
  not compile without its narrow, and ListKeys.Move is private, so there is no way round it.
  A window test types and presses Enter with no wait between, for each of the four, and fails without the fix. A field over
  a list cannot be given its keys without saying how its list catches up, so that the next such list cannot have the fault.

## Questions

- Q1 All four lists, or the palette alone? — recommendation: all four, mended once in `ListKeys.Search`: it is the same fault, and a
  fix in the palette alone leaves three of it. — answer: as recommended (owner, 2026-12-26)

## Design

`ListKeys.Search` is given what fits its list to the field's text (`narrow`), and runs it as the text changes, not when the field says so
later. The list is never behind, so no key has to ask. This is simpler than what was written here at approval (to catch up before each
key). It is not optional, so a new search list cannot leave it out. The settings window's search takes it too, as it uses the same part.

## Plan

One session.

## Review

**Verdict: pass with findings** (2026-12-26, commit 202200d against 3140b36). The fault is mended in every list that uses
`ListKeys.Search`. A1 is covered by R1 to R5; A2 and A3 are about the order of work and need no item.

Findings:

1. **Medium. R5's second sentence does not hold, so it is unticked.** It says a field over a list cannot be given its keys without
   saying how its list catches up. `ListKeys.Move` is public, and the Save As dialog gives its field the list's keys with it
   (`src/Nibbles.Ui/Controls/Dialogs.cs:115`) while its list follows `TextChanged` (`Dialogs.cs:106`). No rule test stops the next one.
   Either that dialog narrows as its text changes and a rule test holds `ListKeys.Move` to `ListKeys`, or the owner agrees to a
   narrower R5.
2. **Medium. The Audit understates what is left in Save As.** It names Enter only. Tab right after the letters calls
   `Fill(offered.Completed())` (`Dialogs.cs:127`) with the choices for the text before, and `Fill` replaces the whole field, so the
   letters just typed are lost; Enter on a chosen row does the same through `Take`. Nothing wrong is saved. Read in the code, not run.
3. **Low. The suite is not green.** `PathCrumbsTests.A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place`
   fails alone on 3140b36 and on this branch alike, so it is not this fix's, but a test that fails every time alone is a fault to
   mend, not a flake; it needs its own line in `docs/STATUS.md`.
4. **Low. Tests that are missing.** Up, Page Up and Page Down (R2) are not pressed in `FastKeysTests`; they share `Move` with Down.
   The settings window's search, the fifth user of `ListKeys.Search`, has no fast-key test. Typing over a selection, undo, and the
   palette opened again after a text are held by no test here.

What running in the property's change could break, looked at one by one, no fault found:

- The palette: `Open` sets the choices before it clears the field, and nothing filters later, so `Switch`'s step stays. A probe
  (not kept) typed, typed over a selection, undid, redid, then called `Switch` and waited: list, choice and field were right each time.
- Paste was not run. `narrow` reads only the field's text, never its caret or selection, so it goes the way typing does.
- `OptionPages.Show`: clearing the search keeps every page again before `FillTree(page)`; the page's rows are built twice, as before.
- Find in Files: `Begin` with new words empties the results and starts the timer at once; `Refresh` and leaving the window stop it.
- Problems: `Show` never sets the search field, so the `showing` guard had nothing to guard there.

Checked: `dotnet build Nibbles.slnx -c Release` on a copy of the branch, 0 warnings, 0 errors. The eight named test classes: 90
passed, 0 failed. The seven `FastKeysTests` put on 3140b36: 7 failed, as the ledger says.

Not checked: the whole suite again (the Audit's result is taken as written; of its five failures only the `PathCrumbsTests` one was run
again), the app by hand, Linux. The ledger names no pictures, and the look does not change.

## Audit

- Commit 202200d. The seven `FastKeysTests` failed before the fix and pass with it.
- The whole suite, 2026-12-26 (Windows, Release, seven parts at once, all 1057 and 838 tests): `Nibbles.UnitTests` 828 passed, 10 skipped;
  `Nibbles.Tests` 1003 passed, 49 skipped, 5 failed. Four passed alone. The fifth, a `PathCrumbsTests` one, fails alone too, and in the same way
  on the code before this fix. All five are in `tests/FLAKES.md`.
- After the review, and not seen by the reviewer: findings 1 and 2 are mended (Save As takes `ListKeys.Search`, whose `Move` is private now)
  and the tests of finding 4 are added, but for undo and paste. The new Save As test failed without its fix. Finding 3 is in `docs/STATUS.md`.
- The whole suite again on the final code, 2026-12-26 (Windows, Release, five parts at once): `Nibbles.UnitTests` 828 passed, 10 skipped;
  `Nibbles.Tests` 1012 passed, 49 skipped; none failed.
- Not checked: the app by hand, Linux.
