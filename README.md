# Nibbles

A lightweight, good-looking IDE for scripts and text files, made for system administrators.
C# on .NET 10 and Avalonia. Windows first; macOS and Linux later.

> Version 0.1.0, not yet released. The look follows [Passenger](https://github.com/Zaneris/passenger); the keys follow VS Code.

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
  `%LOCALAPPDATA%\Nibbles\servers` only when you agree. A server you installed yourself and that is on your path is used as it is.
- **Markdown:** a full-width rendered preview with tables, task lists and images (Ctrl+Shift+V).
- **Terminal:** PowerShell and Git Bash tabs, in a panel or among the editor tabs. Run a script, or the selected lines,
  from the gutter.
- **Git:** changes, diffs inline, stage, commit, fetch, pull, push, branches, change marks in the margin. A separate Stash pane
  opens each stash to its files, and applies, pops or drops it.
- **Connections:** saved SSH servers for each folder. One click opens a terminal logged in, with the password supplied for
  you (kept encrypted by Windows, never in the project folder) and a Copy password button.
- **Navigation:** Go to File (Ctrl+P), Find in Files (Ctrl+Shift+F), the command palette (Ctrl+Shift+P).

## Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), and `git` and `ssh` on your path for the parts that use them.

```
dotnet run --project src/Nibbles.App                 # run
dotnet run --project src/Nibbles.App -- <folder|file>   # open a folder, or a file and its folder
dotnet test Nibbles.slnx                             # the tests
dotnet publish src/Nibbles.App -c Release -r win-x64 # a self-contained, ahead-of-time compiled build
./scripts/package.ps1                                # the same, zipped: artifacts/package/nibbles-<version>-win-x64.zip
```

`.github/workflows/ci.yml` builds and tests every push to main and every pull request on Windows, and checks that the
package still publishes.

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
