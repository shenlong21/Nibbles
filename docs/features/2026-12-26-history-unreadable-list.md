# Local History: a list that cannot be read

status: done
branch: fix/history-unreadable-list (on top of fix/windows-ci-late-dialog-session, whose `AtomicFile.ReadText` it uses)

## Asks

- A1 (2026-12-26) "Fix Local History. Own branch, ledger and test; an unreadable list leaves the history untouched"

The fault, found by the `reviewer` of `2026-12-25-windows-ci-late-dialog-session.md` (its finding 1): a file's list of versions
that could not be read was taken for an empty one. The next save wrote a list of the newest version alone over it and deleted
every other copy.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 (A1) — evidence: FileHistoryTests.A_list_another_program_holds_leaves_the_history_as_it_is, A_damaged_list_leaves_the_history_as_it_is, Windows_that_keep_one_file_at_once_lose_nothing_of_each_others (each fails without its fix).
  A list that cannot be read, held by another program, damaged, or being swapped in by another window, leaves all that is kept
  of that file as it is, and says nothing changed.
- [x] R2 (A1) — evidence: FileHistoryTests.A_list_held_a_moment_is_waited_for_and_the_version_kept (failed before).
  A list held for a moment is waited for, and the version is kept with those before it.

## Design

`FileHistory.Listed` gives no versions only where there is no list. Any other failure, and a list that is damaged in any way
that can be told, reaches `Keep`, which lets the version go, as it already did for one it could not write. `Keep` reads through
`AtomicFile.ReadText`, which waits about half a second for a held file. `Of`, asked as the window is drawn, reads once and never
waits.

**Turns.** Every Nibbles of this user takes a file's history in turn: `Keep` and `Prune` hold a named mutex of the file's folder.
So neither sees the instant in which another swaps the list in, none deletes a copy another has just written, and each adds to the
other's versions. `Keep` waits up to 2 seconds for its turn, which takes milliseconds, then lets the version go; `Prune` passes
over a folder in use. The system gives back the turn of a window that ended in the middle.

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

### Second review

2026-12-26, `reviewer`, commit 630d8bf. **Verdict: fail**, on finding 1 alone, whose fix is a line or two. `Keep` no longer loses
versions through a list held, away or of the damaged shapes named before. `Prune` still can through one away for an instant, so
R1 is unticked. R2 holds.

1. **`Prune` can still delete a whole history in use as its list is swapped** (`FileHistory.cs:163`). It asks whether the list is
   there, then for its time. Where the swap falls between the two, the time of a missing file is 1601, older than 30 days, and the
   folder goes. Seen: the time read as 1601 in 166 of 102,265 looks while another process kept versions. With one process keeping
   and one calling `Prune` without pause, the list collapsed 16, 10 and 11 times in 400 versions, over 25,000 to 45,000 calls each.
   `Prune` runs once a window's start, so it is very rare, but it takes everything, and the fixes above say it is closed. Read
   the time once and take 1601 as "away", which the folder's time then decides (that was never old in 791 looks at a list away).
2. **A first `Keep` cut short stops that file's history for the session, about 515 ms at each `Keep`** (`FileHistory.cs:195`). New
   with this commit: a copy and no list used to start again at once. Now every open and save waits on the UI thread and keeps
   nothing, until a `Prune` over a minute later. A restart within the minute after a crash does not clear it (probe). `Keep` could
   use `ListAway` as `Prune` does; that gives up the copies sooner, so it is a choice to write down.
3. **A file idle for 30 days, opened as `Prune` forgets it, may not have that version kept** (`FileHistory.cs:199`). New with this
   commit: `Keep` sees copies and no list, waits, and the folder is gone by then, which is now a failure and not "nothing kept".
   Probe, aimed at that moment with 100 copies: 19 of 60 not kept, up to 538 ms. Prune and the session's files both run at a
   start. What is lost is the text as it was opened, before the first edit. After the wait, a folder with neither list nor copy
   should give `[]`.
4. **The Audit's "the older ones stay" is not the whole of it.** After two processes kept one file, 13 and 48 of the 100 versions
   listed had no copy: each window's clearing of stale copies deletes the one the other has just written. Such a version is
   shown and cannot be opened. Older than this fix, and far busier than real use; the Audit should say it.
5. Minor: a `Hash` that is there but wrong still passes, and the copy it should name is deleted (probe: `"Hash":"ab"`, both
   copies gone). The comment at `FileHistory.cs:200` says a version that names no copy is damage; only an empty hash is.
   Damage that leaves good JSON and a wrong hash is unlikely.
6. Minor: `Of` reads once, and nothing asks again. A list held just as `Changed` refreshes the window shows "No earlier versions
   yet." until the next change of tab or save.

Read and sound: `ReadText`'s filter (the attempts bound covers both kinds of exception; `Settings` and `Session` do not pass
`expected`, so they behave as before); a first `Keep` of a new file does not wait; a held list that is due to go keeps its copies.

Run (Release, Windows): `FileHistoryTests` and the `AtomicFile` tests, 33 passed. The new tests over 2cde6c7's code: 8 failed,
all the new ones, so "failed before" is true. Two processes keeping one file, twice: no collapse, as the fixes say.

Not checked: the whole suite and WSL (taken as given), the Debug build, CI, the running app; findings 1 to 4 were shown on Core
alone, on Windows.

**Fixes after the second review** (main session, 2026-12-26)
- Findings 1, 3 and 4 were one fault, windows at one history with nothing between them, and are gone with the turns above. They
  replace the first review's waiting for a list that is away. Two processes keeping 45 versions each while a third forgot old
  files without pause: before, 21 listed and 17 of them without a copy; after, all 90 with their copies, three times of three.
- Finding 2: copies without a list are a first version cut short, and the next `Keep` starts again at once.
- Finding 5: a version's hash must have a hash's form.
- Finding 6 stands: a list held just as the window is refreshed shows as none until the next look.

### Third review

2026-12-26, `reviewer`, commit 14dd08d. **Verdict: pass with findings; none blocks a merge.** R1 and R2 hold. The turns do what
the Design says: no two holders at once in 43,000 turns on Windows and as many on Linux, and no version lost to another window.

1. **A window ended in the middle of a swap still costs the history** (`FileHistory.cs:208`, and the comment at 239, which is
   not true of this case). On Windows the list can be gone when a process is killed inside `File.Replace`; the next `Keep` takes
   that for none and deletes the copies. Probe: a process saving without pause, killed 300 times: the list was gone 3 times, and
   31 and 101 copies became 1. A power cut may do the same. 630d8bf left such copies alone until the next `Prune`, so this is
   back with this commit. It needs a kill within a fraction of a millisecond of a save, so it is very rare. One copy with no list
   is a first version cut short; more than one is a list lost, which `Keep` could leave alone. Worth doing, or saying in the Audit.
2. **One exception gets out of `Keep` and `Prune`** (`FileHistory.cs:231`): `WaitHandleCannotBeOpenedException`, which is neither
   an `IOException` nor an `UnauthorizedAccessException`. Seen on Windows where the name is held by a mutex not made for this user
   alone, or by another kind of handle. Nothing in Nibbles makes one; whether a window run as administrator beside an ordinary
   one does was not tried. If it did, every save would report an error. Add it to both catches.
3. **The new test can fail with nothing wrong** (`FileHistoryTests.cs:150`). It wants all 40 versions, and `Keep` lets one go after
   2 seconds.
   - In WSL it failed 1 run in 40. The cause is the clock: this WSL's steps by 5 seconds now and then, and on Linux the wait
     ends early when it steps forward. In 107,440 versions 3 were let go, each within a millisecond of such a step.
   - On a slow machine the wait itself may run out: with the processors kept busy the longest `Keep` was 600 ms, and 870 ms on one
     processor. That is inside the 2 seconds, but not by much for a slow CI disk. Give the test a longer wait than the app's.
4. **The bound on the UI thread is 2 seconds for the turn, and more after it**: up to half a second each for a held list, the copy
   and the list. A `Keep` took 44 ms (median) with two windows saving without pause, so the bound is met only where a window hangs
   in its turn; then each save of that file waits 2 seconds (2,005 ms measured) and its version is let go in silence. Acceptable.
5. Minor: `Of` takes no turn, so the Design's "none sees the instant" is true of `Keep` and `Prune` only. The History window may
   show no versions for a moment as another window saves.

The mutex, read and sound: the name is one for each folder, through `Paths.Key`, and short enough; it is for this user, over all
sessions; an abandoned one is taken over (tried on both systems); it is given back on the thread that took it, as nothing in a
turn awaits; every return gives it back, and `Changed` is raised after. On Linux an unusable `TMPDIR` does no harm.

Run (Release): `FileHistoryTests` on Windows, 19 passed. The new test with the lock taken out: failed 5 times of 5. The test's
work on Windows, 20 times over: nothing lost. `ReadText` is as it was in 27e2599.

Not checked: the whole suite (taken as given), the Debug build, CI, the running app, a window run as administrator, a power cut.

**Fixes after the third review** (main session, 2026-12-26)
- Finding 2: a name that is something else's gives no turn, and the version is let go; no test holds it. Finding 3: the test
  waits up to 5 minutes for a turn. Findings 1, 4 and 5 stand, the first in the Audit.

## Audit

- **A window killed within the instant it swaps its list in can still lose that file's history** (Windows; 3 of 300 kills of a
  process that saved without pause): the next version starts it again.
- Checked: the whole suite on Windows (Release), in five parts side by side: `Nibbles.UnitTests` 779 passed, 10 skipped;
  `Nibbles.Tests` 885 passed, 49 skipped; none failed. That was before the third review's
  fixes; after them, `Nibbles.UnitTests` whole and the History and rule tests of `Nibbles.Tests`, all passed.
  `FileHistoryTests`, `SessionTests` and the `AtomicFile` tests on Linux (WSL): 44 passed.
- Not checked: the running app by hand.
- CI passed on `main` at 693f28d, Windows and Linux (2026-12-26). Closed 2026-12-26.
- **A window of 0.1.5 or older beside a newer one takes no turns:** the old fault stays while both have one file open.
- **A damaged list stays damaged:** nothing more is kept of that file until its folder is forgotten, 30 days after the list was
  last written (`Prune`), and then its history starts again. That is the ask's "untouched"; until then the copies are on the disk.
