# Programs, downloads and the crash log

status: done
branch: fix/programs-and-secrets

## Asks

- A1 (2026-12-28) "what are all the bugs that are in the backlog or in the audit? we are going to address them first."
- A2 (2026-12-28) "Start with security", the first group of the list given in answer: how Nibbles starts and ends programs, what it
  downloads, and what `crash.log` keeps.
- A3 (2026-12-28) "I write group 1's ledger for your approval, leaving folder trust for last"
- A4 (2026-12-28) "Approve, limit all Git": "Same, but fetch, pull, push and commit get a time limit as well as Stop"
- A5 (2026-12-28) "Yes, download them": "I fix versions and checksums, then test all four in a scratch folder"
- A6 (2026-12-29) "yes let go.", to: should Nibbles let go of what Git leaves open once Git has finished by itself?

This ledger says what is to hold. What is behind each item is in the local audit (`reference/`), as the working agreement asks.
Trusting a folder is not in it: it gets a ledger of its own, last.

## Requirement

Approved by the owner: 2026-12-28 ("Approve, limit all Git"), with the recommendations as the answers but for Q2

**Starting programs**

- [x] R1 (A2) Every program Nibbles starts is started by its full path, found one way. The folder that is open, and the one Nibbles runs in, are never looked in for it. — evidence: ProgramsTests, PlantedProgramTests, GitCloneTests.What_a_clone_starts_in_turn_is_not_looked_for_in_the_open_folder, GitLimitTests.What_Git_starts_in_turn_is_not_looked_for_in_the_open_folder_inside_the_repository
- [x] R2 (A2) The same holds for what a batch file goes on to start: npm, and a language server the person installed themselves. — evidence: BatchTests
- [x] R3 (A2) A rule test fails where a program is started, or looked for on the PATH, anywhere but in that one place. — evidence: ProgramRulesTests.A_program_is_started_and_looked_for_only_in_Core_Programs

**Ending programs**

- [x] R4 (A2, A6) No Git command, language server or install that Nibbles started runs on after Nibbles has ended, however it ended: closed, crashed or killed. What a person starts in a terminal, and the file manager and browser, are not touched by this. What Git leaves open once it has ended by itself is let go of (A6); a browser that a sign-in opened may still close with Stop, or with Nibbles, during the sign-in. — evidence: LifelineTests.A_child_and_its_child_end_with_the_host_and_one_started_apart_does_not, LifelineTests.What_Git_opened_and_left_goes_on_after_Nibbles_once_Git_ended_by_itself, LspStopTests, ServerInstallTests, and the running app (Audit)
- [x] R5 (A2) A Git command that only looks (status, diff, log) is ended once it passes a limit, and the window says so and can try again (Q1). — evidence: GitLimitTests.A_command_that_only_looks_is_ended_after_60_seconds_and_says_so, GitStopTests
- [x] R6 (A2, A4) A fetch, pull, push or commit can be stopped by the person, and is ended by itself after 10 minutes (Q2). Every other Git command that changes something has the same limit. A clone, which has its Stop already and can rightly take longer, is ended after 10 minutes in which Git said nothing. The window says what was ended and why, and whether a lock file was left behind; it never deletes one by itself. — evidence: GitLimitTests.A_command_that_changes_something_is_ended_after_10_minutes, GitLimitTests.A_commit_ended_after_it_was_made_says_that_it_was_made, GitCloneTests, GitStopTests

**The crash log**

- [x] R7 (A2) `crash.log` never holds a password or passphrase given to Nibbles, or the user and password written in an address. The error's kind, where it happened and the rest of its words stay, so that a report is still of use (Q3). — evidence: KnownSecretsTests, SecretsInCrashLogTests, GitCloneTests.The_user_and_password_of_an_address_are_never_written_to_the_crash_log; but for two odd forms of an address (After the review, 6)

**Downloads**

- [x] R8 (A2) PowerShell Editor Services is installed at a version Nibbles names, and is unpacked only if its SHA-256 is the one Nibbles holds. If it is not, nothing is installed and the person is told. — evidence: ServerInstallTests, FreshFolderTests.A_folder_another_Nibbles_is_filling_is_left_to_it_until_it_has_ended
- [x] R9 (A2) The Bash, YAML and JSON servers are installed at versions Nibbles names, with everything they depend on, each checked by npm against a lock file that ships with Nibbles. — evidence: ServerInstallTests, FreshFolderTests, ServerNetworkTests (by hand, Windows)
- [x] R10 (A2) What installing says before the person agrees names the version. Servers already installed go on working (Q4). — evidence: ServerInstallTests

**All of it**

- [x] R11 (A2) Each item has a test that fails without it, and the whole suite passes on Windows and on Linux. — evidence: the whole suite clean on both on 7dc4c0f (Audit); which tests were seen to fail and which were only read is said there

## Questions

- Q1 The limit for a Git command that only looks? — recommendation: 60 seconds. Long enough for a very large repository, and short enough
  that a folder on a dead network drive does not leave Source Control waiting for ever. — answer: as recommended (owner, 2026-12-28)
- Q2 A limit for fetch, pull, push and commit too? — recommendation: no, a Stop button. They can rightly take minutes (a slow line, a
  commit's own hooks), and one ended half way can leave a lock file behind; the person should be the one to decide. — answer: a limit as
  well as Stop (owner, 2026-12-28, A4). The owner named no number: 10 minutes, and the clone's rule, are the main session's choice.
- Q3 Mask secrets in `crash.log`, or leave every error's words out? — recommendation: mask. The words are often what tells the cause. What it
  cannot promise: a secret Nibbles was never given, in a form it does not know, could still be written. — answer: as recommended (owner, 2026-12-28)
- Q4 Servers already installed, at whatever version they were? — recommendation: leave them as they are; only a new install takes the named
  version. Nothing is downloaded that the person did not ask for. — answer: as recommended (owner, 2026-12-28)

## Design

Passenger starts every program through one class (`ChildProcesses`) and ties each to the IDE's life (`Lifeline`). This is a small
form of both. Every R item can be met; four are read as follows, and the owner may say otherwise:

- **R1:** relative PATH entries, the open folder itself and the current folder are skipped. An absolute PATH entry for a folder *inside*
  the open one is the person's own choice and stays (else opening the home folder would lose `~/.local/bin`).
- **R4:** what Git starts ends with Nibbles too, a password cache included. Only a program that cuts itself loose on Linux (a session of
  its own: ssh's kept connection, a hook's own service) goes on; none of those is a Git command.
- **R7:** a password of one to three characters is masked only where it stands as a word of its own.
- **R7:** entries written before this version are left as they are (see The crash log).

### Starting programs (R1 to R3)

- **Home: Core, `Programs/`** (`Nibbles.Core.Programs`). `Nibbles.Terminal` gets a reference to Core, as `Nibbles.Ui` has; no new
  shipped project. `WindowsCommandLine` moves there from the Terminal, unchanged, as Core now needs it too.
- **`Programs.Find(name, folder)`** is the one PATH lookup: a full path or null, `.exe` added on Windows. `folder` is the open one,
  skipped with the current folder. It takes the PATH as an optional argument, for tests. `Shells.Program` stays as its short name;
  the other lookups go. `Programs.Batch(name, folder)` finds a `.cmd`.
- **`ChildProcesses`** has three ways to start, all refusing a program that is not a full path:
  - `RunAsync(start, limit, input, said, cancel)`: runs to the end and gives the exit code, output and errors. `said` hears
    each line of the errors as it comes (a clone's progress).
  - `Start(start)`: one that stays (a language server); the caller has its streams and `End()`.
  - `StartApart(start)`: one that is not Nibbles' to end (the file manager).
- **`limit` has no default:** `ChildLimit.Whole(time)`, `.Silent(time)` or `.None`. Past it, or cancelled, the program and all it started are
  ended, and `ChildEndedException` says which. Once a program has exited, output held open by something it left is waited for 2 seconds.
- **Every child** gets a PATH of the entries `Find` would use, `NoDefaultCurrentDirectoryInExePath=1` on Windows, UTF-8 and no window.
  The terminal's shells keep the person's own environment.
- **The rule, twice.** `BannedSymbols.txt` bans all the static `Process.Start` calls; the starter uses the instance one, so it needs no
  exemption. `ProgramRulesTests` reads `src` and fails on `new Process(`, `UseShellExecute = true` and a read of `PATH` outside
  `Core/Programs`, and on `PtyProvider` outside `PseudoTerminal`. Exempt: the pseudo-terminal (its program still comes from `Find`),
  Avalonia's `Launcher` (the system opens the page) and Velopack (starts its own updater). Tests start programs as they like.

### Batch files on Windows (R2)

- **npm** runs as `node <npm-cli.js>`, with no cmd: the script is looked for beside the `npm.cmd` found on the PATH, then beside `node`.
  Where neither has it, `npm.cmd` runs as below. On Linux npm is started by its full path.
- **A person's own `.cmd` server** runs through the full path of `cmd.exe`, its line made by `WindowsCommandLine.ThroughCmd`, which also
  turns off cmd's AutoRun.
- **Where they run:** npm in the new install's folder, an npm-made server in Nibbles' own servers folder (it is told the open folder
  over the protocol). So nothing they look up by the current folder is the project's: `node`, an `.npmrc`, or the files
  by which a Node version manager picks its version. To check in the build: that each server works from there.

### Ending with Nibbles (R4)

`ProcessFamily` (Core, internal) is a child with all it starts. It is held until it is empty, and `End()` ends the whole of it.

- **Windows: a job object for each child**, set to end its processes when its last handle closes, which the system does however Nibbles
  ends. .NET 10 cannot start a child inside a job (Passenger's .NET 11 can), so it is put in just after its start. What it started in
  that moment would be missed; a program is still loading then, so this is accepted rather than writing our own `CreateProcess`.
- **Linux: a process group and a watcher.** .NET 10 alone cannot do it: the parent-death signal must be set inside the child, fires
  when the *thread* that started it ends (a pool thread does), and does not reach grandchildren; and a child's group cannot be set after
  it has begun its program. So a child starts through `setsid` (the system's; it becomes the program, with the same id), and one `/bin/sh`,
  started with the first child, reads a pipe only Nibbles holds. When the pipe closes it kills every group on its list. Without
  `setsid` the watcher knows only the child itself.
- **Not caught:** the file manager, browser, terminals and updater never pass through `Start` or `RunAsync`. Nibbles itself is never
  put in a job.

| What Git may leave | What happens |
|---|---|
| `gc --auto`, maintenance | Kept, but in the foreground (`gc.autoDetach=false`, `maintenance.autoDetach=false`): part of the command, its limit and its Stop. Git may be ended there safely |
| fsmonitor | Not started: `core.fsmonitor=false`, for a clone too |
| credential-cache daemon | Lives on until its own time limit, after Nibbles too (A6; before, it ended with Nibbles) |
| A browser a sign-in opened | Let go of once Git has ended by itself (A6). Ended during the sign-in, Git takes it along |
| ssh ControlMaster (Linux) | Has a session of its own and goes on, as the person set it to |

### Git's limits (R5, R6)

- **`GitLimits`** (Core) holds 60 seconds, 10 minutes, 10 minutes of silence, and the clock. `Git.OpenAsync` and `GitClone` take one, the real
  one by default. A test gives a held clock with timers (`tests/Shared/HeldTime.cs`) and passes the time by hand.
- **No call without a kind.** `Git`'s one private run method becomes two. `LookAsync` takes only the commands on its list and throws for
  any other; `ChangeAsync` is for the rest.

| Kind | Commands |
|---|---|
| Look, 60 s | `rev-parse`, `status`, `log`, `diff`, `show`, `ls-tree`, `for-each-ref`, `stash list` |
| Change, 10 min | `init`, `add`, `reset`, `restore`, `commit`, `fetch`, `pull`, `push`, `stash push/apply/pop/drop`, `switch`, `merge`, `branch -d/-D` |
| Silence, 10 min | `clone` |

- **A commit of ticked files** is one operation with one limit over its `add` and `commit`. The `reset` that puts the index back runs
  after a stop as well, with a limit of its own; if it fails too, the first reason is what is said.
- **Ending on Linux** asks first (SIGTERM, on which Git removes its own locks) and kills after 2 seconds. Windows has no such way here, so a
  left lock is likelier there.
- **A left lock:** once the processes are gone, `GitLocks` asks `rev-parse --git-dir --git-common-dir` and looks for `index.lock` and
  `HEAD.lock` in the first, and `config.lock`, `packed-refs.lock`, `shallow.lock` and `refs/**/*.lock` in the second, so a worktree is
  covered. It names the file and says to delete it only if no other Git is running: whose it is cannot be known. A submodule's
  own locks are not looked for.
- **`GitEndedException : GitException`** carries the reason and the lock. Methods that read a `GitException` as "nothing there"
  (`OpenAsync`, `MessagesAsync`, `FileHistoryAsync`, `StashFilesAsync`) let it through, and their callers say it.
- **The window after a look is ended** keeps what it last showed and says "Git did not answer within 60 seconds" in the
  panel's report bar with **Try Again** (Refresh). With nothing read yet, the panel's `EmptyState` says it with the same link, never
  "not in a Git repository". A diff, the History window and the branch list say it in their own place. The marks of an editor stay.
- **After a change is ended** the same command runs again as it was; a clone's dialog keeps its fields.

### Stop (R6)

- **The controller holds the one operation under way** (`GitWork`: its words, whether it can be stopped, its cancellation), whether the
  panel or the menu began it. A second one is refused, saying what is running.
- **Where:** the panel's report bar ("Pushing…") gets a **Stop** button (`Buttons.Of`). A status bar item with `WorkingRing` shows the
  same words while it runs, a click stopping it, as a server transfer has: a fetch from the menu may have no panel open.
- **One `AppAction`, `StopGit`** ("Git: Stop"), which all of them call; greyed with its `Why` when nothing can be stopped. No key. It
  is offered for fetch, pull, push and commit; a clone keeps its Cancel.
- **After a stop** the words are "Stopping…" until Git has gone. Then the folder and repository are read again, so what is shown is what
  is there. A commit's message and ticks stay, and Commit and Push does not go on to push. A stopped push says that it may already
  have reached the server. The person's own stop is told in the bar, not in a dialog, unless a lock was left.

### The crash log (R7)

- **`KnownSecrets`** (Core, `State/`) keeps no secret: for each it keeps the length and a keyed hash (HMAC-SHA256, a random key for each
  run), and finds one by hashing each stretch of the text of that length. So nothing has to be let go, and `SudoPassword`'s
  wipe still holds. Forms: as typed, JSON-escaped, percent-encoded and base64.
- **Registered** where a secret comes in: `Dialogs.AskSecretAsync`, the connection dialog, `Secrets.SaveAsync` and `RevealAsync`,
  `SudoPassword`, and the user and password of a clone's address. What is typed in a terminal is never seen by Nibbles as a secret.
- **`CrashLog` writes an exception by its parts:** type, code, message, place, then each inner one (all of an `AggregateException`'s).
  Only words are masked, as `(hidden)`; types and stack lines never, so a password that is also a word of the code spoils nothing.
- **Addresses:** what stands between `://` and `@` is masked in any message, registered or not.
- **Earlier logs** (`crash.log`, `crash.old.log`) are not rewritten: a password in them could not be told from other words. The release
  notes say to look through one from before when sending it.

### Downloads (R8 to R10)

- **`ServerVersions`** (Core, `Lsp/`) holds PowerShell Editor Services' version and SHA-256. The npm versions are read from the shipped
  `package.json`, so each is written once. The note before installing is made from the same values.
- **`FreshFolder`** (Core, `Files/`): an install is made in a new folder beside the server's and takes its place by renaming only when
  it is whole. A failure puts the old one back. What a killed install left is cleared by the next.
- **PowerShell:** the archive is hashed as it downloads and compared before anything is unpacked. A mismatch removes it and says that
  nothing was installed.
- **npm:** `src/Nibbles.Core/Lsp/Npm/<bash|yaml|json>/` holds `package.json` and `package-lock.json`, embedded in Core. They are
  written to the fresh folder and `npm ci --ignore-scripts --omit=dev --no-audit --no-fund` runs there. A test reads each lock: every
  package has a SHA-512 and an https address, and none but `core-js` has an install script, so turning scripts off loses nothing.
- **Licences:** the locks hold names, addresses and hashes, no code, so `THIRD_PARTY_NOTICES.md` needs nothing for them.
- **To look up in the build, not written here:** the current version of all four, the archive's SHA-256 (computed from the download and
  compared with the one GitHub shows for the asset), and the lock files (npm makes them with `--package-lock-only`).
- **Raising one later:** `scripts/server-versions.ps1 <server> <version>` does that work and writes the files; the diff is then reviewed,
  and an opt-in test (`NIBBLES_NETWORK`) installs all four for real.
- **Installed servers** are found where they were. Nothing compares versions or updates.

### Switch, documents

- **No switch in Settings.** Limits, masking and checks are not features, and Stop is a part of Source Control, which is from before the
  rule: turned off, it would only leave a command that cannot be stopped. It is added to Source Control's row in `docs/feature-list.md`.
- **`docs/passenger-decisions.md`:** row 6 taken, with what differs: no runtime files followed, `setsid` and jobs of our own on .NET 10, Git's
  limits, hashes in place of a mask that holds the secrets. Row 7 (trust) stays open.
- `docs/architecture.md` (Core's `Programs/`, the Terminal's row, the rule), `docs/look.md` (the Git item), `docs/engineering-rules.md`
  (raising a server's version).

### Proof

`tests/Nibbles.FakeProgram` is a small console program, copied under the name a test needs (`git`, `node`, `npm`): it waits, talks, writes a
lock, starts a child of its own or says how it was started, as told. No test below needs a network. (U) is a unit test, (W) a window test.

| Item | Shown by |
|---|---|
| R1 | (U) `ProgramsTests`: a program planted in the open folder, the current one and a relative entry is not found; the starter refuses a bare name |
| R2 | (U) `BatchTests`, Windows: with a `node` planted in the open folder, npm and a `.cmd` server start the real one; arguments with `&`, `%` and quotes arrive whole |
| R3 | `ProgramRulesTests`, with a sample of each fault that it must catch; the build for the banned calls |
| R4 | (U) `LifelineTests`: a host is killed, and its child and grandchild go; one started apart stays. The same for a host that ends by itself |
| R5 | (U) `GitLimitTests`: ended at 60 s, not before; the look list refuses a change. (W) the bar and Try Again, which then reads; picture |
| R6 | (U) each change ended at 10 min; a clone that talks goes on, a silent one ends; a lock found in a repository and a worktree, and still there after. (W) Stop from the bar, the status bar and the palette; message and ticks kept; nothing pushed; picture |
| R7 | (U) `KnownSecretsTests`, `CrashLogTests`: each form, inner exceptions, a one-letter password, an address; type, place and other words stay. (W) a secret given to each dialog is not in the log |
| R8 | (U) an archive from a handler in the test: right hash installs; wrong hash leaves no file and the old server as it was. (W) the person is told |
| R9 | (U) the lock files' test; the fake npm is given `ci`, no scripts and the shipped files. By hand once, for real: the opt-in test |
| R10 | (U) each note names its version; an older installed server is still found. (W) picture of the question |
| R11 | Each test seen to fail without its item; the whole suite on Windows and in WSL |

### Groups of work

No file is in two groups. A and B come first and can run side by side; then C and D side by side; then E; then F.

| Group | Files |
|---|---|
| **A** Starter | new `Core/Programs/*`; `Core/Scripts/Shells.cs`, `Core/Files/FileManager.cs`, `Core/Remote/Ssh.cs`; `Nibbles.Terminal` (`TerminalSession.cs`, `WindowsCommandLine.cs`, the csproj); `MainWindow.ContextMenus.cs`; `tests/Nibbles.FakeProgram`, both test csproj files, `Nibbles.slnx`, `tests/Shared/HeldTime.cs`, `ProgramsTests`, `LifelineTests` |
| **B** Crash log | new `Core/State/KnownSecrets.cs`; `CrashLog.cs`, `CrashHandler.cs`, `Secrets.cs`, `SudoPassword.cs`; `Ui/Controls/Dialogs.cs`, `ConnectionDialog.cs`; their tests |
| **C** Git in Core | `Git.cs`, `GitClone.cs`, `GitPrompts.cs`; new `GitLimits.cs`, `GitLocks.cs`; `GitTests`, `GitCloneTests`, `GitLimitTests`. New arguments are optional, so the App builds unchanged |
| **D** Servers | `LspServers.cs`, `LspSession.cs`, new `ServerVersions.cs`, `Lsp/Npm/*`, `Core/Files/FreshFolder.cs`; `Nibbles.Core.csproj`; `LanguageServersController.cs`; `scripts/server-versions.ps1`; their tests, `BatchTests` |
| **E** Git in the window | `App/SourceControl/*`, `HistoryController.cs`, `MainWindow.Actions.cs`, `MainWindow.Status.cs`, `MainWindow.SourceControl.cs`; their window tests |
| **F** The rule and documents | `BannedSymbols.txt`, `ProgramRulesTests`, `LayeringTests`; the documents above |

### The versions, looked up and tried 2026-12-28 (A5)

| Server | Version | Checked |
|---|---|---|
| PowerShell Editor Services | 4.7.0, 20,484,361 bytes | SHA-256 `5084f0326cc88539e9d880b08f6c52ce5be4672bb8ecee8921e35f8895a6b9d7`, computed from the download; GitHub shows the same for the asset |
| `bash-language-server` | 5.8.1 | 36 packages, needs Node 20 |
| `yaml-language-server` | 2.0.0 | 21 packages, needs Node 22.13 |
| `vscode-langservers-extracted` (JSON) | 4.10.0 | 33 packages |

- Every package in the three locks has a SHA-512 and comes from `https://registry.npmjs.org`. `npm ci --ignore-scripts --omit=dev` installed all three.
- **Tried on Windows in a scratch folder** (Node 24.20), each started from a folder of its own with `NoDefaultCurrentDirectoryInExePath` set:
  all four started and answered for a file's symbols; PowerShell, YAML and JSON also reported the fault in it. Bash reports faults through
  ShellCheck, which is not on this computer, so that was not seen. Linux was not tried.
- **One package has an install script:** `core-js` (JSON's), read whole: it only prints a request for donations. The lock files' test names it
  as the one allowed.
- **`npm audit`** names faults in packages under two servers, and none under YAML's. JSON's are in its Markdown part, which the JSON server
  was seen not to load. Bash's are `zod` (reads the server's settings, which Nibbles gives) and `minimatch` (reads the patterns of a project's
  `.editorconfig`): at worst that server hangs or runs out of memory. The versions its makers chose are kept; forcing the mended `zod` would
  put a new major version under it. The server started with both forced, so that stays open to us.
- The note before installing also says which Node is needed, and an older one is told of before anything is fetched.

### Open points

1. ~~The build's downloads need the owner's yes.~~ Given 2026-12-28 (A5).
2. No switch for Stop (above), if the owner reads the rule more strictly.
3. Not yet tried, to be seen in the build: that `node` started by a shim, and what a server starts, heed
   `NoDefaultCurrentDirectoryInExePath`; that no server needs an install script; the servers run from Nibbles' own folder.

## Plan

The groups are the Design's, with their files. One worker each; the main session commits each group once it has read its diff.

| Step | Groups | Where | Begins when |
|---|---|---|---|
| 1 | A and B, side by side | A in the checkout, B in a worktree of its own (`wip/ps-b`) | now |
| 2 | C and D, side by side | the same way (`wip/ps-d`) | A and B are in; D also needs the owner's yes to its downloads |
| 3 | E | the checkout | C is in |
| 4 | F, then the whole suite on Windows and in WSL, the review | the checkout | all are in |

- `LayeringTests` goes with A, not F, if the Terminal's new reference to Core needs its row changed: each step must leave the tests passing.
- A leaves every caller working as before; C and D move Git and the servers onto the starter.

**As built, where it differs from the Design**

- A: the lookup is `ProgramPaths` (`Find`, `Batch`), not `Programs`: a class named as its namespace cannot be reached from the rest of Core.
  A cancel throws `ChildEndedException` too. Started as administrator with no path given, Nibbles leaves Windows' system folder, as it leaves
  its own, or nothing there would be found.
- B: one entry holds at most 100 errors, and a message is searched up to 16,384 characters; the rest is left out, and says so.
- A: the Linux watcher's script took the line ends of the machine it was built on, so a package for Linux made on Windows ended nothing. It is
  now always Linux's (`LifelineTests`), and the Linux tests are run from a copy with Windows' line ends.
- C: a limit is counted by `GitLimits.Clock`, over all the commands of one change; `GitLimits.SearchPath` is for tests. A clone runs in the nearest
  folder there is above its target. The names a host takes before a token (`git`, `oauth2`, `x-access-token`, `x-token-auth`) are not masked. A
  lock is said to be "most likely" the ended command's: another Git could have made it meanwhile.
- D: npm has no limit: it says nothing until it is done, and gives up on a dead network by itself. A PowerShell download in which nothing
  arrives for 60 seconds is given up. JSON's lock asks for Node 22 only by its Markdown part; it is asked for all the same.
- E: only a fetch, pull, commit and what sends can be stopped; any other change has Git's limit, and a second one is refused, saying which is
  running. One that sends says it may have reached the server when it is ended by its limit too. Closing the window does not stop Git at
  once: it ends with Nibbles (the last window), and what was to be sent after a commit is not. The bar over the panel is a new shared
  control, `PanelNotice`. A read that was too slow keeps what was there, and says so with Try Again.
- F: `Shells.Program` is gone; `ProgramPaths.Find` is the one lookup. `setsid` is looked for in the system's own folders alone. A rule holds that
  a shell's script written as a raw string is given Linux's line ends.

## Review

2026-12-28, `main...0c5e2b8`. **Fail**: findings 1 to 4 are to be mended before the items they name are ticked. "Proved" means seen by
running it, in a scratch copy of the branch or with a scratch program on the Release build of Core; "read" means from the code alone.

**Findings, the most serious first**

1. **Commit and Push can push another folder's repository.** `ChangesPage.cs:456` starts the push as a second job, and
   `SourceControlController.cs:283` takes whichever repository is open by then. Proved with a window test: folder B is opened in the same
   window while A's commit runs, and B's commits, which nobody asked to send, arrive on B's server. A's status also decides whether an
   upstream is set. `main` has the same fault by reading, but it is in the code this change rewrote. The push must keep the commit's
   repository, or not run once the folder has changed. No test has this.
2. **R1: the open folder stays on the PATH that Git's own children are given.** `ChildProcesses.cs:178` takes out the folder the child *runs
   in*, not the open one, against the Design ("a PATH of the entries `Find` would use"). The two differ for a clone (`GitClone.cs:55`; the
   filtered path of line 40 is used only to find Git) and where the open folder is inside the repository (`Git.cs:783` runs at its root).
   Proved for both, with the open folder on the PATH: Git ran an `ssh.exe` planted there. Hooks and credential helpers are looked up the same way.
   `A_git_planted_in_the_open_folder_does_not_clone` checks Git alone.
3. **R4: a browser that Git's sign-in opens is ended with Nibbles, or by Stop.** What a child opens is in its job
   (`ProcessFamily.cs:209`, no breakaway) or, on Linux, its process group. Proved on Windows with a harmless program: opened through the shell
   by a child that had already ended, it was gone once the host ended. So where a credential manager opens a browser that was not
   running, closing Nibbles, Stop or the 10 minutes should close that browser with all its tabs; not tried with a real browser. R4 and
   `CHANGELOG.md` say the browser is left alone. Mend it, or put it to the owner and change both.
4. **R8, R9: a second copy of Nibbles deletes an install under way in the first.** `FreshFolder.cs:42` clears every `.new-*` beside the
   server, and "being installed already" (line 15) is known only inside one process. Proved with two processes: the first one's folder went,
   and what it wrote afterwards was put in place without the file it had written before. A server can so be called installed with packages
   missing. It needs a lock that both processes see.
5. **R6: a commit that was made is told as stopped.** `Git.cs:271-293`: Stop, or the limit, during a post-commit hook or the `gc` now kept in
   the foreground comes after the commit exists. Proved with a post-commit hook: "Git was stopped.", and the commit is in the log. The message
   stays in its box, and nothing says a commit was made, as a stopped push does. Compare HEAD before and after, or say it may have been made.
6. **R7: two forms of address are not masked.** `KnownSecrets.cs:293-300`: a password of digits up to a slash (`https://me:12/34@host`) and one
   with a space (`https://me:pa ss@host`) are written whole. Proved with `Mask`. A clone's address registers the second but, by reading, not the first
   (`GitClone.cs:109` ends at the first slash).
7. **The rule test holds less than `docs/engineering-rules.md` says.** "Naming the open folder" is marked **(test)**, but
   `ProgramRulesTests` passes a `ProgramPaths.Find("git")` that names none (read). Findings of the kind of 2 would come again unseen.
8. **A stop that comes too late for the commit has no test** (`ChangesPage.cs:450`). By reading it is right: the push is not begun, and
   the bar says so. Taken out, every test would still pass.

**For the owner to know:** closing the last window while a commit or push runs now ends it half way, without asking, and a lock it
leaves is told by nobody. That is R4 as written; before, Git went on to its end.

**The items**

| Item | Its evidence |
|---|---|
| R1 | Does not hold: finding 2. The lookup itself does, and every caller in `src` names the open folder |
| R2 | Holds on Windows. A bare `nibbles-cannot-ask` planted in the current folder was not run by Windows' `ssh-keygen` either (proved) |
| R3 | Holds for starting and for reading the PATH; finding 7 |
| R4 | Holds for Git, servers and installs; the browser does not (finding 3). A Nibbles killed between a child's start and its being held leaves that child: accepted in the Design for Windows, true of Linux too |
| R5 | Holds; pictures looked at |
| R6 | The limits, Stop and locks hold; finding 5, and finding 1 beside it |
| R7 | Holds for what is registered; finding 6 |
| R8 | Holds: the checksum is compared before anything is unpacked; finding 4 |
| R9 | Holds on Windows; finding 4. The real install was not run on Linux |
| R10 | Holds; both questions' pictures name the version |
| R11 | Not yet: Linux was still running, findings 1 to 6 have no test, and no item was taken out here to see its test fail |

**Counts:** the Release build of the copy, 0 warnings and 0 errors. Unit evidence 94 of 94 twice, after a first run in which 2 failed while a window
test ran beside it: `ProgramsTests.A_limit_on_silence_leaves_a_program_that_talks_and_ends_a_silent_one` (waited in vain for a line) and
one whose name was not kept. A likely cause, not measured: the FakeProgram's `talk` deletes its file while the test may still hold it,
and ends on the error. It belongs in `tests/FLAKES.md`. `GitLimitTests` 52 of 52, `GitStopTests` 18 of 18, the rules, layering, secrets and install window tests 41 of 41.

**Not checked:** the whole suite (the main session's); anything on Linux but by reading, the watcher and `setsid` included; the opt-in
network test; the lock files' contents beyond their test; a real credential manager or browser.

**After the review** (2026-12-28, the main session). Each test named was seen to fail with its mending taken out, in a scratch copy.

1. Mended: a push begun by a commit goes to the commit's repository (`GitJob.For`), whatever folder is open by then.
   `GitStopTests.Commit_and_Push_pushes_what_it_committed_though_another_folder_was_opened_meanwhile`
2. Mended: `ChildProcesses` is told the open folder by every caller and takes it off the PATH too.
   `GitCloneTests.What_a_clone_starts_in_turn_is_not_looked_for_in_the_open_folder`,
   `GitLimitTests.What_Git_starts_in_turn_is_not_looked_for_in_the_open_folder_inside_the_repository`
3. Settled by the owner (A6): what Git leaves open once it has ended by itself is let go of (`ProcessFamily.LetGo`). Not covered, and told
   to the owner: Stop, a limit or the end of Nibbles during the sign-in may close a browser it opened.
   `LifelineTests.What_Git_opened_and_left_goes_on_after_Nibbles_once_Git_ended_by_itself`
4. Mended: a file held open beside the folder, which the system lets go of when its Nibbles ends, keeps other copies out.
   `FreshFolderTests.A_folder_another_Nibbles_is_filling_is_left_to_it_until_it_has_ended`
5. Mended: HEAD is compared before and after. A commit that was made is told as made, its message leaves the box, and nothing is pushed.
   `GitLimitTests.A_commit_ended_after_it_was_made_says_that_it_was_made`
6. Mended for the forms found. A host and its port look like a user and a password, so `host:8080/users/a` before an `@` is hidden as
   well: a report loses that much. Not caught where the address is not a clone's: a password with both an `@` and, after it, a space;
   and one that begins with digits only and has two spaces or more.
   `KnownSecretsTests.The_user_and_password_of_an_address_are_hidden_registered_or_not`
7. Mended by the compiler: the open folder is asked for by `Find`, `Batch`, `RunAsync`, `Start` and `StartApart`, with no default.
8. Mended: `GitStopTests.A_stop_too_late_for_the_commit_does_not_push_and_says_the_commit_was_made`

### The recheck (2026-12-29, `0c5e2b8..ace59d6`)

The reviewer's verdict: pass with findings. All eight are mended; these came of the mending or beside it.

- **A. Mended:** a branch switched to while a commit ran, and then a stop, was told as a commit that was made, and the message was lost. The new
  commit's parent and message are looked at now, and in doubt the message is kept.
  `GitLimitTests.A_branch_switched_to_while_a_commit_ran_is_not_told_as_the_commit`
- **B. Mended in part:** what was chosen for a folder opened during a Commit and Push is kept
  (`GitStopTests.Commit_and_Push_pushes_what_it_committed_though_another_folder_was_opened_meanwhile`). Left: "Pushing…" and a failed push
  show in the panel of the folder that is open now, without the other's name; and closing the window during the commit pushes nothing and
  says nothing.
- **C. Mended:** a lock file that cannot be opened is named. `FreshFolderTests.A_file_in_the_way_that_cannot_be_opened_is_named`
- **D. Left:** a password with an `@` and, after it, a `/` is not hidden, a clone's address included. Git cannot use such an address.
- **E. Mended by the compiler:** `Shells`, `Ssh`, `FileManager`, `LspServerKind`, `GitClone` and `TerminalSession` ask for the open folder too.
- **F. Mended in part:** Stop ends the look at HEAD before a commit. After a stop it is looked at once more, which a folder that does
  not answer can hold for up to a minute.

## Audit

Commits: `c21a7aa..7dc4c0f` on `fix/programs-and-secrets`. After `7dc4c0f` only documents changed.

- **Windows, Release, the whole suite in five parts at once** (`7dc4c0f`, 2026-12-29): 2,158 passed, 60 skipped, none failed.
- **Linux (WSL, Ubuntu 24.04), the same** (`7dc4c0f`, 2026-12-29): 2,205 passed, 13 skipped, none failed. The server windows' tests ran after
  the others, as beside them they hang (older than this work, `tests/FLAKES.md`).
- **Each test seen to fail without its item:** done for the six findings the review proved, for the recheck's A, B and C, for the browser and for the watcher's line ends. For
  the other items no one took the code out: their tests were read by the reviewer, not seen to fail.
- **In the running app** (Windows, a scratch data folder and repository, 2026-12-29): a commit whose hook never ends shows "Committing…" with
  Stop; the status bar's item stopped it at the first click, the bar said that the commit had already been made, and the box was
  empty. With another such commit under way Nibbles was killed: Git, its child and the hook's shell were gone within 2 seconds.
- **For real, by hand** (Windows): all four language servers installed at their versions, and started (`ServerNetworkTests`).
- **Not checked:** a real browser or credential manager in a sign-in; the real server installs on Linux, and Nibbles run by hand there; Bash's
  faults, which need ShellCheck; the recheck's mending, which the reviewer has not seen; two computers sharing one data folder.
- **Known and left:** two odd forms of a password in an address are not hidden unless the address was a clone's (After the review, 6). Closing
  Nibbles while a commit or a send runs ends it half way without asking, and a lock it leaves is not told: R4 as written. The recheck's B, D and F say
  what is left of them.
