# The marks of added and removed lines follow the typing

status: done
path: small
branch: fix/live-change-marks

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-31) "the git tracking was also feeling slow, was that fixed in this?", then "i meant that the editor shows the lines that were added
  or removed. i am talking about that indication"
- A2 (2026-12-31) "Build it", with "Compare in memory as you type, in its own ledger and worktree; I ask before merging"
- A3 (2026-12-31) "Merge it", with "Merges into local main, removes worktree and branch, closes the ledger. No push"

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 A line typed, changed or removed is marked in the editor at once, before the file is saved and without Git being run (A1, A2) — evidence: GitStopTests.Lines_are_marked_as_they_are_typed_without_Git (Git held at its diff; it fails without the comparison); picture git-marks-typed
  - Measured in the window from the edit to its mark, 15 edits each: 40 ms in the middle and 55 at the longest with 200 lines, 33 and 51 with 20,000.
- [x] R2 The marks are of the difference from what is staged, as they were: the same lines Git's own diff leaves alone, with either line ending (A2) — evidence: StagedTextTests; LiveMarksTests.TheChangesFoundInMemoryAreGitsOwn
  - As many lines are new and gone as Git says, and putting them all back gives the staged text. Where lines alike stand together, which of them is the
    new one can be told in two ways: over 150 random edits of a C# file the marks were on Git's own lines in 133. The diff tab, which is Git's, may then
    show such a change a line or more away.
- [x] R3 Staging, committing and putting a change back still set the marks right, and a click on any mark still finds its change (A2) — evidence: GitStopTests.Lines_staged_are_no_longer_marked_and_the_next_ones_are; SourceControlTests.A_change_bar_offers_to_put_its_lines_back and The_change_at_the_caret_is_put_back_by_its_keys_and_one_step_undoes_it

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
Files: tests/Nibbles.UnitTests/GitTests.cs, tests/Nibbles.Tests/Window/GitStopTests.cs
Files: tests/Nibbles.Tests/Window/LiveMarksTests.cs, CHANGELOG.md, docs/passenger-decisions.md

## Crash check

None: a fix; what it holds is in memory alone, and it writes and starts nothing that was not written and started before.

## Review

Reviewed in `.claude/worktrees/live-change-marks`, which holds `main` at 9050d9e (`main` has nothing newer).

**Pass with findings.** Findings 1 and 2 are wrong marks that stay, which `main` does not have: mend them, each with a test, before the merge.

1. **Reload leaves the old text's marks.** `EditorTab.cs:68` returns while a text is loaded, before `Compare()` (line 73), and `Reload` (569) asks for
   no comparison. Type a line, have another program change the file so that the save is refused, then press Reload: the typed line is gone, and its
   "Added" mark stood 5 s later on a line that is as it was, the line that did change having none. The next read of Git puts it right. On `main` the mark was
   right throughout, as Git's marks were read while the edits stood; the early return (finding 2) now skips that read.
2. **A file that stops being comparable is never read again.** `SourceControlController.cs:267` takes `SavedText` null for "edits still to be saved", but
   `EditorTab.Marks.cs:18` also gives null, for good, for UTF-16 and for a text laid out in lines or pieces. A tab that follows the staged lines and then becomes
   one of these keeps the old ones until it is closed. Shown: type a line, save the file as UTF-16, stage it: the line stays marked "Added"; on `main`
   the mark goes. A file that became one line of 15 million characters lost its "Modified" mark, which `main` shows. The early return should be for unsaved edits alone.
3. **An edit made while Git answers a discard puts the lines in the wrong place** (`SourceControlController.cs:235` and 250, `EditorTab.cs:228`). Not of
   this fix: `main` does the same. `one, two, three, four` with `two` made `2`; Ctrl+Alt+Z, and two lines typed at the top before Git answers: the file is
   saved as `a, two, one, 2, three, four`. One step undoes it. By reading, the change card left open during an edit does the same. It writes to the person's file, so it
   should be mended here or have its own ledger: do nothing where the text is not the one the change was found in.
4. Small: `ChangeOnAsync` compares on the window's thread (line 235). At 300,000 lines, 38 ms with one line changed and about 300 ms with all of them.

**Items.** R1 holds: its test fails with the comparison taken out ("Waited 60 s for the lines typed to be marked"), and the picture shows three marked lines
with the file unsaved. R2 holds: beside its tests, 360 random edits of small files (LF, CRLF and mixed; autocrlf false, true and input; with and without a byte
order mark and a last line break) all gave the staged text back, line endings aside. R3 holds for ordinary text, not in the case of finding 2. Its test of
staging passes without the comparison too, as it should: it is of Git's part.

**Asked of the review.** Dropping a result the text has moved past is right: the marks shown move with their lines, and the comparison runs again. Keys faster than one
comparison would hold new marks back until a pause, which needs a very large file. A closed tab is held only until a comparison under way ends (by
reading). The path is honestly small: one more Git command that looks, and no new way of writing. The crash check's reason holds. The one new wait on the clock
(100 ms, that nothing is marked) cannot fail falsely.

**Tests.** The whole suite, Release, Windows: 2359 passed, 0 failed, 64 skipped, of 2423. Linux was not needed: no path, terminal or ssh is touched.

**Not checked:** by hand in the running app; `.gitattributes` filters, Git LFS, conflicted files and the `-diff` attribute, by reading only; a JSON file laid out in lines
(finding 2 should hold for it too); two slow reads of one tab ending out of order, which `main` could have as well.

**Mended after it, by the main session,** the first three each with a test in `GitStopTests` that fails without its mending:

- 1: a text read again is compared again (`A_file_read_again_is_marked_as_it_is_now`); one shown laid out in lines or in pieces lets the staged lines go.
- 2: only edits still to be saved put off the read (`A_file_that_is_no_text_to_Git_any_more_keeps_no_old_mark`).
- 3, here as it is in the function this fix changes: a change is put back only in the text it was found in, and otherwise the status bar says why not
  (`A_change_is_not_put_back_in_a_text_edited_while_Git_was_asked`). The card left open takes the same way; it has no test of its own.
- 4: that comparison is off the window's thread. No test holds it.

## Audit

- Commits: 47f980a (built), 3daa882 (the review's findings mended); merged as 6428461 on 2026-12-31, on the owner's yes (A3). `main` had gained nothing
  since the worktree was cut. Not pushed.
- Checked: the whole suite at 47f980a, on Windows: 2359 passed, 0 failed, 64 skipped. At 3daa882, the merged code: the Git, Source Control, editor, history,
  save, tab and rule tests, none failed.
- Not checked: the whole suite at 3daa882; the mending, by the reviewer; Linux; the running app by hand; Git's filters and LFS, conflicted files and the
  `-diff` attribute but by reading; a card left open while the text is edited.
- Left: among lines alike a mark may stand on another of them than in the diff tab (R2).
