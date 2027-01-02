# Changelog

## 0.1.8 (2027-01-01)

For Windows and Linux (x64). The same downloads as 0.1.7; an installed 0.1.7 offers this one by itself. The first time you open
a folder you already use, this version asks whether you trust it.

### New since 0.1.7

- **Trusting a folder.** Before Git or a language server runs in a folder, Nibbles asks once whether you trust it: Trust,
  Trust Parent Folder or Open Without Trusting. Folders you already use are asked about too, each the first time you open it.
  Without trust, files are still read, edited, saved and searched, and Local History is kept; there are no changes, branches
  or commits, and no completion or problems from a server. Trust Folder… in Source Control, in the File menu and over a file
  asks again. Cloning from a folder of this computer asks about that folder too.
- **Trusted folders** are listed in Settings, Version Control, each with Forget, which takes the answer back. If a commit or a
  push is under way there, it asks before stopping it. Folder trust, in the same place, turns all of this off: every folder is
  then trusted.
- **Your system's own shell.** A new terminal opens the shell the system has for you: on Linux your own, zsh and fish
  included, and on Windows PowerShell. Settings, Terminal, Shell offers the others found on the computer. Command Prompt is
  new on Windows, and what was called Git Bash is called Bash on Linux.
- **Nibbles can start empty.** With no folder to open, as on a first start, it opens with no folder instead of on your home
  folder. Open a folder when you like: the files, text and terminals you have open stay. A terminal opens in your home
  folder until then. Text typed with no folder open comes back at the next start, in a window of its own if that start
  opens a folder.
- **Started from a terminal** with no folder named, Nibbles no longer takes the folder you are in on a first start. Name it
  after the program, as in `nibbles .`, to open it. (The installer does not put `nibbles` on the PATH.)
- **If your last folder was your home folder,** it is not reopened the first time. It stays in the recent folders, with its
  tabs.
- **Server connections** saved while no folder was open are still kept under your home folder, and show when you open it.
  A window with no folder has a list of its own, which starts empty.
- **Background picture and Corners**, in Settings, Appearance. A theme's picture can be turned off, and the shape of the
  corners, tabs and headers can be chosen over the theme's own.
- **Language servers at named versions.** Installing one fetches the version Nibbles names, checked before it is used:
  PowerShell Editor Services 4.7.0, and the Bash (5.8.1), YAML (2.0.0) and JSON (4.10.0) servers with everything they
  depend on. The question before installing says the version and the Node it needs. Servers already installed go on working.
- **Limits for Git.** A command that only looks is ended after 60 seconds, and Source Control offers Try Again. A change,
  such as a commit or a push, is ended after 10 minutes, and a clone after 10 minutes in which Git said nothing. If a lock
  file is left, it is named; Nibbles never deletes one.
- **Stop** ends a fetch, pull, push or commit: in Source Control, in the status bar, or as Git: Stop in the palette.
- **Nothing left running.** Git commands, language servers and installs that Nibbles started end with it, however it ends.
  Terminals and the file manager are left alone, and so is what Git leaves open once it has ended by itself, such as the
  browser a sign-in opened. Stop, or closing Nibbles during the sign-in, may close that browser.

### Fixed

- `crash.log` no longer holds passwords or passphrases given to Nibbles, or the user and password written in an address. A
  crash log from an earlier version should be looked through before it is sent.
- Pasting into a folder that has just been deleted no longer makes it again. The status bar says it is gone, and what was
  copied or cut can still be pasted.
- A line read at a slow moment, such as the first line of the first file opened, no longer stays partly coloured until it is
  edited.
- Lines below blank ones take their new colours when lines added above them open or close a comment or a string.
- The marks beside added, changed and removed lines follow your typing. They came more than a second after it, once the file
  was saved and Git had read it.
- Discarding a change no longer puts its lines in the wrong place when the text is edited before Git has answered, or while the
  change's card is open. Nothing is put back then, and the status bar says so.
- The completion list no longer closes by itself less than half a second after you stop typing.
- On a very busy computer, what Git answered could be lost, and Source Control could then show too little or say that the
  repository is elsewhere. It is now waited for until it is read.

### Known to be wrong

- zsh, fish, sh and Command Prompt terminals have no command marks, so Ctrl+Up, Ctrl+Down and the red mark of a failed
  command do nothing in them.
- Command Prompt cannot stand in a network folder (`\\server\share`). It says so and opens in the Windows folder.
- A clone from a folder of this computer ends, with no question first, if that folder is forgotten meanwhile. It says so.
- A Git worktree inside a trusted folder opens without a question, though the repository that keeps its history was never asked
  about. A no given to that repository does count.
- What 0.1.7 lists below as known to be wrong still is.

### Not yet seen working

- Trusting a folder on a mapped network drive.
- By hand, only the tests have: trusting a folder with the real language servers; starting with no folder; and, as in 0.1.7,
  Restart to update and logging off with several windows, and a second start bringing its window to the front on Linux.

## 0.1.7 (2026-12-27)

For Windows and Linux (x64). The same downloads as 0.1.6; an installed 0.1.6 offers this one by itself. Close every window
of the older Nibbles before starting this one.

### New since 0.1.6

- **Arguments for local scripts.** A `.ps1`, `.sh` or `.bash` file has the Set Arguments button in the path bar and Set
  Script Arguments in the palette, as a server's script does. While arguments are set, a notice over the editor shows them,
  with Clear, and every run of the whole file passes them; a selection runs without. They are kept while the window is open.
- PowerShell's line is split into words, quotes keeping a word whole, and nothing in it is evaluated. Bash reads the line as
  its shell would.
- **A switch for them.** Settings › Terminal › Script arguments turns arguments off for local and server scripts alike.
- **One Nibbles for all windows.** New Window and Open Folder open in the Nibbles that runs, and starting it again hands your
  folder or file to it. A folder already open comes to the front instead of opening twice, New Window opens the Welcome page,
  and a changed setting shows in every window at once. An error that ends Nibbles now closes every window.
- **Restart to update** closes every window, each asking about its unsaved files, and then installs.
- **Themes.** Their colours are taken again from Passenger's. Dracula has its own light side, Alucard, and Nightjar has Night
  Owl Light. Nocturne and Dracula had the same colours and are now one theme, Dracula, which a kept Nocturne becomes. Slate
  has no light side: it stays dark, and Settings says why.
- The status bar says how much is selected and how many carets there are.
- The palette puts the commands you ran last first.
- The bar of the editor's tabs shows only while a tab is open.

### Fixed

- The palette, Find in Files, Find Usages, Problems and Save As could act on the wrong row when a key such as Enter followed
  the letters at once.
- Ctrl+` did not open the terminal again after hiding it, and a hidden terminal panel came back when its last shell ended.
- In a small window: a stripe's names printed over each other, a notice's buttons were cut off, and the Server Explorer's file
  names were pushed out of view.
- Line numbers stood out of line in diffs and sticky lines, and the sideways scrollbar covered the last line.
- The hint in an empty field was hard to read in the light theme.
- With several windows open, one could write over another's settings, tabs, bookmarks, recent files, saved connections and
  untitled files. A Nibbles 0.1.6 or older left running beside this one still can, until it is closed.
- "Close anyway", where a file could not be saved, also deleted untitled files with text.
- A damaged settings or session file is set aside as `.bad` and told of, and one that is in use is not written over.
- Closing a window with a terminal open froze it for three seconds.
- A local Bash script always ended with "[finished with exit code 0]", whatever it returned.
- Ctrl+C in a local Bash run closed the shell with the script. It now stops the script alone and leaves the prompt.
- In Git Bash, a script whose path holds a `'` and no space did not run.
- The Explorer lost its chosen row, and F2 or Delete then did nothing, when a file was added or removed beside it.
- After another folder was opened in the same window, New File and New Folder could still write into the folder left.
- New Folder made a folder again that was deleted while the new name was being typed. It now says that the folder is gone.

### Known to be wrong

- The Server Explorer: a file only root can read (a sudoers file on most servers) cannot be opened yet, so it cannot be
  saved with sudo either.
- A save with sudo makes a new file in the old one's place, so another hard link to it keeps the old text. No backup is
  made.
- A file whose Local History list is damaged keeps no new versions until the list is forgotten, 30 days after it was last written.
- The Server Explorer: after Escape in a typed path, the page has no keyboard focus until a click; file times show in
  your time zone, not the server's.
- Running a script assumes the server's login shell reads sh's syntax (bash, sh, zsh): under fish or csh the exit line,
  or a name with a `'`, may come out wrong.

### Not yet seen working

- By hand, only the tests have: a second start bringing its window to the front on Linux; Nibbles as administrator beside an
  ordinary one; Restart to update with several windows; logging off with several windows.
- Save with sudo on a server with BusyBox or BSD tools, or with fish or csh as the login shell.

## 0.1.6 (2026-12-26)

For Windows and Linux (x64). The same downloads as 0.1.5; an installed 0.1.5 offers this one by itself.

### New since 0.1.5

- **Server Explorer: save files that need sudo.**
  - When the server refuses a save for permission (most of `/etc`), the notice offers Save with sudo…. Nothing uses sudo
    until you choose it. Later saves of that file use sudo while its tab is open, and the path bar says "Saved with sudo".
  - The sudo password is asked once per server and kept in memory only. A login that needs no password for sudo is not
    asked. A wrong password asks again; nothing retries by itself.
  - The text goes to a private copy first, then replaces the file in one step, keeping its owner, group and mode. The file
    is read back and compared, and your edits stay in the tab if anything fails.
  - A sudoers file is saved only after `visudo` accepts it. If it does not, you see its message and the file is unchanged.
  - Links are refused: open the file the link leads to and save that. So is a file whose folder has moved or become a link
    since you opened it, and a server whose `mv` has no `-T`.
  - Works with the classic sudo and with sudo-rs, which Ubuntu 26.04 uses.
- **Animations.** The side panels, the rows under a folder, and folded code slide open and shut. Settings › Appearance ›
  Animations turns them off, all together or each on its own, at once and with no restart.
- **A new app icon.**

### Fixed

- In a narrow side panel, Source Control's Changes and Stashes tabs ran under the buttons beside them. Tabs now shorten to
  fit, show the whole name in a tip, and scroll with the wheel when there is still no room. The tabs of Find with many
  searches do the same, and the open one stays in view.
- Local History could lose the kept versions of a file, when its list could not be read for a moment or two windows saved the
  same file at once. A list that cannot be read is now left as it is, and windows take turns.
- A message about work that ended after its window was closed no longer causes an error.

### Known to be wrong

- The Server Explorer: a file only root can read (a sudoers file on most servers) cannot be opened yet, so it cannot be
  saved with sudo either.
- A save with sudo makes a new file in the old one's place, so another hard link to it keeps the old text. No backup is
  made.
- Two windows open at once each write all of the settings and the open tabs, so one can undo what the other changed.
- A file whose Local History list is damaged keeps no new versions until the list is forgotten, 30 days after it was last written.
- The palette can run the wrong command when Enter follows the letters at once: it picks before it filters.
- The Server Explorer: after Escape in a typed path, the page has no keyboard focus until a click; file times show in
  your time zone, not the server's.
- Running a script assumes the server's login shell reads sh's syntax (bash, sh, zsh): under fish or csh the exit line,
  or a name with a `'`, may come out wrong.

### Not yet seen working

- Save with sudo on a server with BusyBox or BSD tools, or with fish or csh as the login shell.
- The animations and the shortened tabs by hand on Linux; there only the tests have run.

## 0.1.5 (2026-12-18)

For Windows and Linux (x64). The same downloads as 0.1.4; an installed 0.1.4 offers this one by itself.

### New since 0.1.4

- **Server Explorer: change files on the server.**
  - New File, New Folder, Rename (F2) and Delete. Delete asks first, and a folder is counted before it goes.
  - Move with Cut and Paste, which goes into the folder shown, or by dragging rows onto a folder row.
  - Copy Path of one row or many, and Copy as `user@host:/path`.
  - Upload and download by dragging between Nibbles' Explorer, or your file manager, and the page, or from the menu
    (Upload Files…, Upload Folder…, Download…). Each file is written beside its place and swapped in whole, and uploads
    are read back.
  - A file that is already there asks Replace, Skip or Cancel, with "Do this for the rest".
  - The status bar shows the files and bytes as they go; a click stops the transfer. Closing the window during one asks
    first and leaves nothing half-written behind.
- **Server Explorer: run scripts on the server.**
  - Terminal in the page's header opens one terminal on that server, in the folder shown. It stays logged in, and a
    second click takes it to the folder the page shows.
  - A shell script's menu has Run, typed into that terminal (`cd` to its folder, then `./name`), so you can answer its
    questions and stop it with Ctrl+C. Its exit code shows when it ends.
  - A script this login may not run offers Make Executable and Run instead. Make Executable and Remove Executable work
    on one row or many, as `chmod +x` does.
  - F5 on an open remote script saves it to the server and runs it there.
  - Arguments are set once, from the button at the right of the path bar, and shown over the editor with Clear. The
    server's shell expands them.
  - Every run asks first, naming the server. "Don't ask again for this server" stops that, and the connection's settings
    turn it back on. A terminal you open from Connections is never typed into.

### Fixed

- A save follows a symbolic link instead of replacing it, keeps the file's permissions (setuid too) off Windows, writes a
  hard-linked file in place, and refuses a read-only file at once.
- Local History's copies are readable by you alone.
- A file with a byte order mark followed by bytes not of its encoding opens as "not text" instead of crashing.
- A language server message that cannot be read ends that server and goes to the crash log, instead of leaving requests
  waiting.

### Known to be wrong

- The palette can run the wrong command when Enter follows the letters at once: it picks before it filters.
- The Server Explorer: after Escape in a typed path, the page has no keyboard focus until a click; file times show in
  your time zone, not the server's.
- Running a script assumes the server's login shell reads sh's syntax (bash, sh, zsh): under fish or csh the exit line,
  or a name with a `'`, may come out wrong.

## 0.1.4 (2026-12-16)

For Windows and Linux (x64). The same downloads as 0.1.3; an installed 0.1.3 offers this one by itself.

### New since 0.1.3

- **Server Explorer.** Right-click a connection and choose Explore Files.
  - A page in the editor lists the server's folders as `ls -la` does: permissions, owner, group, size, date and name,
    hidden files too, folders first.
  - Move around with the breadcrumb (click a part, or Ctrl+L to type a path, `~` included), double-click or Enter,
    Backspace or Alt+Up, F5 to list again, and Back and Forward.
  - Files open in the editor. Ctrl+S writes a checked copy beside the file and swaps it in, so a dropped connection never
    leaves a file cut short. Where that would change the file (another owner, a folder you may not write, a link), the
    file is written in place with a backup beside it. Every save is read back, and the file keeps its encoding, byte
    order mark and line endings. A file changed on the server since you opened it asks before it is overwritten.
  - One SSH login per server, shared by the page and its files. Nothing retries or reconnects by itself. The status bar
    says Connecting, Connected or Disconnected, and a click reconnects. Servers are checked against your `known_hosts`.
  - Nothing from the server is written to your disk or reopened at the next start. Files over 10 MB are not opened.
- **Bookmarks:** Toggle, Next and Previous (Ctrl+K Ctrl+K, N, P), numbered bookmarks 1 to 9 (Ctrl+Shift+digit to set,
  Ctrl+digit to go), a ribbon in the gutter, and the Bookmarks window (Ctrl+K Ctrl+W). Kept per folder and carried
  through a rename or move.
- **Recent Files (Ctrl+E):** the folder's files lately in front, open and closed, kept across a restart; Delete takes a
  row off. Go to File's rows have file icons.
- **Paste from History (Ctrl+Shift+Insert):** the window's last 100 copies, from editors, the terminal, Copy Path and
  more. Never saved, and never the password Connections copies.

### Fixed

- Ctrl+6 to Ctrl+9 were read as Ctrl+Enter.
- A folder opened again in the same window lost its tabs.

### Known to be wrong

- The palette can run the wrong command when Enter follows the letters at once: it picks before it filters.
- The Server Explorer: after Escape in a typed path, the page has no keyboard focus until a click; file times show in
  your time zone, not the server's.

## 0.1.3 (2026-12-11)

For Windows and Linux (x64). The same downloads as 0.1.2; an installed 0.1.2 offers this one by itself.

### New since 0.1.2

- **Open Folder is now Ctrl+K Ctrl+O** (VS Code's key). Keys of two presses work: press the first, the status bar says it
  waits, then the second; Escape gives up.
- **Editor:** fold to a level (Ctrl+K Ctrl+1 to 5), fold and unfold recursively, Fold to Definitions, Fold Doc Comments;
  Paste as Plain Text; New Line Below and Above (Ctrl+Enter, Ctrl+Shift+Enter); Delete to Line End and to Line Start.
- **Moving around:** Go to Line (Ctrl+G) is a popup that moves the caret as you type and takes `line`, `line:column` or
  `:column`; Escape puts the caret back. Last Edit Location (Ctrl+K Ctrl+Q). Next and Previous Usage (F7, Shift+F7) light
  and step through the uses of the symbol at the caret, from the language server, else the word's matches. Method Up and
  Down. Find in Selection (Alt+L in the find bar). Find the word at the caret (Ctrl+F3, Ctrl+Shift+F3).
- **Tabs, Git, files:** Close to the Left. One Commit button whose drop-down holds Commit and Push (also in the palette).
  Compare Files: choose two files in the Explorer with Ctrl+click, or one and pick the other from the file list.
- **Settings** is a window of pages under a search box. A change takes effect at once, with Reset to default; a greyed
  row says why; the folder's `.editorconfig` values show under their rows. New settings for the editor (font, spacing,
  ligatures, line numbers, Ctrl+wheel zoom), the terminal (shell, font, size, cursor, copy on selection), what opens at
  start, closing, and opening a file with one click in the Explorer.
- **Popups** share one frame with a title row (its name, what it found, "Open in Find Window"); Tab stays inside them.
  Find Usages opens a Usages popup under the caret.
- **Title bar and status bar:** Back and Forward arrows and a magnifier (Find in Files) in the title bar; the changes as a
  pencil and count, the problems as a tick or counts, and the indentation says when it comes "from .editorconfig".
- **Tool windows:** each header has an Options button (also a right click on its stripe button) to move the window to any
  of six places, maximize it (or double-click its header) and hide it; where they were moved is kept, and Reset Layout
  brings back the theme's places. The window that has the keys shows it on its header.
- **Lists and scrollbars:** a chosen row is a rounded wash, as the theme shapes it; scrollbars are thin, without arrows,
  showing their track under the pointer. The Explorer follows the file in front (Always Select Opened File, in Settings).

### Fixed

- Picking a command from the palette that opens another popup (Go to File) showed nothing.

### Known to be wrong

- The palette can run the wrong command when Enter follows the letters at once: it picks before it filters.
- The first Fold to Definitions while a language server is still starting folds nothing and says nothing.
- Menus and flyouts have no shadow.
- A huge one-line file takes a lot of memory (about 560 MB).
- `crash.log` keeps an error's message whole, so anything secret in it is not masked.
- Contrast and colour choices are not settled; Dracula has no light variant of its own.

### Not yet seen working

- Linux, beyond start-up, the session and saved passwords.
- Next and Previous Usage and Fold to Definitions have been tried by hand with PowerShell's language server only.

## 0.1.2 (2026-12-10)

For Windows and Linux (x64). The same downloads as 0.1.1; an installed 0.1.1 offers this one by itself.

### New since 0.1.1

- **Themes:** fifteen to choose from in Settings: Passenger's twelve (Passenger, Harbour, Sorbet, Nocturne, Saffron,
  Bonbon, Ledger, Slate, Orbit, Nightjar, Moss, Phosphor), Cubicle, High Contrast and Dracula, each dark and light. A theme
  now sets more than colours: the shape of corners, tabs and headers, its fonts, a background picture, and where the tool
  windows stand (a right side, both sides, the bottom panel split in two, the editor's tabs in a column). Settings can
  overrule its tabs and buttons.
- High Contrast is used while the system asks for it, unless turned off in Settings.
- **Untitled files:** Ctrl+N, or a double click on the tab bar, opens one. They are kept for each folder and come back
  when the folder is opened again. Save asks where, in a box of its own: type the place, with the folders and files listed
  after each separator and completed with Tab. Closing one with text asks Save, Don't Save or Cancel.
- A side window left open comes back open, and a split panel's divider no longer draws over itself.

### Fixed

- Pasting closed the window.
- An unexpected error closed the window with nothing said. Errors are now written to `crash.log` in the data folder; an
  error on the window's thread is said in the status bar and Nibbles goes on, and after one that ended it the next start
  says so.

### Known to be wrong

- Menus and flyouts have no shadow.
- A huge one-line file takes a lot of memory (about 560 MB).
- `crash.log` keeps an error's message whole, so anything secret in it is not masked.
- Contrast and colour choices are not settled; Dracula has no light variant of its own.
- Copy password on Linux uses the ordinary clipboard, which a clipboard manager may keep in its history. It is cleared
  after 30 seconds.

### Not yet seen working

- The themes have been checked in pictures of the window, not yet used by hand.
- On Linux only start-up, the session and saved passwords have been seen working; the terminal, Git, the language servers
  and connections there have not.

## 0.1.1 (2026-12-08)

For Windows and Linux (x64).

### Downloads

- `Nibbles-win-x64-Setup.exe`: the installer for Windows. It installs for you alone, asks for no administrator, and keeps
  itself up to date.
- `Nibbles-win-x64-portable.zip`: unzip anywhere and run `nibbles.exe`. It says when a newer version is out.
- `Nibbles-linux-x64.tar.gz`: unpack and run `./nibbles`. It needs an X11 or XWayland desktop. It says when a newer
  version is out.

Nothing else to install: .NET comes with it. The programs are not signed, so Windows SmartScreen may warn ("More info",
then "Run anyway"). Coming from 0.1.0: settings and saved connections are kept; delete the old unzipped folder.

`git` and `ssh` are used from your PATH where you have them.

### Known to be wrong

- Menus and flyouts have no shadow.
- A huge one-line file takes a lot of memory (about 560 MB).
- Copy password on Linux uses the ordinary clipboard, which a clipboard manager may keep in its history (Windows' is kept
  out of it). It is cleared after 30 seconds.
- On Linux only start-up, the session and saved passwords have been seen working; the terminal, Git, the language servers
  and connections there have not.

### New since 0.1.0

- Updates: Nibbles asks GitHub for newer releases at start and once a day (a setting turns it off; Help, Check for
  Updates asks now). The installed copy downloads one, checks it, and installs it when closed or on "Restart to update".
- F5 runs the script in front, or what is selected in it.
- A save no longer fails when another program (Git, a virus scanner) has the file open for a moment.
- A long signature wraps in the completion card and the hover.
- Structure marks a Markdown heading with `#`.
- Change bars show in the editor's margin again (they were lost in the move to the new editor). A press on one offers to
  discard that change or show the diff; Ctrl+Alt+Z discards the change at the caret.
- A diff can be shown side by side.
- File history: the History window has a Git tab with the commits that changed the file.
- A refresh keeps the chosen stash chosen, and no longer swallows a click made at that moment.
- Source Control is now two tabs, Changes and Stashes. Changes is one list with a tick box for each file, new files
  among them; Commit takes the ticked ones. The message and buttons are at the bottom, with Amend, Sign-off, earlier
  messages, Commit and Push, and a way to list the files under their folders.
- Structure window: the names the file declares, indented, the one the caret is in chosen.
- Find window: Ctrl+Enter in Find in Files keeps what was found, and Find Usages now lists there.
- Local History: earlier versions of each file Nibbles has seen, compared with the file now and restored. Kept on this
  computer for 30 days; can be turned off in Settings.
- A comparison tab shows its file's path above it.
- Go to Symbol in File (Ctrl+Shift+O), from the language server or a Markdown file's headings, and Find Usages
  (Shift+F12).
- PowerShell and bash terminals mark each command (red where it failed); Ctrl+Up and Ctrl+Down step between them.
- Find in the terminal (Ctrl+F, or its right-click menu).
- Back and Forward (Alt+Left, Alt+Right, the mouse side buttons) through jumps and the files left.
- Replace in Files (Ctrl+Shift+H): asks first, naming the files. Files open in a tab can be undone.
- `.editorconfig` is followed: indentation, charset, line endings, trimming and the final new line. Two settings do the
  last two where no `.editorconfig` speaks. A line with the caret on it keeps its trailing space.
- Clone Repository (File and Git menus, and the project button): the address and the folder, with progress and a way to
  stop it.
- Opening a folder while files are open asks: this window or a new one, with "Don't ask again" and a setting.
- Deleting in the Explorer to the Recycle Bin can stop asking; discarding several changes lists the files.
- About says the version, commit, system and .NET, copies them for a bug report, and opens the licences.
- Go to Line takes a column too (`12:5`).
- A Git command that needs a password, a passphrase or a new host's approval now fails with what to do. With Windows' own
  OpenSSH it had waited for ever.
- F8 and Shift+F8 go to the next and previous problem in the file.
- Ctrl+Tab switches to the tab used before, and Go to File lists the files lately used first.
- Tabs can be pinned: they stand first, and Close All and Close Others leave them. The list of all tabs is narrowed by
  typing.
- The status bar's indentation can go back to the file's own and convert it to tabs or spaces; its encoding can read the
  file again or save it as UTF-8, UTF-8 BOM, UTF-16 or Windows-1252.
- Ctrl+Shift+Tab now switches tabs backwards; reopening a closed tab is Ctrl+Shift+T.
- The Explorer's right-click menu has cut, copy and paste of files (Ctrl+X, C, V), copy path, find in this folder, open
  a terminal here, show in the file manager and add to `.gitignore`.
- The menu has recent folders, the open files, maximise the bottom panel, hide all panels, release notes and report a
  problem. A terminal's menu has Select All.
- Deleting in the Explorer works on Linux, where it deletes for good and says so first.
- The project button drops a list: open a folder or file, a new window, and the folders lately open, narrowed by typing.
- The branch button drops the Git commands and the branches, narrowed by typing. Choosing a branch asks what to do with
  it (switch, merge, new branch from it, delete), and where there is no repository it offers to make one.
- The editor's own commands are in the menu and the command palette: move, duplicate, delete and join lines, change case,
  toggle comments, several carets, column selection, and go to the matching bracket.
- Zoom the text (Ctrl+=, Ctrl+-, Ctrl+0), show whitespace, and optional Vim keys; the status bar says which mode is on.
- Toggling a comment works in every kind of file that has comments, not only in scripts.
- Shell scripts no longer jerk while scrolled: the lines pinned at the top loaded the grammar again for each of them.
- A newer editor from Passenger: a tab reaches the next tab stop, Find reaches every match, pasting with several carets
  gives each its own line, and middle-click scrolls.
- A right-click menu in the editor (also Shift+F10 and the menu key), on a file's tab (close others or those to the right,
  copy its path, show it in the file manager, open a terminal in its folder) and on a changed file in Source Control (open,
  stage, discard, add to `.gitignore`).
- A new editor, taken from Passenger. Wrapped lines keep their indentation, large files take less memory (about half
  for a 10 MB log in a trial), and there can be several carets (Ctrl+D, Ctrl+Shift+L).
- The side panels (Explorer, Source Control, Connections) look alike: one row and heading, buttons that show on the row
  under the pointer, and a Hide button in each header. The Explorer can select the open file and close all folders, and the
  saved connections can be filtered.
- The stripe's buttons stand clear of the title bar and apart from each other, and the open window's has a mark down its
  side.
- Nothing divided the side panel from the panel under the editor: the splitter's line was painted over, and so was its
  highlight under the pointer.
- Problems and the terminal have the same bar: a title, a line under it, and the same ground. A problem's place and a
  file's count stand beside it, not at the far end.
- A file's icon in the Explorer stood slightly right of a folder's.
- Settings and the connection dialog are laid out the same way, labels beside their fields.
- The command palette's rows are like every other list's, and the find bar looks like the other popups.
- A long path over the editor is shortened to fit, keeping the file's name.
- Closing Nibbles while a language server was still starting left it running; PowerShell's takes long enough for that.

## 0.1.0, a preview (2026-12-05)

The first release: a lightweight IDE for scripts and text files, for Windows and Linux (x64). It is a preview. What is known
to be wrong, and what has not yet been seen working, is listed below and in `docs/STATUS.md`.

### Downloads

- `nibbles-0.1.0-win-x64.zip`: unzip anywhere and run `nibbles.exe`. Nothing to install: .NET comes with it. The program is
  not signed, so Windows SmartScreen may warn on its first start ("More info", then "Run anyway").
- `nibbles-0.1.0-linux-x64.tar.gz`: unpack and run `./nibbles`. It needs an X11 or XWayland desktop.

`git` and `ssh` are used from your PATH where you have them.

### What is in it

- **Editor:** syntax colours (Bash, PowerShell, Batch, Markdown, YAML, JSON and more), folding, sticky lines, find and
  replace, breadcrumbs, word wrap, autosave, and your tabs, carets and layout back as you left them. A one-line file of
  millions of characters opens laid out in lines.
- **Language servers** for PowerShell, Bash, YAML and JSON: problems, hover, completion, signature help, Go to Definition,
  Rename and Format Document. None is bundled: a banner offers to install one and says what it will download or run.
- **Problems** underlined in the text, marked down the scrollbar, listed in the Problems window and told in a card.
- **Terminal:** PowerShell and Git Bash tabs on Windows, your own shell, bash and pwsh on Linux; run a script, or the
  selected lines, from the gutter.
- **Git:** changes, inline diffs you can edit, stage, commit, fetch, pull, push, branches, marks in the margin, and a Stash
  pane.
- **Connections:** saved SSH servers per folder, a terminal logged in at a click, and Copy password. Passwords are never kept
  in the project folder: Windows encrypts them; on Linux the system's keyring keeps them, and where none runs Nibbles asks
  once whether to keep them unencrypted in a file only you can read.
- **Markdown** preview with tables, task lists and images.
- **Navigation:** Go to File (Ctrl+P), Find in Files (Ctrl+Shift+F), the command palette (Ctrl+Shift+P); the keys follow
  VS Code's.
- **Themes:** Passenger (the default) and Dracula, each dark and light, and your own palettes as JSON files.

### Known to be wrong

- Menus and flyouts have no shadow.
- A wrapped line does not keep its indentation.
- A huge one-line file takes a lot of memory (about 560 MB).
- A long signature in a card is cut, not wrapped.
- Copy password on Linux uses the ordinary clipboard, which a clipboard manager may keep in its history (Windows' is kept
  out of it). It is cleared after 30 seconds.

### Not yet seen working

- On Linux only start-up, the session and saved passwords (in GNOME Keyring, and in the file) have been seen; the terminal,
  Git, the language servers and connections there have not.
- Signature help on screen, and some smaller states listed in `docs/STATUS.md`.
