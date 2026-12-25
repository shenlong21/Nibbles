# The Windows run's two failures: a late dialog, and a session read as empty

status: review
branch: fix/windows-ci-late-dialog-session

## Asks

- A1 (2026-12-25) "this is the error in windows test run", with CI's log: 2 failed, 881 passed. One is
  `ToolWindowOptionsTests.Where_a_window_was_moved_is_kept_over_a_restart_and_a_theme_until_Reset_Layout` (expected
  BottomRight, was LeftTop); the other's name is cut from the log, and its trace is `SourceControlController.Report`.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 (A1) — evidence: DialogTests.A_dialog_for_a_window_that_has_closed_is_let_go_and_answers_as_cancelled (failed before), DesignRulesTests.Every_dialog_is_shown_through_Dialogs. Work that ends after its window has closed shows no dialog and throws nothing; a test holds it, and a rule test holds
  that every dialog is shown the one way.
- [x] R2 (A1) — evidence: SessionTests.ASessionHeldAMomentByAnotherProgramIsWaitedFor (failed before), ASessionThatIsNotThereIsNotWaitedFor. A session or a settings file another program holds for a moment is waited for, not read as empty (which the next save
  would put over the tabs, bookmarks and layout kept); a test holds it. Settings use the same read, with no test of their own.

## Design

**The late dialog.** A Git command that failed after the window had closed reported it with `ShowDialog` over that window.
Avalonia throws there ("Cannot show a window with a closed owner"), out of an `async void`. `Dialogs.ShowAsync` is now the one
way a dialog is shown: over a closed window it shows nothing and answers as cancelled.

**The empty session.** `Session.Load` tried once, and took any failure to read for "no session". `Settings.Load` did the same.
Both read through `AtomicFile.ReadText`, which tries a held file again for as long as a write is tried (about half a second).

## Audit

- Checked: the whole suite on Windows (Release), in four parts side by side: `Nibbles.UnitTests` 766 passed, 10 skipped;
  `Nibbles.Tests` 883 passed, 49 skipped, 2 failed and passing since: this ledger's form, and
  `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime`, known in `tests/FLAKES.md` to fail under load.
- Not checked: Linux; CI itself, which runs once this is pushed; the running app by hand.
- Which test the late dialog came out of is not known: its name is cut from the log.
- **The cause of the layout test's failure is not proven.** An empty session gives exactly what the log shows, but the log does
  not say why the session was empty or old; the save as the window closed may have been refused instead, which the window lets
  go in silence. `Rig.Reopen` now checks that save and says so, should it fail again.
