# Feature switches

The rule (the owner, 2026-12-22): **every new feature can be turned off by one switch in Settings, and an animation is a
feature.** Off means not in use: nothing of it shows, moves, listens or runs. Turning it off or on holds at once, with no
restart. Every feature, and which have a switch: `feature-list.md`.

## The parts

| Part | Where | What it does |
|---|---|---|
| `Feature` | `Nibbles.Core/Features` | A name, the feature it is a part of, `IsOn`, and `Changed` for what is on screen or running already. A part goes off with its whole and comes back as it was |
| `AppFeatures` | `Nibbles.Core/Features` | Every feature, declared once. Core, Ui, the editor and the App all ask it |
| The switch | `Declared.cs` | A `ToggleSetting` whose member has the feature's name, with a row in Settings |
| `FeatureSwitches` | `Nibbles.App/Preferences` | Turns the features as the settings say, as a window is made and at each change. Nothing else turns one |
| `Slide` | `Nibbles.Ui/Motion` | The one way anything moves. It is given its feature, and lands at once while that is off |
| `AppAction.Feature` | `Shell` | With it off the command is in no menu or palette, its button (`ActionButtons`) is gone, it hears no keys, `Can()` is false and it does nothing |
| `ToolWindow.Feature` | `Docking` | With it off the window has no stripe button and cannot be shown; one that shows is put away |

## Adding a feature

1. Declare it in `AppFeatures` and add it to `All`. A feature with a folder of its own in the App has the folder's name. One
   that is a part of another names it as its parent.
2. Add the member to `Settings`, on by default, and its `ToggleSetting` to `Declared`, with its words in `SettingsWords`. A
   part also says `When = FeatureSwitches.PartOf(...)`, which greys its row while the whole is off.
3. Name the feature on each of its commands (`AppAction.Feature`) and its tool window (`ToolWindow.Feature`).
4. Where it does something else (a status item, a mark in the gutter, a timer, a watcher), its controller asks
   `AppFeatures.X.IsOn` where the work begins, once, and not at every step after. What must stop at the moment it is turned
   off hears `AppFeatures.X.Changed`. A feature lives as long as the app, so what listens lets go as it leaves the window
   (`WorkingRing` does), or it is never freed. A list of commands made by hand takes those that `Can()`.
5. Test it off as well as on: the window is as it would be had the feature never been built.

No `case` is added anywhere for the switch itself.

## Adding an animation

1. Declare it in `AppFeatures` with `Animations` as its parent, and give it its setting on the Animations page.
2. Make a `Slide` with that feature, and give it two callbacks: `moved` takes the number at each frame, `landed` puts the end
   state in place. **The end state is written only in `landed`**, which also runs with the animation off, so the two can never
   come out different.
3. State that others read (whether a panel is shown, which code is folded) changes at once. Only what is drawn takes its time.
   What measures or scrolls must not take a size half way for the end: a tree is scrolled to a row by `TreeFold.BringIntoView`.
4. Its time is `Timing.Slide`. A part that must draw its own (the editor's folds) takes it from `Slide.TimeOf(feature)`, which
   is no time while the feature is off.
5. Test it with a `HeldClock`, never with a guessed wait.

## What the tests hold (`FeatureRulesTests`)

- A feature is in `All` and has one switch, with a row, that turns it.
- A part's row is greyed while its whole is off.
- Nothing in `src` animates but `Slide` and `WorkingRing`, and both ask a feature.
- Code asks the feature, never the setting, and only `FeatureSwitches` turns one.
- A new folder in `Nibbles.App` has a feature of its name. The folders from before the rule are listed in the test; a name
  only ever leaves that list, as its feature is given a switch.

## What no test sees

- Whether a feature's controller stops everything it does. That is what step 5 is for.
- What Avalonia's own Fluent theme moves by itself (a button's press). Animations does not reach that.
- That a command which folds the whole file (Fold All, Fold to Level), or several blocks side by side, does not slide: they
  go at once, as with the animation off.
- A caret's blink, in the editor or a terminal. Animations does not reach that either.
