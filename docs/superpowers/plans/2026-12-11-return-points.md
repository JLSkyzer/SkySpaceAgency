# Return points (R1): plan (2026-12-11)

Spec: `docs/superpowers/specs/2026-12-11-return-points-design.md`. Read it first. Roadmap section R1:
`docs/superpowers/roadmap-booster-return-video-scripting.md`. Suivi: `tasks/skyspaceagency/todo.md`.

Rules for every task: pure code has no Unity or game types and is tested in EditMode; every game read is in a `try`;
no tooltip; commit small, in the submodule, push to `origin`, then commit the pointer in the parent. Unity creates the
`.meta` files on the first import: commit them with their file. Heavy runs (Unity batch tests, the pipeline) are done once
at the end of the batch (tasks 1 to 7 use the 5-second Roslyn check described in the project's CLAUDE.md, the
`SkySpaceAgency.rsp` file and the current list of `.cs`), and never while another session runs the game or Unity.

Folders: code `Assets/SkySpaceAgency/Code/Return/` (namespace `SkySpaceAgency.Return`), tests `Assets/Tests/Return/`
(asmdef `SkySpaceAgency.Tests.Return`, copy of `Assets/Tests/Vab/SkySpaceAgency.Tests.Vab.asmdef`, which already
references Newtonsoft.Json).

## Task 1. Geometry and rules (pure)

Files: `PlaceGeometry.cs`, `PlaceRules.cs`, `PlaceText.cs`; tests `PlaceGeometryTests.cs`, `PlaceRulesTests.cs`.
- `PlaceGeometry.DistanceMeters(lat1, lon1, lat2, lon2, radius)` (haversine), `BearingDegrees(...)` (0..360),
  `NormalizeLongitude`.
- `PlaceText.Coordinates(lat, lon)` -> `0.10° S · 74.56° W`; `PlaceText.Distance(m)` -> `2.3 km` / `840 m`;
  `PlaceText.Summary(place, distance)` -> the mockup's second line. Invariant culture everywhere.
- `PlaceRules.Validate(...)` as in the spec; verdict flags, none of them throw.
Tests: known pairs (KSC to the stock barge about 110 km, same point 0, antipodes half the circumference, across the
antimeridian, at a pole), bearings (due east 90, due north 0), text rounding, every verdict.

## Task 2. The store and the file (pure)

Files: `ReturnPlace.cs`, `PlaceStore.cs`, `PlaceFile.cs`; tests `PlaceStoreTests.cs`, `PlaceFileTests.cs`.
- `ReturnPlace` and `PlaceKind` as in the spec.
- `PlaceStore`: `Add`, `Rename`, `Remove`, `Choose`, `ChoiceFor`, `PlacesFor(body)`, `SetBuiltIns(list)`; unique names
  (case-insensitive, trimmed, 1 to 40 characters); `Remove` clears the choices that named the place; built-ins refuse
  rename and remove.
- `PlaceFile`: `ToJson(store)` / `FromJson(text, out error)` (version 1, built-ins never written, unknown version and
  broken JSON return an error and no store), `ChoicesFor missing place` are dropped with a note.
Tests: the list in the spec's Tests section (store and file items).

## Task 3. Game glue: reads (thin)

File: `PlaceReads.cs`.
- `PlaceReads.Vessel(out body, out lat, out lon, out guid)`: the active vessel's body, latitude, longitude (degrees) and
  GUID, from `VesselComponent` as the Land and Lift code do (read how `KSPVessel` reads them, do not invent members).
- `PlaceReads.BodyRadius(bodyName)`, `PlaceReads.TerrainHeight(body, lat, lon)` (the body's surface provider, as
  `LandingPilot` reads it; used only for the sea warning).
- `PlaceReads.BuiltIns()`: the stock barge (always) and the pad through `KscLocation.TryGet` (only when it answers).
- Each read returns false with a reason on any exception; one `[Return] place:` line per distinct failure.

## Task 4. The file in the game folder (thin)

File: `PlaceFiles.cs`. Folder `Path.Combine(AssemblyFolder, "places")` (add `PlacesFolder` next to `PlansFolder` in
`SkySpaceAgencyPlugin.cs`). Load at first use; save after every change by temporary file then rename; a refused file is
moved to `places.bad-<yyyyMMdd-HHmmss>.json` and logged. One static `ReturnPlaces` holder owns the `PlaceStore`.

## Task 5. The flight-view picker (new, unverified)

Files: `IPlacePicker.cs`, `MapPlacePicker.cs` (wraps `ReduxPlacement.Begin/Cancel/Tick`), `ViewPlacePicker.cs`.
- `IPlacePicker`: `Begin(onPicked(body, lat, lon), onFailed(reason))`, `Cancel()`, `Tick()`, `Waiting`.
- `ViewPlacePicker`: on click, a ray from the main camera through the cursor, `Physics.Raycast` against the colliders that
  are not the active vessel's, hit point to latitude and longitude with the body's `GetLatLonAltFromRadius`; Escape
  cancels; no hit says so. It logs the diagnostics of the spec (collider name, layer, point, result). Layer mask and
  camera are the only unknowns: start with every layer except the vessel's own, and let the first in-game run say.
- Ticks come from the plugin's `Update` the same way `ReduxPlacement.Tick` does for Land.

## Task 6. The tab

Files: edit `AppUI/Tabs/ReturnTab.cs`; new `AppUI/Tabs/ReturnPlacesBlock.cs` (the live "Return point" box),
`AppUI/Tabs/ReturnPlacesModel.cs` (pure: what the box shows for no vessel, no place, wrong body, valid choice, under the
sea). Style in `Assets/UI/SkySpaceAgency_UI/App/Tabs/` (the Return `.uss`) only for the new rows, same variables.
- Replace the disabled "Return point" box, "Pick on map" and "Coordinates" by the live block; keep every other control
  disabled (`Disable(...)` as today). Keep `Badge = "Planned"` and update `PlannedMessage` (the point is saved, nothing
  flies).
- Block: dropdown of `PlacesFor(vessel body)`, the gold box, buttons Pick on map, Pick in view, Here, Coordinates (two
  fields + Add), Rename and Delete (greyed for built-ins), a note line for the guards.
- Refresh only while shown; the cancel-on-close hook (`AppTab.OnWindowClosed`) cancels a pending pick.
- `AppSettingsCoverageTests` must still pass: places are not settings keys (own file).
Tests: `ReturnPlacesModelTests` (the visible state). Harness render of the tab for a screenshot compared with `return.png`
(`AppUiHarness.RenderAll`, captures in `docs/design/ui/migration/`).

## Task 7. Wiring and docs

- The plugin loads the places on campaign load and ticks the picker (`SkySpaceAgencyPlugin`, next to the other
  per-frame ticks; nothing runs when the mod is disabled in the campaign).
- `CHANGELOG.md` (submodule): the Return tab's return point is live; nothing flies.
- In-game list: section 32 in `docs/testing/2026-10-24-transfers-in-game-checklist.md` (spec's Tests section).
- Parent `CLAUDE.md`: a short "Return points (R1)" bullet under SkySpaceAgency; `tasks/skyspaceagency/todo.md` ticks R1.

## Task 8. Verification (once, at the end)

- Roslyn check clean, then one Unity EditMode run (`Unity.exe` 6000.6.8f1, `-batchmode -nographics -projectPath
  D:/KSPReduxModding/SkySpaceAgency -runTests -testPlatform EditMode`): all previous tests (1588) plus the new ones pass.
- The pipeline `Deploy to Zip File` builds the zip (exit code 1 is normal: judge by the ThunderKit log and the zip).
- Install into `G:\SteamLibrary\steamapps\common\Kerbal Space Program 2\mods\SkySpaceAgency` (no game launch is made
  here, so the Minecraft launch lock does not apply), keeping the previous install in a backup folder outside the repo.
  Keep the installed `places/` folder if one exists (the player's places), like `plans/`.
- Not testable here, listed for the user: section 32 (the flight-view picker above all).

## Order and checkpoints

1 -> 2 -> (3, 4 in parallel) -> 5 -> 6 -> 7 -> 8. Tasks 1 and 2 are pure and block nothing else; 5 is the risky one and
is kept last before the tab so that, if the ray does not work, the tab ships with four of the five ways and the picker is
fixed after the first in-game run.
