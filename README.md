# Nibbles

Nibbles is a small, fast editor for system administrators: scripts, a terminal, Git and your servers' files in one window, on Windows and Linux.

![Nibbles with a disk report script open, its folder beside it, and a web server reported low on disk in the terminal](site/assets/images/opening/passenger-dark-terminal.webp)

**Download:** [Windows installer](https://github.com/shenlong21/Nibbles/releases/latest/download/Nibbles-win-x64-Setup.exe) · [Windows portable zip](https://github.com/shenlong21/Nibbles/releases/latest/download/Nibbles-win-x64-portable.zip) · [Linux tar.gz](https://github.com/shenlong21/Nibbles/releases/latest/download/Nibbles-linux-x64.tar.gz)

## One low disk, start to finish

The app in these pictures is real. The servers and figures are made up.

### 1. Find the low disk

![The disk report run in the terminal, showing web01's /var/log as low](site/assets/images/find-2x.webp)

Run the disk report with F5. web01's `/var/log` has 10.5% free.

### 2. Open its file on the server

![The Server Explorer at /etc/logrotate.d on web01, with the nginx file chosen](site/assets/images/open-2x.webp)

In the Server Explorer, open `/etc/logrotate.d/nginx`. It belongs to root and keeps 52 days of logs, uncompressed.

### 3. Fix it, and save it safely

![Film: the nginx file is changed, the save is refused, then saved with sudo](site/assets/images/film.gif)

Keep 14 days and add `compress`. The server refuses the save, so choose **Save with sudo…**.
Where sudo wants a password, Nibbles asks once for that server.

### 4. Run the check again

![The disk report run again, with no disk low](site/assets/images/check-2x.webp)

In web01's terminal, run `sudo gzip /var/log/nginx/*.log-*` once, so that the new rule counts the old files too.
After logrotate has run, run the check again: web01 is ok.

### 5. Commit the change

![Source Control with the two changed files ticked and a commit message](site/assets/images/commit-2x.webp)

Download the server's file over the copy in your folder, look at the diff, tick the files and commit.

## Small and fast

Nibbles 0.1.6 showed a folder 0.6 s after starting and held 159 MB; VS Code 1.151.1 took 1.3 s and held 1,419 MB.
[How this was measured](docs/compare.md).

## What keeps your files and passwords safe

- **Saves to a server are checked.** Nibbles writes a checked copy and swaps it in, so the file is never half written.
  Where it cannot swap (another owner, a link, a folder you may not write), it writes in place, with a backup first if the
  folder allows one. Every save is read back.
- **sudo is used only when you choose it.** Its password is kept in memory, never written to disk.
- **Saved passwords** are encrypted by Windows or kept in your keyring. On a Linux with no keyring, Nibbles asks before
  keeping one unencrypted in a file only you can read. None is kept in your folder.
- **Local History's copies** are readable by you alone.
- **Language servers are downloaded only when you say yes.** The update check sends only Nibbles' name and version, and
  can be turned off. While it is on, a copy put there by the Windows installer downloads a new release by itself.

## Not yet

- Opening a server's file that only root can read.
- Jump hosts, ssh-agent and `~/.ssh/config` in the Server Explorer.
- macOS.
- Signed downloads.

## Install

- **Windows (x64):** run the installer. It installs for you alone, with no administrator. Or unzip the portable zip
  anywhere and run `nibbles.exe`.
- **Linux (x64):** unpack the `.tar.gz` and run `./nibbles`. It needs an X11 or XWayland desktop.

.NET comes with it. Nothing is signed yet, so Windows SmartScreen may warn ("More info", then "Run anyway").

## More

- [Keyboard shortcuts](docs/shortcuts.md)
- [How updates work](docs/updates.md)
- [Beside VS Code and Notepad++](docs/compare.md)
- [Themes, and making your own](docs/themes.md)
- [The site](https://shenlong21.github.io/Nibbles/)
- [What changed, and what is known to be wrong in each release](CHANGELOG.md)
- [What is being worked on and what comes next](docs/STATUS.md)
- [How to report a fault and build Nibbles](CONTRIBUTING.md)
- [Open an issue](https://github.com/shenlong21/Nibbles/issues/new/choose)

## Licence

MIT. See `LICENSE`, and `THIRD_PARTY_NOTICES.md` for what it builds on: [Passenger](https://github.com/Zaneris/passenger)'s
terminal, editor and colours, the Fluent UI icons, JetBrains Mono and Inter. The language servers are not part of Nibbles:
they are downloaded when you ask, each under its own licence.
