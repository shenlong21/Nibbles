# Local History: a list that cannot be read

status: review
branch: fix/history-unreadable-list (on top of fix/windows-ci-late-dialog-session, whose `AtomicFile.ReadText` it uses)

## Asks

- A1 (2026-12-26) "Fix Local History. Own branch, ledger and test; an unreadable list leaves the history untouched"

The fault, found by the `reviewer` of `2026-12-25-windows-ci-late-dialog-session.md` (its finding 1): a file's list of versions
that could not be read was taken for an empty one. The next save wrote a list of the newest version alone over it and deleted
every other copy.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 (A1) — evidence: FileHistoryTests.A_list_another_program_holds_leaves_the_history_as_it_is, A_damaged_list_leaves_the_history_as_it_is, Copies_whose_list_is_away_are_left_as_they_are (all failed before).
  A list that cannot be read, held by another program, damaged or away for an instant, leaves all that is kept of that file
  as it is, byte for byte, and says nothing changed; a test holds it.
- [x] R2 (A1) — evidence: FileHistoryTests.A_list_held_a_moment_is_waited_for_and_the_version_kept, A_list_away_for_a_moment_is_waited_for_and_the_version_kept (both failed before).
  A list held or away for a moment is waited for, and the version is kept with those before it; a test holds it.

## Design

`FileHistory.Listed` gives no versions only where there is neither a list nor a copy. Any other failure reaches `Keep`, which lets the version go,
as it already did for one it could not write. It reads through `AtomicFile.ReadText`, which waits about half a second for a
held file, or for one another window is swapping in. `Of`, asked as the window is drawn, reads once and never waits. The History window still shows a list it cannot read as empty.

## Review

2026-12-26, `reviewer`, commit 2cde6c7. **Verdict: fail.** A list held or torn is now left alone, but the same loss still
comes by two other ways, both seen in a probe against the built `Nibbles.Core.dll`. R1 is unticked: its tests pass, but what
it says does not hold for every damaged list. R2 holds.

1. **A list missing for an instant is still taken for an empty one** (`FileHistory.cs:187`). On Windows `File.Replace` leaves
   the name absent for a moment as it swaps. Another Nibbles window that keeps the same file then gets `FileNotFoundException`,
   which gives `[]`, writes the newest version alone and deletes the other copies. Probe: two processes keeping one file, 400
   times each, with 15 ms between: the list fell from as many as 100 versions to 1 or 2, 8 times in one run and 32 in another. That
   is far busier than two windows with one file open, but there a save in one is followed by a `Keep` in the other. Older than
   this fix, and the fault A1 names. A folder that holds copies (`*.gz`) and no list is not a new one: wait for its list, and
   leave it alone if none comes. (`Prune` clears such a folder at the next start, so a first `Keep` cut short heals.)
2. **Damage that is still valid JSON gets through** (`FileHistory.cs:191`). `"Versions":[]` and `[{}]` were written over and
   both copies deleted; a first entry with no `Hash` lost its copy. `[null]`, or a null before good entries, throws
   `NullReferenceException` out of `Keep`: no caller in `HistoryController` catches it. A save has its file written by then and
   the window goes on after the error, but it comes at every save; in Find in Files it stops the replacing part way
   (`SearchController.cs:127`). A null before good entries also leaves an extra copy on the disk. The throw is older than
   this fix. `Listed` should throw `JsonException` for an empty list, a null entry or one with no hash; the shapes are rows
   for the `[Theory]`.
3. **The wait is on the UI thread, about 515 ms each** (measured), in `Of` as well as `Keep`. `Refresh` runs at every change of
   tab and every redecorate while the History window shows (`MainWindow.axaml.cs:292`, `MainWindow.SourceControl.cs:54`), so
   opening a file can wait twice. A moment's hold is worth it in `Keep`. A list that may never be read
   (`UnauthorizedAccessException`) costs it at every open, save and tab change, where it cost nothing before. `Of` only shows:
   it could read once, or off the thread.
4. **`Prune` can take the copies and leave the list** (`FileHistory.cs:160`). With a list over 30 days old and held, the
   recursive delete removed the copy, then failed on the list, which now names what is gone. Only history already due to go is
   lost. It also means a damaged list ends in all its copies being deleted 30 days on, though the file is in daily use; the
   Audit says so, but the owner should know "untouched" has that end.
5. **The History window says "No earlier versions yet." of a list it could not read** (`HistoryController.cs:135`): untrue, and
   the one place a person could learn that nothing more is being kept. The Design states it; no ask covers it.
6. Minor: `never.Wait(20)` (`FileHistoryTests.cs:114`) is a fixed sleep the count in `ProcessRulesTests` does not see.

Exceptions: `Keep` and `Of` let out nothing new; `IOException`, `UnauthorizedAccessException` and `JsonException` are caught in
both. Only the null entries of finding 2 escape.

Linux: the held-list tests hold. `FileShare.None` takes an exclusive `flock`, which refuses a second open in the same process
too. `FileHistoryTests` in WSL (Ubuntu, ext4, Release): 11 passed, three times over. The lock is advisory: a program that does not
take it never makes a list unreadable there.

Run: `FileHistoryTests` on Windows (Release), 11 passed. The same tests over the old `FileHistory.cs`: 6 failed (all the new
ones), so "failed before" is true. The Release build of the unit tests and Core had no error.

Not checked: the whole suite and the whole solution's build (not run again; the Audit's counts are taken as given), the Debug
build, CI, the two-window loss in the running app (shown with two processes on Core alone), and that loss on Linux.

**Fixes after the review** (main session, 2026-12-26)
- Finding 1: copies with no list are waited for, then left alone. Two processes keeping one file, 400 times each: the list
  collapsed 14 times before, and not once in three runs after.
- Finding 2: a list of none, a null entry and one with no hash are damage; each is a row of the test.
- Finding 3: `Of` reads once and does not wait. `Keep` still waits, up to about half a second where a list may never be read.
- Finding 4: `Prune` removes the list first, so a held one keeps its copies; and copies whose list is away are forgotten only
  after a minute, where a start at that instant would have removed them all.
- Findings 5 and 6 stand: no ask covers the window's words, and the short waits in the tests only let go of what they hold.

## Audit

- Checked: the whole suite on Windows (Release), in five parts side by side, after the review's fixes: `Nibbles.UnitTests` 779
  passed, 10 skipped; `Nibbles.Tests` 885 passed, 49 skipped; none failed.
- Two windows keeping one file at the same instant can still each miss the other's newest version; the older ones stay.
- Not checked: the whole suite on Linux; CI; the running app by hand.
- **A damaged list stays damaged:** nothing more is kept of that file until its folder is forgotten, 30 days after the list was
  last written (`Prune`), and then its history starts again. That is the ask's "untouched"; the copies are still on the disk.
