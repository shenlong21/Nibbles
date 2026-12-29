# How the owner and an agent work on Nibbles

Standing rules from the owner. They hold in every session, whatever the task. (The project's build and look rules are in
`CLAUDE.md`; where things stand is in `docs/STATUS.md`.)

## Asking and deciding
- **Ask when in doubt, with a recommendation** (one question, not a survey). Do not ask again what the owner has decided.
- **The UI and UX as they are now are the standard** (the owner, 2026-12-16: "we are going to follow that same while
  developing further"). A new feature looks and behaves as the existing parts do and is built from them (`docs/look.md`);
  it brings no look of its own.
- **Quality over breadth.** Finish and look at what exists before adding. Say plainly what was done and what was not checked.
- Report in short plain words: what is done, what is not checked. End with a question only when a decision is the owner's.
- Before building anything Passenger (https://github.com/Zaneris/passenger, MIT; the owner keeps a clone) has, read how it does
  it. A different choice goes in `docs/passenger-decisions.md` with its reason. Keys follow VS Code. Git panels follow VS Code's
  Source Control view.

## Git and releases
- The main folder stays on `main`, for documents; code is changed in a worktree of the feature's own, and reaches `main`
  by the merge of its branch (`docs/features/README.md` says how). Commit at the end of each small milestone. Commit messages
  end with the attribution line the harness gives (`Co-Authored-By: ...`).
- **Once on a new clone**, the owner runs in the main folder `git config core.hooksPath .githooks`: Git then judges every
  commit. Claude does not set it, and cannot commit until it is set. The owner may pass the hook with `--no-verify`.
- **Do not release, tag or bump the version until told.** Installed copies update from what is published.
- The session merges a reviewed branch once the owner says yes to that feature.
- **Pushing is the owner's alone.** Give them the command in its own code block; they run it.
- `gh` is not installed. CI is GitHub Actions (Windows and Ubuntu); a failure's log comes from the owner.

## The repository is public
- No private or work names, paths, projects or screenshots, and no personal email, anywhere in it or in a commit.
- `reference/` is local only (Git ignores it): Passenger look screenshots and the audit of unfixed faults
  (`reference/audit-2026-12-08.md`, the backlog to work from). **Do not copy an unfixed fault from there into a tracked file.**

## The owner's machine
- **Do not take actions the owner did not ask for** (no killing processes by name, no changing Passenger's settings, no
  capturing their screen). Their own Nibbles window may be open and lock the Debug build: ask them to close it, or test with
  `-c Release`; never kill it. The same holds for Passenger's IDE: use only its `run` and `app_*` tools.
- Downloads and installs need the owner's explicit OK. NuGet packages that are widely used and trusted may be added.
- **Running Nibbles:** set `NIBBLES_HOME` to a scratch folder (settings and session go there, not to the owner's) and give a
  scratch folder as the argument: the owner's last folder is private. If the real settings are used, back up
  `%APPDATA%\Nibbles\settings.json` and `session.json` first and restore them after.
- Headless tests use `NIBBLES_HOME` too. `Rig.Shot("name")` saves a picture to `artifacts/bin/Nibbles.Tests/<config>/shots`:
  look at it beside the reference; a passing test does not show that a thing is in line.
- Python is `py`. Text with backslashes or newlines written by a script gets mangled: use the Edit or Write tool, or
  `chr(92)`, and check that it compiles. The shell is Git Bash on Windows; WSL (Ubuntu-24.04) is there for Linux checks.

## Testing
- Which tests are run when: `docs/features/README.md`, Tests. Use Release while the app is open. Warnings are errors, and
  what was run must pass before a merge.
- A fault found becomes a test; a fault that could come again elsewhere becomes a rule test (the way `DesignRulesTests` and
  `KeyRulesTests` are). Prefer a rule test to a sentence here: a sentence is forgotten.
- Load the `dotnet:csharp-refactoring` skill before moving, extracting or renaming code.
