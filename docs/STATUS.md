# Status

The one page to read for what is being worked on, what comes next and what waits. 0.1.6 is the newest release
(2026-12-26). On `main` since, in no release yet: the terminal key's fix, the editor's fixes, the themes' new colours and local scripts' arguments.

- What is finished is in its ledger (`docs/features/`, whose README says how work is run) and in `CHANGELOG.md`, not here.
- A line here says what a thing is and links to the rest. A rule test holds that every open ledger is in Now, every waiting one
  in Backlog, no finished one in Now, and that this stays a page.
- What it held before 2026-12-26 is in Git: `git show 693f28d:docs/STATUS.md`.

## Now

- [The palette runs the wrong command](features/2026-12-26-palette-wrong-pick.md): fixed, in review.
- [Two windows overwrite each other's settings and session](features/2026-12-26-two-windows-state.md): designed, not yet built.
- [Features as modules](features/2026-12-26-feature-modules.md), so that each can have its switch: audited, waiting for the owner's yes.
- [Editor UI and UX](features/2026-12-26-editor-ux.md): eight faults and the themes done, in review; waiting for the owner's own list.
- [Three layout faults in small windows](features/2026-12-26-small-windows.md): fixed, in review.

## Next, in order

As recommended on 2026-12-26; the owner has not settled it. Each gets its ledger when it starts.

1. **A switch for each of the 20 older features** ([the list](feature-list.md), [the rule](feature-switches.md)), on the modules above.
2. **Find in Files:** scopes, and a preview under the rows.
3. **The themes:** taken again from Passenger's on 2026-12-26; to be used by hand; then a theme gallery, one window with every
   control and state.
4. **Small things:** a button for tabs past the row's end, GraphQL's colours, and the other small rows of
   [Passenger's features](passenger-features.md) and [window](passenger-diff.md).
5. **The foundations** left in the local audit (`reference/`, not in the repository): one starter for programs, rules for
   background work, lock files, everyday edges, then trusting a folder.
6. **The next release,** only when the owner says so. To check with it: an installed copy updating to it, and
   whether the Linux AppImage's own updating needs FUSE.
7. **More languages** (`REQUIREMENTS.md`, Later): Python, then C# and Java once a folder can be trusted.

## Backlog

Set aside by the owner; not started until they say so.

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

- Two windows each write the whole `session.json` and `settings.json`: one can write stale state over the other's, and lose its
  tabs, bookmarks or settings (in Now).
- The palette can run the wrong command: it picks before it filters (in Now).
- On Linux two `SmallWindowTests` fail each time (the stripe in Phosphor at 720, and names that come back with a theme's font), found 2026-12-26.
- `PathCrumbsTests.A_click_on_the_empty_end_...` fails each time it is run alone on Windows, found 2026-12-26 (`tests/FLAKES.md`).
- No shadow on menus and flyouts.
- A huge one-line file takes about 560 MB.
- Source Control writes a folder two ways on Windows (`src\deep` and `src/deep`).
- `crash.log` keeps an exception whole: a secret in its message is not masked.
- In a side 160 wide, "Sign-off" is drawn under the history button by Source Control's message box.
- The History window says "No earlier versions yet." of a list it could not read.
- Contrast and colour choices are not settled (Next, 3).

Tests that fail now and then are in `tests/FLAKES.md`.

## Never checked by hand

- Linux: the terminal, scripts, Git, language servers, ssh, the keyring prompt.
- The Setup.exe, and an update from GitHub's releases.
- Menus and dialogs in the new shapes; a real crash and the next start's line; two windows on one folder with untitled files.
- The Server Explorer with a login that asks more than the password (a one-time code).
