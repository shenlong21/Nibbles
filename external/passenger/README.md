# Passenger's editor and text engine

From [Passenger](https://github.com/Zaneris/passenger) at `91ab762a2` (MIT, `LICENSE` here), copied so that Nibbles'
editor can stand on it (`docs/passenger-decisions.md`).

| Folder | From | Taken |
|---|---|---|
| `Passenger.Editor` | `src/Passenger.Editor` | all of it |
| `Passenger.Text` | `src/Passenger.Text` | all of it |
| `Passenger.Core` | `src/Passenger.Core` | only the 24 files the two above reach |

Ours, not Passenger's: the project files, `Passenger.Editor/Keys.cs` (the theme's key names, which Passenger generates
from its theme) and `Passenger.Core/IdentifierAttributes.cs` (the attributes its source generator writes).

A change to a copied file is listed here, so that taking a newer Passenger does not lose it. So far: none.
