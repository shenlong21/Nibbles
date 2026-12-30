# Nibbles: Requirements

## Goal

A lightweight, good-looking IDE for scripts and text files, made for system administrators,
with a JetBrains-like feel
(Passenger is the visual reference) and VS Code-like keybindings.

## Technology

- C# on .NET 10, Avalonia UI.
- Editor: start with AvaloniaEdit rather than writing a text control.
- Terminal: any approach (borrowed or library), as long as it works and is snappy.
- Windows first. Windows-specific code (terminal connection, shell detection, paths)
  stays isolated so macOS and Linux can be added later.
- Passenger (https://github.com/Zaneris/passenger, MIT) is a reference. Any copied code
  keeps its copyright and licence notice, including third-party notices.

## Version 1

### Look
Modelled on Passenger's dark UI. Every spacing, size, radius, type size and popup width is a named token
(`src/Nibbles.Ui/Design`, repeated for XAML in `Tokens.axaml`), and `DesignRulesTests` fails on a number written in its
place, so the look stays alike from one window to the next.
- **Title bar:** menu, project (folder) switcher, Git branch switcher, settings button,
  window controls. Nothing else.
- **Menu:** opens from the title bar's menu button, laid out as Passenger's: File, Edit,
  View, Navigate, Code, Run, Tools, Git, Window, Help. Only items that work.
- **Left strip:** Explorer, Git, Connections at its top; Problems and the Terminal at its foot, which take turns in the panel
  under the editor, as Passenger's. No right strip. Search is Find in Files, a popup
  over the window (Ctrl+Shift+F), as Passenger's.
- **Explorer:** filter box on top, file tree with icons, indentation and a clear
  selection highlight, with Passenger's row spacing. Changed files are coloured and marked with their Git status
  letter (M, A, R and so on).
- **Tab bar:** Passenger style, with an accent underline on the active tab.
- **Editor:** Passenger's fonts, spacing, line height, current-line highlight and syntax
  colours. Breadcrumbs above the editor for navigation. Foldable blocks; a file's
  leading comment header is folded when opened.
- **Status bar:** file path, branch, incoming/outgoing counts, changes count,
  line:column, line endings, encoding, indentation, language.
- **Run button:** in the editor's line-number gutter, shown for runnable scripts.
- **Settings:** a small window: theme, font size and the version.
- **Version:** semantic. 0.1.0 was a preview; version 1 (what this document calls it) is released as 0.1.1.
- **Updates:** the installed Windows copy updates itself from the GitHub releases, as Passenger does; other copies say a
  newer one is out. Checks can be turned off.
- One dark and one light theme, following Windows.

### Files and editing
- Highlighting: Bash, PowerShell, Markdown, YAML, JSON, plain text.
- Folding of code blocks, find and replace, undo and redo.
- Sticky lines as in VS Code: up to five enclosing lines (function, block, Markdown
  heading) stay at the top; clicking one goes there.
- File tree: create, rename, delete.
- UTF-8 and other common encodings. Line endings (LF/CRLF) are preserved.
- JSON format (Shift+Alt+F) and validation as you type. Comments only in `.jsonc`.
- A change in the Git view opens as an inline diff. The working tree's changes can be edited there (the removed lines are locked) and are saved to the file as you type; staged and stash diffs are read only. A banner on every diff has an Open file button.
- Word wrap (Alt+Z), kept in the settings.
- Problems are underlined (a wave for errors, dashes for warnings, dots for hints), marked down the scrollbar, and told
  in a card when the pointer rests on them or on Ctrl+Q. A language server's diagnostics and hover text use the
  same card and marks.
- Language servers (LSP): PowerShell Editor Services (`.ps1 .psm1 .psd1`, over a named pipe, as VS Code does; its
  standard streams do not carry the protocol), bash-language-server (`.sh .bash .zsh`), yaml-language-server and
  the JSON server of vscode-langservers-extracted (`.json .jsonc`). Each gives diagnostics, hover, completion (typed or
  Ctrl+Space), signature help, Go to Definition (F12), Rename (F2) and Format Document (Shift+Alt+F; JSON keeps its own
  formatter). Servers are found on the path or in `%LOCALAPPDATA%\Nibbles\servers`; if missing, a banner offers to install
  (PowerShell: the release zip from GitHub; the others: `npm install --prefix`) after saying what it will run. Nothing is
  bundled. A server's questions (the PowerShell rename disclaimer) are put to the user in a dialog. Texts over 1 MB, and
  large-line views, are not sent to a server.
- A line over a million characters (a minified JSON, say) does not freeze the window: JSON is laid out in lines, anything
  else is shown in pieces, read only.

### Markdown
- Full-width rendered preview or full-width source, with a toggle between them.
- Side-by-side split is optional.
- Tables, task lists, images, highlighted code. No browser engine, no Mermaid, no
  embedded HTML.

### Navigation
- Go to File, Find in Files, command palette.
- Fixed VS Code-like keybindings.

### Terminal and Run
- Multiple tabs, opening in the project folder, or in the home folder while none is open.
- The system's own shell unless Settings names another: on Windows PowerShell 7 (falling back to Windows PowerShell 5.1),
  with Git Bash and Command Prompt offered; on Linux your own (`$SHELL`, else bash, else sh), with Bash, zsh, fish and
  PowerShell offered. Only shells found on the computer are offered.
- Run for Bash and PowerShell, from the gutter: the whole file (first line) or the
  selection (first selected line). Saves first, runs in a terminal tab.

### Git
- Panel like Passenger's Commit window, with two tabs, Changes and Stashes; the header holds a menu (Pull, Push, Fetch,
  Stash Changes). Changed and new files are one list with tick boxes; new files start unticked. The message, Amend,
  Sign-off, earlier messages, Commit and Commit and Push are at the bottom.
- While something is staged (by a merge, the menu or another tool) the list is of Staged and Unstaged, and Commit takes
  what is staged.
- Status, diff, stage, commit, fetch, pull, push; switch and create branches.
- Stash (new files included, with an optional name). A stash opens to the files it holds, each shown as a diff, and is
  applied (kept), popped or dropped.
- Diffs are inline by default. Side-by-side is a switch on the diff, read only.
- One change can be discarded, from its bar in the margin, from a diff or with Ctrl+Alt+Z.
- A file's history: the commits that changed it, what each changed, and that version compared or restored.
- Change marks in the editor margin.
- In the panel, a row is the file's tick box, icon, name, folder set back and status letter at the end. Ctrl or
  Shift+click picks several files; Space ticks them.

### Session
- One folder per window, or none; multiple windows allowed.
- Opening single files. (`nibbles .` from any terminal is postponed.)
- Autosave after a short typing pause and on focus loss.
- Reopens the last folder, tabs, cursor positions and window layout. With none to reopen, it starts with no folder and the
  Welcome page; opening one then keeps what is open.

### Connections (SSH)
- Saved servers: name, host, port, username, and a password or a key file with its
  passphrase. No jump hosts or one-time codes.
- Kept per folder in the user's Windows profile, never inside the project folder, and not
  shared between folders or exported (a window with no folder has a list of its own). Secrets are protected
  with Windows' own encryption; on Linux the system's keyring (Secret Service) keeps them, and where none
  runs, a file only the user can read, once the user has agreed to that.
- One click opens a terminal logged in with Windows' `ssh`; the password or passphrase is
  supplied automatically and never put on a command line.
- A Copy password button at the top right of that terminal. The clipboard is cleared after
  30 seconds and the password is kept out of clipboard history.
- Explore Files (right-click a connection) opens a page in the editor area that lists the server's folders over SFTP.
  A file opens in the editor as a remote tab and is saved back through the same session (a new file swapped over
  the old one, read back, a backup before an in-place write). One login a server; nothing remote is written to this
  computer or reopened at the next start.
- A save the server refuses for permission offers Save with sudo… beside the refusal. It is never tried unasked. The
  password is asked once for a server, kept in memory only until that server's last page and file close, and sent only to
  `sudo`'s standard input (a login with no password for sudo is asked nothing). The file keeps its owner, group and mode,
  and the tab then says "Saved with sudo". A sudoers file is saved only after `visudo` checks it. The first sudo save of
  a server is a second login to it.

## Distribution

Public-ready open source under MIT.

## Version 2

### Multiple cursors

### MCP server
- An agent can read and edit files, search, list open tabs and read Git status.
- It cannot run commands, commit or push.

## Out of scope for version 1

Extensions, keybinding editor, debugger, build or test system, .NET project features,
built-in AI chat, merge conflict tool, blame, branch graph, WSL, Explorer right-click.

## Later

1. More of the language server protocol: code actions and quick fixes, find usages, workspace symbols, semantic
   colours, ShellCheck as the Bash server's linter (needs `shellcheck` installed), TOML and other servers.
2. TOML and `.env` highlighting (they open as plain text until then).
3. Python: Pyright (from npm, as the Bash, YAML and JSON servers), with the folder's virtual environment found.
4. C# and Java, after a folder can be trusted: Microsoft's Roslyn language server (from nuget.org, needs the .NET SDK)
   and Eclipse JDT LS (needs Java 21 or later). Both run the folder's own build code as they load a project, and take
   far more memory than the targets below, so each is turned on by the user. They share work: problems the client asks
   for (`textDocument/diagnostic`), a step after the server starts that opens the project, and progress while it loads.
5. macOS (Linux runs since 2026-12-04).

## Targets (measured 2026-12-02, Release, ReadyToRun publish, Windows 11)

- Starts in under 1 second: **met**. The window shows in 0.56 to 0.89 s (the first run after a build is slower).
- Under 200 MB of memory with a typical folder open, including child processes except
  those started by the user in a terminal: **met** by the private working set (115 MB, which is what Task
  Manager shows); the full working set, shared pages included, is 190 to 215 MB.
- Opens a 10 MB file without freezing: **met**. A 10 MB, 88,000-line log shows in about 1 s (350 MB). A line
  over a million characters (the editor takes about a second and 80 MB for every million of one line) is dealt
  with: JSON is laid out in lines (editable; a banner says so and offers the raw text), anything else is shown
  in pieces of 10,000 characters, read only and never saved (`LargeText.cs`). A 5.6 MB one-line JSON opens in
  about 1.4 s (was 7 s), a 7.5 MB one-line text file in about 1.2 s (about 560 MB for either). Files over
  1 MB, or with a line over 10,000 characters, are shown without syntax colours (`Limits.cs`).

## Milestones

Each ends with something to try, then a commit.

0. Requirements and project rules.
1. Prototypes: terminal, and editor with highlighting.
2. App shell: title bar, explorer, tabs, status bar, theme; open, edit and autosave.
3. Terminal tabs and Run.
4. Git panel, inline diff, branches, change marks.
5. Markdown preview, search, command palette, session restore.
6. Git panel rows and spacing, JSON, folding and sticky lines.
7. Menus, settings window, version.
8. Connections.
9. Restyle: bundled fonts, own dialog chrome, welcome screen, shared control styles, icon.
10. Design tokens and the rules that enforce them; shared components (hover card, diagnostics, error stripe, banner, tips,
    empty states, splitter, copy button).
11. Word wrap; very long lines; the measured targets.
12. Git polish; the Git and Stash panes.
13. Language servers (PowerShell, Bash, YAML, JSON); editing in the Git diff.
14. Themes made from palettes (Passenger, Dracula, and the user's own).

What is being worked on, what is planned and what is known to be wrong is kept in [docs/STATUS.md](docs/STATUS.md);
what is done, in [CHANGELOG.md](CHANGELOG.md).
