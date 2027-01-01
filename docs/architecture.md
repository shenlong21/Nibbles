# Architecture

How Nibbles is put together, and the rules that keep it that way. Its shape follows Passenger's (MIT): a project where a
boundary needs holding, a feature folder with a controller in the App, one home for each kind of key. It is kept smaller,
as Nibbles is.

## Projects

| Project | What it is | May stand on |
|---|---|---|
| `src/Nibbles.Core` | The logic that needs no window: files, text, Git, LSP, SSH, sessions, themes worked out from palettes. | nothing of ours, no Avalonia |
| `src/Nibbles.Ui` | The design system: the tokens, the icons, the styles every control takes, and the controls shared across features. | Core |
| `src/Nibbles.Editor` | The editor: the tab a file is edited in, its gutter, sticky lines, colours, Markdown preview, hover and problem marks, and its side of the language servers. | Core, Ui |
| `src/Nibbles.Terminal` | The terminal control (from Passenger's). | Core |
| `src/Nibbles.App` | The window: the features, and the shell that puts them together. | everything above |
| `tests/Nibbles.UnitTests` | Core's logic, with no window. | Core |
| `tests/Nibbles.Tests` | The rules (design, theme, keys, layering), what needs the built app, and the window driven headless (`Window/`). | everything |
| `external/passenger/` | Passenger's editor and text engine, and the little of its core they need, copied from its source (MIT; its `README.md` says from where and what is ours). The app's editor, diff and search preview are its `CodeEditor`. | Avalonia, each other |

`LayeringTests` fails when an assembly takes what its row forbids. A new project adds its row there.

## Core: feature folders

Each folder is its own namespace, `Nibbles.Core.<Folder>`, never named as a type is (a namespace `Git` would hide the class
`Git`).

| Folder | Holds |
|---|---|
| `Text/` | a file's text and encoding (`TextFile`), very long lines (`LargeText`), folds, JSON, problems (`Diagnostics`) |
| `Files/` | the one whole-file writer (`AtomicFile`), the folder's files (`Workspace`), find in files (`Search`), the kinds of file (`Languages`: each one's name, extensions, icon and colour, language server, the shell it runs in, and whether it is JSON or Markdown; the one place an extension is read) |
| `SourceControl/` | Git, through the person's `git`, each command with its limit |
| `Trust/` | which folders may run Git and language servers (see "Trusting a folder" below): `TrustedFolders` (the answers, kept in `trusted.json`, and the one maker of a `TrustGrant`), `TrustPlace` (what an answer for a folder covers) |
| `Programs/` | the one place a program is looked for and started: `ProgramPaths` (the PATH's absolute folders, never the open folder), `ChildProcesses` (by full path; what it runs or starts ends with Nibbles), `WindowsCommandLine` |
| `Remote/` | saved connections, SSH and its password helper, the private clipboard, a server's session and the safe save, the tree steps (count, delete, move), the sudo save (`SudoSave` over the SFTP link and a second login with a command channel, `IRemoteCommands`; `SudoCommand` holds every line that runs as root, `SudoPassword` the typed password in memory only), and `RemoteRun`: the line that runs a script on a server (quoting, the arguments' checks, whether a login may run a file, the run bits' arithmetic) |
| `Transfers/` | copying files and folders between this computer and a server: `Transfer.RunAsync` over two `ITransferSide`s (`LocalSide` written through `AtomicFile` alone, `RemoteSide` over a `RemoteSession`, a piece a step), the clash and its answers (`ClashPolicy`), the report |
| `Scripts/` | the shells a terminal runs in (`TerminalShells`: the one home of their names, places, arguments and which is the system's) and those a script runs in (`ShellType`, for scripts alone) |
| `History/` | the versions Local History keeps (`FileHistory`) |
| `State/` | what is kept between runs and who keeps it: the session (the window's layout and each folder's tabs), `KeptFile` (one kept JSON file: a damaged one is set aside as `.bad`, a held one is never written over), where all of it is (`DataFolder`, moved by `NIBBLES_HOME`), `OneRun` and `StartRequest` (one Nibbles for a data folder: a lock, a pipe, and what a later start hands over), the crash log |
| `Updates/` | the list of releases and the download of their files (`Releases`) |
| `Lsp/` | the language servers: the connection, the session, the servers and their install, a hover's Markdown |
| `Features/` | what can be turned off: `Feature` (a name, the feature it is a part of, whether it is on) and `AppFeatures`, where each is declared once (`feature-switches.md`) |
| `Preferences/` | what Settings is made from, generic over the kept object: a declared setting (`Setting<T>` and its kinds `ToggleSetting`, `NumberSetting`, `ChoiceSetting`, `TextSetting`, `FontSetting`, `ActionSetting`), its row (`SettingRow`, `EditorConfigOver`), the pages as a tree, the search (`SettingsSearch`) and `DeclaredSettings` (the one list the window, the search and the load's clamp read) |
| `Theming/` | palettes, the colours worked out from them (`ThemeBuilder`), and `BrushKeys` |

## Ui: the design system

- `Design/`: the tokens (`Gaps`, `Sizes`, `Radii`, `TextSizes`, `Fades`, `Hairlines`, `Insets`, `PopupFrame`, `Shadows`),
  mirrored for XAML in `Design/Tokens.axaml`.
- `Icons.axaml`, and `Styles.axaml`: the styles every control takes, whichever feature it is in.
- `Keys/`: `StyleClasses`, `IconKeys`, `ResourceKeys` (the brushes' home, `BrushKeys`, is in Core beside `ThemeBuilder`).
- `Motion/`: `Slide`, the one way anything moves; it is given its feature and lands at once while that is off.
- `Controls/`: `TreeFold` (a tree's folder opening and closing, on a `Slide`), `Banner`, `BottomView` (a bottom window's view and bar), `CopyButton`, `DialogWindow` and `Dialogs` (with `WithFooter`, `ForTheRest`), `DragAndDrop` (`Source` begins a drag from a list or tree, `Target` takes drops and marks the row under the pointer with `dropTarget`; `DragItems` carries local paths and a feature's own object), `Draggable`, `EmptyState`,
  `HairlineSplitter`, `Icons`, `InfoCard`, `ITab` (what the tab bar shows), `KeyWords` (shown keys to a gesture), `ListKeys`
  (a list's keys and clicks), `ListMenus` and `MenuChoice` (every menu's items), `ListRow`, `OptionPages` (a window of pages and a search, from declared settings) with `OptionRow` and `SettingEditors`, `OptionToggles`, `PanelView` (a side window's view, `side-panels.md`), `SearchBox`,
  `StatusBar` (the window's status bar: its items declared once with `StatusBar.Add`, in `Shell/MainWindow.Status.cs`, the branch going first when narrow), `StatusItem`, `Tags` (count, initials, key chip), `Theming`, `Tips` (every tip), `ToolButtons` (every icon button), `Buttons` (every button with words), `FormRows` (every form), `PathCrumbs` (the breadcrumbs), `TabHeader` (a tab), `CaptionButtons` (the window's own), `ToolbarRow` and `ShrinkingRow` (every bar: the title bar, a tool window's header, the terminal's bar, whose parts give way in turn as it narrows), `Underlines`, `WorkingRing`.
- Text takes its role by class (`caption`, `small`, `muted`, `strong`, `paneTitle`, `code`), never a size or weight by hand.
- `Looks/`: `FileLook` (a file's icon and its colour) and `GitLook` (a change's colour), recoloured with the theme.

## Editor

The editor is its own project, standing on Core and Ui and on nothing of the window. What it takes from the window's theme
comes through `EditorTheme`: its `Changed` event (the App's `Themes.Changed` is this same event, so every listener is in one
list) and `Syntax`, the code's colours for a variant, which the App's theme loader gives it.

The text control is Passenger's `CodeEditor` (`external/passenger/`). Every one is made by `CodeEditors.Create`, which gives it
Nibbles' font and VS Code's keys, less those that would take a key of the window (`EditorKeyTests`). `Colouring/` is what it is
given: TextMate grammars as its highlighter, and the theme under the names it asks for. What the editor draws itself (problem
underlines and the stripe, folds, change marks, line numbers) is only told to it. What Nibbles adds stands beside it: `Gutter`
(the Run button, a gutter column), `StickyLines`, `FindBar`, `HoverHost` and `CompletionList`. Cards and lists are placed on
the `EditorLayer`, a canvas over the text in the same window, not in popup windows of their own, so the headless tests see
them. `LanguageServers/` holds the editor's side of the servers (`LspHub`, `LspDocument`, `LspTyping`, `LspHover`); the
window's side, installing a server and the commands, is the App's `LanguageServers/` feature.

`external/passenger/` is not edited to suit Nibbles: what is missing is added in `Nibbles.Editor`, so that a newer copy can
be taken. The one exception is the folds' slide: where a row stands is private to `CodeEditor`. It is listed in that folder's
`README.md`, and does nothing unless `CodeEditors.Create` gives it a time.

## App: features and the shell

A feature is a folder and a namespace, `Nibbles.App.<Feature>`. One that does work has a controller, and the window answers
what the controller asks through one interface, which it implements in a file of its own (`Shell/MainWindow.<Feature>.cs`).
The window does none of a feature's work. A feature that is only a view (`Welcome/`, `Preferences/`) has no controller.

| Folder | Controller | Seam | Holds |
|---|---|---|---|
| `SourceControl/` | `SourceControlController` | `ISourceControlHost` | the Source Control view (`GitPanel`, its `ChangesPage` and `StashesPage`, as Passenger's Commit window), diffs, branches |
| `Terminals/` | `TerminalsController` | `ITerminalsHost` | the terminals of the bottom panel, running a script, a login's terminal, and each server's one terminal for the Server Explorer (found again by its connection, typed into through `TerminalsController.Type`, the only caller of `TerminalSession.TypeLine`) |
| `Problems/` | `ProblemsController` | `IProblemsHost` | the open files' problems (a `ProblemList` in Core), the Problems window (`ProblemsView`), the status bar's count |
| `Connections/` | `ConnectionsController` | `IConnectionsHost` | saved servers, logging in, a password on the clipboard |
| `ServerFiles/` | `ServerFilesController` | `IServerFilesHost` | a server's folders in a page (`ServerPage`) and its files as remote editor tabs, one SSH session a connection (`Nibbles.Remote`'s `SshNetLinks` over Core's `RemoteSessions`), the safe save, the status bar's session; saving with sudo (`ServerFilesController.Sudo.cs`: offered only after a write was refused, the password asked once a server in the window's secret dialog and never filled in from the saved login, a sudoers file told of first; the session's command login is `Nibbles.Remote`'s `SshNetCommands`, opened on the first sudo save); its changes (`ServerFilesController.Changes.cs`: new, rename, delete, move, Copy Path) and its transfers (`ServerFilesController.Transfers.cs`: upload and download as jobs on the thread pool, each holding the session of its own and using it a piece at a time, queued per server, one status item, Stop, the end's report and banner; the Explorer takes a page's rows dropped on it through `IExplorerHost.CanTake` and `Take`, never seeing a server type) |
| `ServerScripts/` | `ServerScriptsController` | `IServerScriptsHost` | running a script of a server in the server's one terminal: the order every run goes through (save, a fresh read of the mode, the question, the run bit, then `RemoteRun.Line` typed through `ConnectionsController.ToServerTerminal`), the page's Terminal (`RemoteRun.CdLine`), and a server script's arguments following a rename or move on the page. It takes the page's controller (which only raises what was asked and reads the server), Connections and `ScriptArgumentsController`, never a page's or a terminal's controls |
| `ScriptArguments/` | `ScriptArgumentsController` | `IScriptArgumentsHost` | the arguments of scripts, local and on a server, behind the feature `AppFeatures.ScriptArguments`: the only `ArgumentStore` (Core's `Scripts/`, keyed by `ScriptKey`, kept while the window is open), the one-line question, the notice and its Clear, and the one gate that answers none while the feature is off (renames and deletes are followed all the same). A local script is worked out here (`Shells.ForScript`), a server's asked of the window (`ServerTarget`), so it knows no server's controller. The window hands a local run its line through `TerminalsController.Run` |
| `FindInFiles/` | `SearchController` | `ISearchHost` | find in files |
| `Results/` | `ResultsController` | `IResultsHost` | the Find window: kept searches and usages |
| `Structure/` | `StructureController` | `IStructureHost` | the Structure window |
| `History/` | `HistoryController` | `IHistoryHost` | the History window: Local History (versions kept by Core's `FileHistory`) and a file's Git commits; comparing and restoring |
| `Explorer/` | `ExplorerController` | `IExplorerHost` | the tree and its filter (`ExplorerView`), new, rename and delete |
| `Docking/` | `ToolHost` | | the tool windows: each a `ToolWindow` (id in `ToolWindowIds`, title, icon, view, header buttons, place); the `Stripe`s (a side place's windows at their top, a bottom place's at their foot), each side's `SideArea` of one or two `ToolPane`s and the `BottomArea` of two (one or two windows, at the height it was left at) are made from them; a pane's header is a `ToolHeader`, with ⋮ Options (`ToolHost.ShowOptions`, words in `DockingWords`: the window's own items, Move to, Maximize, Reset Layout, Hide) and a maximize on a double click. A window of either kind of view can stand in any of six places (`ToolSpot`): the theme says where, and the person's moves (`ToolArrangement` in Core, kept in `session.json` as `WindowLayout.Moved`) stand over it until Reset Layout. A maximized area's size from before is held and never saved |
| `LanguageServers/` | `LanguageServersController` | `ILanguageServersHost` | a file's server, installing one, definitions, rename, format |
| `Shell/` | `TabsController` | `ITabsHost` | the window: layout, the tab bar, menus, the command palette, the status bar, session |
| `Windows/` | `WindowsController` | `IAppWindow` (in `Shell/MainWindow.Windows.cs`) | the owner of the windows (see "One Nibbles" below): the one settings, session, connections and updates, making and closing windows, one window a folder, taking what a later start hands over |
| `FolderTrust/` | `FolderTrustController` | `IFolderTrustHost` | the question whether a folder is trusted (`TrustDialog`), one for the process: which window asks, one question a folder, "not now", and telling the windows of a change; the answered folders in Settings (`TrustedList`) |
| `Updates/` | `UpdatesController` | `IUpdatesHost` (the owner) | looking for a newer release, downloading it and installing it as the last window closes (`VelopackUpdater`); one for the process, its words shown in each window's status bar |
| `PathBar/` | `PathBarController` | `IPathBarHost` | the breadcrumbs over the editor and their menus |
| `Welcome/`, `Preferences/` | | | the welcome page; the settings window (`Declared.cs`: every setting declared once, `SettingsWords.cs`: every word, `SettingsPages.cs`: the tree; `FeatureSwitches.cs`: the features turned as the settings say), whose changes the window puts in force in `Shell/MainWindow.Settings.cs` |

The tool windows are declared once (`Shell/MainWindow.ToolWindows.cs`); the stripe's buttons, the side panel's header, switching
and hiding, and the commands that show them are made from the declarations, so the window holds no view, title or strip
button of its own.
The window's commands are declared once, each an `AppAction` (`Shell/MainWindow.Actions.cs`): its name, its keys from
`Ui/Shortcuts.cs`, what it does and when it can. The menu, the command palette and the window's keys read that one list.
Popups over the window stand on its `PopupLayer`, one at a time, and every one is a `PopupBox` (`Nibbles.Ui`): a title
row (`PopupTitle`: name, what it found, a link) over its body, with Tab held inside it and Enter and Escape heard anywhere
in it. `PopupLayer.Show` takes only a `PopupBox`, and a rule test fails a popup that is not one. The `Palette` (commands, Go
to File, Go to Symbol, the tab switcher and lists, the project and branch lists), `FindInFilesPopup` and the Usages popup
(`LanguageServers/UsagesPopup`, which Find Usages opens; its link or Find Usages again keeps the usages in the Find window)
are the three.

A controller takes another feature's controller where it needs it (Connections takes Terminals to log in), never its
controls. What several features share but is not the design system stays at the App's root: `Settings`, `Product`,
`ProjectNames`, `Ui/Themes.cs` (the theme loader), `Ui/Shortcuts.cs`.

## One Nibbles

One process runs for a data folder, and every window is its own. `Program.Main` asks `OneRun` before Avalonia starts: the
first holds `running.lock` and listens on a pipe only this user can open; a later start sends it the path it was given and
ends. The lock is held until `Main` ends, past the last window and the update handed over, so that a new start never reads
files still being written.

`WindowsController` alone makes a window (`Make`) and holds what there is one of. A window writes its own folder's part of
the session and nothing of another's; a setting is changed once and every window follows it. A folder is open in one window
at most. A window's closing lets go of all that is its own (terminals, language servers, server sessions, transfers), as
the process goes on; the process ends with the last window.

A window may have no folder. `MainWindow.Folder` is then null and is the one truth: no path stands in for it, and a
feature's host answers `string?`. `Standing` (`Folder`, else home) is only for what must start somewhere: a terminal,
Save As, Clone and Vim's `:e` with a relative path. A command that needs a folder gives its `AppAction` a `Needs`, the
reason it cannot run now, which `Can` and `Why` ask first. A path named at a start or handed over, or the last folder,
is looked for through Core's `PathLook`, so that a dead network drive holds each such look up no longer than its limit (2 s, and 0.2 s for the recent folders).

A start that cannot hand over (the running one does not answer, is another user's or an administrator's, is in another
session, or the data folder cannot be written) runs **apart**: the owner is told to keep nothing. It reads the settings,
session and connections and writes none of them, has no untitled files and looks for no updates; a notice and the status
bar's "Not kept" say why. Files are saved, Local History and the crash log written, as always, and so is what is the
computer's rather than Nibbles' state (`known_hosts`, an installed language server).

**Errors** that Nibbles goes on after are told in the window in front (`CrashHandler`, given the owner once). One that ends
the process closes every window; the next start says so. One thrown while taking a later start's request goes to the crash
log, and the sender is told it was not taken.

## Trusting a folder

Git and a language server start only with a `TrustGrant`, which their starters take as a parameter and only
`TrustedFolders.Look(folder)` gives. No grant means neither is started, not even to ask something; what Nibbles must know
of an untrusted folder (is there a repository, and where) it reads from the disk itself. `Look` reads the disk, so it is
never called on the window's thread. A grant ends when its trust is taken back (`Ended`), and with it the Git commands and
servers started under it. With `AppFeatures.FolderTrust` off, every folder is granted.

A new feature that runs something a folder can name takes a grant too.

## Rules the build and the tests hold

| Rule | Held by |
|---|---|
| A warning is an error, the code style's included, and is fixed at its cause. | `Directory.Build.props` |
| An unused import is an error; a doc comment's references and parameters name what is there. | `.editorconfig` (IDE0005), `GenerateDocumentationFile` |
| A banned call fails the build, saying what to call instead (a whole file is written only through `AtomicFile`, a program started only through `ChildProcesses`). | `src/BannedSymbols.txt` |
| A program is started, and looked for on the PATH, only in Core's `Programs/` (the terminal's pseudo-terminal only in `PseudoTerminal`); a shell script written as a raw string is given Linux's line ends. | `ProgramRulesTests` |
| Git and a language server start only with a `TrustGrant`, and only `TrustedFolders` makes one. | `TrustRulesTests` |
| What each assembly may stand on. | `LayeringTests` |
| No number of its own where a token stands; no colour outside the themes. | `DesignRulesTests`, `ThemeTests` |
| Every key in its home: C# writes the constant, XAML the words the home holds; no class without a style. | `KeyRulesTests` |
| Every new feature has one switch in Settings; nothing moves but through `Slide` (`feature-switches.md`). | `FeatureRulesTests` |
| A window, and the settings, session, connections and updates, are made by `WindowsController` alone; Nibbles ends with its last window; `Main` hands over before the app starts. | `WindowRulesTests` |

## Testing the window

`tests/Nibbles.Tests/Window` starts the real app with no screen (Avalonia's headless platform, drawing with Skia) and
drives it with keys, the pointer and the wheel. `Headless` runs a test on the app's thread and waits for what should
happen (`Until`); `Rig` opens the window on a folder of its own and holds what knows which editor is under it
(`EditorTests` went from AvaloniaEdit to Passenger's with its tests unchanged). Settings and sessions go to a temporary folder.
`Rig.Shot` saves a picture beside the built tests. Headless has no operating system windows, so a fault of a popup window
does not show here.

## Moving code

Use the `dotnet:csharp-refactoring` skill for a move, an extraction or a rename: classify it, find the bindings, keep the
order of what runs and every name read from outside the code (XAML, JSON, resource paths), then build and test. A
refactor changes structure only.
