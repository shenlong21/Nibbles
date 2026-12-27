# Tests that failed now and then

A test that fails and then passes on a rerun is written here with what was found, so it is fixed rather than forgotten.
Newest first.

| Date | Test | Where | Cause |
|---|---|---|---|
| 2026-12-27 | The test host with `Window.Server*` | Linux (WSL), the window tests in four parts at once | Not found: it hangs and never ends. The same on `baa6c68`, so not of one Nibbles for all windows. Alone 187 of 187 passed, three times. |
| 2026-12-26 | `PathCrumbsTests.A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place` | Windows, run alone, every time (7 of 7); also in the suite in seven parts at once | Not a fault of one change: the same on `5ae3e44`. It fails as the first test of a run and mostly passes after others, which fits its guessed 50 ms being too short for a cold start; not proven. |
| 2026-12-26 | `ColouringTests.AfterAnyEditsTheColoursAreThoseOfAFreshReading` | Windows, the suite in seven parts at once | Not found: one bracket's colour was missing after an edit (the test took 29 s, 3 s alone). Passed alone. |
| 2026-12-26 | `FirstTourTests.The_stashes_tab_and_the_offer_of_a_repository_are_whole` | Windows, the suite in seven parts at once | Not found: what it looks for at line 171 was not there yet. Passed alone. |
| 2026-12-26 | `ServerListTests.A_server_names_the_symbols_and_where_one_is_used` (`a.ps1`) | Windows, the suite in seven parts at once | The PowerShell language server was not ready in 20 s under load. Passed alone. |
| 2026-12-26 | `BookmarkTests.Kept_per_folder_and_back_on_carried_lines` | Windows, the suite in three parts at once | Not proven: "The window's session was not saved as it closed." Each run has its own `NIBBLES_HOME`, so no other run wrote the file. `RememberSession` lets an `IOException` go, so a write still refused after `AtomicFile`'s retries gives exactly this. Alone 5 of 5 passed, and with its class. |
| 2026-12-26 | `LocalRunTests.Ctrl_C_in_a_local_bash_run_leaves_the_shell` | Windows, the suite in parts at once | Found, by measuring: Ctrl+C sent as soon as the script's first line shows, before its `sleep` has started, was lost 2 times of 30 under load, and 0 of 30 when sent 1.5 s later; a second press always stopped it. The test presses again. |
| 2026-12-25 | `ToolWindowOptionsTests.Where_a_window_was_moved_is_kept_over_a_restart_and_a_theme_until_Reset_Layout` | Windows CI | Not proven: the restarted window had no kept layout. A session file held for a moment read as an empty session, which gives exactly that, and is fixed; `Rig.Reopen` now says so if it was the save that failed. |
| 2026-12-25 | A second test of the same run, its name cut from the log | Windows CI | Found: a Git command that failed after its window had closed showed its dialog over the closed window. `Dialogs.ShowAsync` lets such a dialog go. |
| 2026-12-22 | `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime` | Windows, the suite in six parts at once | Found, by reading: it says a line every 60 ms against a quiet time of 300 ms, so a stall of the machine longer than that is a true quiet. Passed alone. It needs a clock it holds. Again 2026-12-26, the same way; alone 5 of 5 passed. |
| 2026-12-22 | `PathCrumbsTests.A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place` | Windows, the suite in six parts at once | Not found: the click on a crumb was not heard (the test took 18 s). It checks at once after a guessed 50 ms. Passed alone. |
| 2026-12-09 | Two window tests (names not kept) | Windows, full Debug run under load | Not found; both passed alone and on the rerun. Record the names next time. |
| 2026-12-09 | `CrashHandlerTests` | Windows, full run | Found: another test's unobserved task reached the shared report. `CrashHandler.Record` unwraps a single inner exception and the test waits for its own entry. |
