# Passenger's popups, title bar and status bar

status: approved
branch: feature/passenger-popups-bars

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-10) "we make a release first and then we start from the feature difference we made ... diff the UI
  features too ... So diff those, all of those." (the first ask of the window parts ledger, whose next piece this is:
  `passenger-diff.md`, "What to do first" 6 and 7)
- A2 (2026-12-10) "record the theme sync and light theme color pallete correction in nibbles according to passenger for
  later, at this point lets move to the next one." (the theme part is recorded in STATUS, Next 5)
- A3 (2026-12-10) "all alright. One thing we can do is that instead of opening search everywhere in search bar, we can just
  put the find shortcut there till then. rest seems file." (approves the requirement and the answers; the magnifier
  stays, running Find in Files until Search Everywhere exists: R8)

## Requirement

Approved by the owner: 2026-12-10 ("all alright ... rest seems file"), with R8 added for the magnifier

The popups (the palette and what it shows: commands, Go to File, Go to Symbol, the tab list, the branch and project lists; Find in Files)

- [ ] R1 Every popup has a title row over its field, as Passenger's: its name at the left, and at the right what it found ("4 usages", "12 matches in 3 files") and a link where it has one (Find in Files and Find Usages: "Open in Find Window"). Made once in `Nibbles.Ui`, which every popup takes. (A1)
- [ ] R2 Tab and Shift+Tab stay inside an open popup, moving between its field, its options and its list; Enter chooses and Escape gives up wherever the keys are in it. (A1)
- [ ] R3 A rule test fails a popup made without the shared frame and title row. (A1)

The title bar

- [ ] R4 Back and Forward are arrow buttons after the branch button, greyed while there is nowhere to go, their tips with their keys (Alt+Left, Alt+Right), running the same commands as the menu. (A1)
- [ ] R8 A magnifier at the right of the title bar, where Passenger's Search Everywhere is, runs Find in Files (its tip names Ctrl+Shift+F) until Nibbles has Search Everywhere. (A3)

The status bar

- [ ] R5 The changes in the repository show as a pencil icon with their count (Passenger's), not "3 changes" in words; the words go in its tip; a click opens Source Control as now. (A1)
- [ ] R6 The file's problems show as a tick when it has none, else each severity's icon with its count; the words go in the tip; a click opens Problems on the current file. (A1)
- [ ] R7 The indentation says where it came from when an `.editorconfig` set it ("4 spaces, from .editorconfig"). (A1)

For every item: a window test and a picture beside Passenger's (`site/images/usages-dark.webp`, `find-in-files-dark.webp`,
`project-files-dark.webp`).

Already as Passenger's, so not items: the status bar's path as crumbs (`sub › deep › b.txt`), the popups' frame and field.

## Questions

- Q1 Find in Files' preview of the file under the rows, and its scope tabs (Passenger: Solution, Project, Directory, Scope): now, or later? — recommendation: later, its own ledger (a day or two of work, and Nibbles has no projects, so its scopes would be the folder, a folder in it and the open files). — answer: later (owner, 2026-12-10)
- Q2 Passenger's magnifier at the right of the title bar opens Search Everywhere, which Nibbles does not have: leave it out? — recommendation: leave it out; Search Everywhere would be its own feature. — answer: keep the magnifier, running Find in Files till then (owner, 2026-12-10; R8)
- Q3 Should the status bar's counts be icons only, with the words in the tip, as Passenger has them? — recommendation: yes. — answer: yes (owner, 2026-12-10)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
