# Nibbles: Requirements

## Goal

A lightweight, good-looking IDE for scripts and text files, with a JetBrains-like feel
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
Modelled on Passenger's dark UI.
- **Title bar:** menu, project (folder) switcher, Git branch switcher, settings button,
  window controls. Nothing else.
- **Left strip:** Explorer, Search, Git, Terminal. No right strip.
- **Explorer:** filter box on top, file tree with icons, indentation and a clear
  selection highlight. Changed files are coloured and marked with their Git status
  letter (M, A, R and so on).
- **Tab bar:** Passenger style, with an accent underline on the active tab.
- **Editor:** Passenger's fonts, spacing, line height, current-line highlight and syntax
  colours. Breadcrumbs above the editor for navigation. Foldable blocks; a file's
  leading comment header is folded when opened.
- **Status bar:** file path, branch, incoming/outgoing counts, changes count,
  line:column, line endings, encoding, indentation, language.
- **Run button:** in the editor's line-number gutter, shown for runnable scripts.
- **Settings:** small, limited to theme and font size.
- One dark and one light theme, following Windows.

### Files and editing
- Highlighting: Bash, PowerShell, Markdown, YAML, JSON, plain text.
- Multiple cursors, folding, find and replace, undo and redo.
- File tree: create, rename, delete.
- UTF-8 and other common encodings. Line endings (LF/CRLF) are preserved.
- JSON format and validate.

### Markdown
- Full-width rendered preview or full-width source, with a toggle between them.
- Side-by-side split is optional.
- Tables, task lists, images, highlighted code. No browser engine, no Mermaid, no
  embedded HTML.

### Navigation
- Go to File, Find in Files, command palette.
- Fixed VS Code-like keybindings.

### Terminal and Run
- Multiple tabs, opening in the project folder.
- PowerShell 7 (falling back to Windows PowerShell 5.1) and Git Bash.
- Run for Bash and PowerShell, from the gutter: the whole file (first line) or the
  selection (first selected line). Saves first, runs in a terminal tab.

### Git
- Minimal panel, like VS Code's source control view.
- Status, diff, stage, commit, fetch, pull, push; switch and create branches.
- Stash (new files included), list stashes, pop and delete them.
- Diffs are inline by default. Side-by-side is optional.
- Change marks in the editor margin.

### Session
- One folder per window; multiple windows allowed.
- `nibbles .` from a terminal; opening single files.
- Autosave after a short typing pause and on focus loss.
- Reopens the last folder, tabs, cursor positions and window layout.

## Distribution

Public-ready open source under MIT.

## Version 2

### MCP server
- An agent can read and edit files, search, list open tabs and read Git status.
- It cannot run commands, commit or push.

### Portable zip
- The first release is a portable zip with no auto-update.

## Out of scope for version 1

Extensions, keybinding editor, debugger, build or test system, .NET project features,
built-in AI chat, merge conflict tool, blame, branch graph, WSL, Explorer right-click,
auto-update.

## Later

1. Completion and error checking (PowerShell Editor Services, Bash language server,
   ShellCheck). This comes soon after version 1, so version 1 leaves a clean place for
   language servers.
2. TOML and `.env` highlighting (they open as plain text until then).
3. Python.
4. macOS and Linux.

## Targets (to be measured, not yet verified)

- Starts in under 1 second.
- Under 200 MB of memory with a typical folder open, including child processes except
  those started by the user in a terminal.
- Opens a 10 MB file without freezing.

## Milestones

Each ends with something to try, then a commit.

0. Requirements and project rules.
1. Prototypes: terminal, and editor with highlighting.
2. App shell: title bar, explorer, tabs, status bar, theme; open, edit and autosave.
3. Terminal tabs and Run.
4. Git panel, inline diff, branches, change marks.
5. Markdown preview, search, command palette, session restore.
6. Close what is left of version 1.
