# Tests that failed now and then

A test that fails and then passes on a rerun is written here with what was found, so it is fixed rather than forgotten.
Newest first.

| Date | Test | Where | Cause |
|---|---|---|---|
| 2026-12-09 | Two window tests (names not kept) | Windows, full Debug run under load | Not found; both passed alone and on the rerun. Record the names next time. |
| 2026-12-09 | `CrashHandlerTests` | Windows, full run | Found: another test's unobserved task reached the shared report. `CrashHandler.Record` unwraps a single inner exception and the test waits for its own entry. |
