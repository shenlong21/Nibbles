# Nibbles

**A small, fast, native editor for scripts and servers.** PowerShell, Bash, YAML, JSON and Markdown, with a terminal, Git
and your SSH servers' files beside them. Made for system administrators, on Windows and Linux.

![Nibbles with a PowerShell script open, the Explorer and the script's output in the terminal](docs/images/hero.png)

![Opening a script, seeing a problem, fixing it, and running it in the terminal](docs/images/nibbles.gif)

## Install

Download from the [latest release](https://github.com/shenlong21/Nibbles/releases/latest):

- **Windows (x64):** run `Nibbles-win-x64-Setup.exe`. It installs for you alone (no administrator), adds Nibbles to the Start
  menu and keeps itself up to date. Or unzip `Nibbles-win-x64-portable.zip` anywhere and run `nibbles.exe`.
- **Linux (x64):** unpack `Nibbles-linux-x64.tar.gz` and run `./nibbles`. It needs an X11 or XWayland desktop.

.NET comes with it. Nothing is signed yet, so Windows SmartScreen may warn ("More info", then "Run anyway").

## Why Nibbles

- **It is quick and light.** A native program, not a browser in a window: it opens in a moment and stays small.

  | | Nibbles 0.1.4 | VS Code 1.150 |
  |---|---|---|
  | Start, until the window shows the folder | 1.4 s | 2.6 s |
  | Memory, 10 s later | 158 MB, in 1 process | 1,491 MB, in 11 processes |
  | Windows installer | 93 MiB | 248 MiB |

  Start and memory were measured on one laptop (Intel Core i5-1335U, 32 GB, Windows 11) by `scripts/measure.ps1`: each
  opens the same text file with a fresh profile and no extensions; the middle of five starts after a warm-up; memory is
  every process's private memory, added up. The installers' sizes are the files' own: Nibbles' `Setup.exe` for 0.1.4,
  and the size VS Code's download server gives for its 1.150 user installer. Your numbers will differ; the gap is the point.
- **It is made for scripts and servers, not projects.** Open a folder of scripts, or one file; run it from the gutter;
  edit a server's config files over SSH; commit the change. No workspace to set up, no extensions to find first.
- **Nothing happens behind your back.** A language server is installed only when you say yes, after it tells you what it
  will download (the Bash, YAML and JSON servers come from npm and need Node.js). Nibbles asks GitHub for new releases,
  sending only its name and version, and you can turn that off. Passwords are kept by Windows or your keyring; on a Linux
  with no keyring, Nibbles asks before keeping one in a file only you can read. Never in the folder.

## What it does

**The editor.** Colours for PowerShell, Bash, Markdown, YAML, JSON and more; folding, sticky lines, find and replace,
bookmarks, Recent Files (Ctrl+E), Paste from History (Ctrl+Shift+Insert), and your tabs and layout back as you left them.
A one-line JSON file of millions of characters opens in lines instead of freezing.

**Problems as you type.** PowerShell, Bash, YAML and JSON get problems, hover, completion, signature help, Go to Definition
(F12), Rename (F2) and Format Document, from their language servers, which a banner offers to install (Bash's problems
come from [ShellCheck](https://www.shellcheck.net), where you have it on your path). Problems are
underlined, marked down the scrollbar, and told in a card where the pointer rests (Ctrl+Q at the caret).

![A problem underlined in a PowerShell script, and its card](docs/images/problem-card.png)

**A terminal.** PowerShell and Git Bash tabs (on Linux your own shell), in a panel or among the editor tabs. F5 runs the
script, or the selected lines.

**Git.** Tick the files to commit, amend, push, fetch and pull, switch branches, see diffs inline or side by side, discard
one change from the margin, read a file's history, and open stashes.

![Source Control with two changed files ticked to commit](docs/images/git.png)

**Your servers.** Saved SSH connections for each folder: one click opens a terminal logged in. The **Server Explorer**
lists a server's folders as `ls -la` does and opens its files in the editor; a save writes a checked copy and swaps it in,
so a dropped connection never leaves a file cut short.

![The Server Explorer listing a server's /etc/nginx as ls -la does](docs/images/server-explorer.png)

**Markdown.** A full-width preview with tables, task lists and images (Ctrl+Shift+V).

![A runbook in the Markdown preview](docs/images/markdown-preview.png)

**Themes.** Built-in light and dark themes, and your own from a palette file (`docs/themes.md`).

![Four of the built-in themes](docs/images/themes.png)

## Beside other editors

What each does out of the box, as of December 2026. "Extension" and "plugin" mean it can, once you add one.

| | Nibbles | VS Code | Notepad++ |
|---|---|---|---|
| Built as | native (.NET, Avalonia) | Electron (a browser engine) | native (Win32) |
| Windows / Linux / macOS | yes / yes / not yet | yes / yes / yes | yes / no / no |
| PowerShell and Bash problems, completion, Go to Definition | built in, server installed on asking | extension | plugin (NppLspClient) |
| Terminal | built in | built in | plugin (NppExec, a console) |
| Git: commit, push, diffs, history | built in | built in | plugin |
| Edit a server's files over SSH | built in (SFTP) | extension (Remote - SSH) | plugin (NppFTP) |
| Markdown preview | built in | built in | plugin |
| Licence | MIT | MIT source, Microsoft licence for the download | GPL |

## Shortcuts

Most keys are VS Code's; a few (Ctrl+Q, Ctrl+E, Ctrl+Shift+Insert) are JetBrains'.

| | |
|---|---|
| Open folder / file | Ctrl+K Ctrl+O / Ctrl+O |
| Go to file / line / recent files | Ctrl+P / Ctrl+G / Ctrl+E |
| Command palette | Ctrl+Shift+P |
| Find / replace / in files | Ctrl+F / Ctrl+H / Ctrl+Shift+F |
| Save | Ctrl+S (files also save as you type) |
| Close tab / reopen | Ctrl+W / Ctrl+Shift+T |
| Explorer / Git / side panel | Ctrl+Shift+E / Ctrl+Shift+G / Ctrl+B |
| Terminal / new PowerShell terminal | Ctrl+` / Ctrl+Shift+` |
| Run the script or selection | F5 |
| Markdown preview | Ctrl+Shift+V |
| Format document | Shift+Alt+F |
| Go to definition / rename symbol | F12 / F2 |
| Completion / quick information | Ctrl+Space / Ctrl+Q |
| Toggle bookmark / next / previous | Ctrl+K Ctrl+K / Ctrl+K Ctrl+N / Ctrl+K Ctrl+P |
| Paste from history / as plain text | Ctrl+Shift+Insert / Ctrl+Alt+Shift+V |
| Word wrap | Alt+Z |
| Settings | Ctrl+, |

All of them are in the command palette, and in Settings.

## Updates

Nibbles asks GitHub for the list of releases when it starts and once a day, sending nothing but its name and version. The
installed copy downloads a newer one, checks it against the release's SHA-256, and installs it when you close Nibbles or
press "Restart to update" in the status bar. The portable and Linux copies only say that one is out. Turn the checks off in
Settings; Help, Check for Updates asks at once.

## Helping

Found something wrong, or missing? [Open an issue](https://github.com/shenlong21/Nibbles/issues/new/choose) (Help, Report a
Problem opens the issues page). How to report a fault well, and how to build Nibbles yourself, are in
[CONTRIBUTING.md](CONTRIBUTING.md). What is being worked on and what comes next is in
[docs/STATUS.md](docs/STATUS.md); what is known to be wrong in each release, in [CHANGELOG.md](CHANGELOG.md).

## Licence

MIT. See `LICENSE`, and `THIRD_PARTY_NOTICES.md` for what it builds on: [Passenger](https://github.com/Zaneris/passenger)'s
terminal, editor and colours, the Fluent UI icons, JetBrains Mono and Inter. The language servers are not part of Nibbles:
they are downloaded when you ask, each under its own licence.
