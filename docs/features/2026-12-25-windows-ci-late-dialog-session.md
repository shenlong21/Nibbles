# The Windows run's two failures: a late dialog, and a session read as empty

status: done
branch: fix/windows-ci-late-dialog-session

## Asks

- A1 (2026-12-25) "this is the error in windows test run", with CI's log: 2 failed, 881 passed. One is
  `ToolWindowOptionsTests.Where_a_window_was_moved_is_kept_over_a_restart_and_a_theme_until_Reset_Layout` (expected
  BottomRight, was LeftTop); the other's name is cut from the log, and its trace is `SourceControlController.Report`.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 (A1) — evidence: DialogTests.A_dialog_for_a_window_that_has_closed_is_let_go_and_answers_as_cancelled (failed before), DesignRulesTests.Every_dialog_is_shown_through_Dialogs. Work that ends after its window has closed shows no dialog and throws nothing; a test holds it, and a rule test holds
  that every dialog is shown the one way.
- [x] R2 (A1) — evidence: SessionTests.ASessionHeldAMomentByAnotherProgramIsWaitedFor (failed before). A session or a settings file another program holds for a moment is waited for, not read as empty (which the next save
  would put over the tabs, bookmarks and layout kept); a test holds it. Settings use the same read, with no test of their own.

## Design

**The late dialog.** A Git command that failed after the window had closed reported it with `ShowDialog` over that window.
Avalonia throws there ("Cannot show a window with a closed owner"), out of an `async void`. `Dialogs.ShowAsync` is now the one
way a dialog is shown: over a closed window it shows nothing and answers as cancelled.

**The empty session.** `Session.Load` tried once, and took any failure to read for "no session". `Settings.Load` did the same.
Both read through `AtomicFile.ReadText`, which tries a held file again for as long as a write is tried (about half a second).

## Review

2026-12-26, commit 27e2599. Verdict: **pass with findings**. A1 is covered by R1 and R2, and the evidence of both shows what
they say.

Findings, most serious first:

1. **The fault of R2 is still in Local History, where it loses more** (`src/Nibbles.Core/History/FileHistory.cs:173`, saved
   over at `:63-103`). `List` takes a list it cannot read for an empty one; `Keep` then writes a list of one version over it
   and deletes every other version's `.gz`. A list held for a moment at the wrong time loses that file's history for good.
   Found by reading, not reproduced; older than this branch. `AtomicFile.ReadText` there covers the short hold; not writing
   when the list is there but unreadable covers it whole, as `Connections.Read` does. Nothing holds the fault from coming
   again in another store (engineering rules, Tests).
2. **Both new session tests lean on the clock** (`tests/Nibbles.UnitTests/SessionTests.cs:133` and `:144`). One fails if a
   100 ms timer is over 350 ms late, the other if a read of a missing file takes 400 ms. `tests/FLAKES.md` already has a
   stall over 300 ms on a loaded machine. They passed here; on CI they may be the next flakes.
3. **Small: a file that can never be read now costs about 450 ms at each start**, on the UI thread, before the window shows,
   once for settings and once for the session (`AtomicFile.cs:217`): `UnauthorizedAccessException` is retried whether it is
   a hold or a lasting refusal. A missing file is not waited for.

Looked at, no fault:

- The cancelled answer over a closed window: `OnClosing`, the tab and server closes, the save over a changed server file,
  sudo, host trust, clashes and deletes all take null or false as "do nothing" or "stay". None saves, deletes, trusts or
  runs on it.
- `IsVisible`: probed on Avalonia 12.2.0, headless. A minimized owner is visible and its dialog shows. An owner not yet shown,
  hidden or closed already threw, so no dialog that used to show is lost; one asked for too early is now lost in silence.
- `ReadText`'s filter: the attempts bound applies to both kinds of exception, and the last failure reaches `Load`.
- `Rig.Reopen`: the save is finished when `Close` returns, unless the close was held back by a question, and the file's time
  changes with it. No way found for it to fail while the save worked. It would also fail where the window skipped the save.
- The ledger claims no more than is shown: the layout failure's cause is said to be unproven, and is. R2 fixes a real fault
  that would give that log; it is not shown to be the one CI met.

Run (Release): the build, 0 warnings; `SessionTests` and `AtomicFile` tests, 26 passed; the dialog, design rule, tool window
option, recent files, paste history and bookmark tests, 114 passed.

Not checked: the whole suite (not run again; the Audit's counts are taken as given), the Debug build, Linux, CI, a minimized
window on the real Windows platform, and "failed before" by running the old code (the probe shows the throw R1 describes).

## Audit

- After the review: finding 2, the test of a held session lets go after 20 ms on a thread of its own, and the one that timed a
  missing file is gone. Finding 3 stands: a file that may never be read costs a start about half a second. Finding 1 is older
  than this fix and waits for the owner.
- Checked: the whole suite on Windows (Release), in four parts side by side: `Nibbles.UnitTests` 766 passed, 10 skipped;
  `Nibbles.Tests` 883 passed, 49 skipped, 2 failed and passing since: this ledger's form, and
  `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime`, known in `tests/FLAKES.md` to fail under load.
- Not checked: the running app by hand.
- CI passed on `main` at 693f28d, Windows and Linux (2026-12-26). The run that failed was the release of 0.1.6, which was therefore
  never published. Closed 2026-12-26.
- Which test the late dialog came out of is not known: its name is cut from the log.
- **The cause of the layout test's failure is not proven.** An empty session gives exactly what the log shows, but the log does
  not say why the session was empty or old; the save as the window closed may have been refused instead, which the window lets
  go in silence. `Rig.Reopen` now checks that save and says so, should it fail again.
