# Contributing to Nibbles

Thank you for looking. Nibbles is young and kept by one person, so for now it takes **issues, not pull requests**: a
fault you found, or something you wish it did. A pull request will be closed with thanks, and its idea kept as an issue.
That will change once the foundations settle.

## Reporting a fault

Open an issue with **Help, Report a Problem**, or on GitHub's
[new issue page](https://github.com/shenlong21/Nibbles/issues/new/choose), and pick **Something is wrong**. What helps most:

- **The version and your system.** Help, About gives the version; say Windows or Linux, and which desktop on Linux.
- **What you did, step by step**, from a fresh start if you can. A small file that shows it is worth a page of words.
- **What happened, and what you expected.**
- **`crash.log`**, if Nibbles said something went wrong or closed. It is in `%APPDATA%\Nibbles` on Windows and
  `~/.config/Nibbles` on Linux. Read it before you paste it: it holds error messages whole, and a message can name a
  file or a folder of yours.

Never paste a password, a key, or a server's name you would not want public.

## Asking for something

Pick **I wish it did** on the new issue page. Say what you were doing when you missed it, as well as what you would
like: "I keep a list of servers in a YAML file and want to open each one's logs" is more use than "add a log viewer".

Questions go in an issue too.

## Building it yourself

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), and `git` and `ssh` on your path for the parts that use
them.

```
dotnet run --project src/Nibbles.App                    # run
dotnet run --project src/Nibbles.App -- <folder|file>   # open a folder, or a file and its folder
dotnet test Nibbles.slnx                                # the tests (add -c Release while a copy of Nibbles is running)
dotnet publish src/Nibbles.App -c Release               # a self-contained, ahead-of-time compiled build for this system
./scripts/package.ps1                                   # the installer, portable zip and update files, in artifacts/package
./scripts/package.ps1 -Runtime linux-x64                # for Linux, also from Windows: Nibbles-linux-x64.tar.gz
```

On Linux, unpack the `.tar.gz` and run `./nibbles`. It needs an X11 or XWayland desktop and the fonts and libraries any
desktop has (fontconfig, libICE, libSM).

`.github/workflows/ci.yml` builds and tests every push to main and every pull request, on Windows and on Ubuntu.

### How the code is kept

The rules are written down, and most are held by tests that fail the build:

| | |
|---|---|
| `docs/architecture.md` | how the code is put together: projects, feature folders, controllers |
| `docs/engineering-rules.md` | tests, async work, errors, dependencies, commits |
| `docs/look.md` | what each part of the window is made from; nothing is built in place |
| `docs/themes.md` | how a theme is made from a palette, and how to add your own |
| `docs/STATUS.md` | what is being worked on, what comes next, what waits, and what is known to be wrong |
| `REQUIREMENTS.md` | what it should do, what is measured, and what is planned |

| Folder | What it holds |
|---|---|
| `src/Nibbles.App` | the window: each feature in a folder of its own, and the shell that puts them together |
| `src/Nibbles.Ui` | the design system: the tokens every part of the look is made from, the icons, shared styles and controls |
| `src/Nibbles.Editor` | the editor: a file's tab, its gutter, colours, Markdown preview and its side of the language servers |
| `src/Nibbles.Core` | what needs no window: text, files, Git, language servers, connections, themes |
| `src/Nibbles.Terminal` | the terminal |
| `tests` | the unit tests, the window tests, and the rules that keep the look and the layering alike |

Warnings are errors, the code style's included. A fix comes with a test that fails without it.

### The pictures

The README and the site show the same pictures and film, in `site/assets/images`. They are drawn by tests from the made-up
folder in `docs/demo`, never from a screen: `./scripts/pictures.ps1` makes them again (Windows; it needs ffmpeg, named by
`NIBBLES_FFMPEG` or on the path, and PowerShell Editor Services installed in Nibbles). They are made again when the look
changes, and when the README's first sentence does, which the shared-link picture repeats.

### The site's colours

`site/themes.css` is made from the app's own palettes; do not edit it by hand. After a palette changes, run
`./scripts/site-themes.ps1`. A test fails while the file is out of date.

### Releasing (the maintainer)

Set the version in `Directory.Build.props`, give it a section in `CHANGELOG.md`, push, tag `v<version>`, and run
`.github/workflows/release.yml` from the tag (its dry run, the default, publishes nothing). To try an update before that,
`NIBBLES_RELEASES` names another list of releases (HTTPS, or this computer).
