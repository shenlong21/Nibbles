# Trusting a folder

status: done
path: full
branch: feature/folder-trust

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-28) "I write group 1's ledger for your approval, leaving folder trust for last": of the known faults, this one is last
  ([the group before it](2026-12-28-programs-and-secrets.md), A3).
- A2 (2026-12-31) "write the trust ledger", to: "Me look how Passenger does trust, then write ledger for your OK, no code yet?"
- A3 (2026-12-31) "Approve all six": the six questions as recommended, and with them the requirement; the design is next, no code yet.
- A4 (2026-12-31) "Approve the home rule", to: no answer ever covers all of the home folder or a whole disk (the design's O1). Then the
  build plan, no code yet.
- A5 (2026-12-31) "Start step 1": the worktree, and the plan's groups A and B; then it is shown to the owner.
- A6 (2027-01-01) "Start step 2": the plan's groups C and D, the two gates; then it is shown to the owner. No dialog yet.
- A7 (2027-01-01) "Start step 3": the plan's group E, the dialog and the rule test; then pictures are shown to the owner. No Settings list yet.
- A8 (2027-01-01) "Start step 4": the plan's group F: the buttons, the file notice, the Settings list and the warning before trust is taken back; then pictures are shown to the owner.
- A9 (2027-01-01) "Start step 5": the plan's group G: documents, crash check, the whole suite and the review; then the owner is asked before the merge.
- A10 (2027-01-01) "Merge it": into `main` on this computer, marked done there, the worktree and the branch taken away. No push.

## Requirement

Approved by the owner: 2026-12-31 ("Approve all six"), with the recommendations as the answers; R8 as changed the same day ("Approve the home rule", A4)

The recommendations below are the answers. What is behind each item is
in the local audit (`reference/`), as the working agreement asks.

**What waits for trust**

- [x] R1 Until a folder is trusted, Nibbles starts no Git command in it: not as it opens, not as its files change, not from a command (A1) (Q1) — evidence: FolderTrustPlacesTests.Nothing_of_an_untrusted_repository_starts_Git_from_any_place_that_offers_it, GitStopTests.An_untrusted_folder_with_a_repository_starts_no_Git, GitTrustTests
- [x] R2 Until a folder is trusted, no language server is started for it (A1) (Q2) — evidence: ServerTrustTests, LspStopTests.A_server_still_starting_ends_with_its_folders_trust_and_none_starts_without_it
- [x] R3 Reading, editing, saving, searching, the Explorer, earlier versions of files and servers over ssh work the same, trusted or not (A1) — evidence: FolderTrustSettingsTests.An_untrusted_folder_is_edited_saved_searched_and_its_files_made_renamed_and_deleted, FolderTrustSettingsTests.Local_History_in_an_untrusted_folder_keeps_and_restores, FolderTrustSettingsTests.A_servers_file_is_opened_and_saved_from_a_folder_not_trusted
- [x] R4 A rule test fails where Git or a language server can be started for a folder without asking whether it is trusted (A1) — evidence: TrustRulesTests, on Windows and on Linux

**The question**

- [x] R5 A folder not yet answered for asks once, in a dialog that names it and says what trusting lets run: Trust, Trust Parent Folder, Open Without Trusting (A1) (Q3) — evidence: FolderTrustTests.A_repository_asks_as_it_opens_in_words_that_name_it_and_what_trust_lets_run, FolderTrustTests.Each_answer_is_kept_as_what_it_says
- [x] R6 It is asked when it first matters: as a folder in a Git repository opens, or as a language server would first start. A folder of plain text files asks nothing (A1) — evidence: FolderTrustTests.Plain_text_what_is_not_installed_and_a_repository_made_later_ask_nothing, FolderTrustTests.Restored_tabs_that_need_one_folder_are_one_question_and_the_windows_folder_comes_first
- [x] R7 Enter answers nothing. Escape, or closing the dialog, leaves the folder untrusted, and it is asked again at its next open (A1) — evidence: FolderTrustTests.No_key_answers_of_itself_and_Space_presses_the_button_that_has_the_keys, FolderTrustTests.Put_off_keeps_nothing_and_asks_at_the_folders_next_open_and_not_before
- [x] R8 Trust takes in every folder below. Where the folder is inside a Git repository it is the whole repository that is trusted, and the dialog says so (A1, A4) — evidence: TrustPlaceTests, GitTrustTests, FolderTrustTests.The_dialog_says_what_a_repository_in_a_home_folder_covers_and_offers_no_parent
  - No answer covers all of the home folder, a folder that holds it, or a whole disk. Opened itself, such a folder is trusted alone, without
    what is below it.
  - Where the repository is such a folder (a home folder kept in Git), a folder inside it is trusted with what is below *it*. Git then works on
    that repository, and the dialog says so.
- [x] R9 Trust Parent Folder is not offered where the parent is a whole disk, the home folder or a folder that holds it (A1) — evidence: TrustPlaceTests, FolderTrustTests.The_dialog_says_what_a_repository_in_a_home_folder_covers_and_offers_no_parent

**After the answer**

- [x] R10 Trusting starts what waited, at once and with no restart, in every window on that folder (A1) — evidence: FolderTrustTests.Windows_on_one_repository_share_one_question_and_both_start_once_it_is_answered, FolderTrustTests.An_answer_for_the_folder_above_settles_what_waited_without_showing_it
- [x] R11 In an untrusted folder Source Control says why it is empty and has a button to trust; so does the notice over a file whose language server waits (A1) — evidence: FolderTrustPlacesTests.The_panel_says_why_it_is_empty_and_its_button_asks_past_a_not_now, FolderTrustPlacesTests.The_notice_over_a_file_waits_for_the_question_to_go_and_its_button_asks
- [x] R12 Both answers are kept from one run to the next. A list that cannot be read trusts nothing, and is not written over (A1) — evidence: TrustedFoldersTests, WindowNoticeTests.A_list_of_trusted_folders_that_cannot_be_read_is_told_of
- [x] R13 Settings lists the trusted folders and those answered with a no, and takes either back. Trust taken back ends that folder's language servers and running Git commands (A1) — evidence: FolderTrustSettingsTests.Each_answered_folder_is_listed_with_what_was_said_of_it_in_every_Settings_window, FolderTrustSettingsTests.Forget_ends_a_server, FolderTrustSettingsTests.Forget_over_a_push_asks_first_and_Cancel_leaves_it_running
- [x] R14 Two paths to one folder (a link, another case on Windows) are one folder; a link inside a trusted folder does not make the place it leads to trusted when that is opened (A1) — evidence: TrustPlaceTests.A_link_is_judged_by_where_it_leads, TrustPlaceTests.Case_tells_two_folders_apart_only_where_the_disk_does, on Windows and on Linux
- [x] R15 The feature has one switch in Settings, on by default, whose words say that with it off every folder is trusted (A1) (Q6) — evidence: FolderTrustSettingsTests.The_switch_off_starts_what_waited_and_on_again_ends_what_no_yes_is_behind, FolderTrustPlacesTests.With_the_switch_off_none_of_it_shows_and_on_again_it_does, FeatureRulesTests
- [x] R16 Each item has a test that fails without it, and the whole suite passes on Windows and on Linux (A1) — evidence: the Audit: each item's part taken out, Windows on `a8d955f`, Linux on `f9ac263`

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

**Read as follows.** The owner may say otherwise:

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
| `ListSetting<T>` | Core `Preferences/`, its editor in Ui's `SettingEditors` | Shared: a Settings row that lists things kept elsewhere, each with a detail and a button, with words for none |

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
  A no over that place is a no for the worktree or submodule too, unless it was given a yes of its own. With no answer there, it goes by its own.
- **Git is held to that top:** it is told not to look above it (`GIT_CEILING_DIRECTORIES`), and a top it names elsewhere is refused. No top found means no repository: Git is not started to find out, in a trusted folder either.
- **Paths:** `Paths.Real` first, then `Paths.Within` and `Same`. The real path is what is kept, shown and compared; if the folder was opened by
  another name, the dialog shows both. So a link inside a trusted folder is judged by where it leads. The disk is read off the window's thread.
- **The home folder, a folder that holds it, and a disk** are never covered whole (R8). An answer for one is kept as for that folder alone. As
  a repository's top such a folder is not asked for: the folder opened is, and its grant lets Git work at that top.
- **The nearest answer holds.** A folder is trusted when the nearest answer over it *and* the nearest over its top are yes (a top of the kind above aside). A yes given to a folder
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
| R8 | `TrustPlaceTests`: top, subfolder, worktree, submodule, nested clone, no repository; Git held to the top; home and a disk trusted alone; a folder in a home that is a repository |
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

- **O1, settled:** the home folder and whole disks. The owner took the recommendation (A4); R8 has it.
- **O2, for the build to check:** a server working on a trusted folder may read files a trusted folder links to. Trust is about starting programs, not each file they read.
- **O3, for the build to check:** a relative address typed in Clone is made full against the target's parent, now that Git runs elsewhere.
- **Accepted:** trust goes by path, so another folder put at a trusted path is trusted. A no inside a trusted repository holds when that folder is opened, not for what Git
  does from the outer one. A Windows short name (`PROGRA~1`) or a mapped drive counts as another folder: it asks again, and a no given by one name is not seen by the other.
  A Nibbles running apart does not hear trust taken back in the other.

## Plan

One worker a group, in the feature's worktree; the main session reads each diff, runs the group's tests and commits. After every step
the solution builds and its tests pass. Two workers side by side each have their own build output (`-p:ArtifactsPath=...`).

| Step | Groups | Begins when | What stands after it |
|---|---|---|---|
| 1 | A and B, side by side | the owner says build | The answers, their file and the switch; the settings row for a list. Nothing asks yet |
| 2 | C and D, side by side | A is in | The gate: without trust no Git and no language server. No question yet, so this step is never merged alone |
| 3 | E | B, C and D are in | The question, in every window |
| 4 | F | E is in | Every place that offers it, the list in Settings, trust taken back |
| 5 | G, the main session | F is in | The documents, the crash check, `main` brought in, the review |

**A. The answers (Core)**

1. `TrustPlace`, `TrustAnswers`, `TrustedFolders`, `TrustGrant` as the Design has them, the home folder and disks by R8. The home folder is
   given to them, so that a test has its own.
2. `AppFeatures.FolderTrust`, its setting and its switch on the Version Control page, with the words of R15.
3. `WindowsController` makes the one `TrustedFolders` (a test gives its own) and tells of a damaged or held list in its start notice.
4. The tests' helper that gives the ordinary Trust answer; `Rig` uses it, with `trusted: false` to leave it out.

Proves: R12, R14; R8 and R9 but for the dialog.

Files: src/Nibbles.Core/Trust/*.cs, src/Nibbles.Core/Features/AppFeatures.cs, src/Nibbles.App/Settings.cs
Files: src/Nibbles.App/Preferences/Declared.cs, src/Nibbles.App/Preferences/SettingsWords.cs
Files: src/Nibbles.App/Windows/WindowsController.cs, src/Nibbles.App/Windows/WindowsWords.cs
Files: tests/Shared/Trusting.cs, tests/Nibbles.UnitTests/Nibbles.UnitTests.csproj, tests/Nibbles.Tests/Nibbles.Tests.csproj, tests/Nibbles.Tests/Window/Rig.cs, tests/Nibbles.Tests/Window/SettingsWindowTests.cs, tests/Nibbles.UnitTests/TrustPlaceTests.cs, tests/Nibbles.UnitTests/TrustedFoldersTests.cs

**As built (A), for the groups after it**

- `TrustedFolders.Look(folder)` reads the disk: never on the window's thread. It gives the place, the grant (null where not trusted) and the answer
  (null where not yet asked). `Answer` and `TakeBack` say false where the disk did not take it. `Changed` is raised on the thread that made the change.
- C runs Git at the grant's `Top` and starts none where that is null; it never lets Git find a repository by itself.
- A failure as one grant ends stops no other from ending; it is thrown after.
- The switch would keep a list for the whole run: a list made for less (a test's) is let go of with `LetGo`.
- Accepted: the home folder opened by its Windows short name is not known for the home folder. An answer given there holds only for folders opened
  by that name too.
- For E: a `.git` that is itself a link to a folder elsewhere is not named by the dialog as history kept elsewhere.

**B. A settings row that lists things (shared)**

1. `ListSetting<T>` in Core beside `ActionSetting<T>`: its entries (name, detail, the button's words, what it does), its words for none, and
   what tells it that the entries changed. It knows nothing of trust.
2. Its editor in `SettingEditors`; the settings search finds the row. Tested with a list of the test's own. (As built: an entry is its name, wrapped
   whole, the button beside it and the detail under it. `ListRow.Marked` is one line, which cuts a long path. `OptionRow` puts the label level with the first entry.)

Files: src/Nibbles.Core/Preferences/Setting.cs, src/Nibbles.Ui/Controls/SettingEditors.cs, src/Nibbles.Ui/Controls/OptionPages.cs, src/Nibbles.Ui/Controls/OptionRow.cs
Files: tests/Nibbles.Tests/Window/ListSettingTests.cs, tests/Nibbles.Tests/SettingsRulesTests.cs

**C. Git's gate**

1. `Git.OpenAsync` and `InitAsync` take a grant; `RunAsync` looks at it each time and ends with its `Ended`; Git is held to the top found.
2. `GitClone` runs in Nibbles' own folder with full paths, and wants a grant for an address that is a folder here (O3 is checked here).
3. `SourceControlController` and `CloneDialog` get their grants from the window's `TrustedFolders`. Without one there is no repository, as in a
   folder that has none; the words for it are F's.
4. The existing Git tests take their grant from A's helper, the fake program's Git included.

Proves: R1 but for the window's commands, which F shows.

Files: src/Nibbles.Core/SourceControl/Git.cs, src/Nibbles.Core/SourceControl/GitClone.cs
Files: src/Nibbles.App/SourceControl/SourceControlController.cs, src/Nibbles.App/SourceControl/ISourceControlHost.cs, src/Nibbles.App/SourceControl/CloneDialog.cs, src/Nibbles.App/Shell/MainWindow.SourceControl.cs
Files: tests/Nibbles.UnitTests/GitTests.cs, tests/Nibbles.UnitTests/GitCloneTests.cs, tests/Nibbles.UnitTests/GitLimitTests.cs, tests/Nibbles.UnitTests/StagedTextTests.cs, tests/Nibbles.UnitTests/LifelineTests.cs, tests/Nibbles.UnitTests/GitTrustTests.cs
Files: tests/Nibbles.FakeProgram/*, tests/Shared/FakeGit.cs, tests/Nibbles.Tests/Window/LiveMarksTests.cs, tests/Nibbles.Tests/Window/GitStopTests.cs

**As built (C)**

- `OpenAsync` starts no Git where the grant has no `Top`. Git names its tree and its history once, at the opening; either elsewhere than the disk
  shows is refused, in the status bar. Variables inherited from what started Nibbles that name another repository are not passed on.
- Trust taken back is a `GitEndedException` with `TrustTaken`: its own words, and no Git after it, the reset after a commit included, so those
  words say that files may still be staged.
- Clone (O3): every form Git takes for a place here needs that folder's trust, its neighbours ending in `.git` and `.bundle` too. A `file://`
  address that names no folder Nibbles can find is refused. Accepted: a `url.insteadOf` of the person's own settings is not seen.
- For E: nothing hears `Changed` yet, so the panel shows what it last read until the next read. `SourceControlController` holds the status bar's
  words for a folder that is not trusted; F gives them their place.

**D. The language servers' gate**

1. `LspSession.StartAsync` takes a grant. `LspHub` asks for the window's folder and the file's, ahead of its test stand-in, and ends the session
   when either grant ends.
2. `LspState.Untrusted`, which only a server that is installed can come to; `EditorTab` starts it again once trusted. No notice yet.
3. O2 is looked at: what each of the four servers reads and starts in a trusted folder is written down in the local audit, not here.

Proves: R2.

Files: src/Nibbles.Core/Lsp/LspSession.cs, src/Nibbles.Editor/LanguageServers/LspHub.cs, src/Nibbles.Editor/LanguageServers/LspDocument.cs, src/Nibbles.Editor/EditorTab.Language.cs
Files: src/Nibbles.App/LanguageServers/LanguageServersController.cs, src/Nibbles.App/LanguageServers/ILanguageServersHost.cs, src/Nibbles.App/Shell/MainWindow.LanguageServers.cs
Files: tests/Nibbles.UnitTests/LspStopTests.cs, tests/Nibbles.UnitTests/ServerNetworkTests.cs, tests/Nibbles.Tests/Window/ServerTrustTests.cs
Files: tests/Nibbles.Tests/Window/WindowsTests.cs, tests/Nibbles.Tests/Window/NoFolderTests.cs (each trusts its second folder)

**As built (D)**

- A file needs the trust of the window's folder, of the folder it is in, and of the folder it leads to where it is a link.
- A server shared by several files ends when any trust it stands on ends; all its files come to `Untrusted`, and `RestartLanguage` gives those
  still trusted a new one.
- For E: after an answer, `RestartLanguage` every tab. One still `Starting` as `Changed` is raised can come to `Untrusted` just after it: it has
  to be asked again then.

**E. The question**

1. `FolderTrustController` (one for the process), `IFolderTrustHost`, `TrustDialog`, `FolderTrustWords`. When it asks, in which window, one question for
   windows on the same top, and "not now", as the Design has them.
2. An answer reaches every window: Source Control reads again, waiting servers start.
3. `TrustRulesTests`, now that C and D are both in, with samples it must catch and let through.
4. Pictures of the dialog: a plain folder, a repository, a folder in a home kept in Git; light and dark.

Proves: R4 to R7, R10; the rest of R8 and R9.

Files: src/Nibbles.App/FolderTrust/*.cs, src/Nibbles.App/Windows/WindowsController.cs, src/Nibbles.App/Shell/MainWindow.FolderTrust.cs, src/Nibbles.App/Shell/MainWindow.axaml.cs
Files: src/Nibbles.App/SourceControl/SourceControlController.cs, src/Nibbles.App/LanguageServers/LanguageServersController.cs
Files: tests/Nibbles.Tests/TrustRulesTests.cs, tests/Nibbles.Tests/Window/FolderTrustTests.cs
Files: src/Nibbles.App/LanguageServers/ILanguageServersHost.cs, src/Nibbles.App/Shell/MainWindow.LanguageServers.cs, src/Nibbles.Core/SourceControl/Git.cs (`IsInstalled`), src/Nibbles.Editor/LanguageServers/LspHub.cs (`NeededFor`), tests/Nibbles.Tests/Window/ServerTrustTests.cs

**As built (E)**

- No button is the favoured one. "Not now" on the window's folder also holds back the question for files from elsewhere.
- While one window shows the question, another window on the same top shows nothing and can be worked in.
- After trust is taken back, or the switch is turned on again, tabs already open are not asked about.
- Until an answer is taken in, no further question is shown: what it settles must not open and close by itself.
- For F: the controller cannot yet be told to ask. Trust Folder… and Create Git Repository need that, past a no or a "not now", and to hear
  the answer.
- Proved in part: a tab still starting as the answer comes is tried with a stand-in window, not by the race itself.

**F. Where it is offered, and taking it back**

1. The Source Control panel, the branch button and Branches…, the History window, the notice over a file, and the Trust Folder… command. Create Git
   Repository asks first. Git's commands say why they are off.
2. The list on the Version Control page, with B's row; Forget. The row's note stands close under the last entry: set it apart, or have none.
3. Trust taken back while Git works: the confirmation, the stop and its words. The switch off and on again with folders open.
4. R3's tests in an untrusted folder. Pictures: the panel, the notice, the list in Settings.

Proves: R3, R11, R13, R15; the rest of R1.

Files: src/Nibbles.App/FolderTrust/*.cs, src/Nibbles.App/SourceControl/*.cs, src/Nibbles.App/LanguageServers/LanguageServersController.cs, src/Nibbles.Editor/EditorTab.Language.cs
Files: src/Nibbles.App/History/*.cs, src/Nibbles.App/Shell/MainWindow.Actions.cs, src/Nibbles.App/Shell/MainWindow.Menu.cs, src/Nibbles.App/Shell/MainWindow.FolderTrust.cs, src/Nibbles.App/Shell/MainWindow.History.cs, src/Nibbles.App/Shell/MainWindow.SourceControl.cs
Files: src/Nibbles.App/Preferences/Declared.cs, src/Nibbles.App/Preferences/SettingsWords.cs, src/Nibbles.App/Windows/WindowsController.cs
Files: tests/Nibbles.Tests/Window/FolderTrustPlacesTests.cs, tests/Nibbles.Tests/Window/FolderTrustSettingsTests.cs
Files: src/Nibbles.Core/Trust/TrustedFolders.cs, src/Nibbles.Core/SourceControl/Git.cs, src/Nibbles.Ui/Controls/SettingEditors.cs, src/Nibbles.App/Shell/MainWindow.LanguageServers.cs
Files: tests/Nibbles.Tests/Window/FolderTrustTests.cs, tests/Nibbles.Tests/Window/GitStopTests.cs, tests/Nibbles.Tests/Window/SettingsWindowTests.cs, tests/Nibbles.UnitTests/TrustedFoldersTests.cs

**As built (F)**

- The person can ask past a no and past a "not now". A question on show in another window comes to the one that asks; one asked past a no is
  closed only by trust, not by what is said of another folder.
- With no Git installed the panel says so and has no button. Trust Folder… stays, as language servers wait for it too.
- The notice's "Not now" holds for the run, for that server and the window's folder.
- The switch turned on over Git's work is put back off, and turned on only after a yes: its box is ticked for a moment.
- Accepted: a clone from a folder here, and Create Git Repository, are no jobs of Source Control, so the warning does not name them. Such a clone
  ends with its source's trust and says so in its own dialog.
- For the review: R3's tests hold what works without trust, and have no guard of their own to take out. Not tried: a job in a second window under
  a forgotten folder, and the notice over a file from outside the window's folder.

**G. To close (main session)**

1. The documents, and the crash check: Nibbles killed with the question open, and just after an answer.
2. The whole suite on Windows, and in WSL as this touches programs and paths (R16). Each item's test is seen to fail with its part taken out.

Files: CHANGELOG.md, docs/feature-list.md, docs/feature-switches.md, docs/architecture.md, docs/engineering-rules.md, docs/passenger-decisions.md, docs/passenger-features.md

Files: tests/FLAKES.md, tests/Nibbles.Tests/TerminalTypingTests.cs, tests/Nibbles.Tests/Window/ApartWindowTests.cs, tests/Nibbles.Tests/Window/Windows.cs

A file an existing test needs changed that is on no list is told to the main session before it is touched.

## Crash check

2027-01-01, Windows, the Release build of this branch, a scratch `NIBBLES_HOME` and a scratch repository.

- Killed while: the question was open, and in another run 0.2 s after Trust was pressed.
- Files and unsaved text: the folder's file as it was; text of an untitled file, typed before, still there after each kill.
- Settings: killed at the question, no answer was kept and the next start asked again. Killed after Trust, the answer was whole in `trust.json`; the
  next start asked nothing and showed the repository.
- Left behind: no Git, no lock file in the repository, no half-written file. Before the answer Nibbles had started no program.

## Review

2027-01-01, `.claude/worktrees/folder-trust`, holding `main` at `d119d97`; `main...a8d955f`. **Fail**: finding 1 is to be mended before the
merge. "Proved" means seen by running it, "read" from the code alone.

**Findings, the most serious first**

1. **A repository on a drive made with `subst` no longer works once trusted** (`Git.cs:239`, `Held`). Git names its tree by the real path, and
   Nibbles compares that with the drive's letter, which `Paths.Real` does not resolve. Proved with this branch's Core and Git 2.55: the same
   repository opens by its own path, and by `X:\repo` is refused ("Git names a repository elsewhere…"). By reading, `main` takes the root from Git
   and opens it. A mapped network drive most likely fails the same way; not tried. What is shown is then wrong too, by reading: the panel says the
   folder is in no Git repository, and the branch button offers Create Git Repository, which in a subfolder would make a second one inside the
   first (`SourceControlController.cs:203`, `:483`). The ledger accepts that such a drive asks again, not that Git stops. No test has it.
2. **A clone from a folder of this computer is refused, where the Design says it asks** (`GitClone.cs:134`, `CloneDialog.cs`). The dialog says only
   that the folder is not trusted, with no way to answer; the person has to open that folder, trust it and come back. The changelog names only
   that such a clone ends if the folder is forgotten. Offer the question, or settle it with the owner and say it in both places.
3. **`docs/architecture.md:32` names the wrong file:** `trusted.json`; it is `trust.json` (`WindowsController.cs:71`).
4. **Trust Parent Folder after a no is taken for trust taken back** (`FolderTrustController.cs:294`). The no that it removes is missing from the new
   answers, so every open tab in every window is marked as not to be asked about. A file from elsewhere then gets only the notice, where after a
   plain Trust it gets the question. Read.
5. **A commit cut as its trust goes may have been made, and that is not said** (`Git.cs:424`). No Git may run to find out, so the words should say
   that it may have been. They say only that files may still be staged, or, where all that is staged is committed, nothing. Read.
6. **No test holds that a Nibbles running apart leaves `trust.json` alone:** `ApartWindowTests.Kept` lists the other three files. The code does it.
7. A finding told to the main session.

**Asks and items.** Every ask has its R item. The evidence named exists and asserts what its item says, and no tick is taken away; finding 1 is a case
none of it covers (R8, R10). R3 has no part to take out: its tests do the work in an untrusted folder and check the result, which is enough for
R16. R16 stays open until the Linux run is settled. The pictures of the dialog, panel, notice, list and both warnings were looked at: nothing is
out of line. The crash check fits what the feature keeps and starts.

**Tests.** Windows, Release, the whole suite once: 2520 passed, 0 failed, 64 skipped, of 2584. Linux was needed, as this touches programs and paths;
it was run in WSL by the main session, which gives its counts.

**Not checked.** A mapped network drive, and a disk that does not answer. Real language servers under trust (the tests use stand-ins). A job in a second window
under a forgotten folder, beyond reading it. The crash check was read, not repeated. Breaking each part on purpose was not repeated.

**Recheck**, 2027-01-01, same folder, same `main`; `a8d955f..45114cb`. **Pass with findings**: nothing left stops the merge.

- Mended: 1 (the drive, and what the panel and the branch button say), 2, 3, 5, 6, 7. Each test named for them asserts what it says.
- 4, in part: where the parent is trusted already and the folder has its own no, Trust Parent Folder still counts as trust taken back, and the
  open tabs are not asked about (`FolderTrustController.cs`, `SettleAsync`: only a yes that is new is looked at). Proved.
- New, a. Trust Parent Folder, for a submodule whose parent repository has a no, also keeps a yes for the submodule, though the parent's yes is
  enough. When the parent is forgotten later, the submodule stays trusted; it is listed in Settings (`TrustedFolders.cs`, `Answer`). Proved.
- New, b, small, read. Where the folder to clone from cannot be looked into, Clone does nothing and says nothing; before, it gave a reason
  (`CloneDialog.cs`, `Clone`). And a commit that is stopped or runs out of time, with the trust going while its files are being unstaged, still
  says neither that it may have been made nor that they may be staged (`Git.cs`, `CommitOnlyAsync`).

**Tests.** Windows, Release, a copy of this commit: 48 of `GitTrustTests` and `TrustedFoldersTests`, and 5 window tests (those of 1, 2, 4, 6), all
passed. The two marked proved were shown by tests put in that copy alone.

**Not checked.** The whole suite, on Windows or Linux: the main session's. A mapped network drive. Closing the clone dialog while its question is
open or has moved to another window was read, not run: nothing is cloned, and no question is left hanging.

**After the recheck** (`f9ac263`). Its three findings are mended, each with a test seen to fail without the mend. Also, where Git refuses a commit and the
trust then goes, it is said that the files may still be staged. No reviewer has read this last commit.

## Audit

Commits: `d119d97..f9ac263` on `feature/folder-trust`. After `f9ac263` only documents changed. Merged as `0f5eba0`.

- **Windows, Release, the whole suite** (`a8d955f`, the reviewer, 2027-01-01): 2,520 passed, 64 skipped, none failed. Not run whole again after the review's
  mends: on `f9ac263` the tests of trust, Git, the rules and the windows touched were run, 650, all passed.
- **Linux (WSL, Ubuntu 24.04), the whole suite** (`f9ac263`, 2027-01-01): 2,581 passed, 15 skipped, none failed. The run before it, on `a8d955f`, had one
  failure, in a test of the terminal that is not of this work (`tests/FLAKES.md`).
- **Each item's test seen to fail with its part taken out** (Windows): R1, R2, R5 to R15, one part of each, and each mend after the review that
  changed what Nibbles does. Not every test named as evidence was tried so. R3 has no part to take out; R4 is a rule test, shown by its samples.
- **The running app:** the crash check, above.
- **Not checked:** a mapped network drive; a disk that does not answer; real language servers under trust; a job in a second window under a
  forgotten folder.
- **Known:** a worktree under a trusted parent opens without a question where nothing was said of the repository that keeps its history. Turned on in
  one Settings window, the switch's warning shows over the window in front.
