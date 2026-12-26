# Passenger's editor and text engine

From [Passenger](https://github.com/Zaneris/passenger) at `c89e40903` (0.5.1; MIT, `LICENSE` here), copied so that Nibbles'
editor can stand on it (`docs/passenger-decisions.md`).

| Folder | From | Taken |
|---|---|---|
| `Passenger.Editor` | `src/Passenger.Editor` | all of it |
| `Passenger.Text` | `src/Passenger.Text` | all of it |
| `Passenger.Core` | `src/Passenger.Core` | only the files the two above reach |
| `Passenger.Analyzers` | `src/Passenger.Analyzers` | only what makes classes of words from `.resx` files |

Not taken: the translations (`xlf/`), so the editor speaks English. Passenger itself is on .NET 11; this copy builds on
.NET 10 unchanged.

Ours, not Passenger's: the project files, `Passenger.Analyzers`' `Rules.cs` and release files, `Passenger.Editor/Keys.cs` (the theme's key names, which Passenger generates
from its theme) and `Passenger.Core/IdentifierAttributes.cs` (the attributes its source generator writes).

To take a newer one: replace the `.cs`, `.resx` and font files of Editor and Text and the Core files here with the new
ones, build, and add the Core files and `Keys.cs` names the build says are missing.

A change to a copied file is listed here, so that taking a newer Passenger does not lose it:

- **The rows under a fold slide** (2026-12-22). Where a row stands is private to `CodeEditor`, so it could not be added
  beside it. It does nothing unless the app gives `FoldSlideTime` a time, which `CodeEditors.Create` does.
  - `CodeEditor.Folding.cs`: `FoldSlideTime`, `FoldSliding`, `FoldSlide`, `StartFoldSlide`, `FindSingleChangedRange`, `Around` and
    `StepFoldSlide`; `SetFolded` calls `StartFoldSlide` before `Redraw`.
  - `CodeEditor.Rows.cs`: `PrepareFrame` calls `StepFoldSlide`, prepares the rows still sliding in and asks for the next
    frame while a slide runs; `Place` puts a sliding row on its way.
- **The rows end where the sideways bar begins** (2026-12-26). Passenger draws the bar over the last row on screen. The rows'
  layers are private to `CodeEditor`, so they could not be cut from beside it.
  - `CodeEditor.Rows.cs`: `textArea`, `BarHeight` and `PlaceTextArea`; `AddLayers` puts the rows and the overlay in `textArea`.
  - `CodeEditor.cs`: `UpdateScrollBars` calls `PlaceTextArea`; `ThirdDown` and `WithinRows` leave the bar its height.
