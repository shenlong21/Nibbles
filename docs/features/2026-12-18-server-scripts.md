# Server Explorer: running scripts on the server, and making them executable

status: done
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
- A6 (2026-12-18) On the Design's O5 (whether a terminal opened from Connections for the same server is typed into):
  "Keep them separate".
- A7 (2026-12-18) On the Review's F3 (the command still named "Run Script or Selection" for a remote script): "Show Run
  Script".

## Requirement

Approved by the owner: 2026-12-18 ("Approve with these changes", A3)

How others do it: Passenger has no remote files. VS Code's Remote - SSH runs a script in a terminal on the server, where
its output shows and it can be answered and stopped with Ctrl+C. WinSCP has "Execute" on a file (a command run over its
session, output in a window, no input) and a Properties dialog with the run bits. Nibbles runs a local script (F5, Run
Script) in a terminal; a Connections terminal logs in with the system's `ssh`. SSH.NET cannot run a command on the page's
own SFTP login, so running one is a second login however it is done, until the Server Explorer's item 3 (one login per
server) moves the terminal and the page onto one session.

- [x] R1 — evidence: ServerScriptsTests.Run_on_a_script_this_login_may_run_opens_the_servers_terminal_and_types_the_line, A_script_in_another_folder_is_run_in_its_own_folder_and_a_name_with_a_quote_is_quoted, ServerModesTests.Run_follows_this_logins_bits, Links_offer_neither_Run_nor_the_modes, RealServerTests.A_script_runs_in_its_folder_through_its_shebang_and_shows_its_output_and_exit_code (A1, A2) A shell script on the page (what `Languages` names a shell script: `.sh`, `.bash`) that is executable
  has Run as an item of its right-click (context) menu (A3). It runs on the server in the server's terminal (R10), in the
  script's folder, as `./name`, so its first line (`#!`) chooses the interpreter: `cd '<folder>' && ./'<name>' <arguments>`
  is typed into it, so the command line itself shows what ran. "Executable" means this login may run it (O3), from the
  server's `/etc/passwd` and `/etc/group`; a login they do not list counts any run bit. A link offers no Run (O4).
- [x] R2 — evidence: ServerScriptsTests.A_script_this_login_may_not_run_offers_Make_Executable_and_Run_which_sets_the_mode_then_runs, A_refused_mode_types_nothing, Still_not_runnable_after_the_change_types_nothing (A2, A3) A shell script that is not executable has no Run: its right-click (context) menu has Make Executable
  and Run in Run's place, which adds the run bit (as R4) and then runs it as R1. (Q2)
- [x] R3 — evidence: RealServerTests (WSL, sshd, `4efb462`, 33/33) A_prompt_is_answered_through_the_terminal, Ctrl_C_stops_the_script_and_the_shell_stays (prints `[finished with exit code 130]`, then answers in the script's folder), A_script_runs_in_its_folder_through_its_shebang_and_shows_its_output_and_exit_code, Arguments_are_expanded_by_the_servers_shell, A_second_run_is_typed_into_the_same_login; ServerTerminalTests.Nothing_types_exit_or_ends_the_terminal (A1, A4) While it runs it can be answered (a prompt) and stopped (Ctrl+C), and when it ends its exit code is
  shown; the terminal stays logged in at the shell's prompt afterwards (A4). Arguments are expanded by the server's shell
  (O2).
- [x] R4 — evidence: ServerModesTests.Make_Executable_adds_x_where_readable_for_one_and_many_and_the_column_shows_it, Remove_Executable_takes_all_three, A_mix_offers_both_and_each_changes_only_its_own, A_refusal_says_the_servers_words_and_the_rest_go_on, MakeExecutableAsync_sets_the_bit_reads_it_back_and_a_refusal_says_the_servers_words (A1, A2) Make Executable in the right-click menu adds the run bit for each of owner, group and others that may
  read the file, as `chmod +x` does (Q3), for one row or many; the permissions column shows it at once. An executable file
  offers Remove Executable instead, which takes all three away. A refusal says the server's words.
- [x] R5 — evidence: ServerScriptsTests.F5_on_a_remote_script_saves_then_runs, An_unsaved_or_refused_save_runs_nothing, F5_on_a_script_that_is_not_executable_asks_once_with_Make_Executable_and_Run, The_gutters_Run_shows_on_a_remote_script_and_runs_the_whole_file_even_with_a_selection, F5_on_the_page_still_refreshes, MenuRulesTests.Run_Script_and_Refresh_Folder_share_F5_and_are_never_both_able_to_run (A1, A2) An open remote shell script runs with F5 (Run Script) and the editor's Run, as a local one does: saved
  to the server first, and an unsaved or refused save does not run the old file. One that is not executable asks to make
  it so first, as R2. Run Selection is not offered for a remote file. (Q4)
- [x] R6 — evidence: ServerScriptsTests.Every_run_asks_naming_the_server_and_Cancel_types_nothing, The_nudge_is_a_dialog_naming_the_server_and_the_line_with_its_box_and_Run_goes_on, Dont_ask_again_is_kept_with_the_connection_and_the_next_run_is_not_asked, A_run_the_server_does_not_ask_about_still_asks_to_make_it_executable_alone, Where_the_question_is_off_the_alone_question_is_a_dialog_without_the_box, ServerTerminalTests.Dont_ask_again_is_kept_with_the_connection_and_read_back_by_a_new_store, The_connection_dialog_asks_by_default_and_carries_the_choice_through_an_edit (A2, A3) Every run of a remote script (the page's Run and Make Executable and Run, F5, the editor's Run) first
  tells the user it runs on the server (named), not on this computer, and asks Run or Cancel, with "Don't ask again for
  this server". That choice is kept with the connection (across restarts) and can be turned back on in the connection's
  settings.
- [x] R7 — evidence: ServerScriptsTests.The_path_bars_button_sets_arguments_shown_in_the_notice_and_Clear_takes_them_away, Arguments_are_kept_per_file_and_server_and_reach_every_run, A_refused_line_shows_under_the_box, Set_Arguments_on_the_page_is_the_same_as_the_path_bars, Arguments_follow_a_rename (A2) Arguments are set, not asked at each run: a button at the right of a remote script's path bar (above the
  editor) sets them in one line, kept for that file on that server while the window is open. While any are set, a notice
  over the editor says "Runs with arguments: …" with a Clear button. Every run of that file (the page's menu, F5, Make
  Executable and Run) passes them, split as the shell would. The page's menu has Set Arguments… for the same. (Q5)
- [x] R8 — evidence: ServerScriptsTests.Double_click_and_Enter_on_a_script_open_it_and_type_nothing, RemoteRunRulesTests (the six rules, no sudo among them) (A1) Nothing runs without the user asking: no run on a double-click, which still opens the file. A script is
  never run with `sudo` here (that is the next item's).
- [x] R9 — evidence: ServerScriptsTests, ServerModesTests, ServerTerminalTests, TerminalTypingTests, RemoteRunTests, RemoteRunRulesTests, MenuRulesTests; RealServerTests in WSL (33/33 at `4efb462`, 27 real-server ones again on the fixes); the pictures `server-script-menu-*`, `server-run-*`, `server-page-terminal-*` looked at; a live run in the terminal checked by the owner by hand against their server (2026-12-18, "it went well") (A1) Window tests against the fake server, real-server tests in WSL (a script run with its output and exit code,
  Make Executable read back as the mode, a second run typed into the same login), a rule test where a fault could come
  again, and pictures of the menu, the header's Terminal and a run in light and Passenger dark, looked at beside the
  reference.
- [x] R10 — evidence: ServerScriptsTests.Terminal_with_none_open_logs_in_and_types_cd_to_the_pages_folder, Terminal_with_one_open_brings_it_forward_and_types_cd, A_later_run_is_typed_into_the_open_terminal_whatever_runs_there, An_ended_terminal_is_opened_afresh_for_the_next_run_and_nothing_types_exit, ServerTerminalTests.A_terminal_moved_to_the_tab_bar_is_found_and_brought_forward_there, Each_server_has_its_own_terminal_and_a_Connections_terminal_is_never_typed_into, RealServerTests.A_second_run_is_typed_into_the_same_login (A4, A5) The page's header has Terminal beside New File and New Folder. Each server has one such terminal tab:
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

Second version, after the owner's answers to the first one's O1 to O4 (A4, A5). The one-shot `ssh -t <command>` run is
gone: every run, and the page's Terminal, go through one terminal a server.

**Read this first: what is taken another way, or found missing**
- No ask is missing from the Requirement. A2's "nudge the user once" is replaced by A3's "every time, off per server"
  (R6).
- R1 says `cd '<folder>' && ./'<name>' <arguments>` is typed, and R3 that the exit code is shown. In a shell the person
  can type into, only the typed line can show it, so the line typed is R1's followed by
  `; echo "[finished with exit code $?]"` (the words a local run ends with). The whole line shows at the prompt.
- R1, R3 and R10 hold where the server's login shell reads sh's syntax (sh, bash, dash, zsh, ksh: Ubuntu's and nearly
  every server's). Under fish or csh `$?` is not the exit code and `'\''` is read another way, so the exit line, and a
  folder or name holding `'`, may come out wrong there. Nothing tries to tell the shell (Risks).
- O2 "the server's shell expands": the arguments are typed as written. Refused before anything is typed is only what
  would leave the terminal stuck or lose the exit line: a line break or other control character, an unclosed quote and a
  trailing backslash (each leaves the shell at its `>` prompt waiting for more), and an unquoted `#` starting a word (it
  would comment the exit line away; the refusal says to quote it). `;`, `|`, `$HOME`, `*` and the rest reach the shell as
  typed: the owner's choice.
- A5 "type into it": a later run is typed whatever the terminal is doing. If a program runs there (an editor, a pager,
  the last script still waiting), the line goes to that program, not the shell. Nothing checks for it, as A5 says.
- R5 with R6: a remote script that is not executable would ask twice (make it executable? runs on the server?). Where
  both apply they are **one** question, whose button is Make Executable and Run.
- Passenger keeps a program's arguments in a run configuration (from the launch profile's arguments, changed in Edit
  Configurations, saved with the solution). Only its README could be read here, so this is not checked line by line.
  Nibbles follows the owner (A2): arguments kept per file per server for the window's life, set from the path bar, shown
  in a notice with Clear. Passenger runs nothing over SSH, so the server's one terminal, typed into, is Nibbles' own. The
  worker of group E writes both in `docs/passenger-decisions.md`.

**How it works, as seen**
- **The page's header** has **Terminal** (`IconKeys.Terminal`, tip "Terminal on web-1") beside New File and New Folder
  (R10):
  - With no terminal of this server open (or its login ended), a terminal tab opens in the bottom panel, titled as a
    Connections terminal is (the connection's name). It logs in as that does (the system's `ssh`, the saved password
    given once, other questions asked). Once the login is ready, `cd '/srv/app'` (the folder the page shows) is typed and
    runs.
  - With one open and logged in, it is brought forward (in the panel, or in the editor's tab bar where it was moved) and
    `cd '/srv/app'` is typed with Enter.
  - It stays logged in. Nibbles never types `exit` nor ends it; it goes when its tab or the window is closed, as any
    terminal, or when the server logs it out.
- **The page's menu**, for one chosen row that is a shell script (`Languages` says it runs on a server: `.sh`, `.bash`):
  - Open
  - **Run** where this login may run it (O3), else **Make Executable and Run** (R1, R2); **Set Arguments…** (R7).
  - New File… … Download…, Cut, Paste, Copy Path… (as now)
  - **Make Executable** or **Remove Executable** (R4), for any regular file, one row or many
  - Rename…, Delete
  Run and Set Arguments… are there only for a script, and greyed with "One row only" where several rows are chosen.
  Make Executable is shown where any chosen file lacks a run bit it could take, and Remove Executable where any has one;
  with a mix both show, each acting on the files it changes. Folders and links offer neither Run nor the modes (O4); a
  link is greyed, saying why. Double-click and Enter still open (R8).
- **Running** (R1, R3, R10), after the nudge: the server's terminal is brought forward and
  `cd '/srv/app' && ./'deploy.sh' a "b c"; echo "[finished with exit code $?]"` is typed with Enter. With none open, or
  its login ended, one is opened (an ended tab is replaced in its place) and the line is typed once the login is ready.
  The output is live, prompts are answered there, Ctrl+C stops the script (the interactive shell gives it its own process
  group, so the shell stays), the end says `[finished with exit code 130]`, and the shell's prompt comes back in the
  script's folder, still logged in. A later run is typed into the same terminal (A5).
- **The nudge** (R6), before every run (page Run, Make Executable and Run, F5, the gutter's Run), unless turned off for
  the server:
  - title "Run on the Server?"
  - "deploy.sh runs on web-1 (user@host), in its terminal, not on this computer." and the line that will be typed
  - buttons Run and Cancel, and a tick box "Don't ask again for this server".
  Where the file is not executable for this login, its button is Make Executable and Run, and it adds "Its run bit is
  added first: rw-r--r-- becomes rwxr-xr-x." Run with the box ticked keeps the choice with the connection; Cancel keeps
  nothing. The connection's dialog (Edit Connection) has a tick box, "Ask before running a script on this server", which
  turns it back on.
- **Arguments** (R7):
  - A button at the right of the path bar, an icon with the tip "Set Arguments…", shows while the active tab is a remote
    shell script.
  - It opens a one-line dialog with the arguments set now, all of it selected. A refusal (above) shows under the box, and
    an empty line clears.
  - While any are set, the notice over the editor says "Runs with arguments: a "b c"" (as typed) with **Clear**. A
    remote save problem shows in its place first, and the notice comes back after.
  - The page's Set Arguments… sets the same, for that file on that server.
  - They are kept per connection and path for the window's life, and follow the file when it is renamed or moved on the
    page.
- **F5 and the gutter's Run** on a remote script (R5): it is saved first, through the safe save. Then:
  - Unsaved, refused, being saved, or deleted: nothing runs, and the status bar says why.
  - Its mode is read fresh. If this login may not run it, the question above asks (the nudge, or where the nudge is off,
    the executable question alone).
  - Then it runs as on the page.
  - Run Selection is not offered: F5 runs the whole file, and the editor's menu item keeps its name.
  - On the page itself, F5 stays Refresh: the two actions share the key, and only one can run at a time.

**How the code does it**
- **Open and logged in** = the terminal's `ssh` process is alive (`TerminalSession.IsRunning`, false once `Exited` is
  told). `ssh` ends when the server logs the shell out (`exit`, `TMOUT`, an idle `ClientAliveInterval`), when the tab is
  closed, or when the connection drops. So that a dropped network is seen too, `Ssh.Arguments` gains
  `-o ServerAliveInterval=30` (`ssh` ends after about 90 s with no answer). A logout that exits 0 closes the tab, as a
  Connections terminal's does; any other end leaves it saying the code. Either way the next Terminal or run finds it not
  running and opens afresh, in the ended tab's place where it is still there.
- **Found again per connection**: `TerminalHandle.ServerTerminalOf` (`Guid?`, the connection's id), set only on the
  page's terminal. `TerminalsController.ServerTerminal(id)` looks through the panel's handles and the tab bar's
  `TerminalTab`s (a terminal may be moved there), a running one first. A Connections terminal (`Connect`) leaves it unset
  and is never typed into (O5).
- **Typing** is the terminal's own input path, as a paste: new `TerminalSession.TypeLine(line)` is `Paste(line)` and then
  `Write("\r")`. Paste already drops control characters and brackets the text (`ESC[200~…ESC[201~`) where the program
  asked (`Screen.BracketedPaste`, mode 2004: bash 5.1 and later, zsh, fish), so the shell takes the line as text (no
  history expansion of a `!`, nothing run part-way), and the Enter written after the bracket runs it. Where the shell did
  not ask, it goes as typed keys. The line holds no line break (refused above), so both run the same. Paste's filtering
  becomes a static `TerminalSession.Pasted(text, bracketed)`, which `Paste` and `TypeLine` share and a test reads.
- **The first run waits for the login, then types**, rather than `ssh -t host "cd … && ./name args; exec $SHELL -l"`:
  - that runs the first script under a non-interactive `sh -c`, with no job control: Ctrl+C reaches the shell too, which
    then ends, and the login with it (against R3 and A4), unless a `trap` that only sh reads;
  - its environment differs from the later runs' (no `.bashrc`, so no aliases or `PATH` additions), so a script could
    behave one way the first time and another after;
  - waiting makes Terminal, the first run and the later runs one path: open, wait, type.
  New `TerminalSession.ReadyAsync(quiet, limit)`: true when the shell turns bracketed paste on, or once output has come
  and nothing more for `quiet` (400 ms), or at `limit` (20 s); false if the session ends first (nothing is typed, and the
  status bar says the login ended). Typing early is harmless: `SSH_ASKPASS_REQUIRE=force` sends every question of
  `ssh` to the askpass dialog, never to the typed text, and the server's terminal holds text typed ahead until the shell
  reads it; at worst the line shows twice (echoed before the prompt and again after it).
- **The line** (Core, `RemoteRun`): `Line(folder, name, arguments)` gives
  `cd '<folder>' && ./'<name>' <arguments>; echo "<Shells.FinishedLine>$?]"`, and `CdLine(folder)` gives `cd '<folder>'`.
  Folder and name are quoted by `Quote` (in single quotes, each `'` as `'\''`); the arguments are not. A folder or name
  holding a line break or control character is refused (`CheckWord`); `CheckArguments(line)` reads sh's quoting alone
  (no expansion) for the refusals above, and gives why or null. `./` keeps a name starting with `-` from being an option;
  a server's paths are absolute, so `cd` never takes one.
- **Executable for this login** (O3, Core):
  - `UserNames` also keeps each user's main group (passwd's fourth field) and each group's members (group's fourth).
    `UserNames.Login(user)` gives `LoginIds(Uid, Gid, Groups)` (its main group and every group listing it), or null where
    passwd does not list it (a directory service's user).
  - `RemoteRun.MayRun(entry, login)`: no login, or uid 0, any run bit; the file's owner, the owner's read and run bits;
    else in the file's group, the group's; else the others'. The first class that matches alone counts, as the kernel's
    check does; read is needed too, since the interpreter reads the script.
  - The page already reads both files (`RemoteSession.NamesAsync`): no command, no new read. The page's state keeps the
    `LoginIds` beside its `UserNames`.
- **Mode arithmetic** (Core, `RemoteRun`; R4):
  - `IsExecutable(mode) = (mode & 0o111) != 0` (whether Remove Executable is offered).
  - `WithRun(mode) = mode | ((mode & 0o444) >> 2)`: `rw-r--r--` becomes `rwxr-xr-x`, `rw-------` becomes `rwx------`.
  - `WithoutRun(mode) = mode & ~0o111`. setuid, setgid and sticky are kept: `SetModeAsync` sets the whole mode.
  - A file no one may read gains nothing, so Make Executable is greyed for it: "No one may read it, so nothing can run it."
  - Many rows: each file gets a fresh `StatAsync(follow: false)` and `SetModeAsync`, one `RunAsync` each on the page's
    session (no new login); those that would not change are skipped. The page lists again, keeping the chosen rows.
  - A refusal goes on to the rest; the status bar says "Made 3 of 4 executable. deploy.sh: Permission denied".
  - After Make Executable and Run, `MayRun` is asked again on a fresh stat. Where this login still may not run it (a
    file it may change but not read), it says so with the mode and types nothing.

**Shared parts, made or extended first**
- Core `Remote/RemoteRun.cs` (new, no Avalonia): `Quote`, `Line`, `CdLine`, `CheckWord`, `CheckArguments`, `MayRun`,
  `IsExecutable`, `WithRun`, `WithoutRun`.
- Core `Remote/UserNames.cs`: `LoginIds` and `Login(user)`.
- Core `Remote/Ssh.Arguments`: `-o ServerAliveInterval=30`.
- Core `Remote/Connection` gains `bool RunsUnasked = false` (last, with a default, so an old `connections.json` reads as
  "asks").
- Core `Files/Languages`: `Language.RunsOnServer` (init), set on the `bash` entry alone. A script on the page is
  `Languages.Of(name)?.RunsOnServer == true`, never an extension read.
- Core `Scripts/Shells`: the exit line's words become one constant, `Shells.FinishedLine`, used by `Shells.Run` and
  `RemoteRun.Line`.
- Terminal `TerminalSession`: `TypeLine`, `Pasted`, `ReadyAsync`. Anything later that sends a command to a terminal (a
  task, a selection run in an open shell) uses them; the waits are named constants there.
- Ui `Dialogs`: `AskAsync(owner, title, value, Func<string, string?>? check = null, bool wholeSelected = false)` (the
  refusal under the box as a `FormRows.Note`, Enter doing nothing while there is one; a later name dialog can use it),
  and `NeverAgain(string? words = null)`.
- Ui `IconKeys.Arguments` and `Icons.axaml` (a path drawn by hand, as the other icons that are not a codicon) for the path bar's button. The header's
  Terminal takes the existing `IconKeys.Terminal`.
- Editor `EditorTab`: the gutter is `Runnable` for a remote file whose language `RunsOnServer`; `RunRequested` is
  unchanged, and the window sends a remote tab's run elsewhere.
- App `Terminals/`:
  - `TerminalHandle.ServerTerminalOf`.
  - `TerminalPanel.OpenServer(server, ssh, arguments, variables, helper, replacing)`: like `OpenConnection`
    (`CloseOnExit` true), put in the ended tab's place where one is given.
  - `TerminalsController`: `ServerTerminal(id)`, `Bring(handle)` (the panel's tab shown, or a tab bar's through new
    `ITerminalsHost.Activate(ITab)`, answered in `Shell/MainWindow.Terminals.cs`), `Type(handle, line)` (the one caller
    of `TypeLine`), and `OpenServer(…, string firstLine)`, which awaits `ReadyAsync` and types it.
  - Test hooks: `Launching` (`Action<string title, LaunchCommand, Dictionary<string,string>>?`: the tab is made and the
    command recorded, nothing started), `Typed` (`Action<TerminalHandle, string>?`: lines recorded, not written), and
    `Alive` (`Func<TerminalHandle, bool>`, default `Session.IsRunning`).
- App `Connections/ConnectionsController`:
  - `Connect` is split into one private `LoginAsync(connection, Action<string ssh, AskPass, IReadOnlyDictionary<…>> start)`:
    reveal, find ssh, askpass and the failure words, unchanged.
  - New `ToServerTerminal(connection, line)`: a running server terminal is brought forward and the line typed; else
    `LoginAsync` and `terminals.OpenServer(…, line)`. `Connect` and it are the only callers of `Ssh.Arguments`.
  - `Current(id)` (the saved connection, fresh), `KeepRunsUnasked(connection)` (through `connectionStore`), test hook
    `FindSsh` (default `Ssh.Find`).
  - `ConnectionDialog` gets the tick box (`FormRows.Row(null, CheckBox)`) and carries `RunsUnasked` through `with`, so
    editing a connection never resets it.

**The feature (App): `ServerScripts/`** (a folder of its own: running is not the page's work, and it joins three
controllers)
- `ServerScriptsController` takes `ServerFilesController`, `ConnectionsController` and `TerminalsController`. It holds:
  - the arguments, `Dictionary<(Guid, string), string>` (the line as typed) keyed by connection and path
    (`StringComparer.Ordinal`: a server's paths keep their case);
  - `Terminal(connection, folder)` → `ToServerTerminal(connection, RemoteRun.CdLine(folder))`;
  - `RunEntry(connection, entry, makeExecutable)`, `RunTab(tab)`, `SetArgumentsAsync(connection, path)`,
    `ClearArguments`, `ArgumentsOf`;
  - the order every run goes through: 1. save, for a tab; 2. a fresh stat and `MayRun`; 3. the question; 4.
    `MakeExecutableAsync` and `MayRun` again, where asked; 5. `ToServerTerminal(connection, RemoteRun.Line(…))`.
  - It follows `ServerFilesController.Moved` to rebase the arguments.
  - Test hooks `RunAnswer` (Run, Make Executable and Run, Cancel; the box) and `ArgumentsAnswer`.
- `IServerScriptsHost` (in `Shell/MainWindow.ServerScripts.cs`): `Owner`, `Say`, `Active`, `ShowArgumentsNotice()`.
- `ServerScriptsWords`: every word (the menu, the header's tip, the nudge, the box, the notice, the dialog, the refusals,
  the connection dialog's box).
- `ServerFiles/` (raised only; E answers):
  - `ServerPage` gains the header's Terminal and the menu items above, and its events `TerminalRequested`,
    `RunRequested(entry, makeExecutable)`, `ArgumentsRequested(entry)`, `ModeRequested(entries, add)`. Whether a row
    runs comes from `Languages` and `RemoteRun.MayRun` with the page's `LoginIds`.
  - `ServerFilesController` passes them on as its own events with the connection (`TerminalRequested(connection,
    folder)`, `RunRequested(connection, entry, make)`, `ArgumentsRequested(connection, entry)`), so `ServerScripts`
    never touches the page.
  - New `ServerFilesController.Modes.cs`: `ChangeModeAsync(state, entries, add)`, `MakeExecutableAsync(connection, path)`,
    `StatForRunAsync(tab)`, `LoginOf(connection)` and `SaveForRunAsync(tab)`, which gives true only when the tab is clean
    and not gone; a file being saved is refused, never waited on blindly.
  - `ServerFilesController.Changes.cs` raises `Moved(connectionId, from, to)` after a rename or move.
- `Shell/`:
  - `MainWindow.Actions.cs`: `RunScript`'s `Can` = a local tab as now, or a remote tab whose language `RunsOnServer`;
    its run is `w.RunTab(tab, selection)`. New `SetScriptArguments` (palette, no key; `Can` = a remote script in front;
    `Why` otherwise), which the path bar's button runs.
  - `MainWindow.ServerScripts.cs`: `RunTab(tab, selection)` is `tab.IsRemote ? scripts.RunTab(tab) :
    terminal.Run(tab, selection)`, used by the action and by `MainWindow.Tabs.cs`'s `RunRequested`.
  - `MainWindow.axaml.cs`: the arguments button (`ActionButtons`, for `SetScriptArguments`) docked right in `PathRow`,
    shown where the action can run; `ShowProblem` gains, after a remote problem and before a language server's notice,
    `scripts.ArgumentsNotice(tab)` → `Notice.Show(text, BannerKind.Notice, (Clear, …))`.

**Threading and failure words**
- Everything runs on the UI thread as `async` (`UnawaitedWork.Observe` for event handlers). Each server step is one
  `RemoteSession.RunAsync` on the page's session; the terminal's `ssh` is its own process (a second login, as Q1 says).
  `ReadyAsync` waits on the session's output and `Exited`, never blocking the window. Typed text goes out on the
  session's own writer thread, so a terminal whose program reads nothing never holds the window.
- Words (each in `ServerScriptsWords`):
  - "deploy.sh was not run: it is not saved." / "… is being saved. Run it again when it is." / "… was deleted from the
    server."
  - "Could not make deploy.sh executable: <server's words>"; nothing runs after.
  - "deploy.sh still cannot be run by user: rwxr-x---."
  - Under the box: "A quote is not closed." / "It ends in a backslash." / "A # here starts a comment: quote it ('#') to
    pass it." / "It holds a line break."
  - "deploy.sh cannot be run: its name holds a line break."
  - "The login to web-1 ended before it was ready; nothing was typed."
  - ssh missing, or a saved password that cannot be read: the Connections terminal's own words, from `LoginAsync`.
  - The session down: the page's own dropped-session words.

**R item → proof** (window tests in a new `tests/Nibbles.Tests/Window/ServerScriptsTests.cs` against `FakeServer`, with
`TerminalsController.Launching`, `Typed` and `Alive` recording and `ConnectionsController.FindSsh` giving a fixed path; the
real runs are `RealServerTests`, in WSL, driving a `TerminalSession` on `/usr/bin/ssh` with `Ssh.Arguments`, an
`SSH_ASKPASS` fixture giving the key's passphrase and the fixture's known hosts)
- R1:
  - `Run_on_a_script_this_login_may_run_opens_the_servers_terminal_and_types_the_line` (the launch is `ssh` with
    `Ssh.Arguments` and no remote command; the typed line equals `RemoteRun.Line`).
  - `Run_follows_this_logins_bits` (owner, group member, other, root, a login passwd lacks) and
    `Links_offer_neither_Run_nor_the_modes`; `Run_is_offered_only_for_a_shell_script_and_greyed_for_several_rows`.
  - Unit `RemoteRunTests`: `Line`, `CdLine`, `Quote` (`'\''`), `MayRun`'s table; `UserNamesTests.Login` (main group,
    other groups, a user not listed, comment and short lines).
  - Real `A_script_runs_in_its_folder_through_its_shebang_and_shows_its_output_and_exit_code` (it prints `pwd`, `$0` and
    each argument on a line, and exits 3).
- R2: `A_script_this_login_may_not_run_offers_Make_Executable_and_Run_which_sets_the_mode_then_runs` (the fake's mode is
  0755 before the line is typed); `A_refused_mode_types_nothing`; `Still_not_runnable_after_the_change_types_nothing`.
- R3: real `Ctrl_C_stops_the_script_and_the_shell_stays` (`\x03` while the script sleeps; `[finished with exit code
  130]`; then `echo still-here` typed and read back). Real `Arguments_are_expanded_by_the_servers_shell` (`$HOME`
  becomes the home folder, `"b c"` one word, `*` the folder's names). Unit `RemoteRunTests.CheckArguments` (each refusal,
  and `'#'`, `a#b`, `;` passed). Unit `TerminalTypingTests` (in `tests/Nibbles.Tests`): `Pasted` brackets only when
  asked, drops control characters, and `TypeLine`'s Enter comes after the closing bracket.
- R4: `Make_Executable_adds_x_where_readable_for_one_and_many_and_the_column_shows_it`, `Remove_Executable_takes_all_three`,
  `A_mix_offers_both_and_each_changes_only_its_own`, `A_refusal_says_the_servers_words_and_the_rest_go_on`; unit
  `RemoteRunTests.WithRun_WithoutRun_keep_the_special_bits`; real `Make_Executable_is_read_back_as_the_mode` (0644 →
  0755, 0600 → 0700, 04640 → 04750).
- R5: `F5_on_a_remote_script_saves_then_runs`, `An_unsaved_or_refused_save_runs_nothing`,
  `F5_on_a_script_that_is_not_executable_asks_once_with_Make_Executable_and_Run`,
  `The_gutters_Run_shows_on_a_remote_script_and_runs_the_whole_file_even_with_a_selection`, `F5_on_the_page_still_refreshes`;
  `MenuRulesTests`: `RunScript` and `RefreshFolder` share F5 and are never both able to run.
- R6: `Every_run_asks_naming_the_server_and_Cancel_types_nothing` (page Run, Make Executable and Run, F5, the gutter);
  `Dont_ask_again_is_kept_with_the_connection_and_read_back_after_a_restart` (a new `ConnectionStore` on the same file);
  `The_connection_dialog_turns_it_back_on_and_editing_keeps_it_otherwise`; unit
  `ConnectionTests.An_old_connection_without_the_field_asks`; shot `server-run-nudge` (light and Passenger dark).
- R7: `The_path_bars_button_sets_arguments_shown_in_the_notice_and_Clear_takes_them_away`,
  `Arguments_are_kept_per_file_and_server_and_reach_every_run` (the typed line holds them, for page Run, F5 and Make
  Executable and Run), `A_refused_line_shows_under_the_box`, `Set_Arguments_on_the_page_is_the_same_as_the_path_bars`,
  `Arguments_follow_a_rename`; `DialogTests`: `AskAsync`'s check and whole selection; shot `server-run-arguments`.
- R8: `Double_click_and_Enter_on_a_script_open_it_and_type_nothing`. Rule test `RemoteRunRulesTests`:
  - `TerminalSession.TypeLine` is called only in `TerminalsController`, and `Ssh.Arguments` only in
    `ConnectionsController`;
  - `RemoteRun.Line` and `ConnectionsController.ToServerTerminal` with a run line only in `ServerScriptsController`;
  - no `sudo` in `RemoteRun.cs` or `ServerScripts/`;
  - `SetModeAsync` only in `SafeSave.cs` and `ServerFilesController.Modes.cs`.
- R9: the tests above; `RealServerTests` in WSL Ubuntu-24.04 (five new, the second-run one below among them); the rule
  tests (`RemoteRunRulesTests`, `KeyRulesTests` for the icon, `MenuRulesTests`, `DesignRulesTests`, `LayeringTests`).
  Shots `server-script-menu` (a `.sh` row: Run, Set Arguments…, Make Executable), `server-page-terminal` (the header
  with Terminal beside New File and New Folder, its tip shown), `server-run-nudge` and `server-run-arguments`, each in
  light and Passenger dark, looked at beside the Explorer's header and menu, the dialogs and the reference. A live run in
  the server's terminal (the typed line, the output, the exit line, a second run in the same tab) is pictured by the main
  session in the running app against WSL's sshd (`app_screenshot`): headless starts no `ssh`.
- R10:
  - `Terminal_with_none_open_logs_in_and_types_cd_to_the_pages_folder`;
  - `Terminal_with_one_open_brings_it_forward_and_types_cd` (in the panel, and moved to the tab bar);
  - `A_later_run_is_typed_into_the_open_terminal_whatever_runs_there` (one launch for two runs);
  - `An_ended_terminal_is_opened_afresh_in_its_place`;
  - `Each_server_has_its_own_terminal_and_a_Connections_terminal_is_never_typed_into`;
  - `Nothing_types_exit_or_ends_it` (after runs and Terminal the handle is not ended and no line holds `exit`);
  - real `A_second_run_is_typed_into_the_same_login`: the script prints `$PPID` (the login's shell); two runs typed into
    one session print the same number, and the session's `ProcessId` is unchanged.

**Risks**
- The server's terminal is a second login beside the page's SFTP (until the Server Explorer's item 3); a server with
  two-factor asks once a terminal, not once a run, now that it stays.
- A login shell of fish or csh: the exit line and a quoted `'` may come out wrong (above). Shown by the terminal, not
  hidden.
- Typed into whatever runs (A5): a line typed while a program reads the terminal goes to it. With bracketed paste on, an
  editor inserts it as text; without, it acts as keys.
- `ReadyAsync`'s quiet is a guess where the shell asks no bracketed paste (bash 5.0 and older, dash): a slow banner may
  make the line show twice. A server that asks something of its own after login (a password change) would take the
  typed line as its answer; that server's login is broken for any terminal, and the answer fails.
- A network drop is seen only after about 90 s (`ServerAliveInterval`); a run in that time is typed into a terminal that
  will end, and the next run opens afresh.
- "Executable for this login" reads passwd and group as the page has them: a login's groups from a directory service, or
  ACLs, are not seen, so a file may show Make Executable and Run where Run would work, or Run where the server refuses
  (its words show in the terminal).
- The gutter's `Runnable` is set when a tab opens, so a remote file renamed to `.sh` shows the gutter's Run once opened
  again; F5 and the menu follow the new name at once.
- `ssh` with typed input under Windows' ConPTY, and the wait for the login there, are checked live on Windows by the
  owner, not headless.

**Plan-ready groups** (no file in two groups)
- **A. Core** (wave 1): `Core/Remote/RemoteRun.cs` (new), `UserNames.cs`, `Ssh.cs`, `Connections.cs`;
  `Core/Files/Languages.cs`; `Core/Scripts/Shells.cs`. Unit `RemoteRunTests` (new), `UserNamesTests`, `ConnectionTests`,
  `LanguagesTests`, `ShellsTests`, and the `Ssh` arguments test that names `ServerAliveInterval`.
- **T. Terminal library** (wave 1): `src/Nibbles.Terminal/TerminalSession.cs` (`Pasted`, `TypeLine`, `ReadyAsync`);
  `tests/Nibbles.Tests/TerminalTypingTests.cs` (new).
- **B. Ui** (wave 1): `Controls/Dialogs.cs`, `Keys/IconKeys.cs`, `Icons.axaml`; `DialogTests`.
- **C. Editor** (wave 1): `src/Nibbles.Editor/EditorTab.cs`; `RemoteTabTests`.
- **D1. Terminals and Connections** (wave 2, after A and T): `Terminals/TerminalsController.cs`, `TerminalPanel.cs`,
  `TerminalHandle.cs`, `ITerminalsHost.cs`, `Shell/MainWindow.Terminals.cs`; `Connections/ConnectionsController.cs`,
  `ConnectionDialog.cs`. Window tests for the dialog's box, `Connect` unchanged (`ConnectionsTests`), and a new
  `ServerTerminalTests.cs` (open, find again across panel and tab bar, ended tab replaced, typed through the hook).
- **D2. Modes and the page** (wave 2, beside D1): `ServerFiles/ServerPage.cs`, `ServerFilesController.cs`,
  `ServerFilesController.Modes.cs` (new), `ServerFilesController.Changes.cs`, `ServerFilesWords.cs`,
  `IServerFilesHost.cs`, `Shell/MainWindow.ServerFiles.cs`. The R4 tests in a new `ServerModesTests.cs`. D2 adds the
  header's Terminal, the Run, Make Executable and Run and Set Arguments… items, and their events, raised only.
- **E. Running** (wave 3, after D1 and D2): `ServerScripts/` (new: controller, host, words);
  `Shell/MainWindow.ServerScripts.cs` (new), `MainWindow.Actions.cs`, `MainWindow.Tabs.cs`, `MainWindow.axaml.cs`;
  `ServerScriptsTests.cs`, `MenuRulesTests.cs`, `RemoteRunRulesTests.cs` (new), `RealServerTests.cs` (the five real tests,
  the askpass fixture script); the shots; `docs/look.md` (the header's Terminal, the path row's button, the script items,
  the nudge), `docs/architecture.md` (the ServerScripts row, `RemoteRun` in Remote, the server's terminal),
  `docs/passenger-decisions.md`.

**For the owner**
- O5 (R10) A terminal opened from Connections (its Connect) for the same server. Recommendation: it stays its own and is
  never typed into; the page's Terminal and runs use the page's terminal only, so a shell the person opened for other
  work is never sent a script's line. The other way: any open terminal of that server counts as its one terminal, and
  the first found is typed into. — answer: "Keep them separate" (owner, 2026-12-18, A6)

**The first version's points, answered** (kept for the record)
- O1 (R3) When the script ends. — answer: a Terminal button on the page, and runs typed into that terminal (A4, R10).
- O2 (R7) Arguments. — answer: the server's shell expands them (A4).
- O3 (R2, R4) What "executable" means. — answer: runnable by this login (A4), from the server's `/etc/passwd` and
  `/etc/group`, which the page already reads.
- O4 (R1, R4) Links on the page. — answer: neither Run nor Make or Remove Executable (A4).

## Plan

The Design's plan-ready groups, as written there, one worker a group, each in its own worktree on a `wip/ss-<group>`
branch made from `feature/server-scripts`, merged by the main session after each wave:

- Wave 1, side by side: **A** Core (`wip/ss-a`), **T** the terminal library (`wip/ss-t`), **B** Ui (`wip/ss-b`),
  **C** Editor (`wip/ss-c`).
- Wave 2, after wave 1 is merged, side by side: **D1** Terminals and Connections (`wip/ss-d1`), **D2** modes and the
  page (`wip/ss-d2`).
- Wave 3, after wave 2 is merged: **E** running, the rule and real-server tests, the pictures and the docs (`wip/ss-e`).

Each worker runs its own tests and the whole suite (`dotnet test Nibbles.slnx -c Release`) before its last commit, never
re-runs a test that crashes the test host in a loop (`docs/lessons.md`), and ticks only the R items its group proves.
Then the reviewer, the fixes, the owner's check by hand and the audit.

## Review

Reviewed 2026-12-18, `0154b8e..bf4f55a` on `feature/server-scripts`.

**Verdict: pass with findings.** Every ask is covered by an R item; R1–R8 and R10 hold on their evidence (each named test
was opened and asserts what its item says); R9 stays open (the live run's picture, and see F2). No `sudo` anywhere in
`src`; nothing runs on a double-click; a Connections terminal is never typed into; nothing types `exit`.

**Gates** (Release, a separate worktree at `bf4f55a`, `--blame-hang --blame-hang-timeout 4m`): build 0 warnings, 0 errors;
`Nibbles.UnitTests` 649 passed; `Nibbles.Tests` 789 passed, 35 skipped (the `RealServerTests`, which need WSL, and the
README pictures), 0 failed. `RealServerTests` were not re-run here: the ledger's 33/33 at `4efb462` is taken as it stands
(only the ledger changed after it).

**Asks against items**: A1 → R1, R4, R8, R9; A2 → R1, R2, R5, R6, R7; A3 → R1, R2, R6 (context-menu items, the nudge every
time, off per server and back on in Edit Connection); A4 → R3, R10 (Terminal in the header, kept logged in, `cd` from
the page's folder), O2 (shell expands), O3 (`MayRun` from passwd/group), O4 (links greyed, nothing run or chmod'd); A5 →
R10 (typed whatever runs); A6 → R10 (`ServerTerminalOf` set only by `TerminalPanel.OpenServer`). None missing.

**Findings**, most serious first:

- F1 (medium) `src/Nibbles.Core/Remote/RemoteRun.cs:69-125`, `CheckArguments` lets through arguments that leave the
  interactive shell at its `>` prompt waiting for more, which the Design's own refusal list exists to stop (and the exit
  line is then never printed): an unclosed backtick (`` `date ``), a here-document (`a <<EOF`), `$'a\'` (ANSI-C quoting,
  where `\'` does not close), and an unclosed `$(` inside double quotes (`"$("`). Checked with `bash -n -c` on the line
  `RemoteRun.Line` builds: each gives "unexpected EOF" or waits for `EOF`. `RemoteRunTests` has no case for any of these.
  The person can get out with Ctrl+C, so it is not dangerous, but it is a found fault with no test.
- F2 (low) `tests/Nibbles.Tests/Window/ServerScriptsTests.cs:719-725, 749-756`: `server-run-nudge-dark.png` and
  `server-run-arguments-refused-dark.png` are drawn in the **light** theme. The dialog's `RequestedThemeVariant` is set
  after it is shown (the nudge), or not at all (the refused line). `LookTests` sets it before `Show` and gets a dark
  dialog. So the nudge and the arguments dialog have not been looked at in Passenger dark, though R9 and `docs/look.md`
  say they have.
- F3 (low) `src/Nibbles.App/Shell/MainWindow.Actions.cs:118`: on a remote script, the menu, palette and editor menu still say
  "Run Script or Selection", though a selection is ignored there. R5 says Run Selection is not offered. The Design chose
  to keep the name; the words still promise what does not happen. The owner should decide.
- F4 (low) `src/Nibbles.App/ServerFiles/ServerFilesController.Changes.cs:369-372`: arguments that follow a **move** (drag or
  cut and paste) are not tested; `Arguments_follow_a_rename` covers rename only. `Moved` is also raised for a folder that
  moved only in part (`report.Moved > 0`), which rebases the arguments of files that stayed behind.
- F5 (low) `src/Nibbles.App/ServerScripts/ServerScriptsController.cs:69-70, 101`: a run from a page row decides Run or Make
  Executable and Run from the listing's entry, not a fresh stat as the Design's order says (step 2). If the mode has
  changed since the listing, the result is only a "Permission denied" in the terminal, or an unneeded chmod.
- F6 (low) Stale words: `docs/passenger-decisions.md:300-301` gives the old line without the `(trap : INT; …)` subshell;
  `src/Nibbles.App/Shell/MainWindow.ServerFiles.cs:83` still says a remote editor has "no running"; the Design named
  codicon `symbol-parameter`, while `Icon.Arguments` in `src/Nibbles.Ui/Icons.axaml` is a path drawn here.
- F7 (nit):
  - `src/Nibbles.Ui/Keys/IconKeys.cs:9` lost a space (`ArrowDown ="Icon.ArrowDown"`).
  - `Run` and `MakeExecutableAndRun` are defined in both `ServerFilesWords` and `ServerScriptsWords`.
  - The Connections feature now takes `ServerScriptsWords` (`ConnectionDialog.cs:5,25`, `ConnectionsController.cs:6,184`).
    This is a dependency between features, where the words could belong to Connections.
  - `TerminalsController.OpenServer` skips the login wait when the test hook `Launching` is set, so test state changes a
    production path.
  - The `server-page-terminal-*` pictures show the tip at the window's top-left (headless placement), not under the
    button.

Files outside a group's list: `MainWindow.axaml` (the `ArgumentsButton`, E's) and `ServerChangesTests.cs` (the menu's
expected items gained Make Executable). Both are justified.

**Not checked:**
- `RealServerTests` were not re-run in WSL.
- Nothing live on Windows: `ssh` under ConPTY, `ReadyAsync`'s guess with a slow banner, a second run into a busy
  terminal.
- Fish or csh login shells.
- The tab-bar terminal's bring-forward was checked only by its test, not seen.

**Fixes** (branch `wip/ss-fix`):

- F1 — `be0216b`: `RemoteRun.CheckArguments` follows what nests (`$'..'`, `$(` and backticks inside double quotes) and refuses
  an open backtick (`BacktickWhy`) and a here-document (`HereDocumentWhy`). Tests: `RemoteRunTests.CheckArguments_refuses_only_what_leaves_the_terminal_stuck_or_loses_the_exit_line`
  (each refusal; `"$(date)"`, `` `date` ``, `$'a\'b'`, `<<<` and quoted `<<` pass).
- F2 — `36b9ccb`: the nudge and refused-arguments pictures set the theme before the dialog shows; looked at, both are
  Passenger dark. Tests: `ServerScriptsTests.The_nudge_in_light_and_Passenger_dark`, `...The_arguments_notice_and_the_path_bars_button_in_light_and_Passenger_dark`.
- F3 (A7), `4d05e67`, `7a6edd7`: the command is named "Run Script" while a file on a server is in front, in the menu,
  the palette and the editor's menu (`AppAction.Named`, a name that follows what is in front).
  `ServerScriptsTests.Run_Script_is_named_for_the_whole_file_while_a_remote_script_is_in_front`.
- F4 — `8862d7b`: `Moved` carries a question for each path under what moved (did it go?), so a folder moved in part moves only
  the arguments of the files that went. Tests: `ServerScriptsTests.Arguments_follow_a_script_dragged_onto_a_folder`,
  `...Arguments_follow_a_script_cut_and_pasted`, `...A_folder_moved_only_in_part_takes_only_the_arguments_of_the_files_that_went`.
- F5 — `424b983`: a run from a row reads the mode with a fresh stat on the page's session; the row's own flag no longer
  decides. Test: `ServerScriptsTests.A_run_from_a_row_goes_by_the_mode_the_server_has_now_not_the_listings`.
- F6 — `62d04a7`: `docs/passenger-decisions.md`, the `MainWindow.ServerFiles.cs` comment and the Design's icon line. Words only.
- F7 — `62d04a7`: `IconKeys` space; `Run` and `MakeExecutableAndRun` are `ServerFilesWords`' alone; Connections has its own
  `ConnectionsWords` (`AskBeforeRunning`, `LoginEnded`); `TerminalsController.OpenServer` always waits through `LoginReady`, which
  tests replace (as they replace the start); the terminal pictures put the pointer on the button first (the tip is placed at the
  pointer, so it was not a headless artefact but a missing pointer), and the tip is now under the button. Covered by the
  existing tests of those parts (`ServerTerminalTests`, `ServerScriptsTests`, `KeyRulesTests`).

## Audit

**Commits** (`feature/server-scripts`, from `feature/server-explorer-changes` at `8b597c1`, which is not yet merged into
`main`):
- The ledger, the asks A1 to A6, the answers and the two designs: `48529b5` to `0154b8e`.
- Wave 1, merged in `479ea75` (A, Core: `6f6b467`), `b1db2d8` (T, the terminal library: `1c950db`), `321deb6` (C, the
  editor: `df879c5`) and `f9f2e06` (B, Ui: `6d0bb4b`).
- Wave 2, merged in `d3f818a` (D2, modes and the page: `13f2a00`) and `fbf5f80` (D1, terminals and connections: `f242f8a`).
- Wave 3, merged in `b5ba296` (E, running: `15eaa1a`).
- The main session: `51a774e` (the run line's subshell outlives Ctrl+C, found by E in WSL), `e9ab9c7`, `a5a6543`,
  `4efb462` (the real-server tests for a second run and a prompt), `bf4f55a` (R3).
- The review `45a0be5`; its fixes `be0216b` to `d977840`, merged in `e92d7c4`; F3 (A7) in `4d05e67` and `7a6edd7`.

**Checked**
- `dotnet test Nibbles.slnx -c Release --blame-hang`, Windows: on the fixes' tip, 668 unit tests and 793 window and rule
  tests passed, 35 skipped (the real-server tests and the README pictures); on the final commit `f81fd9f`, 668 unit tests
  and 794 window and rule tests passed, 35 skipped, none failed, no hang and no crash of the test host.
- `RealServerTests` against OpenSSH's `sshd` in WSL Ubuntu-24.04: 33/33 at `4efb462` (a run with its output and exit code,
  a prompt answered, Ctrl+C printing exit code 130 with the shell staying in the script's folder, arguments expanded by
  the server's shell, Make Executable read back as the mode, a second run typed into the same login); the 27 real-server
  tests again on the review's fixes.
- Pictures looked at: the script menu (light, dark), the nudge and the refused arguments (Passenger dark after F2), the
  arguments notice with the path bar's button, the header's Terminal with its tip under the button.
- Checked by the owner by hand against their own server (2026-12-18): "it went well".

**Not checked**
- A server whose login shell is fish or csh: the line is sh's syntax (the Design's risk, shown by the terminal).
- `ReadyAsync`'s quiet as a guess where the shell asks no bracketed paste (bash 5.0 and older, dash) with a slow banner.
- macOS, and a Linux desktop's own `ssh` beyond WSL's tests.
- A two-factor login (it asks once a terminal, not once a run).

**Left, for later**
- An ended server terminal that was moved to the tab bar is reopened in the panel, the ended tab left beside it.
- The page's `RunRequested` event still carries a flag its handler no longer reads (F5's fix reads the mode fresh).
- Runs and the page share one login once the Server Explorer's item 3 lands; until then a run's terminal is a second login.
