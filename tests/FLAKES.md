# Tests that failed now and then

A test that fails and then passes on a rerun is written here with what was found, so it is fixed rather than forgotten.
Newest first.

| Date | Test | Where | Cause |
|---|---|---|---|
| 2026-12-22 | `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime` | Windows, the suite in six parts at once | Found, by reading: it says a line every 60 ms against a quiet time of 300 ms, so a stall of the machine longer than that is a true quiet. Passed alone. It needs a clock it holds. |
| 2026-12-22 | `PathCrumbsTests.A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place` | Windows, the suite in six parts at once | Not found: the click on a crumb was not heard (the test took 18 s). It checks at once after a guessed 50 ms. Passed alone. |
| 2026-12-09 | Two window tests (names not kept) | Windows, full Debug run under load | Not found; both passed alone and on the rerun. Record the names next time. |
| 2026-12-09 | `CrashHandlerTests` | Windows, full run | Found: another test's unobserved task reached the shared report. `CrashHandler.Record` unwraps a single inner exception and the test waits for its own entry. |
