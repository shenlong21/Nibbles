# Passenger's popups, title bar and status bar

status: building
branch: feature/passenger-popups-bars

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-10) "we make a release first and then we start from the feature difference we made ... diff the UI
  features too ... So diff those, all of those." (the first ask of the window parts ledger, whose next piece this is:
  `passenger-diff.md`, "What to do first" 6 and 7)
- A2 (2026-12-10) "record the theme sync and light theme color pallete correction in nibbles according to passenger for
  later, at this point lets move to the next one." (the theme part is recorded in STATUS, Next 5)
- A3 (2026-12-10) "all alright. One thing we can do is that instead of opening search everywhere in search bar, we can just
  put the find shortcut there till then. rest seems file." (approves the requirement and the answers; the magnifier
  stays, running Find in Files until Search Everywhere exists: R8)
- A4 (2026-12-11) On the Design's open points: Find Usages "Open the popup (Recommended)"; a file nothing checks "No mark
  (Recommended)".

## Requirement

Approved by the owner: 2026-12-10 ("all alright ... rest seems file"), with R8 added for the magnifier

The popups (the palette and what it shows: commands, Go to File, Go to Symbol, the tab list, the branch and project lists; Find in Files)

- [x] R1 Every popup has a title row over its field, as Passenger's: its name at the left, and at the right what it found ("4 usages", "12 matches in 3 files") and a link where it has one (Find in Files and Find Usages: "Open in Find Window"). Made once in `Nibbles.Ui`, which every popup takes. (A1) — evidence: PopupTests (palette lists, Find in Files, Usages), pictures popup-*.png
- [x] R2 Tab and Shift+Tab stay inside an open popup, moving between its field, its options and its list; Enter chooses and Escape gives up wherever the keys are in it. (A1) — evidence: PopupKeysTests
- [x] R3 A rule test fails a popup made without the shared frame and title row. (A1) — evidence: DesignRulesTests.PopupsTakeTheSharedFrame, ThePopupRuleFailsAPopupMadeWithoutTheFrame (the temporary list of unconverted popups removed by G2, 826b64a)

The title bar

- [x] R4 Back and Forward are arrow buttons after the branch button, greyed while there is nowhere to go, their tips with their keys (Alt+Left, Alt+Right), running the same commands as the menu. (A1) — evidence: TitleBarTests.The_arrows_are_greyed_until_there_is_somewhere_to_go_and_their_clicks_go, The_tips_name_each_button_and_its_keys_and_a_greyed_one_still_shows_its_tip, A_narrow_window_drops_the_arrows_whole
- [x] R8 A magnifier at the right of the title bar, where Passenger's Search Everywhere is, runs Find in Files (its tip names Ctrl+Shift+F) until Nibbles has Search Everywhere. (A3) — evidence: TitleBarTests.The_magnifier_opens_find_in_files, Back_and_forward_stand_after_the_branch_button_and_the_magnifier_before_settings

The status bar

- [x] R5 The changes in the repository show as a pencil icon with their count (Passenger's), not "3 changes" in words; the words go in its tip; a click opens Source Control as now. (A1) — evidence: StatusChangesTests.Changes_show_as_a_pencil_and_their_count_with_the_words_in_the_tip
- [x] R6 The file's problems show as a tick when it has none, else each severity's icon with its count; the words go in the tip; a click opens Problems on the current file. (A1) — evidence: StatusBarTests.A_file_without_problems_shows_a_tick_and_no_words, A_file_with_a_mistake_shows_the_error_and_its_count_and_a_click_opens_problems, Errors_and_warnings_show_each_icon_with_its_count_and_the_words_go_in_the_tip, A_file_nothing_checks_shows_no_mark
- [x] R7 The indentation says where it came from when an `.editorconfig` set it ("4 spaces, from .editorconfig"). (A1) — evidence: IndentationTests (Said), StatusBarTests.An_editorconfig_that_sets_the_indentation_is_named, Without_an_editorconfig_the_indentation_says_only_its_size

For every item: a window test and a picture beside Passenger's (`site/images/usages-dark.webp`, `find-in-files-dark.webp`,
`project-files-dark.webp`).

Already as Passenger's, so not items: the status bar's path as crumbs (`sub › deep › b.txt`), the popups' frame and field.

## Questions

- Q1 Find in Files' preview of the file under the rows, and its scope tabs (Passenger: Solution, Project, Directory, Scope): now, or later? — recommendation: later, its own ledger (a day or two of work, and Nibbles has no projects, so its scopes would be the folder, a folder in it and the open files). — answer: later (owner, 2026-12-10)
- Q2 Passenger's magnifier at the right of the title bar opens Search Everywhere, which Nibbles does not have: leave it out? — recommendation: leave it out; Search Everywhere would be its own feature. — answer: keep the magnifier, running Find in Files till then (owner, 2026-12-10; R8)
- Q3 Should the status bar's counts be icons only, with the words in the tip, as Passenger has them? — recommendation: yes. — answer: yes (owner, 2026-12-10)

## Design

Written 2026-12-11, by the architect, from Passenger's `SearchPopup`, `PopupFrame`, `PopupHost`, `UsagesPopup`,
`FindInFilesPopup`, `MainWindow.axaml`/`.Actions.cs`/`.Problems.cs`, `FileIndent`, and Nibbles at `b530c6f`.

**Said first:**

- **Find Usages has no popup today.** `LanguageServersController.FindUsages` sends what it finds straight to the Find window
  (`host.Keep`). R1 names a Find Usages popup with "Open in Find Window", so this design adds one: Find Usages (Shift+F12)
  opens a **Usages popup**, as Passenger's Show Usages does, and its link, or Shift+F12 pressed again in it, keeps the usages
  in the Find window as now. Find Usages no longer goes straight to the Find window. That changes behaviour, so it is open
  point 1.
- **Where the count stands.** In Passenger's pictures the count comes right after the name ("Usages of
  DaysBetweenWatering  4 usages") and the link is at the far right. This design follows the pictures, and reads R1's "at the
  right" as "after the name, with the link at the end". Passenger's Find in Files puts its count and link on a row under its
  scope tabs. Nibbles has no scopes (Q1: later), so they go in the title row, as R1 says. This is written as a decision.
- **Find in Files already has a preview** (`FindInFilesPopup.ShowPreview`); `passenger-diff.md` §5 says it does not. Q1's
  "later" is about the scopes, and the preview stays as it is.
- **Not every popup counts.** Passenger's command, file and symbol lists show no count, so the palette's lists here show
  their name only. The count is shown where it says something: Find in Files and Usages.
- **Pictures:** Passenger's are dark only. Light is compared by shape, as in the last ledger.

### How it works

**The popups (R1–R3)**

Shared parts, made first in `Nibbles.Ui`:

- **`PopupTitle`** (`Controls/PopupTitle.cs`) is the title row.
  - It is a `ToolbarRow` holding, in order: the name (`paneTitle`), what was found (`strong`, beside the name), a
    `WorkingRing` while the popup is searching, and at the end an optional link (`Button` with the `link` and `caption`
    classes).
  - The count gives way, with an ellipsis, before the link does.
  - Its API: `Text`, `Found`, `Working`, `Link(words, tip, keys, act)` (which returns the button, so the caller can grey
    it), and `LinkEnabled`. A greyed link still shows its tip.
  - Its margin is a token, `Insets.PopupTitle` (in `Insets.cs` and `Tokens.axaml`), taken from Passenger's
    `Gaps.Wide`/`Gaps.Normal`.
- **`PopupBox`** (`Controls/PopupBox.cs`) is a `Border` with the `popup` class and `StyleKeyOverride` `Border`. It is
  every popup's frame: a `PopupTitle` over the popup's body, at a width from `PopupFrame`.
  - It names its field for screen readers by its title (`SearchBox.InPopup` already takes the name).
  - It holds the keys (R2), as Passenger's `PopupFrame.HoldKeys` does:
    - `KeyboardNavigation.TabNavigation = Cycle`, so Tab and Shift+Tab go round the field, the option toggles, the
      buttons and the list, and never leave.
    - A field Tab comes back to keeps its caret and selection (Passenger's `KeepPlace`/`PutBack`).
    - Escape gives up from anywhere in it (tunnel), raising `GaveUp`.
    - Enter chooses from anywhere: an Enter that nothing handled, bubbling up, calls the virtual `Choose()`. On a toggle,
      Enter is caught as it tunnels down so it never flips the option, and it chooses.
    - A button with words (Replace All, the link) keeps Enter as its own click.
    - Ctrl+Tab is left alone, so the tab switcher keeps working.
- **`FoundText`** moves from `App/FindInFiles` to `Nibbles.Ui/Controls/FoundText.cs` and becomes public. It gains
  `FoundText.Row(SearchLine line, string folder)`, Find in Files' row (the code with its matches bold, then file and line,
  muted, with the path as its tip). Find in Files, Usages and the Find window all take it.
- **`Plurals.Of(count, one, many)`** is new in Core (`Text/Plurals.cs`). It replaces the three private `Plural`/`Counted`
  helpers (Find in Files, `SearchController`, `ProblemsController`) and the words of the status tips.

What each popup becomes, in the App:

- **`PopupLayer.Show(PopupBox popup, Control? under)`** takes only a `PopupBox`, so a popup without the frame does not
  build. It closes the popup on `GaveUp`.
- **`Palette` : `PopupBox`.** This covers commands, Go to File, Go to Symbol, the tab switcher, the tab list, and the project
  and branch lists.
  - `Open(title, placeholder, …)` takes a title as well as the placeholder, so `ILanguageServersHost.Choose`,
    `ITabsHost.Drop` and `ISourceControlHost.Drop` each gain a `title` parameter.
  - Its titles:
    - an `AppAction`'s `Name` (trimmed of "…") where an action opens it: Commands, Go to File, Go to Symbol, Switch Tab;
    - "Open Tabs", "Recent Folders", "Branches", "Branches of {name}", the branch's name for its actions, and "Version
      Control" with no repository, written where they are asked for, as the placeholders are now.
  - Its own Escape handler goes; `PopupBox` handles Escape.
- **`FindInFilesPopup` : `PopupBox`.**
  - Its `title` and its `said` row go into `PopupTitle`:
    - the name: Find or Replace in Files, or "… in {folder}";
    - `Found`: "36 matches in 9 files", "Nothing found", "Not a regular expression", "Searching…", with the ring while
      searching;
    - the link: "Open in Find Window", tip with `Shortcuts.KeepFound`, greyed while nothing is found.
  - The option toggles become tab stops in it, and Enter on them chooses (`PopupBox`).
  - `MeasureOverride` stays as it is.
- **`UsagesPopup` : `PopupBox`** (new, `LanguageServers/UsagesPopup.cs`, at `PopupFrame.Wide`):
  - title "Usages of {word}", `Found` "{n} usages" (`Plurals`);
  - a field ("A file's name or code") that narrows by the file's name or the line;
  - rows from `FoundText.Row`, in the order `FindUsages` sorts them now;
  - Enter or a click goes there through `host.Jump`;
  - the link "Open in Find Window", or `Shortcuts.FindUsages` pressed in it, calls the existing `host.Keep(new Found(…))`.
  - `FindUsages` builds the lines as now and asks the host to show the popup (`ILanguageServersHost.ShowPopup(PopupBox)`).
  - The words "Open in Find Window" are one constant, `ResultsController.OpenInFindWindow`, which both popups read.
- **R3, the rule** `DesignRulesTests.PopupsTakeTheSharedFrame`. It fails:
  - the `popup` class (`StyleClasses.Popup` or `Classes="popup"`) set anywhere but `PopupBox` and the cards and bars that
    are not popups over the window: `InfoCard`, the editor's `FindBar`, `TerminalFindBar`, `CompletionList`, each named in
    the rule with its reason;
  - a type outside `Nibbles.Ui` named `*Popup` (or `Palette`) that does not derive from `PopupBox`;
  - a `PopupTitle`'s parts made by hand: a `paneTitle` `TextBlock` in a `PopupBox` subclass.

  The compiler already holds `PopupLayer.Show(PopupBox)`.

**The title bar (R4, R8)**

- **Back and Forward:** `MainWindow.axaml` gains `BackButton` and `ForwardButton` after `BranchButton`, in the left
  `ShrinkingRow`, with `ShrinkingRow.GoesWhole="True"` (Passenger's), so they go whole before the names are cut.
  - `MainWindow.Tips.cs`: `ActionButtons.Give(BackButton, IconKeys.Back, actions.Back)`, and the same for Forward. The tips
    are "Back (Alt+Left)" and "Forward (Alt+Right)", read from the action. A click runs the same `AppAction` as the menu.
  - **Greyed:**
    - `ActionButtons` gains `Grey(Button, AppAction)`, which sets `IsEnabled = action.Can()` and keeps the tip on a
      disabled button. This is general for any action button.
    - `NavigationController` gains a `Changed` event, raised after `Shown`, `Jump`, `Back` and `Forward`. The window
      greys both buttons on it and once at start.
  - **New icons:** `IconKeys.Back` and `IconKeys.Forward` (`Icon.Back`, `Icon.Forward`), the paths of Passenger's arrows
    (MIT), in `Icons.axaml`.
- **R8, the magnifier:** `SearchButton` is the first item in the right `ShrinkingRow`, before `SettingsButton`.
  `ActionButtons.Give(SearchButton, IconKeys.Search, actions.FindInFiles)` gives it the tip "Find in Files
  (Ctrl+Shift+F)". When Search Everywhere comes, only its action changes.

**The status bar (R5–R7)**

- **`StatusItem` learns marks** (`Nibbles.Ui`):
  - `Show(IReadOnlyList<StatusMark> marks)`, where `StatusMark(string Icon, string Brush, string? Count)` is an icon in a
    theme brush with an optional count beside it. Each mark is a `PathIcon` at `Sizes.IconStatus`, spaced by `Gaps.Tight`
    within a mark and `Gaps.Small` between marks.
  - An item shows while it has words **or** marks.
  - `Tip { set; }` sets the tip again with the keys given at `StatusBar.Add`, which the item keeps.
- **New brush:** `BrushKeys.Passed` (`PassedBrush`), made in `ThemeBuilder` as `Run` is, green made legible on the frame.
- **R5, the changes:** `changesStatus` shows `StatusMark(IconKeys.Edit, BrushKeys.Muted, "3")`.
  - The worker checks that `Icon.Edit` is a pencil; if it is not, an `Icon.Pencil` is added from Passenger's path.
  - The tip is "3 changes: show them in Source Control (Ctrl+…)".
  - The click opens Source Control, as now. It is set in `SourceControlController` (line 347 today).
- **R6, the problems:** `ProblemsController.Show` sets `problemsStatus`:
  - with no errors or warnings: one mark `(IconKeys.Check, BrushKeys.Passed)`, tip "No problems found in {file}";
  - else an `IconKeys.Error` mark with the error count and an `IconKeys.Problems` mark with the warning count, each in its
    severity's brush (`Underlines.BrushKey`), only those above 0. The tip is "2 errors, 1 warning in {file}: show them
    (keys)".
  - Hints are not counted, as now (`Serious`) and as in Passenger (open point 3).
  - With no file in front it shows nothing.
  - The click is `problems.ShowCurrent()`, as now. The words leave the item (Q3).
- **R7, where the indentation came from:**
  - Core's `Text/Indentation.cs` gains `enum IndentSource { Chosen, EditorConfig, File }` and
    `Indentation.Said(bool tabs, int size, IndentSource from)`, which gives "Tabs" or "4 spaces", and "4 spaces, from
    .editorconfig" for `EditorConfig`.
  - `EditorTab` (`EditorTab.Saving.cs`) gains `IndentSource` and `IndentFrom`:
    - `IndentSource`: `Chosen` while `IndentOverride` is set, `EditorConfig` where `conventions.Indent(...)` gave one, else
      `File`;
    - `IndentFrom`: the `.editorconfig`'s path, from the existing `EditorConfig.IndentFrom`.
  - `ShowDocument` writes `indentStatus.Text = Indentation.Said(...)`. The tip names the file: "Indentation from
    {path}: click to change".
  - What is said for the other sources stays as now ("4 spaces"). Passenger's "detected" and "default" words are not
    taken (a decision).

### Shared parts, and where state is kept

| Part | Where | Reuses or extends |
|---|---|---|
| `PopupBox` | `Nibbles.Ui/Controls` (new) | the `popup` style, `PopupFrame` widths; Passenger's `SearchPopup` frame and `PopupFrame.HoldKeys` |
| `PopupTitle` | `Nibbles.Ui/Controls` (new) | `ToolbarRow`, `ShrinkingRow`, `WorkingRing`, the `link`, `paneTitle`, `strong` classes, `Tips` |
| `FoundText` (+ `Row`) | moved to `Nibbles.Ui/Controls` | `ListRow.DetailText`, `Tips.Text` |
| `StatusItem` marks and `Tip` | `Nibbles.Ui/Controls/StatusItem.cs`, `StatusBar.cs` | `StatusBar.Add`, `Icons.Get` |
| `ActionButtons.Grey` | `Nibbles.App/Shell/ActionButtons.cs` | `AppAction.Can` |
| `Plurals`, `Indentation.Said`, `IndentSource` | `Nibbles.Core/Text` | |
| New keys | `IconKeys.Back`, `Forward` (and `Pencil` only if `Edit` is not one); `BrushKeys.Passed`; `Insets.PopupTitle` | `Icons.axaml`, `ThemeBuilder`, `Tokens.axaml` |

No new state is kept: nothing is saved, and the popups' last query lives as now, in memory.

### R item and its proof

Pictures are `Rig.Shot` in the Passenger theme, dark and light, set beside `passenger/site/images/*-dark.webp`.

| R | Test | Picture |
|---|---|---|
| R1 | `Window/PopupTests`: <br>• commands, Go to File, Switch Tab (Ctrl+Tab), the tab list, the project list and the branch list each open a `PopupBox` whose `PopupTitle.Text` is its name, above the field;<br>• Find in Files: "n matches in m files" after the name, and the link at the right, greyed before anything is found;<br>• Usages (`UsagesPopup` made with `SearchLine`s, as the rig has no language server; through `FindUsages` too if a fake server exists): "Usages of x", "3 usages", the link keeps them in the Find window. | `popup-usages`, `popup-find-in-files`, `popup-commands`, `popup-branches` |
| R2 | `Window/PopupKeysTests`, in commands, Find in Files and Usages: <br>• Tab and Shift+Tab go round field, toggles, link and list, and the keys never leave the popup;<br>• the field keeps its caret;<br>• Enter on a toggle chooses and leaves the toggle as it was;<br>• Escape from the list or a toggle closes the popup and gives the keys back;<br>• Ctrl+Tab still steps the switcher. | |
| R3 | `DesignRulesTests.PopupsTakeTheSharedFrame` (rule), shown to fail on a made-up popup in the test's own text | |
| R4 | `Window/TitleBarTests`: <br>• Back and Forward stand after the branch button;<br>• both are greyed at start; after a jump Back is enabled and its click returns, after which Forward is enabled;<br>• the tips say "Back (Alt+Left)" and "Forward (Alt+Right)";<br>• a narrow window drops them whole before the names. | `titlebar-arrows` |
| R8 | `TitleBarTests`: the magnifier stands right of the branch, before Settings; its click opens Find in Files; its tip says "Find in Files (Ctrl+Shift+F)" | `titlebar-arrows` (same picture) |
| R5 | `Window/StatusBarTests`: in a repository with 3 changes, the item shows a pencil and "3" with no words, its tip says "3 changes…", and the click shows Source Control | `status-bar` |
| R6 | `StatusBarTests`: <br>• a clean file: a tick in `PassedBrush`, no words;<br>• a file with errors and warnings (JSON's mistake, or problems given to the list): the two marks with their counts;<br>• the tip's words;<br>• the click opens Problems on Current File. | `status-bar`, `status-problems` |
| R7 | Unit `IndentationTests.Said` (each source). Window: a folder with `.editorconfig` `indent_size = 4` says "4 spaces, from .editorconfig"; without one, "4 spaces"; after choosing in the menu, as now | `status-bar` |

`PanelTests`, `LookTests`, `KeyRulesTests` (the new keys) and `FindInFilesTests`, `PaletteTests` and the Find window's
tests, whichever exist, must still pass.

### Build groups

No file is in two groups. **G1 first. G2 and G3 run together once G1 has landed.**

- **G1, the shared parts (R3's rule, and what R1, R2 and R5–R7 stand on).**
  - Ui: `src/Nibbles.Ui/Controls/PopupBox.cs` (new), `PopupTitle.cs` (new), `FoundText.cs` (moved in), `StatusItem.cs`,
    `StatusBar.cs`; `Design/Insets.cs`, `Design/Tokens.axaml`; `Icons.axaml`; `Keys/IconKeys.cs`, `Keys/StyleClasses.cs`
    (if a class is added); `Styles.axaml` (the link in a title, if needed).
  - Core: `src/Nibbles.Core/Text/Plurals.cs` (new), `Text/Indentation.cs`; `Theming/BrushKeys.cs`, `ThemeBuilder.cs`.
  - Tests: `tests/Nibbles.Tests/DesignRulesTests.cs`; `tests/Nibbles.UnitTests/IndentationTests.cs`,
    `PluralsTests.cs` (new).
  - Docs: `docs/look.md` (popups: `PopupBox`, `PopupTitle`; the status bar's marks).
  - `src/Nibbles.App/FindInFiles/FoundText.cs` is deleted here. G1 leaves its two callers compiling with a `using` of
    the Ui namespace (that is all G1 touches in them), and G2 then owns them.
- **G2, the popups (R1, R2), and the changes count (R5).** `SourceControlController` is touched by both `Drop` and R5,
  so R5 is here.
  - Shell: `src/Nibbles.App/Shell/PopupLayer.cs`, `Palette.cs`, `MainWindow.Commands.cs`, `MainWindow.Tabs.cs`,
    `MainWindow.SourceControl.cs`, `MainWindow.LanguageServers.cs`, `MainWindow.FindInFiles.cs`, `ITabsHost.cs`,
    `TabsController.cs`.
  - Features: `FindInFiles/FindInFilesPopup.cs`, `FindInFiles/SearchController.cs`, `FindInFiles/ISearchHost.cs`;
    `LanguageServers/UsagesPopup.cs` (new), `LanguageServersController.Lists.cs`, `ILanguageServersHost.cs`;
    `Results/ResultsController.cs`, `Results/ResultsView.cs`; `SourceControl/ISourceControlHost.cs`,
    `SourceControlController.cs`.
  - Tests: `tests/Nibbles.Tests/Window/PopupTests.cs`, `PopupKeysTests.cs` (new); the R5 case in a new
    `Window/StatusChangesTests.cs`, so that `StatusBarTests` stays G3's.
  - Docs: `docs/passenger-decisions.md` (all of this ledger's decisions, below); `docs/architecture.md` (popups on
    `PopupLayer` are `PopupBox`es; the Usages popup).
- **G3, the title bar and the status bar (R4, R6, R7, R8).**
  - Shell: `src/Nibbles.App/Shell/MainWindow.axaml`, `MainWindow.Tips.cs`, `ActionButtons.cs`, `MainWindow.Status.cs`,
    `MainWindow.axaml.cs` (`ShowDocument`'s indent), `MainWindow.Navigation.cs`.
  - Features: `Navigation/NavigationController.cs`; `Problems/ProblemsController.cs`.
  - Editor: `src/Nibbles.Editor/EditorTab.Saving.cs`.
  - Tests: `tests/Nibbles.Tests/Window/TitleBarTests.cs`, `StatusBarTests.cs` (new).
- **Decisions for `passenger-decisions.md`** (written by G2):
  - Find Usages opens the Usages popup (Passenger has Show Usages and Find Usages apart).
  - Find in Files' count and link stand in the title row, as there are no scopes.
  - The magnifier runs Find in Files until Search Everywhere.
  - The status bar has no solution-wide analysis, and hints are not counted.
  - The indentation names only an `.editorconfig` as its source.
  - Popups are not resizable (Passenger's `ResizeGrip`) and are not `FittingFrame`s.

### Risks

- **Enter in a popup.** Avalonia's `Button` and `ToggleButton` click on Enter. `PopupBox` must catch Enter as it tunnels
  down, on toggles only, or an option flips instead of choosing. The replacement field's own Enter (Replace All) must still
  run first.
- **Ctrl+Tab and Tab.** The switcher's `Switching` mode and `TabNavigation = Cycle` meet on the Tab key. A test holds it.
- **The keys leaving.** `PopupLayer` closes on `LostFocus`. With a cycle, Tab never leaves, but a toggle that cannot take
  focus would make Tab skip it. Toggles are made focusable in a popup.
- **Find Usages' change of behaviour** (open point 1): a test that expects the Find window at once will change.
- **The status bar's room:** marks are narrower than words, but the problems item now shows even for a clean file (a
  tick), so one more item stands. `StatusBar` keeps the branch going whole first.
- **The signature ripple** of `Choose`/`Drop` gaining a title touches three host interfaces. Each caller gives words
  where it gives the placeholder now.

### Open points

1. Find Usages opens the Usages popup, its link or Shift+F12 keeping the usages in the Find window (designed). The
   alternative is a separate Show Usages command with Find Usages left as it is. Recommendation: as designed, as R1
   implies and as VS Code's Shift+F12 peeks.
2. A file nothing checks (no language server ready, not JSON): a tick would say "no problems" falsely. Recommendation:
   show no mark for it (Passenger shows a hollow "not checked" mark instead), and the tick only where something checked
   the file.
3. Hints are not counted in the status bar (as now, and as Passenger). Recommendation: keep it so.

Answers (owner, 2026-12-11): 1 "Open the popup"; 2 "No mark". 3 decided by the main session as recommended (hints not
counted).

## Plan

One worker a group, each owning only its group's files as **Build groups** lists them.

1. **G1** (shared parts, R3's rule) alone, committed on this branch.
2. **G2** (popups, R1, R2, R5) here and **G3** (title bar and status bar, R4, R6, R7, R8) in its own worktree, together,
   once G1 is committed; G3's branch is merged here after.
3. Whole suite, then the `reviewer`.

Workers read and check Nibbles through Passenger IDE's MCP tools (`find_symbol`, `outline`, `definition`, `usages`,
`diagnostics`, `tests_run`), keep each call short, filter every test run and give it a hang limit, and never touch the
owner's running copy of the app.

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
