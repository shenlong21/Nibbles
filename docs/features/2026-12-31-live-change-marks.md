# The marks of added and removed lines follow the typing

status: building
path: small
branch: fix/live-change-marks

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-31) "the git tracking was also feeling slow, was that fixed in this?", then "i meant that the editor shows the lines that were added
  or removed. i am talking about that indication"
- A2 (2026-12-31) "Build it", with "Compare in memory as you type, in its own ledger and worktree; I ask before merging"

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [ ] R1 A line typed, changed or removed is marked in the editor at once, before the file is saved and without Git being run (A1, A2)
- [ ] R2 The marks are of the difference from what is staged, as they were: the same lines Git's own diff leaves alone, with either line ending (A2)
- [ ] R3 Staging, committing and putting a change back still set the marks right, and a click on any mark still finds its change (A2)

## Questions

None.

## Design

None: the small path. What was found on 2026-12-31, by reading the code and timing Git's commands on this repository: a typed line is marked after the
autosave (800 ms after the last key, begun again by each key), the wait after a change on disk (300 ms), and three Git commands one after the other
(status, stash list, diff: about 240 ms), so 1.3 seconds at the least, and never while typing goes on.

Passenger compares the open text with the last commit's in memory, off the window's thread. Nibbles does the same against what is staged.

- **The staged text is worked out from Git's diff, not read as it is stored.** `git show :file` gives it before line endings and filters are applied, so
  a file with CRLF, or one kept by a filter, would be marked all over. The diff and the saved text together give the staged lines as Git compares them.
- **Where that cannot be done** (a binary file, a conflict, a file shown laid out in lines) the marks are Git's, after a save, as before.

## Plan

One group, in `.claude/worktrees/live-change-marks`: the staged lines in Core, the comparison in the editor's tab, the controller giving one to the other.

Files: src/Nibbles.Core/SourceControl/StagedText.cs, src/Nibbles.Core/SourceControl/Git.cs, src/Nibbles.Editor/EditorTab.Marks.cs, src/Nibbles.Editor/EditorTab.cs
Files: src/Nibbles.App/SourceControl/SourceControlController.cs, tests/Nibbles.UnitTests/StagedTextTests.cs, tests/Nibbles.UnitTests/GitLimitTests.cs
Files: tests/Nibbles.Tests/Window/LiveMarksTests.cs, CHANGELOG.md, docs/passenger-decisions.md

## Crash check

None: a fix; what it holds is in memory alone, and it writes and starts nothing that was not written and started before.

## Review

## Audit
