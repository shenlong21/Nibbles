# The terminal opens the system's own shell

status: done
path: full
branch: feature/system-shell

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "The terminal in linux too by default opens the powershell, but it may not be present. We need to present the user
  with the default shell available in the OS in the terminal."
- A2 (2026-12-30) "Also when git bash was opened in the linux, it opened in the home dir not in the folder it was present."
- A3 (2026-12-30) "system's own shell: A system opens it own default shell in windows and powershell both. yes, setting offerrs other
  shell available to open as default. rest all approved."

## What was found

- `Settings.TerminalShell` is "PowerShell" at first on every system, and `ShellType` knows PowerShell and bash alone. On Linux without
  `pwsh` a new terminal says "PowerShell was not found on this computer." and nothing else. zsh and fish cannot be chosen at all.
- `TerminalSession.DefaultShell` already reads the person's own shell (`$SHELL`), as Passenger does, but no terminal of the panel asks it.
- The command "New Git Bash Terminal" is called that on Linux too, where the shell is the system's bash (`MainWindow.Actions.cs:465`).
- A2 did not happen again when tried: bash started by Nibbles' own terminal code in WSL (Ubuntu 24.04), as a login shell and with
  the command marks, stood in the folder it was given. The app itself was not run on Linux. What gives the home folder is a window with no
  folder open, which stands on home today ([its own ledger](2026-12-30-no-folder.md)); a `cd` in the person's own `.bashrc` or
  `.profile` would too.

## Requirement

Approved by the owner: 2026-12-30 (A3)

A3 is read as "in Windows and Linux both": each system opens its own default shell, which on Windows is PowerShell (R2), and
Settings offers the other shells found as the default (R3); on Windows those are Git Bash and the Command Prompt. The owner was told
of this reading.

- [x] R1 On Linux a new terminal opens the person's own shell, the one the system has for them (`$SHELL`: bash, zsh, fish, ...); where that is not set or not there, bash, then sh (A1) — evidence: TerminalShellsTests (every row, run on Windows and in WSL); ShellTerminalTests.A_new_terminal_opens_the_systems_own_shell_named_as_it_is and A_login_sh_stands_in_the_folder_it_is_given in WSL, Ubuntu 24.04
- [x] R2 On Windows a new terminal opens what it does today: PowerShell 7, else Windows PowerShell (A1) — evidence: TerminalShellsTests.Windows_opens_the_PowerShell_it_has_whatever_SHELL_says; ShellTerminalTests.A_new_terminal_opens_the_systems_own_shell_named_as_it_is (Windows)
- [x] R3 Settings, Terminal, Shell offers "System default" first, naming the shell it is, then each shell found on this computer; one that is not there is not offered (A1) — evidence: SettingsWindowTests.Opening_Settings_searches_for_shells_and_the_row_follows_without_writing_or_disturbing_the_rest, A_kept_shell_that_is_not_installed_is_shown_as_chosen_until_another_is; pictures settings-shell, settings-shell-missing
- [x] R4 "System default" is what a new install has. A kept shell that is not on this computer gives way to it, and the choice is kept (A1, Q1) — evidence: SettingsWindowTests.A_kept_shell_loads_and_saves_unchanged_and_loading_searches_for_none; TerminalSettingsTests.A_kept_shell_that_is_gone_stays_in_the_settings_file_after_the_systems_opened
- [x] R5 The terminal's list of shells, the menu and the palette offer the same shells under their right names: "Git Bash" on Windows alone, "Bash" elsewhere (A1) — evidence: ShellTerminalTests.The_list_the_menu_and_the_palette_offer_the_shells_found; TerminalShellsTests.Each_system_offers_what_it_has_under_its_own_names; ProgramRulesTests.A_program_is_started_and_looked_for_only_in_Core_Programs ("Git Bash" only in TerminalShells)
- [x] R6 A script still runs in the shell of its kind (`.ps1` in PowerShell, `.sh` in bash), whatever the default is; one that is not there is said, naming it (A1) — evidence: ShellsTests; LocalRunTests.A_script_runs_in_the_shell_of_its_kind_whatever_the_default_is, A_run_whose_shell_is_missing_names_the_shell_and_the_script
- [x] R7 A new terminal of every shell offered stands in the open folder, and one from "Open Terminal Here" in that file's folder; a test starts each in a real terminal, on Linux and Windows (A2) — evidence: ShellTerminalTests, one a shell: PowerShell, Git Bash and Command Prompt on Windows; bash, PowerShell, zsh 5.9 and fish 3.7.0, installed, in WSL

## Questions

- Q1 A kept "PowerShell" on Linux where `pwsh` is installed may be the person's choice or only the old default: the file cannot tell.
  Which holds? — recommendation: it stays PowerShell, and System default is one click away; without `pwsh` it gives way (R4) — answer: as recommended (owner, 2026-12-30)
- Q2 Where was the folder that bash did not open in: open in Nibbles (its name in the title bar), or the folder Nibbles was started
  from, with none open? — recommendation: take it as none open, which the other ledger mends, and hold the rest by R7 — answer: as recommended (owner, 2026-12-30)

## Design

### Read first: how four items are taken

- **R3, "each shell found on this computer"** is each of the shells Nibbles knows: PowerShell, Git Bash and Command Prompt on Windows;
  Bash, Zsh, Fish, PowerShell on Linux, and sh only where there is no bash. `/etc/shells` is not read: it lists what `chsh` takes, so
  `/bin` and `/usr/bin` twice, and rbash, tmux and git-shell among them. Another shell (nu, ksh) is still opened, and named, where it is
  the person's own, as "System default (nu)".
- **R3 with R4:** a kept shell that is not there has to show as something. The row shows it as the chosen one, "Zsh (not installed)", as
  the font rows do; once another is chosen it is not in the list again. It is never listed for anyone who had not chosen it.
- **R6 is not so today:** a run whose shell is missing says "Run: a.ps1 was not found on this computer." The words are mended here.
- **R7, one known limit:** Command Prompt cannot stand in a network folder (`\\server\share`). It says so itself and goes to the Windows
  folder. The other shells can. Not worked round (`pushd` would take a drive letter).

No new switch: this is a choice within Terminals, a feature from before the switches rule (`FeatureRulesTests` lists its folder).

### The model

- **Two things kept apart.** `ShellType` stays, for scripts alone (`Languages.Runs`, `Shells.ForScript`, `Run`, `WriteSelection`,
  `CheckArguments`). A terminal's shell is new: `TerminalShell(Id, Name, Program, Arguments)`, made only by `TerminalShells` in
  `Nibbles.Core/Scripts`, the one home of the shells' names, places, arguments and "the system's shell". `Shells.Open` goes;
  `Shells.Name` asks `TerminalShells`, which finds PowerShell and bash through `Shells.Find`, so nothing is written twice.
- **Kept values** (`Settings.TerminalShell`, still a string): `System` (new, the default), `PowerShell` and `GitBash` as in every
  file today, `CommandPrompt`, `Zsh`, `Fish`, `Sh`. `GitBash` goes on meaning bash on Linux. An older Nibbles reads a new value as PowerShell.
- **`ShellKind.cs` moves** from `Nibbles.Terminal/Support` to `Nibbles.Core/Scripts` (Passenger's Core uses its own there too), so that
  Core can tell what `$SHELL` is. `TerminalSession.DefaultShell` goes; a session started with no shell asks `TerminalShells.System`.
- `TerminalShells` answers: `Known` (ids that can be on this system, in order), `Name(id)`, `System(folder)`, `Found(folder)`,
  `Find(id, folder)` (null if not there), `Chosen(id, folder)` (the kept one, else the system's; never null). Its rules are
  written over a small record of facts (the system, `$SHELL`, "where is this program", "can this file run"), so that Linux's, macOS's and
  Windows' are all tested on any machine. In them a Linux path is absolute if it starts with `/`; `Path` on Windows says otherwise.

| Shell | Looked for | Arguments |
|---|---|---|
| PowerShell | `pwsh` on the PATH, else on Windows its own `powershell.exe` | `-NoLogo` |
| Bash / Git Bash | as `Shells.Find` does today | `--login -i` |
| Command Prompt | `cmd.exe` of the system folder | none |
| Zsh, Fish | the PATH | `-l` |
| sh | `/bin/sh`, where there is no bash | `-l` |
| the person's own, of another kind | `$SHELL` | none: an option it does not know would end it |

**The system's shell.** Windows: PowerShell 7, else Windows PowerShell. Linux: `$SHELL` where it is an absolute path to a file that can
be run and is not `nologin`, `false` or `true`; else bash, else sh. macOS: the same, with `/bin/zsh` before bash. Where `$SHELL` is a
shell of the list, that program is also the one the list opens, on the PATH or not. Scripts still take bash from the PATH.

**The folder.** None of these arguments moves it. Git Bash's `/etc/profile` would, and `CHERE_INVOKING` (kept) stops it. What a
person's own startup file does with `cd` is theirs.

**The package.** Nibbles for Linux is a `tar.gz`, not an AppImage (`scripts/package.ps1`), and sets nothing a shell inherits, so there is
nothing to undo. An AppImage, if one is made, must take `ARGV0` out of a terminal's environment, which zsh would pass on to every program.

### The search, and what offers its result

- `InstalledShells` (App, `Terminals/`) holds the last answer: the shells found, by id, and the system's name. `Look(folder)` searches on the
  thread pool, one search at a time, and raises `Changed` on the window's thread where the answer differs. It is called once a
  window has drawn (posted at background priority by `TerminalsController`), as Settings opens and as the terminal's list opens. A PATH on a
  dead network drive holds that one thread; the menus and Settings only read what is held.
- **Loading the settings searches nothing:** the setting is a `ChoiceSetting` with `keepsUnknown`, whose clamp then never asks for the list.
- **It only offers.** A terminal looks again for its one shell as it opens, with its own window's folder left out (`ProgramPaths`), on the window's
  thread as today. So one window's folder never decides for another's, and a shell removed since is not started from an old answer.
- **Settings:** "System default (Zsh)", then what was found; "System default" alone until the first search ends. For the kept one that is
  missing, `ChoiceSetting` gains `Missing` (its words for a kept value not in the list) and `SettingEditors.Choice` shows it: general, any
  choice can use it. "(not installed)" is `OptionWords.NotInstalled`, and is said only after a search. An open Settings follows `Changed`.
- **The terminal's list** is filled as it opens (now once, when the panel is made).
- **Menu and palette:** `NewPowerShell` and `NewGitBash` give way to `NewShells`, one `AppAction` for each of `TerminalShells.Known`, as
  `NumberedBookmarks` is: "New {name} Terminal". `AppAction` gains `There` (a `Func<bool>`: whether what it is for is on this computer), which
  `Offered` takes in beside the feature. The menu then hides it and the palette leaves it out with no more code, and `MenuRulesTests` holds as it stands.
- **Opening:** New Terminal, +, Ctrl+` and Open Terminal Here use `Chosen` (gives way, and writes nothing to the settings); the tab is
  named after the shell that opened. A shell picked by name uses `Find`, and says "Zsh was not found on this computer." if it has gone.
- **A run** with no shell says "PowerShell was not found on this computer, so a.ps1 was not run."

zsh, fish, sh and Command Prompt have no command marks (`ShellMarks` knows bash and PowerShell), so Ctrl+Up and the red mark of a failed command do
nothing in them. Not asked for; said in the changelog.

### Passenger

Passenger has a command line as its setting, empty for the login shell. `docs/passenger-decisions.md`, the settings window, item 4 becomes:

> 4. **The terminal's shell is a choice, not a command line** (`ProgramSetting`). "System default" is what Passenger's empty setting is:
>    `$SHELL`, else bash, else sh; PowerShell on Windows. After it stand the shells Nibbles knows that are on this computer
>    (`TerminalShells`). A kept one that is not there gives way to the system's and stays kept. A `$SHELL` that is no shell to work in
>    (`nologin`, `false`) is passed over, and one Nibbles does not know is given no arguments, where Passenger gives every one `-l`.

### Proof

"Any" is Windows, WSL and CI alike. WSL has bash, sh and pwsh; CI's Ubuntu gets zsh and fish (below).

| Item | Test | Runs on |
|---|---|---|
| R1 | `TerminalShellsTests` (unit), rows over the facts: `$SHELL` bash, zsh, fish, nu; unset, empty, relative, gone, a folder, not executable, `nologin`, `false`; no bash; macOS. Each row checks program, name and arguments | any |
| R1 | `ShellTerminalTests` (window): New Terminal really starts, its tab named as the system's shell; and a session with `sh -l` | WSL, CI |
| R2 | `TerminalShellsTests`: with and without `pwsh`; `ShellTerminalTests`: the real one | any; Windows |
| R3 | `SettingsWindowTests`: with a given answer (Bash, Zsh) the row lists System default (Zsh), Bash, Zsh and no PowerShell; it follows `Changed`. Pictures `settings-shell` and `settings-shell-missing` | any |
| R4 | `SettingsWindowTests`: a new `Settings` holds `System`; `PowerShell`, `GitBash` and an unknown value load and save unchanged (lines 353 and 403 change). `TerminalSettingsTests`: with a kept shell that is not there New Terminal opens the system's, and the file still names the kept one. `SettingKindsTests`: `Missing` | any |
| R5 | `ShellTerminalTests`: given an answer, the terminal's list, the menu's visible items and the palette name the same shells; unit: `GitBash` is "Git Bash" on Windows, "Bash" elsewhere. Rule test: the words "Git Bash" stand in a string of `src` only in `TerminalShells` | any |
| R6 | `ShellsTests` as they are; `LocalRunTests`: with another default, a `.ps1` and a `.sh` still launch their own shell; with the shell said to be missing, the words name it | any |
| R7 | `ShellTerminalTests`, for each shell of `TerminalShells.Known`: opened through the window, in the open folder and by Open Terminal Here in a folder under it. The line `echo here > stood.txt`, the same in all of them, is typed, and the test waits for the file in the right folder | Windows: PowerShell, Git Bash, Command Prompt; WSL: bash, pwsh; CI: all |

- **zsh and fish:** their rules are unit tested anywhere. The real ones run where installed and are skipped, saying so, elsewhere; `ci.yml`
  installs both beside the SSH server, and on CI's Linux a missing one fails the test instead of skipping it.
- The real shells get a scratch `HOME` with an empty `.zshrc` (without one zsh asks a new user its questions and never prompts), through a test
  hook of the panel beside `Launching`. The held answer has a hook too, put back after each test.
- `ProgramRulesTests` gains: `$SHELL` is read only in `TerminalShells`.

### Groups for the plan, one after the other

1. **Core and the session.** `src/Nibbles.Core/Scripts/TerminalShells.cs` (new), `src/Nibbles.Core/Scripts/ShellKind.cs` (moved from
   `src/Nibbles.Terminal/Support/ShellKind.cs`), `src/Nibbles.Core/Preferences/Setting.cs`, `src/Nibbles.Terminal/TerminalSession.cs`,
   `src/Nibbles.Terminal/ShellMarks.cs`, `tests/Nibbles.UnitTests/TerminalShellsTests.cs` (new), `tests/Nibbles.UnitTests/SettingKindsTests.cs`.
2. **The terminals and the commands.** `src/Nibbles.Core/Scripts/Shells.cs`; in `src/Nibbles.App/Terminals`: `InstalledShells.cs` (new),
   `TerminalPanel.cs`, `TerminalsController.cs`, `ITerminalsHost.cs`; in `src/Nibbles.App/Shell`: `AppAction.cs`, `MainWindow.Actions.cs`,
   `MainWindow.Menu.cs`, `MainWindow.Terminals.cs`, `MainWindow.ContextMenus.cs`; in `tests/Nibbles.Tests`: `LocalRunTests.cs`,
   `ProgramRulesTests.cs`, and in `Window`: `ShellTerminalTests.cs` (new), `LetGoTests.cs`, `TerminalPanelTests.cs`, `WindowsTests.cs`,
   `ServerScriptsTests.cs`, `ServerTerminalTests.cs` (these five only for the changed call).
3. **Settings.** `src/Nibbles.App/Settings.cs`, `src/Nibbles.App/Preferences/Declared.cs`, `SettingsWords.cs`, `SettingsWindow.cs` (same
   folder), `src/Nibbles.App/Shell/MainWindow.Settings.cs`, `src/Nibbles.Ui/Controls/SettingEditors.cs`; in `tests/Nibbles.Tests/Window`:
   `SettingsWindowTests.cs`, `TerminalSettingsTests.cs`.
4. **Words and CI.** `docs/passenger-decisions.md`, `docs/feature-list.md`, `docs/architecture.md` (Core's `Scripts/`), `REQUIREMENTS.md`
   (line 84), `CHANGELOG.md`, `.github/workflows/ci.yml`. It touches no code, so it can go beside any of the others.

2 needs 1, and 3 needs 2 (`InstalledShells`). The no-folder feature changes some of group 2's files, and is built after this one.

### Risks and open points

- **zsh and fish in a real terminal are first seen in CI**, after the owner pushes. To see them before the merge, the owner would install both in
  WSL (`sudo apt-get install zsh fish`). Newer fish (4) asks the terminal what it is as it starts; CI's Ubuntu may have an older one.
- `$SHELL` is what the login session began with: after `chsh` it changes at the next login, as in every terminal.
- Opening a terminal still looks along the PATH on the window's thread, as today; a dead network folder there can hold that one click.
- On Linux a person whose file says `PowerShell` only because it was the old default keeps it where `pwsh` is installed (Q1).

## Plan

As the Design says, a worker a group, in one worktree. Group 1 with 4 beside it, then 2, then 3; each builds with no warning and its
tests pass before the next starts. The Linux tests are run in WSL by the main session after group 3.

1. **Core and the session** (R1, R2, R4's rules): `TerminalShells` over its facts, `ShellKind` moved, `DefaultShell` gone, `Missing` on
   `ChoiceSetting`.
Files: src/Nibbles.Core/Scripts/TerminalShells.cs, src/Nibbles.Core/Scripts/ShellKind.cs, src/Nibbles.Terminal/Support/ShellKind.cs
Files: src/Nibbles.Core/Preferences/Setting.cs, src/Nibbles.Terminal/TerminalSession.cs, src/Nibbles.Terminal/ShellMarks.cs
Files: tests/Nibbles.UnitTests/TerminalShellsTests.cs, tests/Nibbles.UnitTests/SettingKindsTests.cs

2. **The terminals and the commands** (R1, R2, R5, R6, R7): `Shells.Open` gone, `InstalledShells`, the list, `NewShells` and `There`, a run's words.
Files: src/Nibbles.Core/Scripts/Shells.cs, src/Nibbles.App/Terminals/InstalledShells.cs, src/Nibbles.App/Terminals/TerminalPanel.cs
Files: src/Nibbles.App/Terminals/TerminalsWords.cs
Files: src/Nibbles.App/Terminals/TerminalsController.cs, src/Nibbles.App/Terminals/ITerminalsHost.cs, src/Nibbles.App/Shell/AppAction.cs
Files: src/Nibbles.App/Shell/MainWindow.Actions.cs, src/Nibbles.App/Shell/MainWindow.Menu.cs, src/Nibbles.App/Shell/MainWindow.Terminals.cs
Files: src/Nibbles.App/Shell/MainWindow.ContextMenus.cs, tests/Nibbles.Tests/LocalRunTests.cs, tests/Nibbles.Tests/ProgramRulesTests.cs
Files: tests/Nibbles.Tests/Window/ShellTerminalTests.cs, tests/Nibbles.Tests/Window/LetGoTests.cs, tests/Nibbles.Tests/Window/TerminalPanelTests.cs
Files: tests/Nibbles.Tests/Window/WindowsTests.cs, tests/Nibbles.Tests/Window/ServerScriptsTests.cs, tests/Nibbles.Tests/Window/ServerTerminalTests.cs

3. **Settings** (R3, R4): the default `System`, the row's choices and its missing one.
Files: src/Nibbles.App/Settings.cs, src/Nibbles.App/Preferences/Declared.cs, src/Nibbles.App/Preferences/SettingsWords.cs
Files: src/Nibbles.App/Preferences/SettingsWindow.cs, src/Nibbles.App/Shell/MainWindow.Settings.cs, src/Nibbles.Ui/Controls/SettingEditors.cs
Files: tests/Nibbles.Tests/Window/SettingsWindowTests.cs, tests/Nibbles.Tests/Window/TerminalSettingsTests.cs

4. **Words and CI.**
Files: docs/passenger-decisions.md, docs/feature-list.md, docs/architecture.md, REQUIREMENTS.md, CHANGELOG.md, .github/workflows/ci.yml

## Crash check

(main session, before the review: the four lines, or instead of them `None: <why>`; see README.md)

Killed while: every shell found had a terminal with a long command running (Windows: PowerShell, Git Bash, Command Prompt; WSL: bash, PowerShell), a file just typed in, and the kept shell was being changed and saved again and again; twice on each.
Files and unsaved text: the file held what was typed, saved within a second, and the next start opened it with that text.
Settings: `settings.json` was whole each time; the next start opened the shell it named, and with `Zsh` kept on Windows, where there is none, opened PowerShell and kept `Zsh`.
Left behind: no shell and no command outlived Nibbles. Once, killed in the middle of a save, a `settings.json.<random>.tmp` stayed in the home folder: `AtomicFile` has always done so, and nothing sweeps it.

Not done as `README.md` says: Passenger runs only the folder it has open, which is the main one. The app's own windows and
`WindowsController` were run headless in a process of their own on a scratch `NIBBLES_HOME`, killed by its id, and started again
in a new process. `nibbles.exe` itself was not started. The test that did it is not kept.

## Review

Reviewed in `.claude/worktrees/system-shell` at `73840bf`, which holds `main` at `645dee7`. `main` has since gained `56aa891`, a document alone.

**Verdict: fail**, for finding 1 alone: a rule test this branch breaks, on both systems. The behaviour asked for is there. Once 1 is
mended and the rule tests pass, it is a pass with findings; 2 to 5 do not hold the merge.

**Findings**

1. **A rule test fails, every time.** `ScriptRulesTests.A_local_script_is_run_only_by_the_terminal_panel` looks for the text `Shells.Run(`
   and now finds none: `TerminalPanel.cs:87` hands `Shells.Run` over as a method (`Running { get; set; } = Shells.Run`) instead of
   calling it. The rule is also blind to any other file that does the same. Mend it so that it catches both forms, not by a new list alone.
2. **A program on the PATH that cannot be run is offered as a shell** (R3). `TerminalShells.cs:61` takes what `ProgramPaths.Find` gives,
   which asks only whether a file is there; `CanRun` is asked of `$SHELL` and full paths alone. Seen in WSL: a `zsh` with no executable
   bit and a `fish` that was a broken link were both in `Found`, and a terminal of that `zsh` ended with code 13. A kept one opens the
   same way and does not give way to the system's (R4). Rare. No test.
3. **A search that throws is never said** (`InstalledShells.cs:55`). The next `Look` does search again, but until one succeeds the list says
   "Looking for shells…", the menu and the palette offer no shell by name, and Settings has "System default" alone, or with the kept one.
   Seen in WSL: `Found` throws where the folder Nibbles was started from has been deleted (`ProgramPaths.Folders` asks for the current
   folder). Opening a terminal then throws too where it must look along the PATH; that part is as on `main`. No test.
4. **`An_sh_terminal_stands_in_the_folder_asked_for` runs nowhere:** sh is offered only where there is no bash, and every machine used
   has one. `A_login_sh_stands_in_the_folder_it_is_given` covers the session, not the panel or Open Terminal Here.
5. Small: a kept `Sh` is called "sh (not installed)" once bash is there, though sh is installed (`Declared.cs:261`). A link of another
   name to `nologin` is taken as a shell (`TerminalShells.cs`, `Own`).

**The items, against A1 to A3**

- R1, R2, R4, R5, R6 hold; their tests were read and passed. R3 holds but for finding 2. The pictures `settings-shell`,
  `settings-shell-missing`, `settings-shell-note`, `terminal-shell-list` and `terminal-shell-menu` were looked at and show what is said.
- Every ask has its items. A2 was not made to happen again here either: R7 proves the folder where one is open, and the no-folder ledger has the rest.
- R7: PowerShell, Git Bash and Command Prompt passed on Windows; bash and PowerShell in WSL. zsh 5.9 (Ubuntu's `zsh-static`) and
  fish 3.7.0, unpacked in a scratch folder and not installed, passed the same tests in WSL, and with `$SHELL` that zsh a new terminal opened it.
  They are not the packages as installed, so **leaving R7 open is honest, and it can be merged so** if the owner is told before the yes. CI runs
  on a push to `main`, so after the merge: the feature is not `done`, and nothing is released, until CI's Linux run has passed both.

**Looked at and in order:** `searching` frees itself when a search ends or throws; one that never ends holds one pool thread, and what is
shown stays as in 3. The static event is let go when the list closes, the panel leaves the window and Settings closes; showing the
list anew does not loop. Two windows share one answer, which only offers. Loading the settings searches nothing; old and unknown values are kept.
`$SHELL` relative, empty, a folder, a broken link or a link to a file that cannot run gives bash. The open folder is not looked in.
Windows with no `pwsh` takes Windows PowerShell, and `System32\bash.exe` is not taken for Git Bash (both by reading). The changed
documents say what the code does. No private names.

**Crash check:** believable against what the feature keeps and starts, and open about not being done as `README.md` says. Not repeated.

**Tests**

- Windows, whole suite, Debug: 2266 passed, 2 failed, 64 skipped, of 2332. Finding 1, which failed again alone; and
  `EditorTests.TheCardStaysWhileThePointerGoesToItAndGoesWhenItLeaves` ("The card went while the pointer was on it"), which passed alone: for `tests/FLAKES.md`.
- Linux was needed (programs, paths, the terminal). WSL Ubuntu 24.04, whole suite: 2296 passed, 19 failed, 17 skipped, of 2332. One is
  finding 1; the other 18 (`HookRulesTests` 13, `ProcessRulesTests` 5) read `.claude`, which the scratch copy leaves out, and none failed on Windows.

**Not checked:** zsh and fish as Ubuntu installs them, a newer fish (4), macOS, a dead network folder on the PATH, a computer without
bash, `nibbles.exe` itself on a screen.

**Mended after the review** (main session)

- 1: the rule looks for `Shells.Run`, called or handed over.
- 2: a file that cannot be run is not offered, and gives way where it is kept (`TerminalShellsTests.A_file_on_the_PATH_that_cannot_be_run_...`).
- 3: programs are looked for where the current folder has been deleted (`ProgramsTests.A_current_folder_that_is_gone_is_none_to_skip`); terminals gain
  by it too. Any other throw of a search goes to the crash log (`UnawaitedWork.Observe`), and the next look tries again.
- 4 and 5 stand as they are: sh only where there is no bash, and two rare wordings.
- R7: the owner installed zsh and fish in WSL. Both passed, and with `$SHELL` naming each a new terminal opened it.
- After it: Windows, 265 window and rule tests passed; of 1058 unit tests one failed under load (`LifelineTests`, `exit`) and passed four times
  alone (`tests/FLAKES.md`). WSL: 1053 unit tests and the terminal's window tests passed.

## Audit

- Commits: 10d7bc6 (the words and CI), 95013be (one home for the shells), 419c3f7 (the terminals, the list, the menu and the palette), 52d197b
  (Settings and the crash check), 1520548 (the review, its findings mended); merged as 2881493 on 2026-12-30, on the owner's yes ("Merge it").
  Not pushed.
- Checked: as the Review and what was mended after it say. The whole suite was run once on each system, on 73840bf.
- Not checked: `nibbles.exe` itself on a screen; CI with zsh and fish; fish 4; macOS; a dead network folder on the PATH; a computer without
  bash; the whole suite since 73840bf.
- A2 was not made to happen again. The likely cause, a window standing on home, is [the no-folder ledger](2026-12-30-no-folder.md)'s.
