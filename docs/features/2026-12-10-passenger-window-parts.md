# Passenger's window parts: rows, following, scrollbars, tool window options

status: approved
branch: feature/passenger-window-parts

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-10) "we make a release first and then we start from the feature difference we made and after that after the
  bug fixes the language supports. Also we have only diff-ed the passenger's feature, diff the UI features too. Like every
  panel have the move to, in the passenger theme's explorer active file don't have the rounded borders as in passenger. So
  diff those, all of those."
- A2 (2026-12-10) "okay, lets go with the next task." (after 0.1.2: the differences from Passenger, `docs/passenger-diff.md`,
  its "What to do first" 1 to 5)
- A3 (2026-12-10) "Yes, approve" (the requirement, with the recommended answers to Q1 to Q5)

## Requirement

Approved by the owner: 2026-12-10 ("Yes, approve"), with the recommended answer to each question

The chosen row (A1, "the rounded borders")

- [ ] R1 A chosen row in every list and tree (Explorer, Source Control, Problems, Find, Structure, History, Connections, the palette) is a wash inset from both sides of the list and rounded, with its accent bar inside the rounding, as in Passenger's pictures; the row under the pointer has the same shape in the hover colour. (A1)
- [ ] R2 Each built-in theme's shape sets that rounding (none where a theme has square corners). (A1)
- [ ] R3 A rule test fails a list or tree row that draws its own selection instead of the shared style. (A1)

The Explorer follows the file in front (A1, "explorer active file")

- [ ] R4 When a file's tab comes to the front (opened, clicked, Ctrl+Tab, Back), the Explorer opens its folders, chooses its row and scrolls it into view, without taking the keys from the editor. (A1)
- [ ] R5 A setting, Always Select Opened File, on by default, turns it off, as Passenger's does. (A1)

Scrollbars (A2)

- [ ] R6 Every scrollbar is thin and rounded, has no arrows, and shows its track only while the pointer is over it; Passenger's sizes (14 in the editor, 10 elsewhere) as tokens. (A2)
- [ ] R7 The editor's marks (problems, changes, the caret) stay readable in the editor's scrollbar. (A2)

A tool window's Options (A1, "every panel have the move to")

- [ ] R8 Every tool window's header has a ⋮ Options button, after its own buttons and before Hide; a right click on its stripe button opens the same menu. (A1)
- [ ] R9 Options holds the window's own items, then Move to (the six places: Left Top, Left Bottom, Right Top, Right Bottom, Bottom Left, Bottom Right, the one it is in ticked), Maximize or Restore Size, and Hide. (A1)
- [ ] R10 Move to puts the window and its stripe button in that place at once, and the window keeps its size there. (A1)
- [ ] R11 Where a window was moved is kept across restarts and over the theme's layout; Options has Reset Layout, which brings back the theme's places. (A1)
- [ ] R12 A double click on a tool window's header maximizes it; another restores it. Any place can be maximized, not only the bottom one. (A2)
- [ ] R13 Source Control's ··· menu becomes this Options menu (one kind of menu button for every window). (A1)

The window that has the keys (A2)

- [ ] R14 The tool window that holds the keys shows Passenger's chosen mark on its header; moving the keys to the editor or another window moves the mark. (A2)

For every item: a window test and a picture beside Passenger's, in the Passenger theme dark and light.

## Questions

- Q1 Is this the right first piece: the five window items above, then the popups, title bar and status bar
  (`passenger-diff.md`, "What to do first" 6 and 7) as the next ledger, then the feature list's short list
  (`passenger-features.md`)? — recommendation: yes; these five are seen on every screen and are each small. — answer: yes (owner, 2026-12-10)
- Q2 Dragging a window, floating it, or opening it as its own window or an editor tab (Passenger's View Mode): still not
  (decision 14), Move to only? — recommendation: Move to only; decision 14 stands. — answer: Move to only (owner, 2026-12-10)
- Q3 Is a moved window kept over every theme (R11), or does each theme keep its own arrangement? — recommendation: one
  arrangement over every theme, as Passenger does, with Reset Layout to go back to the theme's. — answer: one arrangement over every theme, with Reset Layout (owner, 2026-12-10)
- Q4 Does Always Select Opened File go in Settings, in the Explorer's Options menu, or both? — recommendation: both, as
  Passenger has it; the Explorer's Locate button stays for when the setting is off. — answer: both, Locate kept (owner, 2026-12-10)
- Q5 Several windows in one place with tabs at its foot (Passenger has it; Nibbles shows one at a time): now, or later?
  — recommendation: later, its own ledger; Move to works without it (a window moved to a taken place takes it, and the
  stripe switches between them as now). — answer: later, its own ledger (owner, 2026-12-10)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
