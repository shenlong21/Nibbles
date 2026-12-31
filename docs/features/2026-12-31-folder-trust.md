# Trusting a folder

status: approved
path: full
branch: feature/folder-trust

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-28) "I write group 1's ledger for your approval, leaving folder trust for last": of the known faults, this one is last
  ([the group before it](2026-12-28-programs-and-secrets.md), A3).
- A2 (2026-12-31) "write the trust ledger", to: "Me look how Passenger does trust, then write ledger for your OK, no code yet?"
- A3 (2026-12-31) "Approve all six": the six questions as recommended, and with them the requirement; the design is next, no code yet.

## Requirement

Approved by the owner: 2026-12-31 ("Approve all six"), with the recommendations as the answers

The recommendations below are the answers. What is behind each item is
in the local audit (`reference/`), as the working agreement asks.

**What waits for trust**

- [ ] R1 Until a folder is trusted, Nibbles starts no Git command in it: not as it opens, not as its files change, not from a command (A1) (Q1)
- [ ] R2 Until a folder is trusted, no language server is started for it (A1) (Q2)
- [ ] R3 Reading, editing, saving, searching, the Explorer, earlier versions of files and servers over ssh work the same, trusted or not (A1)
- [ ] R4 A rule test fails where Git or a language server can be started for a folder without asking whether it is trusted (A1)

**The question**

- [ ] R5 A folder not yet answered for asks once, in a dialog that names it and says what trusting lets run: Trust, Trust Parent Folder, Open Without Trusting (A1) (Q3)
- [ ] R6 It is asked when it first matters: as a folder in a Git repository opens, or as a language server would first start. A folder of plain text files asks nothing (A1)
- [ ] R7 Enter answers nothing. Escape, or closing the dialog, leaves the folder untrusted, and it is asked again at its next open (A1)
- [ ] R8 Trust takes in every folder below. Where the folder is inside a Git repository it is the whole repository that is trusted, and the dialog says so (A1)
- [ ] R9 Trust Parent Folder is not offered where the parent is a whole disk, the home folder or a folder that holds it (A1)

**After the answer**

- [ ] R10 Trusting starts what waited, at once and with no restart, in every window on that folder (A1)
- [ ] R11 In an untrusted folder Source Control says why it is empty and has a button to trust; so does the notice over a file whose language server waits (A1)
- [ ] R12 Both answers are kept from one run to the next. A list that cannot be read trusts nothing, and is not written over (A1)
- [ ] R13 Settings lists the trusted folders and those answered with a no, and takes either back. Trust taken back ends that folder's language servers and running Git commands (A1)
- [ ] R14 Two paths to one folder (a link, another case on Windows) are one folder; a link inside a trusted folder does not make the place it leads to trusted when that is opened (A1)
- [ ] R15 The feature has one switch in Settings, on by default, whose words say that with it off every folder is trusted (A1) (Q6)
- [ ] R16 Each item has a test that fails without it, and the whole suite passes on Windows and on Linux (A1)

**What it does not promise.** What the person starts themselves is theirs: a terminal and whatever its shell runs, and a script they
run (Q4). Trust is about what Nibbles starts unasked.

## Questions

- Q1 Git in an untrusted folder: none at all, or a guarded one as Passenger has (status and diffs shown, with the repository's own
  programs held back)? — recommendation: none at all. Passenger's guard is a list of every Git setting that can name a program, over 300
  lines, and must be kept up with each Git version; one missed is a hole. Without it: no changes, branch or marks beside lines
  until the folder is trusted. — answer: as recommended (owner, 2026-12-31)
- Q2 Language servers in an untrusted folder: none, or as today? — recommendation: none. What each of the four takes from a folder has not
  been tested, and a later server (C#, Java) does run a project's code. Colours stay; completion, hover and problems wait. — answer: as recommended (owner, 2026-12-31)
- Q3 The question as a dialog, or as a banner that can be left? — recommendation: a dialog, as Passenger's. The answer decides what the window
  shows, and a banner sits over a file, which a folder just opened may not have. — answer: as recommended (owner, 2026-12-31)
- Q4 Running a script from an untrusted folder: let it run, or ask for trust first? — recommendation: let it run. The person chose that
  file and pressed Run; asking there too teaches them to click Trust. — answer: as recommended (owner, 2026-12-31)
- Q5 Folders already used, and clones made with Nibbles: trusted, or asked once like any other? — recommendation: asked once. Having opened a
  folder before is not having trusted it, and a fresh clone is the very case this is for. After the update that is one question for
  each repository; Trust Parent Folder answers for all of them kept in one place. — answer: as recommended (owner, 2026-12-31)
- Q6 A switch that turns this off, as the rule for features has it, though it guards? — recommendation: yes, with the plain words of R15.
  Someone who opens only their own work can then be left alone. — answer: as recommended (owner, 2026-12-31)

## How Passenger does it

Read at `ee4c5b4af` (`Core/WorkspaceTrust.cs`, `App/WorkspaceTrustDialog.cs`, `Vcs/UntrustedGit.cs`, `Settings/TrustedFoldersTable.cs`):

- One answer a folder, taking in all below it; a folder in a repository is answered for by the repository's top, which Passenger
  finds by reading the disk, not by asking Git. The home folder and a disk's root are never taken for one.
- The dialog has the three answers of R5. No key gives trust. A no is kept too, and the nearest answer holds.
- A guarded Git runs in an untrusted folder, and reaches no remote (Q1).
- Settings lists the folders and takes one back.

Not taken: the trust a solution lends to projects beside it, the rules for agents, and the guarded Git if Q1 is answered as recommended. The
choices go in `docs/passenger-decisions.md` once answered.

## Design

**For the owner first.** One item cannot be met as written (O1, at the end): R8's "whole repository", and "every folder below",
where that is the home folder or a whole disk. Three items are read as follows, and the owner may say otherwise:

- **R1, a clone:** Git runs in Nibbles' own folder and is given the target's full path, so it runs in no folder of the person's and asks nothing.
  The clone is asked about when it is opened (Q5). Cloning *from* a folder on this computer is Git at work there: that one asks first.
- **R6, a file from elsewhere:** a file outside the window's folder is judged by its own folder, and may ask for that one.
- **R7:** Enter answers nothing even with a button focused. Space presses the focused button, so the keyboard still reaches all three.

### The parts

| Part | Where | What it does |
|---|---|---|
| `TrustPlace` | Core, new `Trust/` | What is asked about for a folder: its real path, the repository's top if any, and the folder an answer covers. Read from the disk alone |
| `TrustAnswers` | Core `Trust/` | The yeses and noes as a value: the nearest answer, adding, taking away. No disk |
| `TrustedFolders` | Core `Trust/` | The one keeper, any thread: answers in force and on disk (`trust.json`, a `KeptFile`), `Look(folder)`, `Answer`, `TakeBack`, `Changed` |
| `TrustGrant` | Core `Trust/` | Leave to start programs for one folder. Only `TrustedFolders` makes one. Its `Ended` token is cancelled when the trust goes |
| `AppFeatures.FolderTrust` | Core | The switch (R15) |
| `FolderTrustController`, `IFolderTrustHost` | App, new `FolderTrust/` | One for the process, held by `WindowsController` as the updates are: which question is shown, where and when |
| `TrustDialog`, `FolderTrustWords` | App `FolderTrust/` | The question (a `DialogWindow` with `Dialogs.WithFooter` and `Buttons`) and every word of the feature |
| `ListSetting<T>` | Core `Preferences/`, its editor in Ui's `SettingEditors` | Shared: a Settings row that lists things kept elsewhere, each with a detail and a button, with words for none (`ListRow.Marked`) |

`WindowsController` takes a `TrustedFolders` as it takes settings and a session: a test gives its own. A Nibbles that runs apart reads the
list, keeps nothing, and its answers hold for that run.

### The gate (R1, R2, R4)

- **It stands in the types.** `Git.OpenAsync` and `InitAsync` take a `TrustGrant` in place of a folder, and `LspSession.StartAsync` takes one too.
  An untrusted folder has no grant, so a controller that forgets to ask does not compile. `GitClone.CloneAsync` takes the `TrustedFolders`,
  for an address that is a folder here.
- **A `Git` keeps its grant** and looks at it in `RunAsync`, the one method every command passes, so a `Git` still held by the History window or a
  panel starts nothing once the trust is gone.
- **`LspHub` asks before it starts or joins a server**, ahead of its test stand-in. It needs a grant for the window's folder and one for the file's
  folder; the session ends when either does. A new `LspState.Untrusted` is what the notice reads. A server not installed is `Missing`, as today.
- **`TrustRulesTests`** reads `src` and the built Core, and fails where: a file not on its list calls `ChildProcesses.RunAsync` or `Start` (the
  list has each caller with its reason); a method of `Git` or `LspSession` that makes one takes no grant; `git` is looked up for running outside
  `Git` and `GitClone`; a `TrustGrant` is made outside `TrustedFolders`, or a `TrustedFolders` outside `WindowsController`.

### Which folder is asked about (R8, R9, R14)

- **The top** is the nearest folder upward with a `.git` folder, or a `.git` file (a worktree, a submodule) that names one. Nearest, where Passenger
  takes the outermost: a clone kept inside another repository is asked about by itself. A worktree or submodule is answered for by its own
  top; where its history is kept elsewhere, the dialog names that place.
- **Git is held to that top:** it is told not to look above it (`GIT_CEILING_DIRECTORIES`), and a top it names elsewhere is refused unless that is
  trusted too. No top found means no repository: Git is not started to find out, in a trusted folder either.
- **Paths:** `Paths.Real` first, then `Paths.Within` and `Same`. The real path is what is kept, shown and compared; if the folder was opened by
  another name, the dialog shows both. So a link inside a trusted folder is judged by where it leads. The disk is read off the window's thread.
- **The nearest answer holds.** A folder is trusted when the nearest answer over it *and* the nearest over its top are yes. A yes given to a folder
  that later comes to be inside a repository therefore asks again. A folder that is not there is not trusted.
- **Trust Parent Folder** adds a yes for the parent and removes a no on the folder asked about. Noes given to its neighbours stand.

### The question (R5 to R7)

- **When.** A window opening a folder asks once Git is installed and a top is found. An editor asks when its server is installed and would start.
  A `.git` that appears while the folder is open asks nothing by itself: the panel offers the button.
- **At start** the window is shown first, with its tree and restored tabs, all readable. Then the question opens over it, and that window takes no
  other input until it is answered; other windows do. Nothing has been started. Tabs that need the same folder are one question; the
  window's folder comes before a file's from elsewhere, which is not asked about after a no to the first.
- **Several windows.** The question shows in the window in front; one behind asks when it comes forward and has no other dialog open. Windows with the same
  top share one question. An answer given anywhere closes or drops each question it settles, and `Changed` reaches every window.
- **Focus** starts on the text, not a button. A close by any way (Escape, the window closing) is "not now": held in memory for the windows
  that were waiting, until one opens the folder again.
- **It says** the folder's name and path, that Trust covers the whole repository or all below, that Git (with what the repository sets up for it) and
  language servers may then run, and that without trust files are still read, edited and saved. The parent is named.
- **A window with no folder** judges each file by its own folder. Untitled files are Nibbles' own and ask nothing there.

### After the answer (R10 to R13)

- **Order:** an answer is written, then put in force. A crash before the write asks again; after it, the answer is kept. If the disk refuses,
  the answer still holds for this run and the person is told; for trust taken back, that it will be trusted again at the next start.
- **Trusted:** each window hears `Changed`, reads its repository, and restarts servers for its `Untrusted` tabs (`RestartLanguage`).
- **Untrusted:** Source Control shows `EmptyState.Offer` with why and **Trust Folder…**, which opens the same question. The file's `Banner` has the same button.
  The branch button and Branches… offer only that. Git's commands are off as with no repository, `Needs` giving the reason; the History window says it for
  commits. No marks beside lines or in the Explorer. A new `AppAction`, Trust Folder…, shows while the open folder is untrusted.
- **Create Git Repository** in an untrusted folder asks the question first and goes on only after Trust.
- **A damaged list** is set aside as `.bad`, a held one is left alone and answers hold for this run (`KeptFile`); both trust nothing and are told in the
  start notice, as for the session. An entry that is empty or no full path is dropped, and never matches anything.
- **Settings:** the list and the switch stand on the Version Control page. Each entry says Trusted or Not trusted, with Forget. A forgotten folder that is open is untrusted
  at once, with the button and no question; it asks at its next open. A yes above it still holds, and the row says so.
- **Taking back while Git works:** if a commit, pull, push or the like runs under that trust, a `Dialogs.ConfirmAsync` first names it and the window. Then the
  grant's token ends servers and Git at once, by the way Stop uses. Source Control says that Git was stopped because trust was taken back, that a push may have
  reached the server, and names a left lock. No further Git runs to tidy up, so files ticked for a commit may stay staged; that is said too.

### The switch (R15)

- **Off:** `Look` gives a grant for every folder; no question, list, button or command shows, an open question closes, and what waited starts. The answers stay on disk.
- **On again:** grants with no yes behind them end at once, after the same confirmation. Open folders get the button, not a question over Settings.

### What stays as it is

The terminal, Run, Run on a server, ssh and installing a server need no grant (Q4): the person starts them, and an install works in Nibbles' own folder.
Nibbles runs no Git on their behalf. Git run in the terminal changes the folder, which only has the window look again, through the gate.

### Tests that open repositories

There is no "trust everything" in the shipped code. `tests/Shared` gets a helper that makes a `TrustedFolders` over a temporary file and gives the ordinary
Trust answer; unit tests take their grant from it. `Rig` answers for its own folder the same way, and `Rig` with `trusted: false` is for this feature's tests.
The programs a test starts for itself are not Nibbles'.

### What shows each item

Unit tests in `tests/Nibbles.UnitTests`; window tests in `Window/FolderTrustTests`. "Fake git" is the tests' stand-in that writes down each start.

| Item | Shown by |
|---|---|
| R1 | Window: open, refresh, a file changed, each Git command and the branch button, with the fake git never started. Unit: a clone's working folder; a local source asks |
| R2 | Window: a stand-in server is not made, for a file inside, a file from elsewhere and a window with no folder |
| R3 | Window: edit, save, find, Explorer and Local History in an untrusted folder; the server file tests pass with `trusted: false` |
| R4 | `TrustRulesTests`, with samples it must catch and let through |
| R5 | Window: the three answers and their words; pictures of the dialog, plain and in a repository, light and dark |
| R6 | Window: text files ask nothing; restored tabs give one question; a server not installed gives none |
| R7 | Window: Enter on each button, Escape, the close button, the window closed; then opened again |
| R8 | `TrustPlaceTests`: top, subfolder, worktree, submodule, nested clone, no repository; Git held to the top |
| R9 | `TrustPlaceTests`: disk, home, a folder over home; window: the button is absent |
| R10 | Window: two windows, one question; the stand-in server and fake git start in both |
| R11 | Window: panel, banner, branch button; a picture of each of the first two |
| R12 | `TrustedFoldersTests`: both answers read again; damaged, held, wrong kinds, an empty entry; a write refused |
| R13 | Window: Forget for a yes and a no; a held push ended and told. Unit: an ended grant starts nothing, the `reset` after a commit included. A picture of the list |
| R14 | `TrustedFoldersTests`: a link to a folder and out of one (a junction on Windows), another case on Windows, two cases as two folders on Linux |
| R15 | Window: off, on again with folders open; `FeatureRulesTests` |
| R16 | The review's whole run, and the suite in WSL, as this touches programs and paths |

`docs/passenger-decisions.md` gets: no guarded Git, the nearest top, a neighbour's no that stands, a worktree answered for by itself, Forget in place of a tick box.

### Risks and open points

- **O1, needs the owner: the home folder and whole disks.** Some people keep their home folder itself in Git. By R8, trusting any folder in it would trust everything in the
  home folder, Downloads included, and so would opening the home folder and pressing Trust. Recommendation: an answer never covers all of the home folder, a folder over it
  or a disk. Opened itself, such a folder is trusted alone, without what is below. A folder inside a home that is a repository is trusted with what is below *it*;
  Git then works on the home repository, and the dialog says so.
- **O2, for the build to check:** a server working on a trusted folder may read files a trusted folder links to. Trust is about starting programs, not each file they read.
- **O3, for the build to check:** a relative address typed in Clone is made full against the target's parent, now that Git runs elsewhere.
- **Accepted:** trust goes by path, so another folder put at a trusted path is trusted. A no inside a trusted repository holds when that folder is opened, not for what Git
  does from the outer one. A Windows short name (`PROGRA~1`) or a mapped drive counts as another folder: it asks again, and a no given by one name is not seen by the other.
  A Nibbles running apart does not hear trust taken back in the other.

## Plan

## Crash check

## Review

## Audit
