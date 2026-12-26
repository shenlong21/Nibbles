# Nibbles

A lightweight IDE for scripts and text files (C#, .NET 10, Avalonia).
Scope and milestones are in `REQUIREMENTS.md`.
What is being built, what comes next and the backlog are in `docs/STATUS.md`, one page; each feature's asks, items and audit in `docs/features/`.
How the owner wants the work done (asking, branches, releases, the public repository, the owner's machine) is in
`docs/working-agreement.md`: read it before anything else.
How the code is put together (projects, feature folders, controllers, the rules that hold them) is in `docs/architecture.md`.
How code is written (tests, async, errors, dependencies, commits) is in `docs/engineering-rules.md`; what was learned the
hard way, and how to look at the running app, in `docs/lessons.md`. Read them when the work touches them.

The visual reference is `reference/passenger-look.png` (local only, ignored by Git).

How a request is run (a ledger a feature, the owner's asks kept in their words, refinement and approval before design, the
`architect`, `worker` and `reviewer` agents, the hooks) is in `docs/features/README.md`: follow it for every feature and fix.

## Working efficiently

- **Find by meaning with Passenger's MCP** (the owner keeps Nibbles open in it): `find_symbol`, `outline`, `definition`,
  `usages` and `hierarchy` to find code and read only the part needed, instead of whole files; `diagnostics` to check a
  file; `run`, `app_screenshot`, `app_click`, `app_key` to run and look at the app; `debug_start`, `breakpoint_set`,
  `debug_evaluate` to debug; `tests_run` for a few tests. Text search is `Grep`; edits are the Edit and Write tools.
  Avalonia's API and behaviour: ask the `avalonia-docs` MCP before guessing.
- **Edit with the Edit and Write tools, never with a script.** A script's `\n` and backslashes, and CRLF files, are mangled.
- **Run the tests you touched while working** (`dotnet test tests/Nibbles.Tests --filter "FullyQualifiedName~UntitledTests"`),
  and the whole suite (`dotnet test Nibbles.slnx`) once, before a commit that ends the work, and at review.
- **Brief an agent with paths, not a search:** the ledger, the files it owns, the tests to run, the rule files to read. It
  starts with nothing; what it must find again costs its whole context.
- Commit messages are written through a here-document or file (`git commit -F -`), never with backticks in `-m`.

## Rules

- **Nothing new is hard-coded or built for one place.** A new kind of thing (a control, a dialog, a list, a row, a piece
  of logic) is made general in `src/Nibbles.Ui` or Core, the way `Buttons`, `PanelView`, `PanelTabs` and `Dialogs` are, so
  the next feature extends it; the feature only uses it. Its sizes, colours, keys, icons and words come from their homes
  (below). Where a rule test can hold it, it gets one.
- **Every new feature has one switch in Settings, and an animation is a feature.** It is declared in Core's `AppFeatures`,
  its `ToggleSetting` has its name, and its commands and tool window name it (`Feature = ...`). Off means not in use: nothing
  of it shows, moves, listens or runs, at once and with no restart. Anything that moves is a `Slide` (`src/Nibbles.Ui/Motion`)
  given its feature. Read `docs/feature-switches.md` before adding either (`FeatureRulesTests`), and add it to `docs/feature-list.md`.

- NuGet packages may be added without asking if they are widely used and trusted by the
  community. Do not use anything risky (obscure, unmaintained or unclear licence).
- Commit at the end of each small milestone.
- This is meant to be public open source: no private or work code, names or screenshots
  in the repository.

## Starting a feature

1. Read how Passenger (https://github.com/Zaneris/passenger) does it before building something it has. A different choice
   is written, with its reason, in `docs/passenger-decisions.md`.
2. Build from what exists: the shared controls and tokens, one `AppAction` a command, the feature's own folder and
   controller (the sections below).
3. Write the feature's window test with it (`tests/Nibbles.Tests/Window`), take a picture (`Rig.Shot`) and look at it
   beside the reference: a passing test does not show that a thing is out of line.
4. Each fault found becomes a test, and a fault that could come again elsewhere a rule test (as `EditorKeyTests` is).
5. It is done when its ledger's audit says what was checked and what was not, and `docs/STATUS.md` no longer has it in Now.

## Keeping the look alike

- Nothing is built in place: `docs/look.md` says what each area of the window is made from. Read it before building any UI;
  a part that is missing is made in `src/Nibbles.Ui` first.
- No number of its own where a size stands: a margin, padding, spacing, width, height, radius, font size or
  opacity is a token from `src/Nibbles.Ui/Design` (`Gaps`, `Sizes`, `Radii`, `TextSizes`, `Fades`, `Hairlines`, `Insets`,
  `PopupFrame`). XAML takes the same from `Design/Tokens.axaml` (`{StaticResource Gap.Normal}`). A new step is added to both.
  A line that draws by pixels may say `// design-rule: drawn`.
- Colours come from a theme's palette (`src/Nibbles.App/Themes/palettes`, worked out in `Nibbles.Core/Theming`, see `docs/themes.md`) and are
  used by brush name, never written in a style, a window or code. A new brush is made in `ThemeBuilder`.
- A tool window (a side view; a bottom one: Problems, the terminal) is one `ToolWindow` declared in
  `Shell/MainWindow.ToolWindows.cs`: the `ToolHost` (`Docking/`) makes its stripe button, its header (a side one's), its place
  and size, and its switching. Nothing builds those by hand (a rule test fails a panel, splitter or stripe touched elsewhere).
- A side window (Explorer, Source Control, Connections and any new one) is built as `docs/side-panels.md` says: its view is
  a `PanelView`, filters and forms go in `AddBar`, lists have the `rows` class with `ListRow.Content` for each row, a part
  that folds is a `ListRow.Tree` row, and its buttons in the header are the window's `HeaderActions`. A bottom window's
  view is a `BottomView`, its bar made by `AddBar`. Read that file before building or changing either.
- A kind of file is one entry in Core's `Files/Languages.cs`: its name, extensions, icon, colour, language server and the
  shell it runs in. Nothing else reads a file's extension (a rule test fails `GetExtension` anywhere else); ask `Languages.Of`.
- A theme is a palette JSON (`docs/themes.md`): colours, a `shape` (corners, tabs, headers), `fonts`, a `background` picture
  and a `layout`. What a shape sets is a resource of the theme (`ResourceKeys`), taken as `{DynamicResource ...}` or bound,
  never `{StaticResource Radius.Card}` or `Radii.Card` in code (`DesignRulesTests` fails it). A built-in theme names its shape
  and its pictures are in `Themes/pictures`; a tool window is placed by the theme's layout through the `ToolHost` alone.
- Paths are compared only through Core's `Files/Paths` (`Paths.Same`, `Paths.Comparer`, `Paths.Key`): Windows ignores the
  case of a path, Linux does not. Sorting names for display may ignore case; telling two files apart may not. A program is
  found with `Shells.Program("git")`, which adds Windows' `.exe`.
- Shortcuts are named once in `Ui/Shortcuts.cs`; the menu, the tips and the welcome screen take them from there. A command of
  the window is one `AppAction` in `Shell/MainWindow.Actions.cs`, which the menu, the palette and the keys all read.
- Use what exists before making another. `src/Nibbles.Ui` is the design system: the tokens, `Icons.axaml`, `Styles.axaml`
  (what every control takes) and the shared controls: `EmptyState` for an empty panel,
  `Banner` for a notice over an editor, `InfoCard` for a card, `SearchBox` for a search field, `OptionToggles` for a search's options, `ToolButtons.Counted` for a toggle with a count (a severity), `PanelTabs` for every tool window's tabs (an editor's tab is the tab bar's), `ListRow` for a row laid out by hand, `PanelView` for a side window, `ListRow.Tree` and `ListRow.Check` for a tree with tick boxes,
  `ListKeys` for a list's keys and clicks, `ListMenus` and `MenuChoice` for any menu's items, `Tags` for a badge, a kind's badge (`KindBadges` in Core names its letter and colour) or a key chip,
  `WorkingRing` beside words that say something is being worked on, the text classes (`caption`, `small`, `muted`, `strong`,
  `paneTitle`, `code`) for a text's role, `ToolbarRow` of `ShrinkingRow`s for every bar (the title bar, a header), `StatusBar.Add` for a status bar's item, `ToolButtons` for every icon button (`ActionButtons` in the App for one that runs a
  command), `Tips.Set` and `Tips.Text` for every tip, `CopyButton`, `HairlineSplitter`,
  `DialogWindow` and `Dialogs` (with `Dialogs.WithFooter`), `Buttons` for every button with words (`Buttons.Split` for one with a drop-down of other choices), `AskPopup` for a popup that asks one line of text, `KeyWords.Chord` to read a one- or two-key gesture, `FormRows` for every
  form, `PathCrumbs`, `TabHeader`, `CaptionButtons`, `Icons.Get`. A style only one feature uses stays in the App's
  `App.axaml`. In `src/Nibbles.Editor`: `CodeEditors.Create` for every editor, `HoverHost` for hover, `DiagnosticMarks` for problems,
  `CompletionList` for a list under the caret, `EditorLayer` to place a card over the text.
- `Nibbles.Ui` never takes the App, the Terminal or the editor (`LayeringTests`); something shared that needs them
  belongs elsewhere.
- `dotnet test Nibbles.slnx` runs them all: `tests/Nibbles.UnitTests` (Core's logic, no window) and `tests/Nibbles.Tests`
  (the design, theme and layering rules, and what needs the built app). Use `-c Release` when a copy of the app is running,
  which locks the Debug build.

## Build rules

- Warnings are errors, the code style's included. A warning is fixed at its cause, never by NoWarn, a pragma or a lowered
  severity.
- An unused import is an error (IDE0005, `.editorconfig`). The compiler sees it only where a project writes its XML
  documentation, which every project does for that alone; so a doc comment's `cref` and `param` tags are checked too, and
  must name what is there. Missing doc comments are not an error.
- A call `src/BannedSymbols.txt` names fails the build, saying what to call instead (a whole file is written only through
  `AtomicFile.Write`).
- Every key has one home, and C# writes the constant, never the words: a style class is `StyleClasses.X`, an icon
  `IconKeys.X`, a brush `BrushKeys.X` (Core, beside `ThemeBuilder`, which makes them), any other resource
  `ResourceKeys.X`. XAML writes the words, which the home must hold. `KeyRulesTests` fails on a literal, on a class XAML
  names that the home lacks, and on a class no style takes. A new class, icon or brush is added to its home.
- A feature of the App lives in its own folder and namespace (`SourceControl/`, `Nibbles.App.SourceControl`) with a
  controller that does its work (`SourceControlController`). The window answers what the controller asks through one
  interface (`ISourceControlHost`, in `MainWindow.SourceControl.cs`) and does none of the feature's work itself. A feature
  moved out of `MainWindow` follows the same shape.
  A feature that is only a view with no work of its own (`Welcome/`, `Preferences/`) gets its folder and namespace but no
  controller. A folder is not named as a type is (`Git`, `Search`, `Settings`, `Terminal`): the namespace would hide it.
- `LayeringTests` holds what each assembly may stand on: Core never takes Avalonia or the App, no library takes the App. A
  new project adds its row there.
- Moving, extracting or renaming code: load the `dotnet:csharp-refactoring` skill first, and keep the order of what runs
  and every name read from outside the code (XAML, JSON, resource paths).
