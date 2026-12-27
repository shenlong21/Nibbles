# Two windows overwrite each other's settings and session

status: done
branch: fix/two-windows-state

## Asks

- A1 (2026-12-26) "Start both fixes", the second being `docs/STATUS.md`'s "Two windows overwriting each other's settings and session
  (theme, tabs, bookmarks): one locked store for the settings and the session".
- A2 (2026-12-26) "I write up both faults for your approval; no code changes yet"
- A3 (2026-12-26) "Approve both. I fix the palette first, then design the two-windows fix before coding it"
- A4 (2026-12-27) "we need to changes the approach for this two windows tab lost. get to the root cause why is this happening?"
- A5 (2026-12-27) "Use one Nibbles. I rewrite the requirements for your approval; no design or code yet"
- A6 (2026-12-27) "Approve all. I write the design next; no code until the design is done"
- A7 (2026-12-27) "Build, keep Exit as is. I build all six steps; Exit still closes only the current window"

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

- [x] R1 (A5) One Nibbles runs for a person, and all windows are its own. New Window, and Open Folder in a new window, open in it. — evidence: `WindowsTests.New_Window_and_Open_Folder_open_in_this_Nibbles`, `HandOverTests.A_second_Main_hands_over_and_ends_with_0_touching_nothing`, `WindowRulesTests.Our_own_program_is_not_started_again`
- [x] R2 (A5) Starting Nibbles again, with a folder, a file or nothing, hands that to the one that runs, whose window comes to the front, and ends. Two started in the same moment still make one. With nothing, the window last in front comes. — evidence: `HandOverTests` (all five), `OneRunTests.Two_started_at_once_make_one_and_the_other_hands_its_path_over`, `WindowsTests.A_start_brings_the_window_last_in_front`, the real check on Windows (Audit)
- [x] R3 (A5) A folder is open in one window at most. Opening it again, from any place, brings that window to the front, and with a file opens the file there. — evidence: `WindowsTests.A_folder_open_elsewhere_comes_to_the_front`, `WindowsTests.A_file_opens_in_the_innermost_window`, `WindowStateTests.The_same_folder_is_not_opened_twice_so_nothing_of_it_is_lost`
- [x] R4 (A5) New Window opens a window on the Welcome page, as Q6 settles, and no longer the same folder again. — evidence: `WelcomeWindowTests` (all five, picture `welcome-with-untitled`)

Nothing is lost

- [x] R5 (A1, A4) The tabs, bookmarks and recent files of every folder are as its window left them, whatever other windows do before or after. The recent folders and the commands last run are one list for all windows. — evidence: `WindowStateTests.A_folders_tabs_survive_another_window_saving_its_own`, `WindowStateTests.The_same_folder_is_not_opened_twice_so_nothing_of_it_is_lost`, `WindowStateTests.The_last_folder_is_the_one_last_in_front_and_holds_while_all_close`
- [x] R6 (A4) No window empties, renumbers or deletes an untitled file of another. — evidence: `WindowStateTests.An_untitled_file_survives_another_windows_new_one_and_both_closing`, `WelcomeWindowTests.Its_untitled_files_come_back_in_the_next_one_with_the_Welcome_page_in_front`, `ScratchTests.Create_never_empties_a_file_that_is_there`
- [x] R7 (A1) A setting changed in one window holds and shows in every window at once: theme, fonts, switches and the rest. — evidence: `WindowStateTests.A_setting_changed_in_one_window_shows_in_the_other`
- [x] R8 (A1) The saved connections and passwords are changed by one Nibbles only, so two windows cannot lose one. — evidence: `WindowStateTests.Two_windows_each_add_a_connection_and_both_stay`, `ApartWindowTests.A_window_apart_writes_nothing_of_the_running_Nibbles_and_says_so`
- [x] R9 (A1) A damaged settings or session file is set aside as `.bad` and told of once. One that is only held by another program is never written over. The files people have now are read as before. — evidence: `WindowNoticeTests` (both cases, picture `window-notice`), `KeptFileTests`, `SessionTests`, `SettingsWindowTests.A_settings_file_written_before_this_loads_with_the_same_meanings_and_the_new_settings_at_their_defaults`

What was made for one window

- [x] R10 (A5) Closing a window ends its own work (terminals, language servers, transfers, server logins) and nothing of another's. Nibbles ends with its last window. — evidence: `WindowsTests.Closing_one_ends_its_terminal_and_not_the_others`, `WindowsTests.Closing_one_ends_its_language_server_and_server_session_and_not_the_others`, `ServerTransferTests.Stop_and_Close_waits_for_the_stopped_transfer_to_take_its_temporary_file_away`, `LetGoTests.A_closed_window_is_let_go`, `WindowRulesTests.Nibbles_ends_with_its_last_window_and_no_sooner`
- [x] R11 (A5) Updates are looked for once, not once a window. "Restart to update" asks each window what closing asks, and installs once all are closed; where one stays open, nothing is installed. — evidence: `UpdateTests.With_two_windows_it_is_asked_for_once_and_installed_once_when_both_have_closed`, `UpdateTests.A_window_that_stays_open_stops_the_restart_and_nothing_is_installed`
- [x] R12 (A5) An error that Nibbles goes on after is told in the window in front, and closes none. — evidence: `CrashHandlerTests.The_owner_tells_an_error_in_the_window_in_front`
- [x] R13 (A4, A5) Window tests hold R1 to R12. The three cases of the root cause are among them, and each fails on the code of today. A rule test fails where a window is made, or the settings or the session read, in any place but the one that owns them. — evidence: the tests named above, `WindowStateTests` (the three cases, each seen to fail with its fix taken out: Audit), `WindowRulesTests.Windows_and_what_there_is_one_of_are_made_by_the_owner_alone`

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
- Q9 (A5) Does File, Exit close this window or every window? Today it closes this one, which was the whole program. — recommendation: every window,
  each asking what closing asks, as in Passenger; the X closes one. — answer: no: Exit closes this window alone, as today (A7)

## How Passenger does it

The same way (`PassengerApp.cs`, at `ee4c5b4af`): one process with its windows, and one way through which everything opens a folder. A start hands
over to the one that runs. A folder that another window has open comes to the front there. New Window opens with nothing in it. One window
watches for updates and hands that on as it closes. All windows share one store of the state.

## Design

Every R item can be met, with three limits:

- **R2 on Linux:** a Wayland desktop may refuse to bring the window to the front. The folder still opens there, and the desktop marks the window.
- **R2 across Windows sessions:** a Nibbles that runs in another session of the same person (remote desktop) cannot come to the front here. It
  is treated as one that does not answer (Q8).
- **R13, "fails on the code of today":** only the untitled case can be run on today's code. The other two need the new owner; the worker
  shows them by taking the fix out (each window given its own session again) and noting the failure in the Audit.

### 1. The owner of the windows

`WindowsController` in a new folder `src/Nibbles.App/Windows/`, one a process, made by `App.axaml.cs`, on the UI thread only. It holds the one
`Settings`, `Session`, `ConnectionStore` and `UpdatesController`, the open windows, and the order they were last in front. It alone makes a
`MainWindow`. A window is given it in its constructor in place of `Settings`, and calls it as it calls any controller: `NewWindow()`,
`Open(path)`, `BringForward(path)`, `Remember(window, ...)`, `CloseAllAsync()`. What it asks of a window goes through `IAppWindow`, in
`Shell/MainWindow.Windows.cs`: its own folder (none on Welcome), whether it is blank, open a file, take a folder, come to the front, close and
say whether it did, show a notice.

The folder joins `TheWindowItself` in `FeatureRulesTests`: it is the app itself, with nothing to switch off. No new `AppAction`:
New Window and Open Folder keep theirs. `MainWindow.Start` and the process that `NewWindow` starts go.

Shared parts, made first:

| Part | Where | What it does |
|---|---|---|
| `KeptFile` | Core `State/` | One kept JSON file: read, set aside as `.bad`, or closed to writing. `Settings` and `Session` both use it |
| `OneRun`, `StartRequest` | Core `State/` | The lock, the pipe and the message (2) |
| `Paths.Real`, `Paths.Innermost` | Core `Files/` | A folder with every link in its path followed; the innermost of some folders that holds a path |
| `OptionPages.Follow` | `Nibbles.Ui` | Shows a setting again that was changed elsewhere |

Reused: `AtomicFile`, `Paths.Moved`, `Banner`, `Dialogs`, `StatusBar.Add`, `UnawaitedWork`.

### 2. The hand-over (R1, R2)

In `Program.Main`, after AskPass, Velopack and `LeaveOwnFolder`, before Avalonia starts.

- **Choosing the one:** `running.lock` in the data folder, held open with `FileShare.None` until the process ends. The system lets it go after a
  crash. The key is the data folder itself, so `NIBBLES_HOME`, the tests and a dev copy stand apart, and an installed and a portable copy on
  one folder stand together. A lock file, not the named lock of `FileHistory`: it needs no name worked out from a path, belongs to no thread,
  and is seen from an elevated process.
- **Finding it:** the winner listens at once on a pipe with a random name and `CurrentUserOnly` (as AskPass does), then writes `running.json`: the
  pipe's name, process id and Windows session. On Linux the name is a full path, so another `TMPDIR` does not matter. A crash leaves only a
  name nobody listens on; the next run takes a new one, so a stale socket is never in the way.
- **The second start** loops: try the lock (won: it is the one); else read `running.json`, connect and send; else wait a moment and try again.
  That covers one still starting, one just ending and a stale file.
- **The message:** one line of JSON, at most 64 KB: a version and one full path, or none. The sender makes the path full. The receiver refuses
  a line that is too long, another version or a path that is not full. A path that is not there brings the front window, which says so.
  Only the first argument counts, as today.
- **The answer:** "starting" or "running" at once, then "taken" or "no" from the UI thread. "No" is said once the last window has closed;
  the sender goes round again and wins the lock. A request older than the sender's limit is dropped, so a Nibbles that wakes late does not open
  it a second time.
- **To the front:** on Windows the sender first calls `AllowSetForegroundWindow` for the process id, then the window calls `Activate`. A
  minimized window is put back as it was, maximized or not. Where a dialog is open, the dialog comes forward and a file opens beneath it.

### 3. When the one that runs does not answer (Q8)

The limit is 5 seconds; 20 where it said "starting". Refused by Windows (elevated on one side only), in another session, or a data folder that
cannot be written: no wait. The new process then runs **apart**: the same code, its owner told to keep nothing. Its own New Window stays in it.

| In a window apart | |
|---|---|
| Settings, session (tabs, bookmarks, recent files, layout) | Read, never written, never set aside as `.bad`. Changes hold until it closes |
| Untitled files | None restored. New Untitled File is off and says why, so none can be lost or clash |
| Connections and passwords | Can be used; adding, editing and deleting are off and say why |
| Files, Local History, `crash.log` | Written as always; Local History keeps its lock between processes |
| Updates | Not looked for or installed. Check for Updates says why |

The person is told by a **window notice**: `Banner` over the editor, shown by `ShowProblem` after a file's own problem and before every other
notice, until it is dismissed. A status bar item ("Not kept") stays, with the reason in its tip. The status bar's text alone will not do: the
next tab change writes over it.

### 4. One window a folder (R3)

- **The same folder:** `Paths.Real` of both, compared with `Paths.Same`: links, junctions, a separator at the end and case do not matter. What
  is saved keeps its key (`Paths.Key`), so today's files are read as before.
- **A file handed over** goes to the window whose own folder holds it, the innermost where several do. Its path is rewritten under that
  window's name for the folder (`Paths.Moved`), or a link would open it twice. No such window: the file's folder opens, with the file.
- **A folder** goes to the window that has it; else to a blank Welcome window with no dialog open; else to a new window.
- **Open Folder, recent folders, Clone, Welcome:** `ChooseWindow` asks the owner first. If another window has the folder, that one comes forward,
  this one stays as it is, and "This Window or New Window" is not asked. Its own folder: nothing is reloaded.
- **Switching folder:** `OpenFolderAtAsync` asks the owner again after its questions, just before the switch, as a start may have taken the folder
  meanwhile.

### 5. The Welcome window (R4, Q6)

It stands on the home folder, as a start with "Reopen the last folder" off does, but has **no folder of its own**. So it never counts as the
window on home, and home can be opened beside it or in it.

- It writes no tabs, bookmarks or recent files to the session, and does not change the last folder. Today such a start writes over home's tabs.
- Its untitled files have a place of their own, `untitled/welcome`. The next Welcome window brings back those with text that no other window has
  open, as tabs, with the Welcome page still in front.
- It does not watch the home folder for changes (a busy place); the Explorer reads again when the window comes to the front.
- **Blank** is no tab and no dialog. New Window brings a blank one forward, else makes one.

### 6. One state (R5 to R8)

- **Tabs, bookmarks, recent files:** a window writes its own folder's entry only, at the moments it does today. The owner refuses a window that has
  closed: a late answer from Git would otherwise write an empty state over the folder.
- **Last folder:** taken out of `Session.Remember`. It is the folder of the window last in front, set as a window comes forward or changes folder,
  so the last one closed by hand is the one that returns. It is held still while all windows close together. Recent folders move with it.
- **Layout:** one, the last saved (Q3); a new window opens with it. A minimized window writes none (today it loses "maximized").
- **Recent folders, commands:** read live from the one session. A Welcome page is filled again when its window comes to the front.
- **Untitled files:** `Scratch.Create` makes a new file only and never empties one that is there; a number whose file exists is passed over. That
  also holds beside an old Nibbles.
- **Settings:** the owner hears `Settings.Changed` first and does once what belongs to the app: the features, the theme, the fonts, the system's
  high contrast. Each window then does its own part. A theme's sizes and open tool windows are taken up only in the window in front; its
  colours, places and tabs in all.
- **Not followed today, now followed:** `DiffSideBySide` (open diffs), `KeepHistory` (the History window), and a Settings window open in another
  window.
- **Connections:** one `ConnectionStore` with a `Changed` event that every Connections view hears, so none edits from an old list. Every change
  is read, changed and written in one go on the UI thread.

### 7. A file that is damaged or held (R9)

`KeptFile` tells four cases apart. *Missing:* the defaults. *Read:* as now. *Damaged* (not JSON, or `null`): moved to `settings.json.bad` or
`session.json.bad`, replacing an older one, and the defaults. *Held or refused* after the half second `AtomicFile.ReadText` waits, or a damaged
file that cannot be moved: the defaults, and that file is not written in this run. The window notice says which file, and what was done.

### 8. Closing, ending, updates, errors (R10 to R12)

- **Closing a window** runs `OnClosing` as today. `CloseAsync` answers true once it has closed, false where `StayedOpen` is called now. The wait
  for its terminals to end (up to 3 seconds) moves off the UI thread, or closing one window would freeze the others; the owner waits for what is
  left as the last one closes.
- **Ending:** `OnLastWindowClose`, set in words. Every dialog has an owner window and closes with it. `desktop.MainWindow` moves to an open window.
- **Updates:** one `UpdatesController`, whose host is the owner. Its words and tip are a state that each window's status item shows; what it says
  goes to the front window. "Restart to update" closes the windows one by one, the front one last, each coming forward and asking what it asks.
  One that stays stops the round and nothing is installed; those closed before it stay closed. The check for other Nibbles processes stays, for
  a window apart or an old version.
- **System log-off** (`WindowCloseReason.OSShutdown`): "Confirm before closing" is not asked. Unsaved server files and running transfers still are,
  as today. No update is installed then.
- **Errors:** `CrashHandler.GoOnAfterUiErrors` is given the owner once, which tells the front window.

### 9. What must be let go

Now that the process outlives a window: `settings.Changed`, `Themes.Changed`, `AppFeatures` (`ActionButtons`, `WorkingRing`), `MarkdownView` and
`StickyLines` (they let go on leaving the visual tree, which a closed window may not raise), `ConnectionStore.Changed`, the update state, the
terminal's blink and the editors' timers. Closing lets every tab go as closing the tab does, keeping untitled text. The test opens a second
window with an editor, a preview, a diff and a terminal, closes it, collects, and checks a `WeakReference`. If Avalonia itself holds the last
window, the test counts the listeners before and after instead.

### 10. R item to proof

Window tests are in `tests/Nibbles.Tests/Window`, unit tests in `tests/Nibbles.UnitTests`. `Rig` makes its window through a `WindowsController` of
its own and gains `Another(...)` for a second window. Two starts are tested with two `OneRun`s on one temporary folder in one process, and the
receiving side by handing `WindowsController` a `StartRequest`. No second program starts, so nothing shows on the screen.

| R | Tests |
|---|---|
| R1 | `WindowsTests.New_Window_and_Open_Folder_open_in_this_Nibbles` |
| R2 | Unit `OneRunTests`: two at once make one; a stale file; one starting; one ending; one that hangs; too long or wrong a message. `WindowsTests.A_start_brings_the_window_last_in_front`, `..._over_a_dialog_brings_the_dialog` |
| R3 | `WindowsTests.A_folder_open_elsewhere_comes_to_the_front` (each way in; through a link), `A_file_opens_in_the_innermost_window`. Unit `PathsTests` |
| R4 | `WelcomeWindowTests`: blank one comes forward; home open beside it; its untitled files. Picture `welcome-with-untitled` |
| R5 | `WindowStateTests`: cases 1 and 2 of the root cause, bookmarks and recent files with them; the last folder. Unit `SessionTests` |
| R6 | `WindowStateTests`: case 3. Unit `ScratchTests.Create_never_empties_a_file_that_is_there` |
| R7 | `WindowStateTests.A_setting_changed_in_one_window_shows_in_the_other` (theme, font size, a switch, diffs, open Settings); the theme is applied once |
| R8 | `WindowStateTests.Two_windows_each_add_a_connection_and_both_stay` |
| R9 | Unit `KeptFileTests`, `SessionTests`. `WindowNoticeTests`, picture `window-notice` |
| Q8 | `ApartWindowTests`: the data folder's settings, session, connections and untitled files are byte for byte as before. Picture `window-apart` |
| R10 | `WindowsTests.Closing_one_ends_its_terminal_and_not_the_others`, `A_closed_window_is_let_go` |
| R11 | `UpdateTests`: asked for once with two windows; both closed, one install; one refusing, none |
| R12 | `CrashHandlerTests`: told in the front window, both stay |
| R13 | `WindowRulesTests`: in `src`, `new MainWindow`, `Settings.Load`, `Session.Load`, `new ConnectionStore`, `new UpdatesController`, `ApplyTheme` and `PutInForce` stand only in their home |

By hand, as no headless test sees it: the window really coming to the front (Windows, X11, Wayland), an elevated Nibbles, a real update, a log-off.

### 11. Steps

Each leaves the app working. 1 and 2 can go side by side; the rest follow one another, as they share the window's files.

1. **Core:** `KeptFile`, `OneRun`, `StartRequest`, `Paths`, `Scratch`, `Session`, `ConnectionStore.Changed`, with their unit tests. Core and the
   unit tests only, and the App's calls keep their meaning: `Session.Remember` lets go of the last folder in step 3, with its caller.
2. **Settings that were not followed:** `OptionPages`, `SettingsWindow`, `MainWindow.Settings.cs`, `SourceControlController`, `DiffTab`,
   `HistoryController`. Terminals ending off the UI thread: `TerminalPanel`, `TerminalsController`.
3. **The owner, with one window:** `Windows/`, `App.axaml.cs`, `MainWindow.*`, `ConnectionsController`, `Updates/`, `CrashHandler`, `Rig` and the tests
   that make a window; the window notice; `WindowRulesTests`. New Window still starts a program.
4. **Several windows:** New Window, one window a folder, Welcome, untitled places, closing all, letting go.
5. **The hand-over:** `Program.cs`, the window apart.
6. **Docs:** `architecture.md` (Core `State/`, the `Windows/` row, updates), `feature-list.md`, `passenger-decisions.md`.

Steps 4 and 5 go out in one release: after 4 alone, a second start is still a program of its own.

### 12. Not done, and other choices than Passenger's

Not done: bringing back every window at the next start (Q7); a list of windows in the menu; several paths in one start; Paste from History shared by
windows; a clean end on Linux's SIGTERM; reaching a Nibbles 0.1.6 that still runs.

For `passenger-decisions.md`, where rows on state files, updates and Confirm before closing also change: a lock and one pipe, not a socket a process
tried in turn; an owner that is an object, not static, so each test has its own; updates belong to the owner, not to a window that hands them on; a
Nibbles that cannot be reached gives a window that keeps nothing, where Passenger starts an ordinary one.

## Plan

The six steps of the design (11), each a commit or more on `fix/two-windows-state`, the tests it touches run before it.

| Group | Steps | Where | Files it owns |
|---|---|---|---|
| A | 1 | a worktree of its own, `wip/one-a` | `src/Nibbles.Core`, `tests/Nibbles.UnitTests` |
| B | 2 | a worktree of its own, `wip/one-b` | `OptionPages`, `SettingsWindow`, `MainWindow.Settings.cs`, `SourceControlController`, `DiffTab`, `HistoryController`, `TerminalPanel`, `TerminalsController`, and their window tests |
| C | 3, 4, 5, 6 | one after another, once A and B are merged | the rest, as the design names them |

Then the whole suite on Windows and in WSL, the review, and what must be looked at by hand.

## Review

Reviewed 2026-12-27, `baa6c68..2edc769`. **Verdict: pass with findings; 1 and 2 are to be fixed before the merge.** Every ask has its R item.
No R item was ticked or unticked. Findings 1 to 5 were each shown by a throwaway test in a scratch copy.

1. **Closing can still delete untitled notes** (`MainWindow.Closing.cs:108`, `TabsController.cs:265`). Where any file in the window cannot be
   saved, "Close anyway" runs `AbandonAll`, which abandons every editor without `keepUntitled`: untitled files with text, already saved, are
   deleted, and the question does not say so. Older than this work (`baa6c68` has the same code), but it is the loss this fix is about.
   **Before the merge.**
2. **A log-off brings back the wrong folder** (`WindowsController.cs:269`, `:430`). `SetLastFolder` is held still only by `closingAll`, which a
   log-off does not set. The window in front closes, the next becomes the front one, and its closing makes its folder the last. Design 6 says
   it is held while all close together. Shown by closing two windows after `SystemEnding()`, not by a real log-off. **Before the merge.**
3. **"Restart to update" is remembered after a round that did not end Nibbles** (`WindowsController.cs:338`, `CloseAllAsync`). A folder opened
   while the round is asking makes a window the round does not know; the round answers true, `StayedOpen` is not called, and closing that
   window later installs and starts Nibbles again unasked. Answer true only where no window is left.
4. **A copied password can enter Paste from History** (`WindowsController.cs:90`). Two windows each copy a password within 30 seconds:
   `SecretOnClipboard` gives the first window's, not the one on the clipboard, so the newer one is not kept out. It should hold them all.
5. **A slow take is acted on twice** (`WindowsController.cs:177`, `OneRun.cs:71`). "Taken" is sent after `Open` has run. Where that outlasts the
   sender's limit (a slow start of a window, a network folder that does not answer), the path opens here and in a window apart too. Nothing
   is lost. The comment "the two never both act on it" is not true.
6. **From reading, not shown.** `LetGo` is heard before the owner's `Closed` (`WindowsController.cs:126`): an error in it leaves a closed window in
   the owner's list, which then holds its folder and takes starts. `Task.WhenAll(ending).Wait` (`:447`) throws where a shell's ending
   failed, and `Updates.Closed` is then not reached. An error after a closing question leaves `CloseAsync` without an answer, and `closingAll`
   set for good. A `finally` in each would do.
7. **Small.** `OneRun`'s `answering` and `listening` are kept and never read: remove them. `PutInForce` in `Make` (`:121`) repeats what the
   constructor and `SettingChanged` do. `CHANGELOG.md`'s Unreleased says nothing of this change, which people will see.

**Do the tests fail without their code?** Taken out one at a time in a scratch copy: a session for each window (cases 1 and 2 fail), one window
a folder (case 2 fails), `Scratch` never emptying with New Window on Welcome (case 3 fails), `Remember` refusing a closed window (fails), a late request
dropped (fails), `Themes.Changed` let go (fails). **One does not:** with `owner.SystemEnding()` taken out of `OnClosing`, all of `UpdateTests` pass,
as the log-off test calls it itself.

**Weak evidence:** the log-off's part of R11 (above) and the last folder's hold for a log-off (none). R2's coming to the front was seen on Windows
only. R10's test of the last window's wait covers no shell that fails to end.

**The gates, Windows, Release:** the build has no warning. Unit tests: 861 passed, 10 skipped. Window tests, four filters side by side: 1,064 passed,
49 skipped, none failed (`PathCrumbsTests` too). A stress of `OneRun` (25 rounds of 8 starts at once, ending at random) never made two and left none apart.
The pictures `welcome-with-untitled`, `window-notice` and `window-apart` show what they should.

**Not checked:** Linux (the worker's run is taken as told), a full disk and a network data folder (read only), a real second process, and what is
listed as by hand in the Audit. The Linux hang of the server filter: the only wait on the windows' thread that this work adds ends after 3 seconds, so it
is not a likely cause; it was not run on `baa6c68`, so it is not shown to be old.

**After the review (2026-12-27), by the main session; the reviewer has not seen these:**

- 1 to 4 are fixed, each with a test that was seen to fail with the fix taken out:
  `WindowStateTests.Untitled_text_stays_where_another_file_could_not_be_saved_and_is_let_go`,
  `WindowStateTests.The_last_folder_holds_while_a_log_off_closes_the_windows`,
  `UpdateTests.A_window_opened_while_the_others_close_stops_the_restart`; for 4 the two-password case in
  `WindowStateTests.A_copied_password_is_offered_by_no_window_and_goes_with_its_own` and `CopyHistoryTests` (not taken out).
- 5: "taken" is answered before the path is opened. `HandOverTests` pass; none has a slow open.
- 6: a `finally`, or its like, in each of the three places. From reading, as the finding; no test.
- 7: `PutInForce` is gone from `Make` and the changelog has the change. `OneRun`'s two fields stay: the compiler refuses a task that is let drop.
- The log-off test now closes the window as the system does, and fails with `owner.SystemEnding()` taken out.

## Audit

Commits: `baa6c68..cb673ac` on `fix/two-windows-state`; the review's findings are in `cb673ac`.

The last code, `cb673ac` (2026-12-27):

- **Windows, Release, the whole suite in parts:** window and rule tests 1,066 passed, 49 skipped, 1 failed
  (`TerminalTypingTests.ReadyAsyncWaitsOn...`, known in `tests/FLAKES.md`; alone it passed 3 of 3). Unit tests 861 passed, 10 skipped.
- **Linux (WSL, Ubuntu 24.04), the same:** window and rule tests 1,105 passed, 8 skipped, 3 failed: the two `SmallWindowTests` that fail on
  `baa6c68` too, and `PathCrumbsTests`' click on the empty end, known. Unit tests 870 passed, 1 skipped.
- **The Linux hang of the server filter is older than this work:** with four filters at once it hung on `baa6c68` and was stopped after 7
  minutes, and did not on `cb673ac` (187 of 187). Its cause is not found.
- **Not checked:** the real check below was not run again after the review's fixes; nor were a full disk and a network data folder.

Steps 5 and 6 (2026-12-27):

- **The three cases, fix taken out for one run and put back** (R13): with each window given a session of its own,
  `A_folders_tabs_survive_another_window_saving_its_own` fails ("no tabs at all") and
  `The_same_folder_is_not_opened_twice_so_nothing_of_it_is_lost` fails; with New Window on the same folder and `Scratch`
  emptying what is there, `An_untitled_file_survives_another_windows_new_one_and_both_closing` fails (the file is gone). The
  last passed at first with the fix out, as it did not wait for the notes to be saved; it waits now.
- **The real check, Windows, a Release build and a temporary data folder:** a second start with another folder ended with code
  0 and the first opened it in a second window; a start with nothing restored the minimized window last in front and it was
  the foreground window; two started at the same moment made one with two windows; `running.json` gone and `session.json`
  holding both folders after closing; no `crash.log`.
- **The suite, Windows, Release, in parts side by side:** 1,064 window tests passed and 49 were skipped, 861 unit tests passed
  and 10 were skipped, none failed.
- **Linux (WSL, Ubuntu 24.04):** the unit tests passed (870, 1 skipped), and every window test passed in some run. Under four
  filters at once the server filter's test host hangs, with step 5 and without it (the same on the committed code before it);
  alone it passed 187 of 187 three times. The cause is not found. `PathCrumbsTests` (the click on the empty end) and a few
  others fail there under load, and two `SmallWindowTests` fail alone, as they did before this work.
- **`CrashHandlerTests` timing out under load:** not the time. One test process recorded 169 errors, and `CrashHandler` writes
  50 a run; the two tests begin the count again.
- **Not checked, by hand:** coming to the front from the shell, taskbar and file manager (Windows, X11, Wayland), an elevated
  Nibbles, another Windows session, a real update's restart, a log-off.
- **Besides the design:** `ConnectionStore` has a read-only form for a window apart; `LspHub.StandIn` is a test's stand-in for
  a server's process. A window apart still writes what is the computer's and not Nibbles' state: `known_hosts`, an installed
  language server.
