# Search and Destroy tests

In-game tests using [DevTools](https://github.com/MemeGoddess/DevTools) (git submodule in `DevTools/`).
This folder is a small mod of its own (`MemeGoddess.SearchAndDestroy.Tests`) that holds the test DLL and DevTools.dll.
RimWorld only loads top-level folders in `Mods/`, so nothing here loads with Search and Destroy itself.

## Build

```
git submodule update --init
dotnet build Source/SearchAndDestroy/SearchAndDestroy.csproj -c Release
dotnet build Tests/SearchAndDestroy.Tests.csproj
```

The tests reference `1.7/Assemblies/SearchAndDestroy.dll`, so build the mod first. The test build writes
`Tests/1.7/Assemblies/SearchAndDestroy.Tests.dll` and `DevTools.dll` (both gitignored).

## Run

1. Link (or copy) the `Tests` folder into the RimWorld `Mods` folder, e.g. as `Mods/SearchAndDestroy.Tests`,
   next to Search and Destroy itself.
2. Enable Harmony, Search and Destroy and "Search and Destroy - Tests".
3. Start the game with `--pid MemeGoddess.SearchAndDestroy.Tests --test --exit`, or open the DevTools test window in game.

Results are written to `Test.log` in RimWorld's data folder (Windows:
`%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Test.log`).

## What is covered

- `SetupTests`: Harmony postfixes are applied; the S&D node is in the Humanlike (before `ThinkNode_ConditionalColonist`),
  Animal, Mechanoid (Biotech) and Ghoul (Anomaly) think trees with both job givers.
- `GizmoTests`: the toggle shows only for drafted pawns capable of violence, ranged vs melee variant, toggling and
  undrafting.
- `AiTests`: job selection of the S&D node and its job givers (called directly, no ticks): fight job for ranged and
  melee pawns, hostility response override and restore, non-attacking hostile animals ignored, go-to fallback picks the
  nearest reachable non-downed hostile, `JobGiver_Orders` expiry, queued orders, saved flag.
- `CombatTests`: with the game running, a drafted S&D pawn engages a hostile on its own; without S&D it holds position.
- `KnownIssueTests` (`[Disabled]`): reproductions of bugs found in review (go-to fallback onto the enemy's cell, data
  store growth, queued orders lost). They fail on the current code; remove `[Disabled]` while fixing them.
