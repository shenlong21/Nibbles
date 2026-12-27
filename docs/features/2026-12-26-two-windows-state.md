# Two windows overwrite each other's settings and session

status: approved
branch: fix/two-windows-state

## Asks

- A1 (2026-12-26) "Start both fixes", the second being `docs/STATUS.md`'s "Two windows overwriting each other's settings and session
  (theme, tabs, bookmarks): one locked store for the settings and the session".
- A2 (2026-12-26) "I write up both faults for your approval; no code changes yet"
- A3 (2026-12-26) "Approve both. I fix the palette first, then design the two-windows fix before coding it"
- A4 (2026-12-27) "we need to changes the approach for this two windows tab lost. get to the root cause why is this happening?"
- A5 (2026-12-27) "Use one Nibbles. I rewrite the requirements for your approval; no design or code yet"
- A6 (2026-12-27) "Approve all. I write the design next; no code until the design is done"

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

## The root cause (A4)

Reproduced 2026-12-27 with two real windows, each with its own copy of the state as two programs have (a throwaway window test, on `main`):

| What was done | What was left |
|---|---|
| A has three tabs open in folder X and closes; B then opens a file in its own folder Y | X has no tabs at all. The next start opens Y alone |
| Both on X: A opens three tabs and closes; B, never touched, closes | X has no tabs at all |
| Both on X: A has "MY NOTES" in Untitled-1; B presses Ctrl+N | B empties the same file. As both close, it is deleted and the text is gone |

**Nobody owns the state.** Session restore (2026-12-01) was made for one window: it reads the file once, holds it as its own and writes it
whole. New Window (2026-12-08) starts a second program, which does the same with the same files. Neither knows that the other is there, so
the last to write wins with a copy from its start. Untitled files are the same fault: a window counts only its own tabs to choose the next
number, though the files belong to the folder. New Window opens the folder that is open already, so it leads straight there.

The first design let every window go on with its own copy and merged the copies at each save. That treated the effect, and missed the
untitled files. The owner let it go (A5); it is in Git: `git show f91f7e3:docs/features/2026-12-26-two-windows-state.md`.

## Requirement

Approved by the owner: 2026-12-27 ("Approve all"), with the recommendations of Q6 to Q8 as the answers

One Nibbles

- [ ] R1 (A5) One Nibbles runs for a person, and all windows are its own. New Window, and Open Folder in a new window, open in it.
- [ ] R2 (A5) Starting Nibbles again, with a folder, a file or nothing, hands that to the one that runs, whose window comes to the front, and
  ends. Two started in the same moment still make one. With nothing, the window last in front comes.
- [ ] R3 (A5) A folder is open in one window at most. Opening it again, from any place, brings that window to the front, and with a file opens
  the file there.
- [ ] R4 (A5) New Window opens a window on the Welcome page, as Q6 settles, and no longer the same folder again.

Nothing is lost

- [ ] R5 (A1, A4) The tabs, bookmarks and recent files of every folder are as its window left them, whatever other windows do before or
  after. The recent folders and the commands last run are one list for all windows.
- [ ] R6 (A4) No window empties, renumbers or deletes an untitled file of another.
- [ ] R7 (A1) A setting changed in one window holds and shows in every window at once: theme, fonts, switches and the rest.
- [ ] R8 (A1) The saved connections and passwords are changed by one Nibbles only, so two windows cannot lose one.
- [ ] R9 (A1) A damaged settings or session file is set aside as `.bad` and told of once. One that is only held by another program is never
  written over. The files people have now are read as before.

What was made for one window

- [ ] R10 (A5) Closing a window ends its own work (terminals, language servers, transfers, server logins) and nothing of another's. Nibbles ends
  with its last window.
- [ ] R11 (A5) Updates are looked for once, not once a window. "Restart to update" asks each window what closing asks, and installs once all are
  closed; where one stays open, nothing is installed.
- [ ] R12 (A5) An error that Nibbles goes on after is told in the window in front, and closes none.
- [ ] R13 (A4, A5) Window tests hold R1 to R12. The three cases of the root cause are among them, and each fails on the code of today. A rule test fails
  where a window is made, or the settings or the session read, in any place but the one that owns them.

What this costs, said plainly:

- An error that ends Nibbles closes every window, where it closed one. Edits are saved as they are now, a moment after typing.
- A terminal in a window opened from a command line has the environment of the Nibbles that runs, not that of the command line.
- Nibbles 0.1.6 and older know nothing of this. One left running beside the new one can still write over its files, until it is closed.

## Questions

- Q1 to Q4 (2026-12-26) asked how separate programs should share the files. They fall away with that approach, but for Q3, which stands: the
  window's size and panels are one for all windows, the last saved.
- Q5 (A4) One Nibbles with all the windows, or a program a window with merged files? — recommendation: one. — answer: "Use one Nibbles" (A5)
- Q6 (A5) What does New Window show, as it can no longer show the same folder? — recommendation: the Welcome page, as a start with "Reopen the last
  folder" off. Where a window stands on it with nothing opened, that one comes to the front. — answer: as recommended (owner, 2026-12-27)
- Q7 (A5) What does the next start bring back after several windows were open? — recommendation: the folder last left, alone, as today. The others
  have their tabs when they are opened again. Bringing back every window can follow. — answer: as recommended (owner, 2026-12-27)
- Q8 (A5) What if the one that runs does not answer (it hangs, or runs as administrator and may not be reached)? — recommendation: after a few
  seconds the new one opens a window, says why, and writes neither settings nor session. So files can still be edited, and nothing is
  written over. — answer: as recommended (owner, 2026-12-27)

## How Passenger does it

The same way (`PassengerApp.cs`, at `ee4c5b4af`): one process with its windows, and one way through which everything opens a folder. A start hands
over to the one that runs. A folder that another window has open comes to the front there. New Window opens with nothing in it. One window
watches for updates and hands that on as it closes. All windows share one store of the state.

## Design

(architect, once approved)

## Plan

(main session)

## Review

(reviewer)

## Audit

(commits, what was checked, what was not)
