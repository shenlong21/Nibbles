# Programs, downloads and the crash log

status: building
branch: fix/programs-and-secrets

## Asks

- A1 (2026-12-28) "what are all the bugs that are in the backlog or in the audit? we are going to address them first."
- A2 (2026-12-28) "Start with security", the first group of the list given in answer: how Nibbles starts and ends programs, what it
  downloads, and what `crash.log` keeps.
- A3 (2026-12-28) "I write group 1's ledger for your approval, leaving folder trust for last"
- A4 (2026-12-28) "Approve, limit all Git": "Same, but fetch, pull, push and commit get a time limit as well as Stop"
- A5 (2026-12-28) "Yes, download them": "I fix versions and checksums, then test all four in a scratch folder"

This ledger says what is to hold. What is behind each item is in the local audit (`reference/`), as the working agreement asks.
Trusting a folder is not in it: it gets a ledger of its own, last.

## Requirement

Approved by the owner: 2026-12-28 ("Approve, limit all Git"), with the recommendations as the answers but for Q2

**Starting programs**

- [ ] R1 (A2) Every program Nibbles starts is started by its full path, found one way. The folder that is open, and the one Nibbles
  runs in, are never looked in for it.
- [ ] R2 (A2) The same holds for what a batch file goes on to start: npm, and a language server the person installed themselves.
- [ ] R3 (A2) A rule test fails where a program is started, or looked for on the PATH, anywhere but in that one place.

**Ending programs**

- [ ] R4 (A2) No Git command, language server or install that Nibbles started runs on after Nibbles has ended, however it ended: closed,
  crashed or killed. What a person starts in a terminal, and the file manager and browser, are not touched by this.
- [ ] R5 (A2) A Git command that only looks (status, diff, log) is ended once it passes a limit, and the window says so and can try again (Q1).
- [ ] R6 (A2, A4) A fetch, pull, push or commit can be stopped by the person, and is ended by itself after 10 minutes (Q2). Every other
  Git command that changes something has the same limit. A clone, which has its Stop already and can rightly take longer, is ended
  after 10 minutes in which Git said nothing. The window says what was ended and why, and whether a lock file was left behind; it
  never deletes one by itself.

**The crash log**

- [ ] R7 (A2) `crash.log` never holds a password or passphrase given to Nibbles, or the user and password written in an address. The error's
  kind, where it happened and the rest of its words stay, so that a report is still of use (Q3).

**Downloads**

- [ ] R8 (A2) PowerShell Editor Services is installed at a version Nibbles names, and is unpacked only if its SHA-256 is the one Nibbles holds. If
  it is not, nothing is installed and the person is told.
- [ ] R9 (A2) The Bash, YAML and JSON servers are installed at versions Nibbles names, with everything they depend on, each checked by npm
  against a lock file that ships with Nibbles.
- [ ] R10 (A2) What installing says before the person agrees names the version. Servers already installed go on working (Q4).

**All of it**

- [ ] R11 (A2) Each item has a test that fails without it, and the whole suite passes on Windows and on Linux.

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
| credential-cache daemon | Lives on between commands, ends with Nibbles; the password is asked again. One the terminal started is not touched |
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
- Left for E: `ShowMessages`, `Amend` and `ReadCommits` now meet a `GitEndedException` with nothing to catch it, and `Read`, `ChangeOnAsync`,
  `ReadMarksAsync` and `ReadFilesAsync` read it as "nothing there".
- Left for F: `Shells`, `Ssh` and `FileManager` name the open folder to `Find`.
- Left for F: `THIRD_PARTY_NOTICES.md` names `Core/Programs` for Passenger's adapted code.

## Review

## Audit
