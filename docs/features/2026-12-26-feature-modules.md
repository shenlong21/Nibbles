# Features as modules, so that each can have its switch

status: refining
branch: feature/ponytail-audit

## Asks

- A1 (2026-12-26) "add ponytail skill here, and analyse our whole cadebase based on that skill it. If something needs bifurcation for
  being scalable, as we did with the components in UI, same kind of thing for the feature and modules, as we are going to have the
  toggle buttons for all of them."
- A2 (2026-12-26) "If something needs a new project, and a separation of classes for functionanlity, ask me and do it."
- A3 (2026-12-28) "what are all the bugs that are in the backlog or in the audit? we are going to address them first." and, of the two
  faults of Q3, "these above two are done." So this waits behind the known faults.

## The skill

`.claude/skills/ponytail` and `.claude/skills/ponytail-audit`, unchanged, from https://github.com/DietrichGebert/ponytail at
`c01848810e995f356b91dfcf5d1d24fa8c5dda67` (MIT, the licence beside each). Its hooks and its other skills were not taken: the hooks
are programs that run by themselves.

## What the audit found

Read, not run. The load assumed: one person, a few windows, each its own process, folders of some thousand files.

1. **Two windows undo each other's settings and session.** `Settings.Save` and `Session.Save` write the whole file from what the
   window read as it started. A theme chosen in one window is lost when an older one next changes any setting.
2. **The palette runs the wrong command.** `Palette.PickChosen` takes the chosen row, and `Filter` runs a moment after the letters.
   Enter in between takes the old row. Fix: filter first in `PickChosen` where the text is not what was filtered.
3. **The window knows every feature.** `MainWindow` is 33 files and 3,487 lines; `MainWindow.Actions.cs` declares 140 command
   properties; the tool windows, the status items, the menu, `ShowActive`, `OpenFolder`, `Refresh` and the closing each name features by hand. No command
   or tool window names a feature yet, so 20 switches made this way are an "is it on" at each of those places, and a missed one is
   a feature that is off and still works.
4. **A menu whose commands are all off stays, empty.** `ListMenus.Sub` shows its header whatever is in it (Git, Bookmarks).
5. **`ServerFilesController` does several jobs** in five files that share one set of fields. The transfers (jobs, queues, progress)
   touch little of the rest and can be a class of their own.
6. **Features lean on the window or on each other for shared things.** `Choice` is in `Shell` and used by Source Control, the
   language servers, Recent Files and Paste from History. Source Control and History each use a type of the other's.
7. **Two ways to look for a program on the path:** `LspServers.OnPath` and `Shells.OnPath`, with different rules. Keep `Shells`'.
8. **`crash.log` keeps an exception's message whole,** and a secret in it.

Not read closely: the terminal's screen and reader, the diff, themes, Passenger's copied editor, the tests' own quality.

## Requirement

Waiting for the owner's approval.

- [ ] R1 (A1) A feature is one module in its own folder: it gives its commands, tool window and status items, and is told of what
  the window does (a folder opened, the tab in front, the disk changed, closing) and of its switch. The window goes through a list.
- [ ] R2 (A1) A module that is off is told nothing and shows nothing, held in the one list, not at each place.
- [ ] R3 (A1) Bookmarks is moved first and given its switch, as the trial; the others follow one at a time, each leaving `BeforeTheRule`.
- [ ] R4 (A1) What features share moves to a shared home: `Choice`, and what Source Control and History take from each other.
- [ ] R5 (A1) A menu with nothing in it is not shown.
- [ ] R6 (A1) The Server Explorer's transfers are a class of their own.
- [ ] R7 (A1) A rule test fails where a feature takes another feature that it does not say it leans on.

Questions:

- Q1 (A2) A new project for each feature? — recommendation: no. Folders with R7's test hold them apart as well; 20 projects add build
  and start time, and every type they share would have to be made public. — answer:
- Q2 (A2) A new project for the server code? — recommendation: no. `Core/Remote` and `Core/Transfers` are 4,713 lines, over a third of Core,
  and `Nibbles.Remote` is there to take them if that is ever wanted; nothing is wrong today because of it. — answer:
- Q3 The two faults (1, 2) before or after? — recommendation: before, each a fix of its own. — answer: both are done (owner, 2026-12-28)

## Design

## Plan

## Review

## Audit
