# Two windows overwrite each other's settings and session

status: approved
branch: fix/palette-and-two-windows

## Asks

- A1 (2026-12-26) "Start both fixes", the second being `docs/STATUS.md`'s "Two windows overwriting each other's settings and session
  (theme, tabs, bookmarks): one locked store for the settings and the session".
- A2 (2026-12-26) "I write up both faults for your approval; no code changes yet"
- A3 (2026-12-26) "Approve both. I fix the palette first, then design the two-windows fix before coding it"

## The fault

From reading the code, not reproduced again for this ledger. Each window is a program of its own. It reads `settings.json` and
`session.json` once, as it starts, and from then on writes the whole file from its own copy.

- **Settings:** choose a theme in window A, then change anything in window B, and B writes the old theme back. A keeps showing the new
  one until it is started again.
- **Session:** it is written each time a window loses focus, changes tab, changes folder or closes, so this one happens in everyday use.
  Window B writes the tabs, bookmarks and recent files of A's folder as they were when B started.
- **A file that cannot be read** is taken for an empty one, and the next save writes that over it. A damaged file is lost without a word.
- **The saved connections and passwords** are read again before each change, so they are lost only where two windows change them in the
  same instant.

## Requirement

Approved by the owner: 2026-12-26 ("Approve both"), with the recommendations as the answers

- [ ] R1 (A1) A setting changed in one window stays changed whatever another window saves later. Each save changes only what that window
  changed. Where both changed the same setting, the later one holds.
- [ ] R2 (A1) A window's save of the session leaves every other folder's tabs, bookmarks and recent files as they are in the file. The
  recent folders and the commands last run of both windows are kept, within the numbers kept today.
- [ ] R3 (A1) Two windows that save in the same moment both keep their change: a save reads, changes and writes in its own turn.
- [ ] R4 (A1) A damaged settings or session file is set aside beside the old one as `.bad`, and the window says so once. A file that is only
  held by another program is never written over.
- [ ] R5 (A1) What this Nibbles does not know in a file, written by a newer one, is still there after a save.
- [ ] R6 (A1) The files that people have now are read as before, and nothing is lost by updating.
- [ ] R7 (A1) The saved connections and passwords take the same turns, so that two windows cannot lose one.
- [ ] R8 (A1) Tests with two of each open over one file hold R1 to R7, each failing without the fix, and a rule test fails where a state file
  is written any other way.

## Questions

- Q1 Does a setting changed in one window show in the others at once? — recommendation: not in this fix. Nothing is lost without it, and
  the other window has it at its next start. It can follow on the same store. — answer: as recommended (owner, 2026-12-26)
- Q2 Two windows on the same folder: whose tabs are kept? — recommendation: the window that saved last, as today, for the tabs. Bookmarks and
  recent files are merged, so that one made in either window is kept and one removed stays removed. — answer: as recommended (owner, 2026-12-26)
- Q3 The window's size and panels: one for all windows, or one a folder? — recommendation: one for all, the last saved, as today. — answer: as recommended (owner, 2026-12-26)
- Q4 The connections and passwords (R7) here, or apart? — recommendation: here. It is the same turn-taking, and a lost password entry is
  worse than a lost tab. — answer: as recommended (owner, 2026-12-26)

## How Passenger does it

`StateStore` and `StateDocument` (`ee4c5b4af`): one document a file. A change is merged over what the file holds at that moment, under a
lock every Passenger honours; what a build does not know stays; a file that does not read is set aside as `.bad`. It also writes a
moment later off the window's thread, keeps versions of each file, and splits the state into some fifteen files. None of those three
is needed for this fault.

## Design

(architect, once approved.) To build on: `FileHistory` already has windows take turns, by a named lock that is given back when a window
ends in the middle; that is made a shared part. `AtomicFile` already waits for a held file.

## Plan

(main session)

## Review

(reviewer)

## Audit

(commits, what was checked, what was not)
