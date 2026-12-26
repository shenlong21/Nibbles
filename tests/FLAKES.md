# Tests that failed now and then

A test that fails and then passes on a rerun is written here with what was found, so it is fixed rather than forgotten.
Newest first.

| Date | Test | Where | Cause |
|---|---|---|---|
| 2026-12-26 | `BookmarkTests.Kept_per_folder_and_back_on_carried_lines` | Windows, the suite in three parts at once | Not proven: "The window's session was not saved as it closed." Each run has its own `NIBBLES_HOME`, so no other run wrote the file. `RememberSession` lets an `IOException` go, so a write still refused after `AtomicFile`'s retries gives exactly this. Alone 5 of 5 passed, and with its class. |
| 2026-12-26 | `LocalRunTests.Ctrl_C_in_a_local_bash_run_leaves_the_shell` | Windows, the suite in parts at once | Found, by measuring: Ctrl+C sent as soon as the script's first line shows, before its `sleep` has started, was lost 2 times of 30 under load, and 0 of 30 when sent 1.5 s later; a second press always stopped it. The test presses again. |
| 2026-12-25 | `ToolWindowOptionsTests.Where_a_window_was_moved_is_kept_over_a_restart_and_a_theme_until_Reset_Layout` | Windows CI | Not proven: the restarted window had no kept layout. A session file held for a moment read as an empty session, which gives exactly that, and is fixed; `Rig.Reopen` now says so if it was the save that failed. |
| 2026-12-25 | A second test of the same run, its name cut from the log | Windows CI | Found: a Git command that failed after its window had closed showed its dialog over the closed window. `Dialogs.ShowAsync` lets such a dialog go. |
| 2026-12-22 | `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime` | Windows, the suite in six parts at once | Found, by reading: it says a line every 60 ms against a quiet time of 300 ms, so a stall of the machine longer than that is a true quiet. Passed alone. It needs a clock it holds. Again 2026-12-26, the same way; alone 5 of 5 passed. |
| 2026-12-22 | `PathCrumbsTests.A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place` | Windows, the suite in six parts at once | Not found: the click on a crumb was not heard (the test took 18 s). It checks at once after a guessed 50 ms. Passed alone. |
| 2026-12-09 | Two window tests (names not kept) | Windows, full Debug run under load | Not found; both passed alone and on the rerun. Record the names next time. |
| 2026-12-09 | `CrashHandlerTests` | Windows, full run | Found: another test's unobserved task reached the shared report. `CrashHandler.Record` unwraps a single inner exception and the test waits for its own entry. |
