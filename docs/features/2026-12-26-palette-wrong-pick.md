# The palette runs the wrong command

status: review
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
- [x] R5 (A1) — evidence: the seven tests of FastKeysTests failed before the fix; ListKeys.Search does not compile without its narrow.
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

(reviewer)

## Audit

- Commit 202200d. The seven `FastKeysTests` failed before the fix and pass with it.
- The whole suite, 2026-12-26 (Windows, Release, seven parts at once, all 1057 and 838 tests): `Nibbles.UnitTests` 828 passed, 10 skipped;
  `Nibbles.Tests` 1003 passed, 49 skipped, 5 failed. Four passed alone. The fifth, a `PathCrumbsTests` one, fails alone too, and in the same way
  on the code before this fix. All five are in `tests/FLAKES.md`.
- Left as it is: the Save As dialog's list of folders also follows its field a moment late. There Enter only puts a name in the field; it saves
  nothing.
- Not checked: the app by hand, Linux.
