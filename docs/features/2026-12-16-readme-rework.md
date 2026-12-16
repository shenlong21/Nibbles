# The README, for people who have never seen Nibbles

status: review
branch: docs/readme-rework

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "i want to people know about this": the project is to be shown to people beyond the owner.
- A2 (2026-12-16) "Merged and pushed, now start the README rework": the rework as proposed the same day, which was
  pictures of the running app at the top, a short "why Nibbles" with measured numbers beside VS Code, a comparison, and
  what lets others help (`CONTRIBUTING.md`, issue templates).
- A3 (2026-12-16) On Q1: "Issues only for now": no pull requests invited yet.
- A4 (2026-12-16) On Q2: "Yes, measure and name it": VS Code is measured on this machine and named.
- A5 (2026-12-16) On Q3: "Now, install ffmpeg": a GIF in this change, ffmpeg installed for it.
- A6 (2026-12-16) On Q4: "Write them, you paste": the GitHub page's words and preview picture are written here; the owner
  sets them.
- A7 (2026-12-16) "i have downloaded the zip for ffmpeg that is in donwloads folder, rest you do": ffmpeg comes from the
  owner's own download; the rest, as the requirement says, is to be done.
- A8 (2026-12-16) On Q6 (the demo's root): "make something more better, this is a small ones, add some sysout and print
  statements etc.": the demo scripts are to be fuller, and print what they do, so the terminal shows real output. The root
  itself was not objected to; the recommended `%SystemDrive%\ops-scripts` is used.
- A9 (2026-12-16) On Q7: "Off for now": no GitHub Discussions; issues only.
- A10 (2026-12-16) On Q8: "When the look changes": the pictures are made again when the look changes, not at every release.

## Requirement

Approved by the owner: 2026-12-16 ("rest you do", A7)

### What a visitor sees first

- [x] R1 (A2) The README opens with one line on what Nibbles is and for whom, then a picture of the window at work (a PowerShell script, the terminal, a built-in theme), above the install section. — evidence: ReadmeRulesTests.The_first_picture_comes_before_the_install; `hero.png` (ReadmePictures.The_window_at_work) looked at by the main session
- [x] R2 (A2) Three to five more pictures further down, each beside the feature it shows (the editor with a problem's card, Git, the Server Explorer, the Markdown preview, the themes). — evidence: five, in README.md's "What it does", each under its feature; ReadmeRulesTests.Every_picture_linked_is_there_and_every_picture_there_is_linked; each looked at by the main session
- [x] R3 (A2) The pictures are made by a test from a demo folder of made-up scripts (no private names, paths or servers), headless as `Rig.Shot` takes them, so the same command makes them again; they are kept in `docs/images` at a fixed size, small enough for GitHub to show quickly. — evidence: `ReadmePictures` (all eight tests, each through `Private.Check`) run twice by `./scripts/pictures.ps1` with the same files; ReadmeRulesTests.Pictures_have_their_fixed_size_and_stay_small (94 to 359 KB); ReadmeRulesTests.The_demo_names_nothing_real
- [x] R4 (A2) A short "Why Nibbles" section: native and quick to start, made for scripts and servers rather than projects, nothing installed or sent without asking. — evidence: README.md, "Why Nibbles" (three points); read against A2
- [x] R5 (A2, A4) Numbers measured on one machine, with the method written beside them: start to a usable window, memory with one script open, and the download's size, for Nibbles and VS Code. — evidence: README.md, "Why Nibbles": `scripts/measure.ps1` run 2026-12-16 (1.4 s and 158 MB against 2.6 s and 1,491 MB); installers 93 MB (`package.ps1`) and 248 MB (the size VS Code's download server gives); the method beside them. A plain text file was opened rather than a script, so neither starts a language server
- [x] R6 (A2, A4) A comparison table with VS Code and Notepad++ that says only what can be checked, yes or no, with no claim of "better". — evidence: README.md, "Beside other editors": built in, extension, plugin or no, dated December 2026; a row on saved SSH passwords dropped as it could not be checked
- [x] R11 (A5) A GIF of 10 to 15 seconds near the top: a script opened, a problem shown and fixed, the script run in the terminal, drawn headless and put together by ffmpeg, made again with one command; under 3 MB. — evidence: ReadmePictures.The_film (its holds add up to 10 to 15 s), `./scripts/pictures.ps1` (fails at 3 MB): `nibbles.gif` 11.4 s, 225 KB, second image in README.md

### What is already there, brought up to date

- [x] R7 (A2) The feature list names what 0.1.4 has (the Server Explorer, Bookmarks, Recent Files, Paste from History) and is cut to a line or two a feature; the literal `\n` in the Git line is gone. — evidence: README.md, "What it does", checked against CHANGELOG.md's 0.1.4; ReadmeRulesTests.No_escape_is_written_as_words (README and CONTRIBUTING)
- [x] R8 (A2) Building, releasing and the code's map move below the features, or to `CONTRIBUTING.md`, so the README is for people who use it first. — evidence: ReadmeRulesTests.Building_and_releasing_are_for_contributors_not_above_the_features; the map is in CONTRIBUTING.md, "How the code is kept"

### Helping

- [x] R9 (A2, A3) `CONTRIBUTING.md`: issues are welcome, pull requests are not taken yet; how to report a fault well; and, for whoever builds it, how to build and test and where the rules are (`docs/`). — evidence: CONTRIBUTING.md, read against A3
- [x] R10 (A2, A3) Issue templates for a fault (version, system, what was done, what happened, `crash.log` if any) and for a wish. No pull request template while none are taken. — evidence: ReadmeRulesTests.Issue_forms_are_there_and_no_pull_request_template_while_none_are_taken
- [x] R13 (A8) The demo scripts are full enough to look real (parameters, functions, comments, a few dozen lines) and print as they go, so the terminal in the pictures and the GIF shows output. — evidence: ReadmePictures.The_window_at_work waits for the script's "Done:" line; `hero.png` and `nibbles.gif` show the coloured lines, the table and the summary
- [x] R14 (A9) Nothing points to GitHub Discussions; CONTRIBUTING and the issue forms send questions to issues. — evidence: ReadmeRulesTests.Issue_forms_are_there_and_no_pull_request_template_while_none_are_taken (no "discussions"); CONTRIBUTING.md: "Questions go in an issue too"
- [x] R12 (A6) The GitHub page's words, in the ledger for the owner to paste: a description, topics, and a social preview picture (`docs/images/social.png`, 1280 by 640) made by the same test. — evidence: the words in this ledger's Design ("R12's words"); ReadmePictures.The_social_preview, 1280x640 held by ReadmeRulesTests.Pictures_have_their_fixed_size_and_stay_small

## Questions

- Q1 Pull requests from others now, or issues only for a while? — recommendation: both — answer: issues only for now (A3).
- Q2 Measure the VS Code installed here and name it in the README? — recommendation: yes — answer: yes (A4).
- Q3 A GIF or short video now or later? — recommendation: later, on its own — answer: now, install ffmpeg (A5).
- Q4 GitHub's description, topics, Discussions and preview picture? — recommendation: written here, pasted by the owner —
  answer: so (A6).

## Design

### Read first: what cannot be met as written

1. **R5 against "no windows on the owner's screen"** (`docs/engineering-rules.md`, `docs/working-agreement.md`). Timing start to
   a usable window means opening real windows of Nibbles and VS Code on this machine. The design gives a script for it
   (`scripts/measure.ps1`) that the owner runs, or that an agent runs only after the owner says yes (Q5).
2. **The problem card in R1, R2 and R11 needs PowerShell Editor Services.** A `.ps1` gets problems only from PSES, which the
   headless window takes from the real `%LOCALAPPDATA%\Nibbles\servers` (`LspServers.Root`; `ServerListTests` already
   counts on this). Without it the picture tests fail, saying how to install it. They never skip silently. CI never runs
   them.
3. **The terminal shows the shell's prompt, and the prompt shows the folder's path.** The headless terminal runs a real
   shell: F5 starts `powershell -NoLogo -NoExit -File <script>` (`Shells.Run`), which loads the owner's profile, and
   `TerminalCommandTests` passes against that shell. With a temp folder the prompt would read `PS C:\Users\<owner>\...`.
   So the demo is copied to a path with no name in it (`%SystemDrive%\ops-scripts`, which `NIBBLES_DEMO_ROOT` can
   change; Q6). Every shot also goes through a privacy check (below). Nothing is ever typed into the terminal: PSReadLine
   would show the owner's history as a grey prediction.
4. **Missing from the Requirement:** Q4 named GitHub Discussions, but no R item says whether to turn them on (Q7).

### How it works

Nothing new goes in `src/`: no `AppAction`, controller, control or token. Everything below is test code, docs and one
script. The window is driven only through its existing commands and keys (`Shortcuts`, `Window.Commands`), as the window
tests do.

**The demo folder (R3):** `docs/demo/ops-scripts/` is tracked. Every name in it is made up, and every host is under
`example.test`.
- `Get-DiskReport.ps1`: the hero script. It reads made-up disks from `servers.json`, writes a small table, and ends with a
  `Write-Host` marker line that the test waits for. Nothing in it calls the network or writes outside the folder.
- `Restart-StaleServices.ps1`: the Git picture changes this one.
- `servers.json` and `config.yaml`: so the Explorer and the colours show more than one kind of file.
- `runbook.md`: headings, a table and a task list, for the Markdown preview.
- `backup.sh`
- No `.log` file and no `Release/` or `bin/` folder: `.gitignore` would drop them.

**The shared test parts** (in `tests/Nibbles.Tests/Window`, reused by later tests):
- `Rig.cs`, extended:
  - `Rig.On(string folder, double width, double height)` is the existing constructor with the folder and size made
    parameters. Today they are fixed at a temp folder and 1100x800.
  - `Rig.ShotTo(string path)` writes `Shot`'s PNG to a path that is given, not to `shots/`.
- `Demo.cs`:
  - `Demo.Lay()` copies `docs/demo/ops-scripts` to `<NIBBLES_DEMO_ROOT>/ops-scripts`, clearing what an earlier run left.
  - `Demo.Repository()` runs `git init` there with `user.name=Demo`, `user.email=demo@example.invalid`, `core.autocrlf
    false` and `commit.gpgsign false` (as `SourceControlTests.Repository` does), commits, and then changes one file.
  - `Demo.Connection()` saves `web01` (`admin@web01.example.test`) for the folder through Core's `ConnectionStore`, which
    lives in the test's own `NIBBLES_HOME`.
  - `Demo.Server()` fills a `FakeServer` (`tests/Shared`) with `/etc/nginx/nginx.conf`, `/var/log/nginx/`, `/home/admin`
    and so on.
  - So the **Server Explorer is shown with no real server**, as `ServerFilesTests` does it: `ServerWork.Links` is set to
    the fake server.
- `Private.cs`: `Private.Check(Rig)` collects the window's `Title`, every visible `TextBlock` and `TextBox` text, and
  `TerminalScreen.ScreenText()` of every `TerminalView`. It fails if any of them holds `Environment.UserName`,
  `Environment.MachineName` or the user profile's path. Each picture test calls it before each shot. This is the rule test
  for the fault R3 guards against: a private name in a picture.
- `Film.cs`: `Film.Frame(Rig, TimeSpan hold)` writes `frame-00001.png` and so on to `artifacts/pictures/frames`, and writes
  an ffconcat list `film.txt` with each frame's `duration`.
  - The scene decides each hold, so a slow language server or shell stretches the waiting but not the GIF.
  - The waiting is done with `Headless.Until`, and no frame is taken during it.
  - Typing is one frame per key, held 80 ms.
- `Repo.Root`: the folder that holds `Nibbles.slnx`, as `KeyRulesTests.FindRoot` finds it.
- `PicturesFactAttribute`: a `FactAttribute` that sets `Skip` unless `NIBBLES_PICTURES` names a folder, the way
  `SshdFactAttribute` does. Its tests also carry `[Trait("Category", "Pictures")]`.

**Keeping them out of `dotnet test Nibbles.slnx`:** without `NIBBLES_PICTURES` each picture test is reported as *skipped*,
with the reason "set by scripts/pictures.ps1". It writes nothing and runs nothing, on CI or here.

**The pictures** (`tests/Nibbles.Tests/Window/ReadmePictures.cs`) are written to `$NIBBLES_PICTURES`, which is
`docs/images`. Built-in theme **Passenger**, dark. Windows 1280x800 unless the list says otherwise. Each test asserts its
state before its shot.

| Test | File | How it is reached | Shows |
|---|---|---|---|
| `The_window_at_work` | `hero.png` | `Rig.On(demo)`, `OpenFile(Get-DiskReport.ps1)`, Explorer (`Shortcuts.Explorer`), F5 (`RunScript`), `Until` the marker is in `ScreenText()` | R1: script, Explorer, terminal with output |
| `A_problem_and_its_card` | `problem-card.png` | the script has an unclosed `(` (a PSES parse error); caret on it; Quick Information (Ctrl+Q) retried until `rig.Card` shows, as in `EditorTests` | R2: problem card |
| `Changes_in_Git` | `git.png` | `Demo.Repository()`, then `Shortcuts.Git`; the changed file open, so its change bars show | R2: Git |
| `The_server_explorer` | `server-explorer.png` | `Demo.Connection()` and `Demo.Server()`, `ServerWork.Explore(connection)`, `nginx.conf` opened from the page | R2: Server Explorer |
| `The_markdown_preview` | `markdown-preview.png` | `OpenFile(runbook.md)`, `MarkdownPreview` (`Shortcuts.Preview`) | R2: preview |
| `Four_themes` | `themes.png` | the hero state shot in four built-in themes (Passenger dark and light, and two more the worker picks on looking), each 640x400, put into one 1280x800 picture with a `RenderTargetBitmap` | R2: themes |
| `The_social_preview` | `social.png` | the hero state with the window at 1280x640 | R12 |
| `The_film` | frames and `film.txt` in `artifacts/pictures/frames` | Go to File (Ctrl+P) and the name typed, to open the script; Ctrl+Q shows the card; `)` typed; `Until` the problem is gone; F5; `Until` the marker shows; the end held. Holds add up to 12 s | R11 |

**The GIF (R11):** the terminal *can* be shown headless: a real PowerShell runs under ConPTY, as `TerminalCommandTests`
already depends on. If the run turns out unreliable, the fallback scene ends on Find in Files (Ctrl+Shift+F) across the
demo instead of the run. It is used only with the owner's word.

**`scripts/pictures.ps1`** (PowerShell, laid out as `package.ps1` is):
- Parameters: `-Ffmpeg`, defaulting to `$env:NIBBLES_FFMPEG`, else `(Get-Command ffmpeg).Source`. If neither is found it
  stops and names both. The owner unpacks the zip from Downloads anywhere outside the repository and sets
  `NIBBLES_FFMPEG` to its `bin\ffmpeg.exe`.
- Then:
  1. Clears `artifacts/pictures`.
  2. Sets `NIBBLES_PICTURES=<root>/docs/images`.
  3. Runs `dotnet test tests/Nibbles.Tests -c Release --filter "Category=Pictures"`.
  4. Runs `ffmpeg -f concat -safe 0 -i artifacts/pictures/frames/film.txt -vf "fps=10,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle" -loop 0 docs/images/nibbles.gif`.
  5. Stops if the GIF is 3 MB or more, and prints each file's size.
- Windows only (the PowerShell scenes). The one command is `./scripts/pictures.ps1`.

**R5, `scripts/measure.ps1`** (run only as point 1 says):
- It starts each app on the demo script, with a scratch `NIBBLES_HOME` for Nibbles and a scratch `--user-data-dir` and
  `--extensions-dir` for VS Code.
- It times from start to `MainWindowHandle` being set and `WaitForInputIdle`. It takes the best of 5 runs after one
  warm-up.
- Memory is the working set summed over the app's process tree, 10 s after start.
- Download size is the release asset's bytes, and VS Code's user installer's for the same version.
- It prints a Markdown table with the machine (CPU, RAM, Windows build) and both versions. The README states this method
  beside the numbers.

**README, CONTRIBUTING and templates (R4, R6 to R10):** these are docs only.
- `README.md` in this order:
  1. The line on what Nibbles is and for whom.
  2. `hero.png`, then `nibbles.gif`.
  3. Install, and Why Nibbles (R4, with R5's numbers).
  4. Features, a line or two each, with R2's pictures beside the features they show.
  5. Comparison (R6).
  6. Shortcuts.
  7. Licence.
- In the comparison, each row is a fact that can be checked: native or Electron, the installer's size, Linux and Windows,
  SSH files built in or by an extension, language servers installed only on asking, licence.
- Build, release and the code's map move to `CONTRIBUTING.md` (R8, R9).
- Issue forms (R10): `.github/ISSUE_TEMPLATE/fault.yml`, `wish.yml`, and `config.yml` with
  `blank_issues_enabled: false`. The fault form asks for `crash.log` (`CrashLog.FileName`, in the data folder, whose path
  the README already gives). There is no pull request template.

**R12's words** (for the owner to paste; the worker may tighten them):
- Description: "A lightweight, native IDE for scripts and servers: PowerShell, Bash, YAML, JSON and Markdown, with a
  terminal, Git and SSH servers' files. Windows and Linux; .NET 10 and Avalonia."
- Topics: `ide`, `text-editor`, `powershell`, `bash`, `sysadmin`, `ssh`, `sftp`, `terminal`, `git`, `avalonia`, `dotnet`,
  `csharp`, `language-server-protocol`, `cross-platform`.
- Preview: `docs/images/social.png`.

**`docs/passenger-decisions.md`** (the worker writes it). Passenger keeps `.webp` pictures in `site/images`, made by a
`just` recipe from sample projects it commits. Nibbles makes PNGs, which Avalonia's headless capture writes, and keeps them
in `docs/images`. They come from an xUnit test that is skipped unless `NIBBLES_PICTURES` is set, from a committed demo
folder, and there is a GIF besides. Passenger invites pull requests; Nibbles takes issues only for now (A3).

**Repository size and `.gitattributes`:**
- `*.png binary` is already there. Add `*.gif binary`.
- No Git LFS: README pictures under LFS use up its bandwidth quota.
- The budget is at most 500 KB a PNG and under 3 MB for the GIF, so about 6 MB of history each time the pictures are made.
  The design advises making them again when the look changes, not at every release by habit (Q8).

### R item → proof

All `ReadmeRulesTests` checks run in the ordinary suite, read only tracked files, and write nothing.

| R | Proof |
|---|---|
| R1 | `ReadmePictures.The_window_at_work` with `Private.Check`; `hero.png` looked at beside `reference/passenger-look.png`. `ReadmeRulesTests.The_first_picture_comes_before_Install`: the first image link precedes `## Install`. |
| R2 | The four R2 tests above, and the pictures looked at. `ReadmeRulesTests.Every_picture_linked_is_there_and_every_picture_there_is_linked` (`social.png` excepted). |
| R3 | `ReadmeRulesTests.Pictures_have_their_fixed_size_and_budget`: the PNG IHDR width and height as the table gives, each at most 500 KB. `ReadmeRulesTests.The_demo_names_nothing_real`: in `docs/demo`, no `C:\Users\`, no `/home/` other than `/home/admin`, and no host or email outside `example.test` or `example.invalid`. `Private.Check` in every picture test. The command `./scripts/pictures.ps1`, run twice, gives the same set of files. |
| R4 | The reviewer reads it against A2. |
| R5 | `scripts/measure.ps1`'s table pasted with its method; the reviewer checks that the numbers and the method are both there. |
| R6 | Each row's source named in a footnote; the reviewer checks there is no "better". |
| R7 | `ReadmeRulesTests.No_literal_backslash_n`, a rule test for that fault's kind: no `\n` outside code spans. The feature list checked against `CHANGELOG.md`'s 0.1.4. |
| R8 | `ReadmeRulesTests.Build_and_release_are_not_above_the_features`, or both are found in `CONTRIBUTING.md`. |
| R9 | `CONTRIBUTING.md` read against A3. |
| R10 | `ReadmeRulesTests.Issue_forms_are_there_and_no_pull_request_template`: `fault.yml` asks for version, system, steps, result and `crash.log`. |
| R11 | `ReadmePictures.The_film`, and `pictures.ps1` failing at 3 MB or more. `ReadmeRulesTests.Pictures_have_their_fixed_size_and_budget` also checks the GIF is under 3 MB. Its length is the sum of `film.txt`'s durations, which the test asserts is from 10 to 15 s. |
| R12 | `ReadmePictures.The_social_preview` (1280x640, held by the size rule test); the words above. |

### Open points

- Q5: who runs `measure.ps1`, which opens windows on this screen. — answer: the main session ran a first version on
  2026-12-16 under A4 ("Yes, measure and name it"), the windows its own, closed by their process ids.
- Q6: the demo's root. Recommendation: `%SystemDrive%\ops-scripts`. — answer: fuller scripts that print (A8); the root
  as recommended.
- Q7: GitHub Discussions. Recommendation: off for now. — answer: off (A9).
- Q8: making the pictures again. Recommendation: when the look changes. — answer: so (A10).
- If the owner's PowerShell profile prints anything private or changes the prompt, `Private.Check` fails and the pictures
  cannot be made until it is dealt with. The test cannot turn off a profile when it runs a script with `-File`.

## Plan

The demo folder (R13, `docs/demo/ops-scripts/`) is written by the main session first. Then two groups, no file in both:

- **Group P, the pictures (worker):** `tests/Nibbles.Tests/Window/Rig.cs` (only `Rig.On` and `Rig.ShotTo` added),
  `Demo.cs`, `Private.cs`, `Film.cs`, `PicturesFactAttribute.cs`, `ReadmePictures.cs` (all new, in
  `tests/Nibbles.Tests/Window`), `scripts/pictures.ps1`, `.gitattributes`, and what they write into `docs/images/`.
  R1's, R2's and R3's pictures, R11, R12's picture.
- **Group D, the words (main session):** `README.md`, `CONTRIBUTING.md`, `.github/ISSUE_TEMPLATE/*`,
  `tests/Nibbles.Tests/ReadmeRulesTests.cs`, `scripts/measure.ps1`, `docs/passenger-decisions.md`. R4 to R10, R12's words,
  R14.

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
