# Every feature of Nibbles

Made 2026-12-22 from the code: the App's feature folders, the window's commands and tool windows, the editor's parts and the
settings. What a switch is, and how a feature is given one, is in `feature-switches.md`. A feature that is added, or given its
switch, is changed here too.

| | Features |
|---|---|
| Have a switch | 7 (the animations, script arguments, the background picture and folder trust) |
| Whole features with no switch yet | 20 |
| Parts of the editor with no feature switch | 20 |
| The window itself, which is always there | 11 |

## 1. Have a switch

The animations in Settings, Appearance, Animations; Script arguments in Settings, Terminal; the background picture in Settings,
Appearance; folder trust in Settings, Version Control.

| Feature | Switch | What it does |
|---|---|---|
| Animations | `Animations` | Everything that moves, the working ring included. Off, the three below are off too |
| Side panels | `SidePanelAnimation` | A side panel slides open and shut |
| Folders | `FolderAnimation` | The rows under a folder slide in the Explorer |
| Folded code | `CodeFoldAnimation` | The lines under a fold slide in the editor |
| Script arguments | `ScriptArguments` | Arguments for a script, local or on a server, passed when it runs |
| Background picture | `BackgroundPicture` | The picture some themes draw behind the window's areas. Off, its file is not read |
| Folder trust | `FolderTrust` | Asks before Git or a language server runs in a folder, and lists the answers in Settings. Off, every folder is trusted; the answers are kept |

## 2. Whole features, no switch yet

Each has a folder of its own in `src/Nibbles.App`, and is on the `BeforeTheRule` list of `FeatureRulesTests` until it is given
its switch. "Leans on" is what it uses of the others, to be settled when one of them can be off.

| Feature | Folder | What it does | Keys | Leans on |
|---|---|---|---|---|
| Explorer | `Explorer` | The folder's tree and its filter; new, rename, delete, drag | Ctrl+Shift+E | |
| Source Control | `SourceControl` | Commit, amend, push, fetch, pull, branches, stashes, clone, diffs, discard a change; Stop for a fetch, pull, push or commit | Ctrl+Shift+G | |
| Terminals | `Terminals` | The system's own shell or another found (PowerShell, Bash, Command Prompt, zsh, fish), in the panel or a tab; runs a script or the selected lines | Ctrl+`, F5 | |
| Connections | `Connections` | Saved SSH servers, and logging in to one | | Terminals, Server Explorer |
| Server Explorer | `ServerFiles` | A server's folders and files over SSH: edit, save, rename, delete, upload, download, modes | F5, Ctrl+L | Connections, which opens it |
| Server scripts | `ServerScripts` | Runs a script on its server, with its arguments | F5 | Server Explorer, Connections, Terminals |
| Problems | `Problems` | The open files' problems in a list, and their count in the status bar | Ctrl+Shift+M, F8 | Language servers, except for JSON |
| Language servers | `LanguageServers` | Completion, hover, Go to Definition, Find Usages, Rename, Format Document; installing a server | F12, Shift+F12, F2, Shift+Alt+F | |
| Structure | `Structure` | The file's functions and headings in a list | | Language servers, where the file has one |
| Find in Files | `FindInFiles` | Find and replace across the folder | Ctrl+Shift+F, Ctrl+Shift+H | |
| Find window | `Results` | Keeps searches and usages, a tab each | | Find in Files, Language servers |
| History | `History` | Local History (kept versions of a file) and a file's Git commits; compare and restore | | Source Control, for the commits |
| Bookmarks | `Bookmarks` | Marks lines, some with a digit, and goes back to them | Ctrl+K Ctrl+K, Ctrl+1 to 9 | |
| Recent Files | `RecentFiles` | The files used lately in this folder | Ctrl+E | |
| Paste from History | `PasteHistory` | Pastes something copied earlier; held in memory only | Ctrl+Shift+Insert | |
| Back and Forward | `Navigation` | Goes through where you have been, and to the last edit | Alt+Left, Alt+Right, Ctrl+K Ctrl+Q | |
| Path bar | `PathBar` | The file's path over the editor, each part a menu | | |
| Editor modes | `Modes` | Vim keys, column selection, overwrite, whitespace shown | Shift+Alt+Insert | |
| Updates | `Updates` | Looks for a newer release, downloads and installs it | | |
| Welcome page | `Welcome` | What shows with nothing open: actions and recent folders | | |

Some of these have a setting that turns off a part, which is not a feature's switch: Local History (`KeepHistory`), looking
for updates (`CheckForUpdates`), the Explorer following the open file (`AlwaysSelectOpenedFile`), Vim keys (`VimKeys`) and
whitespace (`ShowWhitespace`).

## 3. Parts of the editor, no feature switch

These have no folder in the App (most are in `src/Nibbles.Editor` or Passenger's editor), so no test asks a switch of them.
Which of them should have one is still to be decided.

| Part | What it does | Keys | Setting it has today |
|---|---|---|---|
| Colours for code | Colours each language | | |
| Code folding | Folds blocks, to a level, to definitions, doc comments | Ctrl+K Ctrl+1 to 5 | |
| Sticky lines | Keeps the headings of the blocks you are in at the top | | |
| Completion and signature help | Offers words and arguments as you type | Ctrl+Space | |
| Hover card | Tells the problem or the documentation under the pointer | Ctrl+Q | |
| Problem underlines | Underlines problems and marks them down the scrollbar | | |
| Change marks | Marks changed lines in the margin | Ctrl+Alt+Z discards one | |
| Run button | Runs a script from the gutter | F5 | |
| Line numbers | Numbers the lines; a press or drag selects them | | `LineNumbers` |
| Find and replace | In the file, or the selection | Ctrl+F, Ctrl+H | |
| Several carets | Adds a caret, or the next or every same word | Ctrl+D, Ctrl+Shift+L | |
| Line commands | Move, duplicate, delete, join, comment, change case | Alt+Up, Ctrl+/ and others | |
| Matching bracket | Goes to the other bracket | Ctrl+Shift+\ | |
| Word wrap | Wraps long lines | Alt+Z | `WordWrap` |
| Zoom | Makes the text larger or smaller | Ctrl+=, Ctrl+-, Ctrl+0 | `WheelZoom`, for the wheel |
| Ligatures | Joins signs the font can join | | `Ligatures` |
| Markdown preview | Shows a Markdown file as a page | Ctrl+Shift+V | |
| JSON | Its problems and formatting with no server; a very long line is opened in lines | Shift+Alt+F | |
| Saving | Saves as you type; tidies line ends and the last line | Ctrl+S | `TrimOnSave`, `FinalNewlineOnSave` |
| .editorconfig | A folder's own rules for indenting and saving | | |

## 4. The window itself

What the rest stands on. It has no switch, by choice (`TheWindowItself` in `FeatureRulesTests` lists its folders).

| Part | What it does | Keys |
|---|---|---|
| Windows | Several windows in one Nibbles, one a folder; starting it again hands the folder or file to the one running. A second start that cannot reach it opens a window that keeps nothing | Ctrl+Shift+N |
| Tabs | Open, pin, close, reopen and switch files | Ctrl+W, Ctrl+Shift+T, Ctrl+Tab |
| Tool windows | Panels in six places: move, maximize, hide, reset | Ctrl+B |
| Command palette | Every command by its name, those last run first | Ctrl+Shift+P |
| Go to | A file, a line, a symbol of the file | Ctrl+P, Ctrl+G, Ctrl+Shift+O |
| Status bar | Branch, problems, line, what is selected, carets, line endings, encoding, indentation, language | |
| Menus | The main menu and the right-click menus | |
| Themes | 15 built in, light and dark, high contrast, and your own | |
| Settings | Every setting, with a search | Ctrl+, |
| Session | Tabs and layout back as you left them, for each folder | |
| Compare files | Two files side by side or in one | |
| Crash report and About | Reports a problem; the version and licences | |
