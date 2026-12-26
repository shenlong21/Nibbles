# Arguments for local scripts

status: done
branch: feature/script-arguments

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-26) "in one of the features, i made i feature for passing arguments to script in remote scripts, how much effort
  will be required to do the same for the local scripts"
- A2 (2026-12-26) "Write the ledger. Uses the defaults above; no code until you approve it". The defaults, as put to the owner:
  arguments last while the window is open, as the remote ones do; they apply only when the whole file runs, not a selection; the
  parts local and remote share move out of `ServerScripts`, one code for both; PowerShell keeps `-File`, the line split into words.
- A3 (2026-12-26) "Approve both. Starts the design with one switch for both and the exit code fix as R12"
- A4 (2026-12-26) On the design's D2 and D3: "Yes, build with both. Arguments come back with the switch, Ctrl+C fix becomes R13,
  then I plan and build"

## Requirement

Approved by the owner: 2026-12-26 ("Approve both", A3; R10's last sentence and R13, A4)

What is there now: a server's script has its arguments ([Server scripts](2026-12-18-server-scripts.md), R7). A local script
(`.ps1`, `.sh`, `.bash`) runs with none, through `TerminalsController.Run`, `TerminalPanel.Run` and `Shells.Run`, each run in a new
shell started in the open folder.

- [x] R1 — evidence: ScriptArgumentsTests.The_button_and_the_palette_set_a_local_scripts_arguments, A_file_that_is_not_run_has_neither (A1) The path bar's Set Arguments button and the palette's Set Script Arguments work for a local script in front, with
  the same one-line dialog: it opens with the arguments set now, all selected, and an empty line clears them. A file that is
  not run has neither.
- [x] R2 — evidence: ScriptArgumentsTests.The_notice_says_them_and_Clear_takes_them_away (A1) While arguments are set, the notice over the editor says "Runs with arguments: …" with Clear, as for a server's script.
- [x] R3 — evidence: ScriptArgumentsTests.Every_run_of_the_whole_file_passes_them, A_selection_runs_without_them; LocalRunTests.The_window_passes_arguments_to_the_whole_file_alone (A1, A2) Every run of the whole file passes them: F5, Run Script in the menus and the palette, the gutter's Run. A
  selection runs without them.
- [x] R4 — evidence: ScriptArgumentsTests.They_outlive_the_tab_and_not_the_window; ArgumentStoreTests (A2) They are kept for each file while the window is open, closing and reopening its tab included, and are gone after a
  restart. Two files never share them.
- [x] R5 — evidence: ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete; ArgumentStoreTests (A1) A file, or a folder above it, renamed or moved in the Explorer keeps its arguments; one deleted there loses them.
- [x] R6 — evidence: PowerShellArgumentsTests; ShellsTests.PowerShell_gets_each_word, Windows_PowerShell_gets_each_word; LocalRunTests.A_PowerShell_run_in_a_terminal_gets_each_word; ScriptArgumentsTests.A_refused_line_shows_under_the_box (A1, A2) PowerShell: the line is split into words, quotes keeping a word whole and an empty one (`""`) kept, and each is
  passed after `-File`. `-Name "John Smith" -Force` works. Nothing is evaluated: `$env:USERNAME` arrives as those letters, and
  `a,b` as one text, not a list. An unclosed quote is refused under the box.
- [x] R7 — evidence: ShellsTests.Bash_reads_the_line, Bash_expands_the_line_and_redirects_as_typed, Refused_arguments_are_not_run, Each_shell_has_its_own_rules (Git Bash and Linux) (A1) Bash: the line is read by the shell, as on a server: `$HOME` and `*` expand, `"b c"` is one word. What a server's
  line is refused for (an unclosed quote, a `#`, …) is refused here with the same words.
- [x] R8 — evidence: ShellsTests.AScriptWithAnAwkwardPathRuns; ScriptRulesTests.A_local_script_is_run_only_by_the_terminal_panel (A1) The script's own path is still never read as code, whatever characters it or the arguments hold.
- [x] R9 — evidence: ServerScriptsTests, ServerModesTests, MenuRulesTests, RemoteRunRulesTests; ScriptRulesTests.Arguments_are_kept_only_by_their_controller; the Review (A2) Local and remote use one code for keeping, asking, showing and clearing arguments. A server's script behaves as it
  did, and its tests pass with what they check unchanged.
- [x] R10 — evidence: ScriptArgumentsTests.With_the_switch_off_nothing_of_it_is_there, Turning_it_off_and_on_holds_at_once (each local and server), A_rename_while_the_switch_is_off_is_still_followed; FeatureRulesTests (A1, A3, A4) One switch in Settings, Script arguments, on by default, for local scripts and a server's. Off, at once: no
  button, command, menu item or notice, and scripts run without arguments. Turned on again in the same window, the arguments set
  before come back, with their notice. (Q1, D2)
- [x] R11 — evidence: ShellsTests, LocalRunTests, ScriptArgumentsTests; pictures script-arguments-light, script-arguments-dark, script-arguments-refused-dark, looked at by the main session and the reviewer (A1) Unit tests run the real shells with arguments (PowerShell, bash); window tests cover R1 to R5 and R10, off as well as
  on; pictures of the button and the notice in light and Passenger dark are looked at.
- [x] R12 — evidence: ShellsTests.A_bash_run_ends_with_its_scripts_code (Git Bash and Linux) (A3) A local bash run ends with the exit code its script returned, with or without arguments; a test runs a script that
  exits with 3 and reads 3.
- [x] R13 — evidence: LocalRunTests.Ctrl_C_in_a_local_bash_run_leaves_the_shell (a real terminal, Git Bash and Linux; it fails with the trap taken out) (A4) Ctrl+C in a local bash run stops the script alone: "[finished with exit code 130]" is shown and the shell's prompt
  comes. Tried in a real terminal, on Linux and in Git Bash.

Not in it: arguments kept after a restart, several saved sets for one script, environment variables, choosing the folder a
script runs in.

## Questions

- Q1 Does the switch cover a server's scripts too? — recommendation: yes. It is one feature with one code, and a switch for only half
  of it would be hard to explain. It is on by default, so nothing changes until it is turned off. — answer: as recommended (owner, 2026-12-26)
- Q2 A fault found while reading: a local bash run always ends with "[finished with exit code 0]", whatever the script returned,
  because `Shells.Run` prints an empty line before it reads the code. Fix it here? — recommendation: yes, as R12 with a test. R7
  changes that same line, and a wrong argument is just when the code matters. — answer: as recommended, R12 (owner, 2026-12-26)

## Design

### To know first

Nothing asked is missing from the Requirement. These are its edges. D2 and D3 were the owner's: both as recommended (A4), so D3 is R13.

- **D1. Settled by trying it (2026-12-26, PowerShell 7 and Windows PowerShell); nothing for the owner.** A value that begins with a
  dash works: `-Offset -5` and `-Name -foo` arrive. Only a value that is itself a parameter's name of that script is taken for the
  parameter. `-Force:$false` and `:$true` are a real false and true in PowerShell 7, and fail in Windows PowerShell with its own
  message; `-Force`, or leaving it out, works in both. That is PowerShell's own, held in a test and said in
  `passenger-decisions.md`.
- **D2. Arguments set before the switch goes off (R10 does not say).** Recommended: they come back when it is turned on again in
  the same window, with the notice, as a feature's part "comes back as it was". The other choice is to forget them.
- **D3. Ctrl+C in a local bash run.** Tried on Linux in a real terminal: today Ctrl+C ends the script and the shell with it, with no
  finished line and no prompt, and so would the line below. With `trap : INT;` first in its subshell, as a server's line has,
  "[finished with exit code 130]" and the prompt come. Not tried in Git Bash. It is outside R12 as written. Recommended: add the
  trap, as a new R item if the owner agrees.
- **A warning about the file still comes before the arguments' notice**, as for a server's script (R2): changed on disk, a very
  large file. A language server's offer to install comes after it.
- **R9's tests change in names only:** the arguments' test hook and words move to the shared feature. One text does change, the
  palette's reason, "no script on a server is in front", now untrue: it becomes "no script is in front".

### How it works

The person sees what a server's script has: the path bar's button, the palette's command, the one-line box, the notice with Clear.

**Core, `Scripts/`** (no Avalonia):
- `ScriptKey`: which script. `Local(path)` (made full, compared by `Paths.Comparer`) or `OnServer(connection id, path)` (compared
  exactly). Equality is the key's own, so one dictionary holds both and neither can be taken for the other.
- `ArgumentStore`: `Of`, `Set` (trimmed; empty clears), `Clear`, `Moved(from, to)` and `Removed(path)` for local paths through
  `Paths.Moved` and `Paths.Within`, `KeysOf(connection)` and `Move(key, key)` for a server's page, and `Changed`. A local move
  first takes out what moves, then drops anything left under the new name, so a file never inherits the arguments of one
  renamed or moved in Nibbles (R4); a rename of case alone keeps them. A file deleted or renamed outside Nibbles leaves its arguments
  under its path, and a new file of that name runs with them, the notice saying so.
- `PowerShellArguments`: `Check` (why not, or null) and `Split`.
- `Shells.CheckArguments(shell, line)`: the one place that picks the rules. PowerShell's are the splitter's; bash's stay in
  `RemoteRun.CheckArguments`, where its tests need no edit.
- `Shells.Run(shell, script, arguments = null)`; `LaunchCommand` gains optional `Variables`. Refused arguments throw, as in `RemoteRun.Line`.

**App, new folder `ScriptArguments/`**, feature `AppFeatures.ScriptArguments`:
- `ScriptArgumentsController` owns the store, the question (`Dialogs.AskAsync`, `wholeSelected`), the notice's words and Clear, and
  the tests' `ArgumentsAnswer`. It works on a `ScriptTarget` (key, name, shell). `Of(...)` answers null while the feature is off:
  the one gate for both kinds of run and the notice.
- `IScriptArgumentsHost` (`Shell/MainWindow.ScriptArguments.cs`): the owner window, showing the notice and button again, and
  `ServerTarget(tab)`, which the window answers from `ServerScriptsController.TargetOf`. A local target the controller works out
  itself (`Shells.ForScript`). So it knows nothing of servers' controllers.
- `ScriptArgumentsWords`: the words now in `ServerScriptsWords` (title, notice, Clear, action, reason) and "Set Arguments…", which
  `ServerFilesWords.SetArguments` then takes from it.

**Who takes what.** `ServerScriptsController` takes `ScriptArgumentsController` (a controller may take another's) and loses its own
dictionary, dialog and notice. It keeps the page's request, `went` on a move, and the only call of `RemoteRun.Line`.
`TerminalsController` takes no feature: `Run(tab, selection, arguments)` is handed the line by the window's `RunTab`, ignores it for
a selection, and checks it again before running (a `.sh` renamed to `.ps1` changes its rules), saying why in the status bar.
`SetScriptArguments` stays one `AppAction`, now run by the shared controller and naming the feature. F5, the menus, the palette
and the gutter already all go through `RunTab` (R3). `IExplorerHost.Moved` and `Removed` call the store too (R5).

**Shared part extended:** `ActionButtons.Give` shows a feature's button whenever the feature is on, which would put this one over a
text file. It gains `whileItCan`, following `Can()` instead. Everything else seen is used as it is (`Banner`, `Dialogs`, `IconKeys.Arguments`).

### The switch (R10)

`Settings.ScriptArguments`, on by default, a `ToggleSetting` on the Terminal page. Off, at once and with no restart: the command is
in no palette and its button is gone (`AppAction.Feature`), the server page's menu is built without Set Arguments…, the window
hears `Changed` and takes the notice away (letting go as it closes), and both kinds of run get no arguments. A rename or delete is
still followed in the store, so that nothing comes back on the wrong file (D2).

### PowerShell's line (R6)

- White space outside quotes parts words. A quote may open anywhere in a word and the word goes on after it: `-Path:"a b"\c` is one.
- `'…'`: all as written, `''` is a `'`. `"…"`: `""` is a `"`. `""` or `''` alone is an empty word.
- A backtick, outside single quotes, before a quote, a backtick, `$` or white space gives that character; before anything else
  it is a letter, so `` `n `` stays two letters.
- All else is letters: `$ , ; | & > ( ) { } @ # %` and curly quotes.
- Refused, in `RemoteRun`'s words: an unclosed quote, a line break, a control character other than a tab.
- Words after `-File <path>` are the script's, so `-NoExit` or `-Command` there are not PowerShell's own options. One word does not
  arrive, found while building: PowerShell itself drops `--%`, quoted or not, and passes the words after it. Windows'
  quoting is `WindowsCommandLine.Of`'s, already there: a word with a space, a `"` or a last backslash arrives whole.

### Bash's line (R7, R8, R12, R13)

The text of `-c` is constant; the arguments travel in a variable, as `ShellMarks` sends its marks:

    export -n NIBBLES_ARGUMENTS NIBBLES_SCRIPT; set -- "$NIBBLES_SCRIPT"; (trap : INT; eval 'bash "$1" '"$NIBBLES_ARGUMENTS"); code=$?; echo; echo "[finished with exit code $code]"; exec bash -i

- **The path travels in a variable too,** found while building: Git Bash lost the `'` of a script's path that has one and no space
  (`C:\it's\a.sh`), as it reads its command line by rules of its own, so such a script did not run at all before.

- **Why not in the text**, as tried below: a line ending in `;`, `&` or `|` would then break the whole text, so the script would not
  run and the terminal would end; and Git Bash reads its Windows command line by rules of its own, which may change
  backslashes and quotes. `eval` reads the line as the shell would. Tried in Git Bash and on Linux (2026-12-26), with lines
  ending in `;`, `&` and `|`, `; exit 4`, `> file` and a quote in the script's name: the right code and the prompt came each time.
- **The subshell** does what the server's does: `; exit`, `; cd /tmp` or a syntax error in the line ends only itself, and the finished
  line and the prompt still come. So `CheckArguments`' refusals mean the same here.
- `;`, `&`, `|`, `>` and matched `( )` act as on a server: `a > out.txt` sends the script's output there and not the finished line;
  after `a; b` or `a | b` the code is the last command's.
- The path is still `$1`, never text (R8). `code` is read before the empty line is printed (R12).
- The variable is always given, empty for none (which takes an inherited one away), and `export -n` keeps it from the script and
  from the shell left open.
- Three differences from a server: `*` is read in the open folder, where a local run starts; `!` is a plain letter; and an unquoted
  or double-quoted `$1` or `$@` gives the script's own path (harmless).

### Untitled files and Save As

An untitled file is kept as `.txt` and is never run, so it has no button and no arguments. Saved as `x.ps1` it opens as that file,
with none, or with those already set for that path if it replaces a script. "Save as" in the status bar changes only the encoding.

### R item → proof

Window tests are in the new `Window/ScriptArgumentsTests`, unit tests in `Nibbles.UnitTests`.

| Item | Shown by |
|---|---|
| R1 | `The_button_and_the_palette_set_a_local_scripts_arguments` (opens with them all selected, empty clears); `A_file_that_is_not_run_has_neither` (text, untitled) |
| R2 | `The_notice_says_them_and_Clear_takes_them_away` |
| R3 | `Every_run_of_the_whole_file_passes_them` (F5, menu, palette, gutter, through `Launching`); `A_selection_runs_without_them` |
| R4 | `They_outlive_the_tab_and_not_the_window`; `ArgumentStoreTests` (case by system, server and local apart, a vanished file's not inherited) |
| R5 | `They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete`; `ArgumentStoreTests` |
| R6 | `PowerShellArgumentsTests` (a table of the rules); `ShellsTests.PowerShell_gets_each_word` with the real shell, and Windows PowerShell where it is; `A_refused_line_shows_under_the_box` |
| R7 | `ShellsTests.Bash_reads_the_line` (`$HOME`, `*`, `"b c"`, backslashes; lines ending in `;`, `&`, `\|`; `; exit 4`; `> file`), the finished line in each; `RemoteRunTests` unedited |
| R8 | `ShellsTests.AScriptWithAnAwkwardPathRuns`, now with awkward arguments too; a rule test that only `TerminalPanel` calls `Shells.Run` |
| R9 | `ServerScriptsTests`, `ServerModesTests`, `MenuRulesTests`, `RemoteRunRulesTests`; a rule test that only `ScriptArgumentsController` makes an `ArgumentStore` |
| R10 | `FeatureRulesTests`; `With_the_switch_off_nothing_of_it_is_there` and `Turning_it_off_and_on_holds_at_once`, each for a local and a server's script, with a text file in front as it is turned on |
| R11 | the above; pictures `script-arguments-light` and `-dark`, and `script-arguments-refused-dark`, looked at |
| R12 | `ShellsTests.A_bash_run_ends_with_its_scripts_code` (3, with and without arguments). `A_bash_run_ends_with_the_finished_line` reads the old text and changes with it |
| R13 | `Ctrl_C_in_a_local_bash_run_leaves_the_shell` in `Nibbles.Tests`: a real `TerminalSession` given Ctrl+C, on Windows (Git Bash) and Linux |

### Groups for the Plan

1. **Core and the terminal:** `Core/Scripts/*`, `App/Terminals/*`, `Shell/MainWindow.Terminals.cs` (the host
   gains `Say`), the unit tests.
2. **The switch and the button:** `AppFeatures`, `Settings`, `Declared`, `SettingsWords`, `ActionButtons`, `SettingsWindowTests` (its list
   of the Terminal page's rows grows by one), `docs/feature-list.md`.
3. **The feature, after 1 and 2:** `App/ScriptArguments/*`, `App/ServerScripts/*`, `ServerPage`, `ServerFilesWords`, the other
   `Shell/MainWindow.*` files, the window and rule tests, `docs/architecture.md`, `docs/look.md`, and `docs/passenger-decisions.md`: Passenger keeps a
   script's arguments as one command line in a saved run (its `RunsFile.cs`; how it splits them was not found), Nibbles keeps
   them for each file while the window is open, by the owner's word (A2).

1 and 2 share no file and can be built side by side.

### What was tried or read before the design

- `-File` was tried in PowerShell 7 and Windows PowerShell: a quoted word, a switch and an empty word arrive as they should;
  `$env:USERNAME` and `a,b` arrive as text (R6).
- `-Command` would evaluate them, but the path and the line would then be code to quote, against R8.
- Bash was tried with the line placed after `bash "$1"` in the text of `-c`: words, quotes and `*` are read as they should be,
  and the path stays an argument of its own.
- `RemoteRun.CheckArguments` already holds the refusals of R7. R6 needs a splitter of its own.
- A new folder in `Nibbles.App` must have a feature of its name (`FeatureRulesTests`).
- `IExplorerHost.Moved` and `Removed` already tell the bookmarks and recent files what R5 needs. Paths are compared through `Paths`.

## Plan

Groups 1 and 2 side by side, each in its own worktree, merged into the feature's branch; then group 3 on the merged branch.

**Group 1, Core and the terminal** (R6, R7, R8, R12, R13, and the store of R4 and R5). Files: `src/Nibbles.Core/Scripts/*`,
`src/Nibbles.App/Terminals/*`, `src/Nibbles.App/Shell/MainWindow.Terminals.cs`, `tests/Nibbles.UnitTests/{ShellsTests,ArgumentStoreTests,PowerShellArgumentsTests}.cs`,
a new `tests/Nibbles.Tests/LocalRunTests.cs`.
1. `ScriptKey`, `ArgumentStore`, `PowerShellArguments`, `Shells.CheckArguments`, each with its tests.
2. `Shells.Run` with arguments, the bash line, `LaunchCommand.Variables`, taken by `TerminalPanel.Start`.
3. `TerminalsController.Run(tab, selection, arguments = null)`: none for a selection; a refused line is said and nothing runs.
4. Ctrl+C in a real terminal (R13).

**Group 2, the switch and the button** (R10's part). Files: `src/Nibbles.Core/Features/*`, `src/Nibbles.Core/Preferences/*`, `ActionButtons`,
`tests/Nibbles.Tests/Window/SettingsWindowTests.cs`, a test of `whileItCan`, `docs/feature-list.md`.
1. `AppFeatures.ScriptArguments`, its setting, words and row on the Terminal page.
2. `ActionButtons.Give(..., whileItCan)`, with its test.

**Group 3, the feature** (R1 to R5, R9, R10, R11). Files: `src/Nibbles.App/{ScriptArguments,ServerScripts}/*`, `ServerPage`, `ServerFilesWords`, the
other `src/Nibbles.App/Shell/MainWindow.*`, `tests/Nibbles.Tests` but group 1's and 2's, `docs/architecture.md`, `docs/look.md`, `docs/passenger-decisions.md`,
`CHANGELOG.md`.
1. `ScriptArgumentsController`, its host and words; `ServerScriptsController` moved onto it, its tests passing.
2. The window: `RunTab`, the button, the notice, the switch, Explorer's moves and deletes.
3. The window tests, the rule tests, the pictures, the docs.

## Review

2026-12-26, `61e5ffc..87e7c9b`. **Verdict: pass with findings.** All are small and none blocks; 1 and 2 are best settled before the merge.

**Asks and items.** Every ask (A1 to A4, with the defaults in A2) has an R item. The tests named for R1 to R8, R10, R12 and R13 exist and
assert what the items say; none is unticked.
- **R9 holds.** `ServerScriptsTests` has 112 lines with an assertion before and after. The changes are the hook, the words' home and
  helpers that ask the shared controller; no check was dropped or loosened. The one changed text is the palette's reason, as the design
  says. `RemoteRunTests`, `ServerModesTests` and `RemoteRunRulesTests` are unedited. `ScriptRulesTests` holds that there is one store.
- **R11 holds.** The real shells are run with arguments, the window tests cover R1 to R5 and R10 on and off, and the three
  pictures were looked at: the button at the right of the path bar, the notice with Clear, the refusal under the box.

**Findings**, most serious first:
1. `src/Nibbles.App/Shell/MainWindow.axaml.cs:361`: the arguments' notice hides a file's own notice that has no button. A script with a
   very long line, shown in pieces, says it "cannot be edited" (`EditorTab.Notice`); with arguments set that is gone. The design says a
   very large file's warning comes first. Only the notice with an action does. No test covers it. It was so for a server's script; local ones now have it too.
2. `tests/FLAKES.md`: the failure of `BookmarkTests.Kept_per_folder_and_back_on_carried_lines` is not written there, which
   `docs/engineering-rules.md` asks. For the entry, see "The Bookmark failure" below.
3. `tests/Nibbles.Tests/LocalRunTests.cs:42` and `:62`: with no PowerShell or no bash the test returns and counts as passed, though it
   checked nothing. It should be skipped with a reason, as `PowerShellFactAttribute` does in the unit tests.
4. `docs/passenger-decisions.md:331` (and D1) says `-Force:$true` is held in a test. Only `$false` is (`ShellsTests.cs:74`, `:83`). What it
   says is true: tried here in both PowerShells.
5. "Two differences from a server" (Bash's line, above) leaves out a third: an unquoted `$1` or `$@` in a local line gives the script's own
   path, since the line is read where `$1` holds it. Tried in Git Bash. Harmless, but the text is not complete.
6. The design's "a file never inherits a vanished one's arguments" is true only of renames and moves in Nibbles. A script deleted, or
   renamed, outside it leaves its arguments under the old path, and a new file of that name runs with them. The notice shows
   them, and R4 and R5 promise no more. The same goes for a script deleted on a server's page, as before this change.

**The Bookmark failure: not from this change, by reading.** The session is saved in `OnClosing`, before `Closed`, and the controller's `Closed`
handler only lets go of the feature. The store's `Changed` is raised only when arguments change, and that test sets none. Each test
process has its own `NIBBLES_HOME`, so another run did not write the file. `RememberSession` swallows an `IOException`, so a
write refused under load past `AtomicFile`'s retries would give exactly this message. That is likely, not proven.

**Looked at and sound.** The bash line, started as a Windows program starts it: paths with `$(…)`, backticks, `;`, `'`, `&`, `%PATH%` and
letters outside ASCII ran as paths; `/usr/x` and `C:\y` arrived unchanged; neither variable reached the script. `Shells.Run` throws for refused
arguments and nothing catches that (`Try` takes only disk errors), but its one caller is reached only after
`TerminalsController.Run` has checked the same line. The CHANGELOG says what is true. No private names, paths or emails in the diff.

**Gates.** Release build: 0 warnings, 0 errors. Filtered tests here: 108 unit (Shells, ArgumentStore, PowerShellArguments, RemoteRun) and 300 in
`Nibbles.Tests` (ScriptArguments, ServerScripts, ServerModes, LocalRun, FeatureSwitch, SettingsWindow, Bookmark, Layering and every
rule test), all passed, none skipped. The whole suite was the main session's run, not repeated: unit 828 passed, 10 skipped;
`Nibbles.Tests` 998 passed, 49 skipped, 2 failed (the Bookmark test, and `TerminalTypingTests.ReadyAsyncWaitsOn…`, already in `FLAKES.md`).

**Not checked.** Linux (its run was still going). That R13's test fails without the trap, as its evidence says. The running app by hand. Two
windows on one folder, where a rename in one is not followed in the other.

## Audit

- Commits: `61e5ffc..e69aed5` on `feature/script-arguments`, and the one that closes this ledger.
- The review's findings 1 to 5 are fixed: a file's own notice comes first, for a server's script too
  (`ScriptArgumentsTests.A_files_own_notice_comes_before_them`); the Bookmark failure is in `tests/FLAKES.md`; a test whose shell is
  missing is skipped (`ShellFactAttribute`); `-Force:$true` is held in a test; the third difference from a server is written. Finding 6 is
  written in the Design as what it is. The reviewer has not seen these fixes.
- Checked 2026-12-26 on the final code, Windows, Release, the suite in four parts at once: `Nibbles.UnitTests` 828 passed, 10 skipped;
  `Nibbles.Tests` 1,000 passed, 49 skipped, one failed: `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime`, a
  known one under load, which passed alone 5 of 5.
- Checked on Linux (WSL, Ubuntu 24.04), the final code: the unit tests (837 passed, 1 skipped), the tests with no window (377 passed, the
  same known one failed), `ScriptArgumentsTests` (15) and the server window tests (187), all passed.
- The other window tests ran on Linux on `87e7c9b`, before the review's fixes: 473 passed, 8 skipped, 3 failed. One was this feature's
  own test, which took a language server's offer for the notice; it is fixed and passes. Two are `SmallWindowTests`, which fail the
  same way on `61e5ffc`, so not from this work.
- Found after the merge: `They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete` failed each time it was run alone or first; it had
  passed only after its neighbours. The Explorer's refresh, a moment after the test makes a folder, cleared the row it had chosen
  before F2, and a file just opened took the keys before Delete. The test waits for each first. The feature is unchanged.
- Not checked: the running app by hand; two windows on one folder, where a rename in one is not followed in the other.
