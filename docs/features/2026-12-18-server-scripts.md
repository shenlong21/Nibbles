# Server Explorer: running scripts on the server, and making them executable

status: approved
branch: feature/server-scripts

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-18) "do this one before that, see the server is ubuntu or linux based, so a way user can run the script and
  get the output, so in context menu for .sh files a run option can be there, also a way to make them to make the file
  with +x permission to be able to make executable." ("that" is the Server Explorer's next item, saving files that need
  sudo; this comes first.)
- A2 (2026-12-18) On Q1 to Q5. Q1: "In a terminal tab". Q2: "if the file does not have executable permissions then run
  option will not be available, the option will be add +x permission and then run". Q3: "+x where readable". Q4 and Q5:
  "For the F5, nudge the user ones that the script will run on the server not on his local machine. For the arguments,
  asking argument everytime is bad UX, user should be able to add the arguments. There can be one option to add argument
  on the top right of the editor in page breadcrum, and when any arguements are set, then there will be a info for user
  that the script will run with the arguemnts: Arguemtns and a clear button too." (with "F5 on an open remote script" and
  "Run with Arguments…" both chosen).
- A3 (2026-12-18) On R1 to R9: "R1 the run and the make executable and run, those are context menu items. the nudge is
  for the remote scripts everytime, and user can disable those per server. Approve with these changes." R1, R2 and R6
  amended to match.
- A4 (2026-12-18) On the Design's O1 (what happens when a script ends): "Along with the new file and new folder, we can
  also give the terminal option there, which will open a ssh terminal session for the server and execute the output in
  the first run and keeps it open (dont logs out) and if there is second run, and the terminal still open (not auto logged
  out) then execute in that only by cd and ./name. Clicking on the terminal option will open the terminal in the place by
  cd from the last place. What you think?" On O2: "Let the server's shell expand". On O3: "Runnable by this login". On
  O4: "Neither".
- A5 (2026-12-18) On whether a later run types into the server's open terminal even when something may be running in
  it: "Type into it". R1, R3 and R9 amended, R10 added.

## Requirement

Approved by the owner: 2026-12-18 ("Approve with these changes", A3)

How others do it: Passenger has no remote files. VS Code's Remote - SSH runs a script in a terminal on the server, where
its output shows and it can be answered and stopped with Ctrl+C. WinSCP has "Execute" on a file (a command run over its
session, output in a window, no input) and a Properties dialog with the run bits. Nibbles runs a local script (F5, Run
Script) in a terminal; a Connections terminal logs in with the system's `ssh`. SSH.NET cannot run a command on the page's
own SFTP login, so running one is a second login however it is done, until the Server Explorer's item 3 (one login per
server) moves the terminal and the page onto one session.

- [ ] R1 (A1, A2) A shell script on the page (what `Languages` names a shell script: `.sh`, `.bash`) that is executable
  has Run as an item of its right-click (context) menu (A3). It runs on the server in the server's terminal (R10), in the
  script's folder, as `./name`, so its first line (`#!`) chooses the interpreter: `cd '<folder>' && ./'<name>' <arguments>`
  is typed into it, so the command line itself shows what ran. "Executable" means this login may run it (O3), from the
  server's `/etc/passwd` and `/etc/group`; a login they do not list counts any run bit. A link offers no Run (O4).
- [ ] R2 (A2, A3) A shell script that is not executable has no Run: its right-click (context) menu has Make Executable
  and Run in Run's place, which adds the run bit (as R4) and then runs it as R1. (Q2)
- [ ] R3 (A1, A4) While it runs it can be answered (a prompt) and stopped (Ctrl+C), and when it ends its exit code is
  shown; the terminal stays logged in at the shell's prompt afterwards (A4). Arguments are expanded by the server's shell
  (O2).
- [ ] R4 (A1, A2) Make Executable in the right-click menu adds the run bit for each of owner, group and others that may
  read the file, as `chmod +x` does (Q3), for one row or many; the permissions column shows it at once. An executable file
  offers Remove Executable instead, which takes all three away. A refusal says the server's words.
- [ ] R5 (A1, A2) An open remote shell script runs with F5 (Run Script) and the editor's Run, as a local one does: saved
  to the server first, and an unsaved or refused save does not run the old file. One that is not executable asks to make
  it so first, as R2. Run Selection is not offered for a remote file. (Q4)
- [ ] R6 (A2, A3) Every run of a remote script (the page's Run and Make Executable and Run, F5, the editor's Run) first
  tells the user it runs on the server (named), not on this computer, and asks Run or Cancel, with "Don't ask again for
  this server". That choice is kept with the connection (across restarts) and can be turned back on in the connection's
  settings.
- [ ] R7 (A2) Arguments are set, not asked at each run: a button at the right of a remote script's path bar (above the
  editor) sets them in one line, kept for that file on that server while the window is open. While any are set, a notice
  over the editor says "Runs with arguments: …" with a Clear button. Every run of that file (the page's menu, F5, Make
  Executable and Run) passes them, split as the shell would. The page's menu has Set Arguments… for the same. (Q5)
- [ ] R8 (A1) Nothing runs without the user asking: no run on a double-click, which still opens the file. A script is
  never run with `sudo` here (that is the next item's).
- [ ] R9 (A1) Window tests against the fake server, real-server tests in WSL (a script run with its output and exit code,
  Make Executable read back as the mode, a second run typed into the same login), a rule test where a fault could come
  again, and pictures of the menu, the header's Terminal and a run in light and Passenger dark, looked at beside the
  reference.
- [ ] R10 (A4, A5) The page's header has Terminal beside New File and New Folder. Each server has one such terminal tab:
  with none open, Terminal opens one logged in to the connection (as a Connections terminal is) in the folder the page
  shows; with one open, it is brought forward and `cd '<folder>'` is typed into it. Run (R1, R2, R5) uses the same
  terminal: the first run opens it and runs there; a later run types into it while it is open and logged in, whatever is
  running in it (A5); a closed or logged-out one is opened afresh. It is never logged out by Nibbles.

## Questions

- Q1 Where it runs and shows its output — recommendation: in a terminal tab logged in to the connection, as a
  Connections terminal is (the system's `ssh`, the saved password given once), running `cd '<folder>' && ./'<name>'`.
  The output is live, it can be answered and stopped, colours show, and it is the same place a local script runs. It is
  a second login to the server, as opening the connection's terminal is today; the Server Explorer's item 3 will put both
  on the page's one login. The other way, a command over a second SSH.NET login with its output in a read-only panel,
  can neither be answered nor show colours, and is a second login too. — answer: as recommended (owner, 2026-12-18)
- Q2 A script that is not executable — recommendation: run with `bash ./name` and say so on the line shown first, rather
  than refusing or making it executable unasked. — answer: no Run for it; Make Executable and Run instead (A2, R2)
- Q3 What Make Executable sets — recommendation: the run bit for each of owner, group and others that may read the file
  (a file `rw-r--r--` becomes `rwxr-xr-x`, `rw-------` becomes `rwx------`), as `chmod +x` does under the usual mask.
  Remove Executable takes all three away. — answer: as recommended (owner, 2026-12-18)
- Q4 A remote script open in the editor — recommendation: F5 and the editor's Run run it on the server (saved first). Run
  Selection is not offered for a remote file: it would have to write the selection to a file on the server. — answer: yes, with a
  nudge the first time that it runs on the server (A2, R5, R6)
- Q5 Arguments — recommendation: Run, and Run with Arguments… beside it, which asks one line (the same dialog as a name)
  and passes it to the script as the shell would split it. — answer: not asked at each run; set from a button in the
  path bar, shown in a notice with Clear while set (A2, R7)

## Design

**Read this first: what is taken another way, or found missing**
- No ask is missing from the Requirement. A2's "nudge the user once" is replaced by A3's "every time, off per server",
  which R6 says.
- R1's "as `./name`, so its first line chooses the interpreter" holds only where the server's login shell reads single
  quotes as sh does (sh, bash, dash, zsh, ksh: Ubuntu's and nearly every server's). A login shell of fish or csh reads a
  backslash or a newline in single quotes another way, so an argument or a folder holding one may not arrive as typed
  there. The fixed part of the command is written with no `'` and no backslash, so it runs under any of them (Risks).
- R7 "split as the shell would": the line is split by sh's rules (spaces, `'…'`, `"…"`, `\`), and **not expanded**
  (`$HOME`, `~`, `*` reach the script as typed). For the owner, O2.
- R2/R4 "executable": SFTP gives the file's owner number but not the login's, so "executable" is read as **any** run bit
  set (`mode & 0o111`). A file whose only run bit is someone else's shows Run, and the terminal shows the server's
  "Permission denied". For the owner, O3.
- R5 with R6: a remote script that is not executable would ask twice (make it executable? runs on the server?). Where
  both apply they are **one** question, whose button is Make Executable and Run.
- Passenger keeps a program's arguments in a run configuration (from the launch profile's arguments, changed in Edit
  Configurations, saved with the solution). Only its README could be read here (it names run configurations from launch
  profiles and no arguments field), so this is not checked line by line. Nibbles follows the owner (A2): the
  arguments are kept per file per server for the window's life, set from the path bar, shown in a notice with Clear. The
  worker of group E writes that in `docs/passenger-decisions.md`. Passenger runs nothing over SSH.

**How it works, as seen**
- **The page's menu**, for one chosen row that is a shell script (`Languages` says it runs on a server: `.sh`, `.bash`):
  - Open
  - **Run** where it is executable, else **Make Executable and Run** (R1, R2); **Set Arguments…** (R7).
  - New File… … Download…, Cut, Paste, Copy Path… (as now)
  - **Make Executable** or **Remove Executable** (R4), for any regular file, one row or many
  - Rename…, Delete
  Run and Set Arguments… are there only for a script, and greyed with "One row only" where several rows are chosen.
  Make Executable is shown where any chosen file lacks a run bit it could take, and Remove Executable where any has one.
  With a mix, both are shown, each acting on the files it changes. Folders and links are skipped and greyed, saying why
  (O4). Double-click and Enter still open (R8).
- **Running** (R1, R3): a terminal tab in the bottom panel, "Run: deploy.sh — user@host". It logs in as the
  Connections terminal does (the system's `ssh`, the saved password given once, other prompts asked). Then it prints
  what ran, `user@host:/srv/app$ ./deploy.sh 'a b' c`, a blank line, and the script's output, live. Prompts can be
  answered, Ctrl+C stops the script, and the end says `[finished with exit code 130]`, the same words as a local run.
  The login then ends and the tab stays with its output until it is closed (O1). The next run of the same file takes
  that tab over, as a local run does. Copy password shows on it, as on a Connections terminal.
- **The nudge** (R6), before every run (page Run, Make Executable and Run, F5, the gutter's Run), unless turned off for
  the server:
  - title "Run on the Server?"
  - "deploy.sh runs on web-1 (user@host), not on this computer." and the line that will run
  - buttons Run and Cancel, and a tick box "Don't ask again for this server".
  Where the file is not executable, its button is Make Executable and Run, and it adds "Its run bit is added first:
  rw-r--r-- becomes rwxr-xr-x." Run with the box ticked keeps the choice with the connection. Cancel keeps nothing.
  The connection's dialog (Edit Connection) has a tick box, "Ask before running a script on this server", which turns it
  back on.
- **Arguments** (R7):
  - A button at the right of the path bar, an icon with the tip "Set Arguments…", shows while the active tab is a remote
    shell script.
  - It opens a one-line dialog with the arguments set now, all of it selected. An unclosed quote is refused under the
    box, and an empty line clears.
  - While any are set, the notice over the editor says "Runs with arguments: 'a b' c" with **Clear**. A remote save
    problem shows in its place first, and the notice comes back after.
  - The page's Set Arguments… sets the same, for that file on that server.
  - They are kept per connection and path for the window's life, and follow the file when it is renamed or moved on
    the page.
- **F5 and the gutter's Run** on a remote script (R5): it is saved first, through the safe save. Then:
  - Unsaved, refused, being saved, or deleted: nothing runs, and the status bar says why.
  - Its mode is read fresh. If it is not executable, the question above asks (the nudge, or where the nudge is off, the
    executable question alone).
  - Then it runs as on the page.
  - Run Selection is not offered: F5 runs the whole file, and the editor's menu item keeps its name.
  - On the page itself, F5 stays Refresh: the two actions share the key, and only one can run at a time.

**The exact command** (Core, `Remote/RemoteRun.Command`). ssh is started with `Ssh.RunArguments(connection, command)`.
That is today's `Ssh.Arguments` with `-t` before `--` (a terminal on the server, so prompts, colours and Ctrl+C work), and
the command as **one** argument after the host:
```
sh -c 'trap : INT; printf "%s\n\n" "$1"; cd -- "$2" && { n=$3; shift 3; "./$n" "$@"; }; printf "\n[finished with exit code %s]\n" "$?"' nibbles '<shown>' '<folder>' '<name>' '<arg1>' '<arg2>' …
```
- Each value word (`shown`, the folder, the name, each argument) is quoted by `RemoteRun.Quote`: in single quotes, each
  `'` written as `'\''`. Nothing a value holds is read as code by the login shell or by `sh`. The values come in as
  `$1…`, never as part of the script's text.
- The fixed part is a constant holding no `'` and no backslash outside `printf`'s formats, so any login shell passes it
  through.
- `trap : INT` lets `sh` outlive Ctrl+C, so the exit line is still printed. The trap is caught, not ignored, so the
  script still gets SIGINT, its default coming back at exec.
- `"./$n"` makes the kernel read the `#!` line. A script without one falls back to `sh`, as a shell does.
- A `cd` that fails prints the server's words and its exit code.
- `shown` is made by `RemoteRun.Shown(address, folder, name, args)`: the arguments quoted only where they need it, so
  the person sees how they were split.
- A name, folder or argument holding a newline or NUL is refused before anything runs, saying so: a single-line form
  is all that crosses every login shell.
- `RemoteRun.Split(line)` gives the words, or why not (an unclosed quote). Inside double quotes `\` escapes only
  `$ \` " newline`, as sh's rules say.
- On Windows the argument list reaches `ssh.exe` through the terminal's `WindowsCommandLine`, which a unit test round
  trips (below).

**Mode arithmetic** (Core, `RemoteRun`; R4):
- `IsExecutable(mode) = (mode & 0o111) != 0`.
- `WithRun(mode) = mode | ((mode & 0o444) >> 2)`: a run bit for each of owner, group and others that may read it.
  `rw-r--r--` becomes `rwxr-xr-x`, and `rw-------` becomes `rwx------`.
- `WithoutRun(mode) = mode & ~0o111`.
- setuid, setgid and sticky are kept: `SetModeAsync` sets the whole mode.
- A file no one may read gains nothing, so Make Executable is greyed for it, saying "No one may read it, so nothing can
  run it."
- Many rows: each file is checked with a fresh `StatAsync(follow: false)` and set with `SetModeAsync`, one
  `RunAsync` each on the page's session (no new login). The ones that would not change are skipped.
- Then the page lists again, keeping the chosen rows, so the permissions column shows it.
- A refusal goes on to the rest, and the status bar says "Made 3 of 4 executable. deploy.sh: Permission denied" (the
  server's words), as the page's changes do.

**Shared parts, made or extended first**
- Core `Remote/RemoteRun.cs` (new, no Avalonia): `Split`, `Quote`, `Shown`, `Command`, `IsExecutable`, `WithRun`,
  `WithoutRun`, `CheckWord` (newline or NUL).
- Core `Remote/Ssh.RunArguments(connection, command)` beside `Arguments`, one list builder for both.
- Core `Remote/Connection` gains `bool RunsUnasked = false` (last, with a default, so an old `connections.json` reads as
  "asks").
- Core `Files/Languages`: `Language.RunsOnServer` (init), set on the `bash` entry alone. A script on the page is
  `Languages.Of(name)?.RunsOnServer == true`, never an extension read (the `GetExtension` rule holds).
- Core `Scripts/Shells`: the exit line's words become one constant, `Shells.FinishedLine` (`[finished with exit code `),
  used by `Shells.Run` and `RemoteRun.Command`.
- Ui `Dialogs`:
  - `AskAsync(owner, title, value, Func<string, string?>? check = null, bool wholeSelected = false)`: the refusal shows
    under the box (a `FormRows.Note`), and Enter does nothing while there is one. A later name dialog can use `check`
    too.
  - `NeverAgain(string? words = null)`, so "Don't ask again for this server" is the same box.
- Ui `IconKeys.Arguments` and `Icons.axaml` (codicon `symbol-parameter`), for the path bar's button (`ToolButtons.Of`).
  The Run item takes no icon, as the menu's items have none.
- Editor `EditorTab`: the gutter is `Runnable` for a remote file whose language `RunsOnServer`. The run button's
  `RunRequested` is unchanged, and the window sends a remote tab's run elsewhere.
- App `Terminals/`:
  - `TerminalsController.RunRemote(server, ssh, arguments, variables, askPass, runKey, title)` and
    `TerminalPanel.RunRemote`. The latter is a run tab (`RunKey` = the file's `sftp://` key, so the next run takes it
    over), with `Server` and `Helper` set, and `CloseOnExit` false.
  - Test hook `TerminalsController.Launching` (`Action<string title, LaunchCommand, Dictionary<string,string>>?`). Where
    it is set, the tab is made and the command recorded, and nothing is started.
- App `Connections/ConnectionsController`:
  - `Connect` is split into one private `LoginAsync(connection, Action<string ssh, AskPass, IReadOnlyDictionary<…>> start)`:
    reveal, find ssh, askpass and the failure words, unchanged.
  - `Connect` and the new `RunOnServer(connection, command, runKey, title)` both call it.
  - `Current(id)` (the saved connection, fresh) and `KeepRunsUnasked(connection)` (saved through `connectionStore`).
  - Test hook `FindSsh` (default `Ssh.Find`).
  - `ConnectionDialog` gets the tick box (`FormRows.Row(null, CheckBox)`), and carries `RunsUnasked` through `with`, so
    editing a connection never resets it.

**The feature (App): `ServerScripts/`** (a folder of its own: running is not the page's work, and it joins three
controllers)
- `ServerScriptsController` takes `ServerFilesController`, `ConnectionsController` and `TerminalsController`. It holds:
  - the arguments, `Dictionary<(Guid, string), string[]>` keyed by connection and path (`StringComparer.Ordinal`: a
    server's paths keep their case);
  - `RunEntry(connection, entry, makeExecutable)`, `RunTab(tab)`, `SetArgumentsAsync(connection, path)`,
    `ClearArguments`, `ArgumentsOf`;
  - the nudge, and the order every run goes through:
    1. save, for a tab;
    2. a fresh stat;
    3. the question;
    4. `MakeExecutableAsync` where asked;
    5. `RunOnServer`.
  - It follows `ServerFilesController.Moved` to rebase the arguments.
  - Test hooks `RunAnswer` (Run, Make Executable and Run, Cancel; the box) and `ArgumentsAnswer`.
- `IServerScriptsHost` (in `Shell/MainWindow.ServerScripts.cs`): `Owner`, `Say`, `Active`, `ShowArgumentsNotice()`.
- `ServerScriptsWords`: every word (menu, tips, the nudge, the box, the notice, the dialog, the refusals, the tab's
  title, the connection dialog's box).
- `ServerFiles/`:
  - `ServerPage` gains the items above, `PageScripts` (whether a row runs, from `Languages`), and the events
    `RunRequested(entry, makeExecutable)`, `ArgumentsRequested(entry)` and `ModeRequested(entries, add)`.
  - New `ServerFilesController.Modes.cs`: `ChangeModeAsync(state, entries, add)`, `MakeExecutableAsync(connection,
    path)`, `StatForRunAsync(tab)`, and `SaveForRunAsync(tab)`. The last gives true only when the tab is clean and not
    gone. A file being saved is refused, never waited on blindly.
  - `ServerFilesController.Changes.cs` raises `Moved(connectionId, from, to)` after a rename or move.
  - `ServerFilesWords`: the mode words.
- `Shell/`:
  - `MainWindow.Actions.cs`:
    - `RunScript`'s `Can` = a local tab as now, or a remote tab whose language `RunsOnServer`. Its run is
      `w.RunTab(tab, selection)`.
    - New `SetScriptArguments` (palette, no key; `Can` = a remote script in front; `Why` otherwise), which the path
      bar's button runs. One `AppAction`, so the button, the palette and its tip read one thing.
  - `MainWindow.ServerScripts.cs`: `RunTab(tab, selection)` is `tab.IsRemote ? scripts.RunTab(tab) :
    terminal.Run(tab, selection)`, used by the action and by `MainWindow.Tabs.cs`'s `RunRequested`. The window does no
    run work.
  - `MainWindow.axaml.cs`:
    - The arguments button (from `ActionButtons`, for `SetScriptArguments`) is put into `PathRow`, docked right, and
      shown where the action can run.
    - `ShowProblem` gains, after a remote problem and before a language server's notice, `scripts.ArgumentsNotice(tab)`
      → `Notice.Show(text, BannerKind.Notice, (Clear, …))`.

**Threading and failure words**
- Everything runs on the UI thread as `async` (`UnawaitedWork.Observe` for the fire-and-forget event handlers). Each
  server step is one `RemoteSession.RunAsync` on the page's session; the terminal's ssh is its own process (a second
  login, as Q1 says). Nothing blocks the window; no `Task.Run` is needed.
- Words (each in `ServerScriptsWords`):
  - "deploy.sh was not run: it is not saved." / "… is being saved. Run it again when it is." / "… was deleted from the
    server."
  - "Could not make deploy.sh executable: <server's words>"; nothing runs after.
  - "Arguments not set: a quote is not closed." (under the box)
  - "deploy.sh cannot be run: its name holds a line break."
  - ssh missing, or a saved password that cannot be read: the Connections terminal's own words, from the shared
    `LoginAsync`.
  - The session down: the page's own dropped-session words.

**R item → proof** (window tests in a new `tests/Nibbles.Tests/Window/ServerScriptsTests.cs`, against `FakeServer`, with
`TerminalsController.Launching` recording what would start and `ConnectionsController.FindSsh` giving a fixed path; the
real run is `RealServerTests`, in WSL)
- R1: `Run_on_an_executable_script_starts_ssh_with_t_and_the_command_in_its_folder` checks the recorded program,
  `-t`, `--`, the host, and the command equal to `RemoteRun.Command`. Also
  `Run_is_offered_only_for_a_shell_script_and_greyed_for_several_rows`, and
  `The_next_run_of_the_same_file_takes_its_tab_over`.
  - Unit `RemoteRunTests`: `Command` (quotes, `'\''`, the order of `$1…`), `Shown`.
  - Real `A_script_runs_in_its_folder_through_its_shebang_and_shows_what_ran_then_its_output_and_exit_code` runs
    `/usr/bin/ssh` with `Ssh.RunArguments` and `-tt`, `SSH_ASKPASS` a fixture script giving the key's passphrase, and
    the fixture's known hosts. The script prints `pwd`, `$0` and each argument on a line, and exits 3.
- R2: `A_script_that_is_not_executable_offers_Make_Executable_and_Run_which_sets_the_mode_then_runs` (the fake's mode
  is 0755 before the launch is recorded); `A_refused_mode_runs_nothing`.
- R3: real `Ctrl_C_reaches_the_script_and_the_exit_code_is_still_shown` writes `\x03` to ssh's input under `-tt` while
  the script sleeps, and reads `[finished with exit code 130]`. `Arguments_arrive_as_typed` uses spaces, quotes, `$HOME`,
  `*`, a `'` and an empty `''`. The terminal's live output and its staying are the existing run tab's; the owner looks at
  a live run (Not checked).
- R4:
  - `Make_Executable_adds_x_where_readable_for_one_and_many_and_the_column_shows_it`.
  - `Remove_Executable_takes_all_three`.
  - `A_mix_offers_both_and_each_changes_only_its_own`.
  - `A_refusal_says_the_servers_words_and_the_rest_go_on`.
  - Unit `RemoteRunTests.WithRun_WithoutRun_keep_the_special_bits`.
  - Real `Make_Executable_is_read_back_as_the_mode` (0644 → 0755, 0600 → 0700, 04640 → 04750).
- R5:
  - `F5_on_a_remote_script_saves_then_runs`.
  - `An_unsaved_or_refused_save_runs_nothing` (the fake refuses the write; no launch).
  - `F5_on_a_script_that_is_not_executable_asks_once_with_Make_Executable_and_Run`.
  - `The_gutters_Run_shows_on_a_remote_script_and_runs_the_whole_file_even_with_a_selection`.
  - `F5_on_the_page_still_refreshes`.
  - `MenuRulesTests`: `RunScript` and `RefreshFolder` share F5 and are never both able to run.
- R6:
  - `Every_run_asks_naming_the_server_and_Cancel_runs_nothing` (page Run, Make Executable and Run, F5, the gutter).
  - `Dont_ask_again_is_kept_with_the_connection_and_read_back_after_a_restart` (a new `ConnectionStore` on the same
    file).
  - `The_connection_dialog_turns_it_back_on_and_editing_keeps_it_otherwise`.
  - Unit `ConnectionTests.An_old_connection_without_the_field_asks`.
  - Shot `server-run-nudge` (light and Passenger dark).
- R7:
  - `The_path_bars_button_sets_arguments_shown_in_the_notice_and_Clear_takes_them_away`.
  - `Arguments_are_kept_per_file_and_server_and_reach_every_run` (the recorded command holds them, for page Run, F5 and
    Make Executable and Run).
  - `An_unclosed_quote_is_refused_in_the_dialog`.
  - `Set_Arguments_on_the_page_is_the_same_as_the_path_bars`.
  - `Arguments_follow_a_rename`.
  - Unit `RemoteRunTests.Split` (sh's rules, the refusals).
  - `DialogTests`: `AskAsync`'s check and its whole selection.
  - Shots `server-run-arguments` (the button and the notice; light and dark).
- R8: `Double_click_and_Enter_on_a_script_open_it_and_start_nothing` (no launch recorded). Rule test
  `RemoteRunRulesTests`:
  - `Ssh.RunArguments` is called only in `ConnectionsController`.
  - `RemoteRun.Command` is called only in `ServerScriptsController`.
  - No `sudo` in `RemoteRun.cs` or `ServerScripts/`.
  - `SetModeAsync` is called only in `SafeSave.cs` and `ServerFilesController.Modes.cs`.
- R9: the tests above; `RealServerTests` in WSL Ubuntu-24.04 (four new); the rule tests (`RemoteRunRulesTests`, and
  `KeyRulesTests` for the icon, `MenuRulesTests`, `DesignRulesTests`, `LayeringTests` as always). A unit test
  `WindowsCommandLineTests.The_ssh_run_arguments_round_trip` joins the list and splits it back with
  `CommandLineToArgvW` on Windows. Shots `server-script-menu` (a `.sh` row: Run, Set Arguments…, Make Executable, in
  light and dark), `server-run-nudge`, and `server-run-arguments`. All are looked at beside the Explorer's menu, the
  dialogs and the reference. A live run tab (what ran, the output, the exit code) is pictured by the main session in
  the running app against WSL's sshd (`app_screenshot`): headless starts no ssh.

**Risks**
- Each run is a new login (until the Server Explorer's item 3), so a server with two-factor asks each time, and a strict
  `MaxStartups` or fail2ban may count them.
- A login shell of fish or csh: a backslash or newline in a value may not arrive as typed. Newlines are refused; a
  backslash is not. If it matters, the values can go base64-encoded, decoded by `base64 -d` on the server.
- "Executable" by any run bit (O3) can show Run for a file the login cannot run. The terminal shows the server's refusal.
- The gutter's `Runnable` is set when a tab opens, so a remote file renamed to `.sh` shows the gutter's Run only once it
  is opened again. F5 and the menu follow the new name at once.
- `ssh -t` under Windows' ConPTY is what the Connections terminal already does interactively. A run with a remote
  command is checked live on Windows by the owner, not headless.

**Plan-ready groups** (no file in two groups)
- **A. Core** (wave 1): `Core/Remote/RemoteRun.cs` (new), `Ssh.cs`, `Connections.cs`; `Core/Files/Languages.cs`;
  `Core/Scripts/Shells.cs`. Unit `RemoteRunTests` (new), `ConnectionTests`, `LanguagesTests`, `ShellsTests`,
  `WindowsCommandLineTests`. `tests/Nibbles.Tests/RealServerTests.cs` (the four real tests, the askpass fixture
  script). New `tests/Nibbles.Tests/RemoteRunRulesTests.cs`.
- **B. Ui** (wave 1): `Controls/Dialogs.cs`, `Keys/IconKeys.cs`, `Icons.axaml`; `DialogTests`.
- **C. Editor** (wave 1): `src/Nibbles.Editor/EditorTab.cs` (gutter `Runnable` for a remote script); `RemoteTabTests`.
- **D1. Terminals and Connections** (wave 2): `Terminals/TerminalsController.cs`, `TerminalPanel.cs`;
  `Connections/ConnectionsController.cs`, `ConnectionDialog.cs`. Tests for the dialog's box, and that `Connect` is
  unchanged (`ConnectionsTests` window file).
- **D2. Modes on the page** (wave 2, beside D1): `ServerFiles/ServerPage.cs`, `ServerFilesController.cs`,
  `ServerFilesController.Modes.cs` (new), `ServerFilesController.Changes.cs` (`Moved`), `ServerFilesWords.cs`,
  `IServerFilesHost.cs`, `Shell/MainWindow.ServerFiles.cs`. The R4 tests go in a new `ServerModesTests.cs`. D2 also
  adds the page's Run, Make Executable and Run and Set Arguments… items and events (raised only), so that E does not
  touch `ServerPage.cs`.
- **E. Running** (wave 3, after D1 and D2): `ServerScripts/` (new: controller, host, words);
  `Shell/MainWindow.ServerScripts.cs` (new), `MainWindow.Actions.cs`, `MainWindow.Tabs.cs`, `MainWindow.axaml.cs`;
  `ServerScriptsTests.cs`, `MenuRulesTests.cs`; the shots; `docs/look.md` (the path row's button, the script items,
  the nudge), `docs/architecture.md` (the ServerScripts row, `RemoteRun` in Remote), `docs/passenger-decisions.md`.

**For the owner**
- O1 (R3) When the script ends. Recommendation: the exit code is printed, the login ends, and the tab stays with the
  output until closed, so no idle login is left on the server. The other way, as a local run does: a shell on the
  server opens in the script's folder after it, and stays logged in. — answer: neither as put; a Terminal button on the
  page, and runs typed into that terminal (A4); the shape is put back to the owner before the design is changed
- O2 (R7) Arguments. Recommendation: split as sh would and passed exactly, **not expanded** (`$HOME`, `~`, `*` reach
  the script as typed), so what the notice shows is what the script gets, and no typed `;` runs a second command. The
  other way: the line handed to the server's shell, which expands it as at a prompt. — answer: the server's shell
  expands it (owner, 2026-12-18, A4)
- O3 (R2, R4) What "executable" means. Recommendation: any run bit set, since SFTP does not say who the login is. The
  other way: ask the server for the login's id once a session (`id -u` over a command), and offer Run only where the
  login's own bit is set. That costs a command per session and adds a step to the page's login. — answer: runnable by
  this login (owner, 2026-12-18, A4). Note: no command is needed: the page already reads `/etc/passwd` and `/etc/group`
  over SFTP for the names, which give the login's uid, its main group and its other groups.
- O4 (R1, R4) Links on the page. Recommendation: a link offers neither Run nor Make or Remove Executable (its listed mode
  is the link's own, and a chmod through it changes a file that may be elsewhere). Open the file it points to, or run it
  from its own folder. The other way: follow the link with a stat, and offer both for a link to a file. — answer: as
  recommended (owner, 2026-12-18)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
