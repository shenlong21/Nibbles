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
| Scrollbars | `ScrollBars.axaml` (`Sizes.ScrollBar`, `EditorScrollBar`, `ScrollThumb*`, `Radii.Thumb`, `ScrollTrackBrush`); the editor's bar is the class `stripe` | `ScrollBarTests` |
| Tool window header | `ToolHeader`: title, parts, own buttons, ⋮ Options, Hide; its mark shows while the host (`toolWindow`) has the keys | `ToolWindowOptionsTests`, `ToolWindowRulesTests` |
| Tab bar | `TabHeader.Template` for an `ITab` | `LookTests` |
| A server's page | `ServerPage` in an editor tab: `PanelView` with a `ToolbarRow` of `PathCrumbs` and a refresh `ToolButtons`, `Banner`, a `rows` list of `ListRow.Content`, `EmptyState` for a refused folder or a dropped session | `ServerFilesTests`, `DesignRulesTests` |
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
