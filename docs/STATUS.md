# Status

What is being built and what comes next. Each feature's asks, items, review and audit are in its ledger in
`docs/features/` (how work is run: `docs/features/README.md`). Version 0.1.6 is released (2026-12-25; what each
release brought is in `CHANGELOG.md`). This file was cut down on 2026-12-09; what it held before (each merged step's
checks, the history table) is in Git: `git show 6138cea:docs/STATUS.md`.

## Now

- **Saving with sudo on Ubuntu 26.04**, whose sudo is sudo-rs: done ([ledger](features/2026-12-23-sudo-rs.md)). Nibbles knows
  its answers, and CI's setup of the real sudo tests works there.
- **Feature switches, and the animations as the first of them:** done
  ([ledger](features/2026-12-22-feature-switches.md)): every new feature has one switch in Settings
  ([the rule](feature-switches.md)); Settings › Appearance › Animations turns off the side panels', the folders' and the
  code folds' slides, together or each. A fold with others shut inside it slides too
  ([ledger](features/2026-12-22-nested-fold-slide.md)). Next: a switch for each of the 20 features from before the rule.
- **The differences from Passenger, the window's parts:** done, the first five of `passenger-diff.md`'s "What to do first"
  ([ledger](features/2026-12-10-passenger-window-parts.md)).
- **The popups, the title bar and the status bar:** done ([ledger](features/2026-12-10-passenger-popups-bars.md)): every
  popup on one frame with a title row (name, count, "Open in Find Window"), Tab kept inside, a Usages popup under the caret
  for Find Usages; Back, Forward and a magnifier (Find in Files) in the title bar; the changes as a pencil and count, the
  problems as a tick or counts, "from .editorconfig". Left: the kind of a usage (the servers do not say it).
- **The settings window, as Passenger's:** done ([ledger](features/2026-12-11-settings-window.md)): pages under a search
  box, each setting declared once (a rule test holds it), changes at once with Reset to default, greyed rows say why, the
  folder's `.editorconfig` values under their rows, links into Settings from the Explorer, the indentation and Local
  History; new settings for the editor (font, spacing, ligatures, line numbers, wheel zoom), the terminal (shell, font,
  size, cursor, copy on selection), start, closing and one-click open. Later: indentation where nothing says, a keymap
  page.
- **The editor's commands, tabs, Git and moving around (the short list, 1 to 3):** done
  ([ledger](features/2026-12-11-editor-commands.md)): fold levels, fold recursively, to definitions and doc comments; plain
  paste, new line above and below, delete to line end and start; Close to the Left, one split Commit button, Compare Files
  of two Explorer rows; Go to Line as a popup taking `:column`; Last Edit Location, next and previous usage, method up and
  down, Find in Selection, the word at the caret; two-key keys (Open Folder is now Ctrl+K Ctrl+O). Left: the palette can
  run the wrong command when Enter follows the letters at once (older than this; a fix of its own).
- **Bookmarks** (the short list, 4): done ([ledger](features/2026-12-15-bookmarks.md)). It has Toggle, Next and Previous
  (Ctrl+K Ctrl+K, N, P), numbered bookmarks 1 to 9 (Ctrl+Shift+digit to set, Ctrl+digit to go; 0 from the palette), a
  ribbon in the gutter, and the Bookmarks window at the left under the Explorer (Ctrl+K Ctrl+W). Bookmarks are kept per
  folder and carried through a rename or move.
  - The stripe now has Passenger's rule between its groups.
  - A key that cannot run says why.
  - Fixed on the way: Ctrl+6 to 9 read as Ctrl+Enter; a folder opened again in one window losing its tabs. `passenger-features.md` was refreshed against Passenger `c0791cbc3`
  (0.5.5) on 2026-12-15, with a table of what Passenger brought since 10 December.
- **Recent Files and Paste from History** (the short list, 5): done
  ([ledger](features/2026-12-16-recent-files-paste-history.md)). Recent Files (Ctrl+E) lists the folder's files lately
  in front, open and closed, kept with the folder across a restart and carried through a rename or move; Delete takes a
  row off. Paste from History (Ctrl+Shift+Insert) offers the window's last 100 copies (editors, the terminal, Copy Path,
  Problems' Copy, Copy Hash), never saved and never the password Connections copies. Go to File's rows now have file
  icons too. Later: Recently Changed Files.
- **Server Explorer** (for network admins): done ([ledger](features/2026-12-16-server-explorer.md)).
  - Explore Files in a connection's menu opens a page that lists a server's folders as `ls -la` does, under a breadcrumb
    you can click or type into.
  - Files open in the editor and save back by swapping in a checked copy, or in place with a backup beside the file.
    Each save is read back, and the file's bytes are kept.
  - One SSH login per server, through SSH.NET, shared by the page and its files. Nothing retries or reconnects by
    itself, and the status bar shows the connection.
  - Nothing remote is written to the local disk or restored.
  - Checked by hand against a real server with a password login (the owner, 2026-12-16).
  - **Next for it, in this order (the owner, 2026-12-17: "we are going to complete the connections and server explorer
    ones"), each a ledger of its own:**
    1. ~~Changing files on the server~~: done 2026-12-18 ([ledger](features/2026-12-17-server-explorer-changes.md)).
       New File and New Folder, Rename (F2), Delete asked first (a folder counted first), Cut and Paste or a drag onto a
       folder row to move (Paste into the folder shown), Copy Path of many rows and Copy as `user@host:/path`; uploads
       and downloads by dragging between the Explorer (or the system's file manager) and the page, or from the menu, each
       file written beside and swapped in whole; a clash asks Replace, Skip or Cancel; progress, Stop and a summary in
       the status bar, on the page's one login. Checked by the owner by hand. Later: Permissions… (chmod); a drag out
       to the system's file manager.
    - ~~Running scripts on the server~~ (asked 2026-12-18, before item 2): done 2026-12-18
      ([ledger](features/2026-12-18-server-scripts.md)). The page's header has Terminal, one terminal a server that is
      never logged out; a shell script's menu has Run (typed into that terminal as `cd` and `./name`, its exit code shown,
      Ctrl+C stopping only the script) or, where this login may not run it, Make Executable and Run; Make and Remove
      Executable for one row or many; F5 on an open remote script saves it and runs it there; arguments are set from the
      path bar and shown over the editor with Clear; every run asks first, "Don't ask again" kept per server. Checked by
      the owner by hand.
    2. ~~Saving files that need sudo~~ (most of `/etc`): done 2026-12-23, checked by the owner by hand
       ([ledger](features/2026-12-18-server-sudo-saves.md)). A save the server refuses offers Save with sudo…; the text
       goes to a private copy, then one root script swaps it in keeping owner, group and mode, and it is read back. The
       password is asked once per server and kept in memory only; NOPASSWD asks nothing. A sudoers file is saved only
       after `visudo` checks it, root 0440. A link, a folder moved since the tab opened, and a server whose `mv` has no
       `-T` are refused, saying why; no backup is made. A file only root can read (a sudoers file) is not opened yet:
       its open says Permission denied (A9).
    3. ~~The terminal on the same login~~: dropped by the owner 2026-12-19 ("we can skip the server one login";
       [ledger](features/2026-12-18-server-one-login.md)): SSH.NET cannot share a login, so a server stays two.
    4. ~~The audit's leftovers~~: dropped by the owner 2026-12-26 ("existing functionality works fine";
       [ledger](features/2026-12-25-server-explorer-leftovers.md)): focus
       after Escape in the typed path; the crumbs of a remote file's path bar opening what is beside them; times in the server's zone rather than the viewer's.
    5. More ways to connect (Q4): in the Backlog below.
    6. Links in an SSH terminal (in the Backlog below): Ctrl+click a server path to open it through the Server Explorer (with the terminal
       links, `feature/terminal-links`, whose ledger has the owner's answers to Q2 and Q3; Q1 and Q4 wait).
    - Not yet tried: a login that asks more than the password (a one-time code). The window tests passed on Linux
      (WSL, 2026-12-16, all 651, the real-server tests among them).
- **Safety fixes before the launch:** done ([ledger](features/2026-12-16-safety-fixes.md)), the foundations backlog's first
  group. A save follows a symbolic link, keeps the file's permissions (setuid too) off Windows, writes a hard-linked file in
  place, and refuses a read-only file at once; Local History's copies are owner-only; a byte order mark followed by bytes
  not of its encoding is "not text" rather than a crash; a language server message that cannot be read ends that server
  and goes to the crash log, rather than leaving requests waiting. Later: a replaced file's owner, group and ACLs
  (`passenger-decisions.md`, "Saving a file"). The terminal links wait on their own feature.
- **The README, for people who have never seen Nibbles:** done ([ledger](features/2026-12-16-readme-rework.md)). Pictures
  first (the window at work and an 11 s GIF), why Nibbles with Nibbles and VS Code measured on one laptop, each feature
  with its picture, a comparison with VS Code and Notepad++ that says only what can be checked; CONTRIBUTING and issue
  forms, issues only. The pictures are drawn headless from a made-up folder (`docs/demo`) by `scripts/pictures.ps1`.
  Found on the way: a run's colours in the terminal were lost in the pictures, fixed below.
- **The terminal's colours lost in a test run:** fixed ([ledger](features/2026-12-17-terminal-colours.md)). Not a race: a
  runner that sets `NO_COLOR` (an agent's PowerShell) passed it through the terminal to PowerShell, which then wrote no
  colour. The window tests take it away; the app is unchanged and still hands a person's own `NO_COLOR` on. The README
  pictures and the GIF were made again with colour, after the server explorer's picture was fixed (its fake server's home
  had been left empty).
- **Next:** to be chosen by the owner. Open: two windows overwriting each other's session and the palette's wrong command (Known to
  be wrong, below); Find in Files' scopes; the tabs' chosen mark; a switch for each of the 20 older features.

## Next, in order

The owner's order (2026-12-10): the release, then the differences from Passenger, then the fixes, then more languages.

1. **The differences from Passenger:** the features (`docs/passenger-features.md`) and the window's parts and behaviour
   (`docs/passenger-diff.md`), both compared afresh on 2026-12-10.
2. **The foundations backlog** in `reference/audit-2026-12-08.md` (local only: it lists unfixed faults of a released build,
   so it stays out of the repository). Its order: safety first (a save on Linux keeps the file's mode and links; a file with
   a byte order mark and a bad byte must not crash; a garbled language server message ends the server, not hangs it;
   terminal links), then one locked state store for settings and session and one starter for programs, then rules for
   background work and lock files, then everyday edges, then trusting a folder. Mark each done in that file.
3. **The release after the fixes,** with a Linux AppImage that updates itself through Velopack (the package script and
   release workflow make it; `VelopackUpdater` takes Linux; whether it needs FUSE is to be checked). Update the installed
   release before it to it first. Release only when told.
4. **More languages** (`REQUIREMENTS.md`, Later 3 and 4): Python, then C# and Java once a folder can be trusted.
5. **The themes in the running app:** nobody has used them by hand yet; then a **theme gallery** (one window with every
   control and state) to judge a theme at once.
   - **Sync the themes with Passenger's, and correct the light palettes** (the owner, 2026-12-10: "record the theme sync
     and light theme color pallete correction in nibbles according to passenger for later"): take each built-in theme's
     colours again from Passenger's palettes and how Passenger works them out, the light variants above all. Seen so far:
     in Passenger dark the chosen row's wash is duller than in Passenger's own picture (`ThemeBuilder`'s `Selection`;
     the window parts ledger, review finding 3).
6. **A polish pass against the references,** screen by screen, with reference screenshots at 100% scale; the contrast
   complaints and the light variants.
7. **Check by hand what was never seen:** Linux (terminal, scripts, Git, language servers, ssh, the keyring prompt), the
   Setup.exe and an update from GitHub's releases, menus and dialogs in the new shapes, a real crash and the next start's
   line, two windows on one folder with untitled files.

## Known to be wrong

- No shadow on menus and flyouts.
- The palette can run the wrong command when Enter follows the letters at once: it picks before it filters (a fix of its
  own; seen 2026-12-11, older than the editor commands feature).
- A huge one-line file still takes about 560 MB.
- Source Control writes a folder two ways on Windows (`src\deep` and `src/deep`).
- `crash.log` keeps an exception whole: a secret in its message is not masked.
- Two windows each write the whole `session.json`: one can write a folder's stale state over the other's and lose its bookmarks
  (and tabs). Not fixed with Bookmarks.
- Contrast and colour choices are not settled; Dracula has no light variant of its own.

## Backlog

Set aside by the owner on 2026-12-26; not started until they say so.

- **More ways to connect:** jump hosts, ssh-agent and Pageant, `~/.ssh/config` (the Server Explorer's item 5).
- **Terminal links:** a web address, a file at its line and a server's path open on Ctrl+click (the Server Explorer's item 6 and
  the short list's item 6). Its ledger is on `feature/terminal-links`, not merged; its Q1 and Q4 wait for an answer.
- **Previews:** images, CSV as a table, and side-by-side previews of Markdown, SVG and HTML (the short list's item 7).

## Later

- Inlay hints (deferred by the owner); more of the language server protocol (code actions, find usages, workspace symbols,
  semantic colours, ShellCheck, TOML); a large-file viewer; TOML and `.env` highlighting, Python, macOS; `nibbles .` on the
  command line; a side-by-side Markdown split; a language picker for untitled files.
- Server Explorer: opening a file only root can read (a sudoers file, most of `/etc/ssh`), by "Open with sudo…" where
  an open is refused for permission, read with the sudo login and password a sudo save uses; it makes the visudo-checked
  sudoers save reachable on a real server (the owner, 2026-12-23: "keep that in backlog";
  [sudo saves](features/2026-12-18-server-sudo-saves.md), A9).
- Version 2: an MCP server (files, search, tabs, Git status; no commands, commits or pushes).
- Out of scope for version 1: extensions, a keybinding editor, a debugger, a build or test system, .NET project features,
  built-in AI chat, a merge tool, blame, a branch graph, WSL, Explorer right-click.

## Done (with a ledger)

- 2026-12-23 [Saving with sudo where sudo is sudo-rs](features/2026-12-23-sudo-rs.md)
- 2026-12-23 [Source Control's tabs under its buttons](features/2026-12-22-source-control-tabs.md)
- 2026-12-23 [Server Explorer: saving files that need sudo](features/2026-12-18-server-sudo-saves.md)
- 2026-12-22 [The site's review](features/2026-12-22-site-review.md)
- 2026-12-18 [Server Explorer: running scripts on the server](features/2026-12-18-server-scripts.md)
- 2026-12-18 [Server Explorer: changing files on the server](features/2026-12-17-server-explorer-changes.md)
- 2026-12-16 [Recent Files and Paste from History](features/2026-12-16-recent-files-paste-history.md)
- 2026-12-16 [Bookmarks](features/2026-12-15-bookmarks.md)
- 2026-12-11 [The editor's commands, tabs, Git and moving around](features/2026-12-11-editor-commands.md)
- 2026-12-10 [Passenger's window parts: rows, the Explorer following, scrollbars, tool window options](features/2026-12-10-passenger-window-parts.md)
- 2026-12-09 [Untitled files](features/2026-12-09-untitled-files.md)
- 2026-12-09 Paste crash fix and crash log (before ledgers: commits 7544afc, ab0797d)
