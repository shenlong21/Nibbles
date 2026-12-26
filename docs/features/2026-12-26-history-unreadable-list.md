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

- [x] R1 (A1) — evidence: FileHistoryTests.A_list_another_program_holds_leaves_the_history_as_it_is, A_damaged_list_leaves_the_history_as_it_is (both failed before). A list that is there and cannot be read, held by another program or damaged, leaves all that is kept of that file
  as it is, byte for byte, and says nothing changed; a test holds it.
- [x] R2 (A1) — evidence: FileHistoryTests.A_list_held_a_moment_is_waited_for_and_the_version_kept (failed before). A list held for a moment is waited for, and the version is kept with those before it; a test holds it.

## Design

`FileHistory.Listed` gives no versions only where there is no list. Any other failure reaches `Keep`, which lets the version go,
as it already did for one it could not write. It reads through `AtomicFile.ReadText`, which waits about half a second for a
held file. The History window still shows a list it cannot read as empty.

## Audit

- Checked: the whole suite on Windows (Release), in four parts side by side: `Nibbles.UnitTests` 771 passed, 10 skipped;
  `Nibbles.Tests` 884 passed, 49 skipped, 1 failed and passed alone:
  `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime`, known in `tests/FLAKES.md`.
- Not checked: Linux; CI; the running app by hand.
- **A damaged list stays damaged:** nothing more is kept of that file until its folder is forgotten, 30 days after the list was
  last written (`Prune`), and then its history starts again. That is the ask's "untouched"; the copies are still on the disk.
