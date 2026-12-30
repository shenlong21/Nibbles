# One look: what each part of the window is made from

The rule: **nothing is built in place.** A window or a feature says what it holds; the design system (`src/Nibbles.Ui`)
says how it looks. A part that does not exist yet is made there first, after reading how Passenger makes it
(`docs/passenger-decisions.md`), and then used.

## Each area

| Area | Made from | Held by |
| --- | --- | --- |
| Title bar | `ToolbarRow` of `ShrinkingRow`s, `ToolButtons`, `CaptionButtons` | `DesignRulesTests` |
| Stripe, side panels, bottom panels | `ToolWindow` in `MainWindow.ToolWindows.cs`, `PanelView`, `BottomView` (`docs/side-panels.md`) | `DesignRulesTests`, `ToolHost`, `PanelTests` |
| What a theme shapes (corners, tabs, headers) and its picture | `ThemeShape`, `ResourceKeys` bound or `{DynamicResource ...}`, `ThemeBackdrop` | `DesignRulesTests`, `ThemeWindowTests`, `ThemeLayoutTests` |
| A chosen row (list or tree) and the mark beside what is chosen | the `rows` class, `TreeViewItem` and `ChosenMark` in `Styles.axaml`; `ThemeShape.Row` and `RowInset` (`RowCorner`, `RowInset`) | `RowTests`, `DesignRulesTests` |
| Anything that moves | `Slide` with a feature of its own, `Timing.Slide`; a tree's folders by `TreeFold`; `WorkingRing` (`docs/feature-switches.md`) | `FeatureRulesTests`, `FeatureSwitchTests` |
| Scrollbars | `ScrollBars.axaml` (`Sizes.ScrollBar`, `EditorScrollBar`, `ScrollThumb*`, `Radii.Thumb`, `ScrollTrackBrush`); the editor's bar is the class `stripe` | `ScrollBarTests` |
| Tool window header | `ToolHeader`: title, parts, own buttons, ⋮ Options, Hide; its mark shows while the host (`toolWindow`) has the keys | `ToolWindowOptionsTests`, `ToolWindowRulesTests` |
| Tab bar | `TabHeader.Template` for an `ITab` | `LookTests` |
| A server's page | `ServerPage` in an editor tab: `PanelView` with a `ToolbarRow` of `PathCrumbs` and the `ToolButtons` New File, New Folder, Upload Files and Refresh, `Banner` (also where files failed to copy, with Show All and Dismiss), a `rows` list of `ListRow.Content`, `EmptyState` for a refused folder or a dropped session. Its right-click menu is `ListMenus.Item`s in the Explorer's order (Open; New File…, New Folder…, Upload Files…, Upload Folder…, Download…; Cut, Paste; Copy Path, Copy as user@host:/path; Rename…, Delete); a greyed one says why in its tip. A drop (the Explorer's rows or the system's files) over a folder row marks it with `dropTarget` (the rows' hover wash and `ChosenMark`, no brush of its own) and goes into it; over a file row or empty room no row is marked and it goes into the folder shown (`DropTake`: a target says whether the row takes the drop) | `ServerFilesTests`, `ServerChangesTests`, `ServerTransferTests`, `DesignRulesTests` |
| Running a script on a server | the page's header has **Terminal** (`ToolButtons`, `IconKeys.Terminal`) beside New File and New Folder; a script row's menu has `ListMenus.Item`s Run (or Make Executable and Run) and Set Arguments… after Open, and Make Executable or Remove Executable after Copy as user@host:/path. The question before every run is `Dialogs.ConfirmAsync` (title Run on the Server?, the file, the server and the line typed, the box `Dialogs.NeverAgain`); its button says Make Executable and Run where the run bit is added first. Its arguments are those of every script (the next row). Nothing of these is drawn by hand | `ServerScriptsTests`, `ServerModesTests`, `MenuRulesTests`, `DesignRulesTests` (pictures `server-run-nudge`, `server-run-arguments`, `server-page-terminal`, `server-script-menu`, each `-light` and `-dark`) |
| A script's arguments, local or on a server | one `ActionButtons` icon (`IconKeys.Arguments`, the action Set Arguments…, given with `whileItCan`) at the right of the window's path bar, shown while a script is in front; one line asked by `Dialogs.AskAsync` (all selected, the shell's refusal under its box); while any are set the editor's `Banner` says "Runs with arguments: …" with Clear. All of it goes with the Script arguments switch, the server page's menu item too. Nothing of these is drawn by hand | `ScriptArgumentsTests`, `ScriptRulesTests`, `ServerScriptsTests` (pictures `script-arguments`, `server-run-arguments`, each `-light` and `-dark`, and `script-arguments-refused-dark`) |
| Saving a server's file with sudo | the refusal is the editor's `Banner`, whose first `Choices` button is Save with sudo… (before Save Again and Reload from Server); the password is `Dialogs.AskSecretAsync` (title Save with sudo, naming the server and the user) and the notice for a sudoers file `Dialogs.ConfirmAsync` (action Check and Save); once saved, the tab's state is `Tags.Word` ("Saved with sudo", its tip saying later saves use sudo) in the window's path bar, in its `PathState` slot at the right of the crumbs. The palette has Save with Sudo (`PaletteOnly`). Nothing of these is drawn by hand | `ServerSudoTests`, `WordChipTests`, `DesignRulesTests` (pictures `server-sudo-offer`, `server-sudo-password`, `server-sudo-saved`, `server-sudo-sudoers`, each `-light` and `-dark`) |
| A transfer's question and its progress | a clash is `Dialogs.ChooseAsync` with Replace and Skip (Cancel is its own) and `Dialogs.ForTheRest()` unticked; progress is one `StatusBar.Add` item (`serverJob`) with `WorkingRing` and the files and bytes done, shown only while a transfer runs, a click stopping it | `ServerTransferTests` (pictures `server-clash-light`, `server-clash-dark`, `server-transfer-status`) |
| Git at work, stopped or ended | the Source Control panel's report bar says what runs ("Pushing…", then "Stopping…") with a **Stop** of `Buttons`; a `StatusBar.Add` item with `WorkingRing` shows the same words while it runs, a click stopping it, as a transfer's does; one `AppAction` (Git: Stop) behind them all, greyed with its reason where nothing can be stopped. A look that passed its limit keeps what was shown, with **Try Again** in the report bar, or in the panel's `EmptyState` where nothing was read yet; a diff, the History window and the branch list say it in their own place | `GitStopTests` (pictures `git-fetching`, `git-stopping`, `git-stopped`, `git-late-kept`, `git-late-empty-status`, each also `-narrow`) |
| Where there is too little room | a named stripe shows its icons (`StripeFace`, chosen by the `Stripe`); a `Banner`'s buttons go under its words (`BesideOrUnder`); the columns before a row's name go whole, the same in every row (`RowColumns`, given to `ListRow.Content`) | `SmallWindowTests`, `ServerFilesTests` |
| Breadcrumbs | `PathCrumbs`, filled by `PathBar/PathBarController` | `LookTests` |
| Editor area | `CodeEditors.Create`, `Banner`, `HoverHost`, `DiagnosticMarks`, `EditorLayer` | `EditorKeyTests` |
| Find in a file | `FindBar`: a `popup`, `SearchBox`, `OptionToggles`, `Buttons` | `LookTests`, `DesignRulesTests` |
| Palette, Find in Files, Usages: every popup | `PopupBox` (the `popup` frame, its keys: Tab cycles, Enter chooses, Escape gives up) with its `PopupTitle` (name, what it found, a link such as Open in Find Window), `SearchBox.InPopup`, a list with `rows`, `ListKeys`, a found line's row from `FoundText.Row`; a popup that asks for one line of text (Go to Line) is an `AskPopup`: one `SearchBox.InPopup` and a hint under it | `DesignRulesTests.PopupsTakeTheSharedFrame` |
| Completion, hover cards, the find bars | the `popup` class on `CompletionList`, `InfoCard`, `FindBar`, `TerminalFindBar` (cards over the code, no popups; named in the rule) | `DesignRulesTests` |
| Menus | `ListMenus`, `MenuChoice` | `DesignRulesTests` |
| Dialogs | `DialogWindow`, `Dialogs.WithFooter`, `FormRows`, `Buttons.Default` | `DesignRulesTests`, `LookTests` |
| Settings | `SettingsWindow`: a `DialogWindow` (`Widest` by `DialogTall`) holding `OptionPages` over `Declared.All`, each row an `OptionRow` made by `FormRows.Setting` from a declaration's editor (`SettingEditors`), the version as the footer's `start` line (`Dialogs.WithFooter`); never a row built by hand | `SettingsRulesTests`, `SettingsWindowTests`, `LookTests` |
| Status bar | `StatusBar.Add`; an item shows words or marks (`StatusItem.Show(StatusMark(icon, brush, count))`: the changes' pencil and count, the problems' tick or severity icons, `PassedBrush`), its `Tip` set again as the fact changes, the words in the tip | `DesignRulesTests` |
| Any button | `Buttons` (words; `Buttons.Split` and `PrimarySplit` for a main action with a drop-down of others, as Commit), `ToolButtons` and `ActionButtons` (an icon) | `DesignRulesTests`, `SplitButtonTests` |
| Words, badges, tips, icons | the text classes, `Tags`, `Tips`, `Icons.axaml` with `IconKeys` | `DesignRulesTests`, `KeyRulesTests` |
| Nothing to show in a view | `EmptyState`: `Say` for words, with a link under them if there is something to do; `Offer` for words with a button of `Buttons` in the link's place (No folder is open, Open Folder); `Working` while something is being done | `DesignRulesTests` |
| A key or a two-key chord written out | `KeyWords.Chord("Ctrl+K Ctrl+Q")` reads one gesture or two; every key is named once in `Shortcuts` | `KeyWordsTests`, `EditorKeyTests` |
| Sizes and colours | the tokens in `Design/`, a theme's brushes by name | `DesignRulesTests`, `ThemeTests` |

## Not covered by a shared part

These draw their own, and are left to: a Markdown document's preview (`MarkdownView`), the welcome page's tiles (its own
styles in `App.axaml`), and a card of a hover (`InfoCard`, itself shared).

## What a rule test cannot see

The tests read the source for the ways a thing was built in place before. They do not see a part that is merely laid out
badly, or a new kind of thing nobody has a rule for. So a new feature still takes its picture (`Rig.Shot`) and is looked at
beside the reference, in light and in dark, and a fault that could come again elsewhere becomes a rule.

A subclass of a styled control must give `StyleKeyOverride` (`typeof(Border)`), or its class styles do nothing: this has
caught a side panel's heading and the find bar.
