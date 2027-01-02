# Status

The one page to read for what is being worked on, what comes next and what waits. 0.1.7 is the newest release
(2026-12-28); 0.1.8 is prepared, and holds all that `main` has.

- What is finished is in its ledger (`docs/features/`, whose README says how work is run) and in `CHANGELOG.md`, not here.
- A line here says what a thing is and links to the rest. A rule test holds that every open ledger is in Now, every waiting one
  in Backlog, no finished one in Now, and that this stays a page.
- What it held before 2026-12-26 is in Git: `git show 693f28d:docs/STATUS.md`.

## Now

- **The release of 0.1.8** (the owner, 2027-01-01: "lets make a release"): prepared; the owner pushes, tags and publishes it.
  It waits for the next line.
- [A program's output cut short on a busy machine](features/2027-01-02-program-output-cut.md), which failed CI on Windows: found and approved; being mended.
- [Features as modules](features/2026-12-26-feature-modules.md), so that each can have its switch: audited; the known faults it waited for are done.

## Next, in order

The known faults, which the owner put before anything new (2026-12-28), are done, [trusting a folder](features/2026-12-31-folder-trust.md)
the last. What follows is as recommended on 2026-12-26 and not settled by the owner. Each gets its ledger when it starts.

1. **A switch for each of the 20 older features** ([the list](feature-list.md), [the rule](feature-switches.md)), on the modules above.
2. **Find in Files:** scopes, and a preview under the rows.
3. **The themes:** taken again from Passenger's on 2026-12-26; to be used by hand; then a theme gallery, one window with every
   control and state.
4. **Small things:** a button for tabs past the row's end, GraphQL's colours, and the other small rows of
   [Passenger's features](passenger-features.md) and [window](passenger-diff.md).
5. **The foundations** left in the local audit (`reference/`, not in the repository): rules for background work, and package lock files.
6. **The next release,** only when the owner says so. To check with it: Restart to update with several windows open, and
   whether the Linux AppImage's own updating needs FUSE.
7. **More languages** (`REQUIREMENTS.md`, Later): Python, then C# and Java, now that a folder can be trusted.

## Backlog

Set aside by the owner; not started until they say so.

- **How work is run:** built, merged and in use; three items wait for a feature to show them
  ([ledger](features/2026-12-29-how-work-is-run.md)). 2026-12-29.
- **Terminal links:** a web address, a file at its line, a server's path, on Ctrl+click
  ([ledger](features/2026-12-16-terminal-links.md); its Q1 and Q4 wait for an answer). 2026-12-26.
- **Previews:** images, CSV as a table, side-by-side Markdown, SVG and HTML. 2026-12-26.
- **More ways to connect to a server:** jump hosts, ssh-agent and Pageant, `~/.ssh/config`. 2026-12-26.
- **Open with sudo…:** a server's file only root can read, as a sudoers file
  ([sudo saves](features/2026-12-18-server-sudo-saves.md), A9). 2026-12-23.
- **The site on a phone:** the second round was made for the desktop only
  ([ledger](features/2026-12-26-readme-and-site.md), A10). 2026-12-26.
- **Inlay hints.**

## Later

Ideas, in no order.

- **Languages:** TOML and `.env` colours; more of the language server
  protocol (code actions, workspace symbols, semantic colours, ShellCheck); the kind of a usage.
- **Server Explorer:** Permissions… (chmod), and dragging out to the system's file manager.
- **Files:** Recently Changed Files, a viewer for large files, a language picker for untitled files, a replaced file's owner,
  group and ACLs kept ([why not yet](passenger-decisions.md)).
- **Settings:** indentation where nothing says, a keymap page.
- **The window:** a polish pass screen by screen against the references, at 100% scale.
- **Reach:** macOS, and `nibbles .` on the command line.
- **Version 2:** an MCP server (files, search, tabs, Git status; no commands, commits or pushes).
- **Not in version 1:** extensions, a keybinding editor, a debugger, a build or test system, .NET project features, built-in AI
  chat, a merge tool, blame, a branch graph, WSL, Explorer right-click.

## Known to be wrong

- A Nibbles 0.1.6 or older left running beside a newer one can still write over its settings and tabs.
- On Linux the tests of the server windows can hang when the suite runs in four parts at once (`tests/FLAKES.md`).
- No shadow on menus and flyouts.
- A huge one-line file takes about 560 MB.
- Source Control writes a folder two ways on Windows (`src\deep` and `src/deep`).
- Closing Nibbles while a commit or a push runs ends it half way without asking.
- In a side 160 wide, "Sign-off" is drawn under the history button by Source Control's message box.
- The History window says "No earlier versions yet." of a list it could not read.
- A folder just answered for in one window can be asked about once more in another; and the completion list and hover card have
  four small faults as the view moves ([both](features/2027-01-01-release-ci.md), Review).
- A save refused because another program holds the file is said, and the text kept, but it is not tried again until the next edit,
  a save by hand or leaving the window.
- Contrast and colour choices are not settled (Next, 3).

Tests that fail now and then are in `tests/FLAKES.md`.

## Never checked by hand

- Linux: the terminal, scripts, Git, language servers, ssh, the keyring prompt.
- The Setup.exe on a computer that never had Nibbles. (The owner's own copy was updated to 0.1.7 on 2026-12-28.)
- Menus and dialogs in the new shapes; a real crash and the next start's line.
- Several windows: coming to the front on X11 and Wayland, one as administrator, Restart to update, a log-off.
- Trusting a folder: on a mapped network drive, and with the real language servers.
- The Server Explorer with a login that asks more than the password (a one-time code).
