# Nibbles

A lightweight, good-looking IDE for scripts and text files, made for system administrators.
C# on .NET 10 and Avalonia, for Windows and Linux (macOS later).

> Version 0.1.0, a preview: what is known to be wrong and not yet checked is in `CHANGELOG.md`. The look follows
> [Passenger](https://github.com/Zaneris/passenger); the keys follow VS Code.

## Install

Download the package for your system from the [releases](https://github.com/shenlong21/Nibbles/releases):

- **Windows (x64):** unzip `nibbles-<version>-win-x64.zip` anywhere and run `nibbles.exe`. .NET comes with it. It is not
  signed yet, so SmartScreen may warn on its first start ("More info", then "Run anyway").
- **Linux (x64):** unpack `nibbles-<version>-linux-x64.tar.gz` and run `./nibbles`.

## What it does

- **Editor:** syntax colours (Bash, PowerShell, Markdown, YAML, JSON and more), folding, sticky lines, find and replace,
  breadcrumbs, word wrap, autosave, and your tabs, cursors and layout back as you left them.
- **JSON:** format (Shift+Alt+F) and an error underlined as you type. A one-line file of millions of characters opens
  laid out in lines instead of freezing.
- **Problems:** underlined in the text, marked down the scrollbar, and told in a card when the pointer rests on them
  (Ctrl+Q for the caret).
- **Language servers:** PowerShell (PowerShell Editor Services), Bash, YAML and JSON files get problems, hover,
  completion (as you type, or Ctrl+Space), signature help, Go to Definition (F12), Rename (F2) and Format Document.
  Nothing is bundled: a banner offers to install a server, says what it will download or run, and installs it into
  `%LOCALAPPDATA%\Nibbles\servers` (`~/.local/share/Nibbles/servers` on Linux) only when you agree. A server you installed yourself and that is on your path is used as it is.
- **Markdown:** a full-width rendered preview with tables, task lists and images (Ctrl+Shift+V).
- **Terminal:** PowerShell and Git Bash tabs (on Linux your own shell, bash and pwsh), in a panel or among the editor tabs. Run a script, or the selected lines,
  from the gutter.
- **Git:** tick the files to commit, amend, commit and push, fetch, pull, branches, diffs inline or side by side, change\n  marks in the margin (a click discards one change), a file's history. A Stashes tab opens each stash to its files, and pops, applies or drops it.
- **Connections:** saved SSH servers for each folder. One click opens a terminal logged in, with the password supplied for
  you and a Copy password button. The password is never in the project folder: Windows encrypts it; on Linux the system's
  keyring keeps it (GNOME Keyring, KWallet, KeePassXC). Where no keyring runs, Nibbles asks once whether to keep it
  unencrypted in `~/.config/Nibbles/secrets.json`, which only you can read; otherwise ssh asks for it on connecting.
- **Navigation:** Go to File (Ctrl+P), Find in Files (Ctrl+Shift+F), the command palette (Ctrl+Shift+P).

## Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), and `git` and `ssh` on your path for the parts that use them.

```
dotnet run --project src/Nibbles.App                 # run
dotnet run --project src/Nibbles.App -- <folder|file>   # open a folder, or a file and its folder
dotnet test Nibbles.slnx                             # the tests
dotnet publish src/Nibbles.App -c Release            # a self-contained, ahead-of-time compiled build for this system
./scripts/package.ps1                                # the same, packed: artifacts/package/nibbles-<version>-win-x64.zip
./scripts/package.ps1 -Runtime linux-x64             # for Linux, also from Windows: nibbles-<version>-linux-x64.tar.gz
```

On Linux, unpack the `.tar.gz` and run `./nibbles`. It needs an X11 or XWayland desktop and the fonts and libraries any
desktop has (fontconfig, libICE, libSM); settings go to `~/.config/Nibbles`.

`.github/workflows/ci.yml` builds and tests every push to main and every pull request on Windows and on Ubuntu, and checks
that the package still publishes on each.

If a copy of Nibbles is running it locks the Debug build; test with `-c Release` meanwhile.

## Shortcuts

| | |
|---|---|
| Open folder / file | Ctrl+K / Ctrl+O |
| Go to file / line | Ctrl+P / Ctrl+G |
| Command palette | Ctrl+Shift+P |
| Find / replace / in files | Ctrl+F / Ctrl+H / Ctrl+Shift+F |
| Save | Ctrl+S (files also save as you type) |
| Close tab / reopen | Ctrl+W / Ctrl+Shift+T |
| Explorer / Git / side panel | Ctrl+Shift+E / Ctrl+Shift+G / Ctrl+B |
| Terminal / new PowerShell terminal | Ctrl+` / Ctrl+Shift+` |
| Markdown preview | Ctrl+Shift+V |
| Run the script or selection | F5 |
| Word wrap | Alt+Z |
| Format document | Shift+Alt+F |
| Go to definition / rename symbol | F12 / F2 |
| Completion | Ctrl+Space |
| Quick information | Ctrl+Q |
| Settings | Ctrl+, |

## Where things are

| | |
|---|---|
| `src/Nibbles.App` | the window: each feature in a folder of its own, and the shell that puts them together |
| `src/Nibbles.Ui` | the design system: the tokens every part of the look is made from, the icons, the shared styles and controls |
| `src/Nibbles.Editor` | the editor: a file's tab, its gutter, colours, Markdown preview and its side of the language servers |
| `src/Nibbles.Core` | what does not need a window: text, files, Git, language servers, connections, themes |
| `src/Nibbles.Terminal` | the terminal |
| `tests` | the unit tests, and the rules that keep the look and the layering alike |
| `docs/architecture.md` | how the code is put together, and the rules that keep it so |
| `docs/STATUS.md` | what is done, what is known to be wrong and what is planned |
| `docs/themes.md` | how a theme is made from a palette, and how to add your own |
| `REQUIREMENTS.md` | what it should do, what is measured and what is planned |

## Licence

MIT. See `LICENSE`, and `THIRD_PARTY_NOTICES.md` for what it builds on: Passenger's terminal and colours, the Fluent UI
icons, JetBrains Mono and Inter. The language servers are not part of Nibbles: they are downloaded on request, each under its own licence.
