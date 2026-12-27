# Two windows overwrite each other's settings and session

status: refining
branch: fix/two-windows-state

## Asks

- A1 (2026-12-26) "Start both fixes", the second being `docs/STATUS.md`'s "Two windows overwriting each other's settings and session
  (theme, tabs, bookmarks): one locked store for the settings and the session".
- A2 (2026-12-26) "I write up both faults for your approval; no code changes yet"
- A3 (2026-12-26) "Approve both. I fix the palette first, then design the two-windows fix before coding it"
- A4 (2026-12-27) "we need to changes the approach for this two windows tab lost. get to the root cause why is this happening?"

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

The design below lets every window go on with its own copy, and merges the copies at each save. That treats the effect, and it does not cover
the untitled files. The requirement and the design wait for the owner's choice in Q5.

## Requirement

Approved by the owner: not yet. The approval of 2026-12-26 was for the approach before A4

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

- Q5 (A4) Which approach? — answer:
  - (a) One Nibbles runs, and has all the windows. New Window opens in it; starting Nibbles again hands the folder to it and ends. There is one
    copy of the settings and the session, so nothing is merged, and a setting shows in every window at once. A folder that is open already
    comes to the front in place of a second window on it, so its tabs and untitled files have one owner. The price: a crash takes every
    window with it, and what the app holds once for a window (theme, features, error messages) must be looked through.
  - (b) A program a window, as now, with the design below, and the untitled files added to it.
  - recommendation: (a). It takes the cause away; (b) keeps it and works round it.

## How Passenger does it

`StateStore` and `StateDocument` (`ee4c5b4af`): one document a file. A change is merged over what the file holds at that moment, under a
lock every Passenger honours; what a build does not know stays; a file that does not read is set aside as `.bad`. It also writes a
moment later off the window's thread, keeps versions of each file, and splits the state into some fifteen files. None of those three
is needed for this fault.

## Design

Every R item can be met as written. The idea: a window never writes its copy of a file. It takes a turn, reads the file as it is
now, puts in only what this window changed, and writes that. The person sees nothing new but one notice (R4). It is a fix, so it has
no switch and no `AppAction`.

### Shared parts (Core)

- **`Files/Turn`**: `FileHistory`'s private `Turn`, moved out as it is; `Turn.Take(path, wait)`. The lock's name is worked out as now,
  so a window of an older Nibbles still takes turns at the history. `FileHistory` uses it with no other change.
- **`State/StateFile`**: one JSON file, held as a `JsonObject`, so what is not known stays (R5).
  - `Read()` reads in a turn. Without one, a file just being swapped in can read as missing.
  - `Change(Action<JsonObject> change, wait)` does turn, read, change, `AtomicFile.Write`. It throws `IOException` or
    `UnauthorizedAccessException` where the turn or the file cannot be had, and then nothing is written.
  - Two kinds: *kept* (settings, session) and *strict* (connections, secrets; can be owner-only). They differ only as the table says.
  - `StateFile.As<T>(document)` makes the typed object. A top-level member of a kind this Nibbles cannot take is passed over alone, and
    stays in the file until this window changes it.
  - `StateFile.Put(node, record)` writes a record's own members over a node and leaves the node's others.
- **`State/Merge`**: two pure functions over what the *file* has, what this window *had*, and what it has *now*: `Merge.Set`
  (bookmarks) and `Merge.Latest` (recent files). A list the file does not have is written whole.

### Settings (`Settings.cs`)

- **What the window changed** is what was announced. `Announce(setting)` marks the setting's member, and a save writes the marked
  members alone. Marks go only when the save lands, so a failed one goes with the next save or the close. A theme chosen again is
  marked too, so the later choice holds.
- **`FontSize` and `FontSizeChosen`** always go together: `Setting<T>` gets `KeptWith` (other members written with it). Otherwise one
  window's reset and another's size could leave a chosen size marked as not chosen.
- **`Save()` becomes private.** The tests that set a member and call it use `Change`.
- **Clamping, and a theme's present name (`Themes.NameNow`)**, are done in memory only and never marked (R6).
- **The old `Theme` that named the appearance** is brought up to date in the document, on a read and again inside each change, before
  the marked members go in. If it were done in memory only, an old `"Theme":"Dark"` left in the file would undo a later choice of
  Light at the next start.

### Session (`Session.cs`, still the one class; `MainWindow.Session.cs`)

`Load`, `For`, `Remember`, `Ran` and `Save` stay. `Remember` and `Ran` change the memory as now, and note what waits to be written.
`Save` puts what waits into the file's document, then takes the file's folders, recent folders and commands into memory.

| Part | How it is saved |
|---|---|
| Other folders | Not touched |
| This folder's tabs, active tab | This window's (last saver); a tab the file also has keeps its unknown members |
| Bookmarks | File's order, less those removed here, then those added here |
| Recent files | Those used here since the last save, newest first; then the file's order, less those removed here; 25 kept |
| Recent folders, `LastFolder` | This folder first, then the file's; 12 kept |
| Commands | Those run here since the last save, newest first; then the file's; 5 kept |
| Layout | This window's known members (last saver) |
| Folders | This one goes last; past 30 the first in the *file's* order goes |

- **What this window had** is its own list as last taken up or last saved, never the merged one. The merged list holds the other
  window's bookmark, which this window does not show; taken as "had", the next save would remove it. After `LoadBookmarks` and
  `LoadRecentFiles` the window gives the session the lists as they came up, so a bookmark whose file is away for now is not a removal.
- **Used here** (`Merge.Latest`) is the start of the list down to the last entry that is new or out of its former order. What a full
  list dropped off its end is not a removal.
- **A bookmark is its path, line and digit.** One that moved is the old one removed and the new one added. Two on one line become one,
  the numbered staying. A digit two have is the one set here; the other becomes plain. If two windows move one bookmark to
  different lines, both stay.
- **Switching folder:** the save before it leaves the memory as the file is, so the new folder comes up as any window last left it. If
  that save fails, the folder left still waits and goes with the next save, and the new one comes up from memory.
- **A folder past the 30** that a window still has open is written whole at that window's next save.

### When a file or a turn cannot be had

| Case | Settings, session (*kept*) | Connections, secrets (*strict*) |
|---|---|---|
| Missing | At a start: defaults. At a save: the last document this window read or wrote, as today | Empty, as today |
| Damaged (not a JSON object) | Renamed in a turn, then as missing | An error as today; never renamed or written over |
| Held, or may not be read | Nothing written; the change waits | An error; nothing written |
| May not be written | Holds for this run, as today | An error, as today |
| No turn in time | A save waits for the next one; a read goes on without, and renames nothing | A save is an error; a read goes on without |

- **`.bad`:** `settings.json.bad`; where that is there, `settings.json.2.bad` and on, so none is lost. It is a rename of the file a link
  ends at. If the rename fails, the file counts as held.
- **A session that could not be read at the start:** that window leaves the file's layout alone, and writes its folder's tabs only if it
  has any, so an empty start does not take the place of what was kept.
- **What the window says:** the `Notice` banner, in `ShowProblem` after a tab's own problem, until OK is pressed: which file, the full
  name of the `.bad`, and that the defaults (or this window's own values) are in force. A file that could not be read at the start is
  told of in the same way. Only the window that renamed it says so. The status bar will not do: the next caret move clears it. The words
  go in `ShellWords`.
- **Time limits** (constants of `StateFile`): the turn is waited for 0.5 s at a start, a read and an ordinary save, and 2 s while closing
  and for connections and secrets. `AtomicFile`'s own tries come on top, about 0.45 s each for the read and the write. A turn is
  normally a few milliseconds. `OnClosing` also saves settings that still wait.

### Connections and secrets (R7)

- `ConnectionStore` and `SecretFile` go through a strict `StateFile`, changing one connection (by `Id`) or one secret in the document.
- "Run without asking" is set inside the turn (`ConnectionStore.Change(folder, id, ...)`), not from a copy read before it.
- The secrets file is written with `ownerOnly`, so the file beside it is the owner's alone from its first byte. It is never set aside or
  copied, and its text is in no message.

### R item → proof

"Two" means two of the object over one file, both loaded before either saves. Unit tests are in `tests/Nibbles.UnitTests`.

| Item | Tests |
|---|---|
| R1 | `Window/TwoWindowsTests` (`Nibbles.Tests`): `A_setting_changed_in_one_window_outlives_the_others_save`, `The_later_change_of_one_setting_holds`, `A_chosen_size_stays_chosen_after_the_other_window_reset_it` |
| R2 | `SessionTests`: `Another_folders_tabs_bookmarks_and_recent_files_stay`, `A_bookmark_made_in_either_window_stays_through_later_saves_and_a_removed_one_stays_away`, `Recent_folders_and_commands_of_both_are_kept_within_their_limits`. `MergeTests`: order, moved line, digit, full list. `TwoWindowsTests`: `A_folder_opened_here_comes_up_as_the_other_window_left_it` |
| R3 | `StateFileTests.Saves_in_the_same_moment_all_stay`: threads, as in the history's test. `FileHistoryTests` unchanged |
| R4 | `StateFileTests`: `A_damaged_file_is_set_aside_and_an_earlier_one_stays`, `A_held_file_is_not_written_and_the_change_lands_later`. `SessionTests.A_start_that_could_not_read_leaves_tabs_and_layout`. `TwoWindowsTests.A_damaged_file_is_told_of_once`, with a `Rig.Shot` with no tab open |
| R5 | `StateFileTests`, `SessionTests`, `ConnectionTests`: unknown members at the top, in a folder, a tab, a bookmark, the layout and a connection |
| R6 | `SessionTests`' old files, each also saved and read again. `TwoWindowsTests`: `An_old_theme_that_named_the_appearance_does_not_undo_a_later_choice`, `A_value_brought_into_range_is_not_written` |
| R7 | `ConnectionTests`: `Connections_saved_in_the_same_moment_all_stay`, the same for `SecretFile`, its 0600 after it, and a damaged file of either left as it is |
| R8 | `StateRulesTests` (`Nibbles.Tests`), below; the worker shows each test above failing on the old code |

**The rule test** reads `src` and fails on:
- a call of `AtomicFile.Write` or `WriteAsync` in a file not on a short list of those that write no state, each with its reason;
- a `DataFolder.Of("....json")` in a file that makes no `StateFile`;
- `AtomicFile`, `File.Move`, `Copy`, `Replace` or a writing `FileStream` in the four owners (settings, session, connections, secrets);
- `new Mutex` outside `Turn`.

`Rig.Reopen` without `keepSession` must delete the session file and load, as an empty `Session` no longer clears what is kept.

### Docs the worker updates

`docs/passenger-decisions.md` (row 8, and an entry): the merge and `.bad` are taken. Different: a named lock and no `.lock` file, as the
history has it; a save at once and not a moment later; no versions; the same few files. Also `docs/architecture.md` (`Files/`, `State/`).

### Not done, on purpose

- A change shown in the other window at once (Q1), bookmarks of the same folder included: they show at its next start.
- Turns with an older Nibbles running at the same time: it knows none for these files, and still writes its whole copy.
- A place for a tool window that only a newer Nibbles knows is not kept once this one saves its layout.
- Saving off the window's thread, a delay before a save, and versions of a file.

## Plan

(main session)

## Review

(reviewer)

## Audit

(commits, what was checked, what was not)
