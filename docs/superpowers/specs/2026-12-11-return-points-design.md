# Return points (R1): design (2026-12-11)

First sub-project of the booster return chain (`docs/superpowers/roadmap-booster-return-video-scripting.md`, section R1).
Decisions of the user, 2026-12-11: **one shared list of named places, each rocket remembers which one it aims at**;
the screen lives in the **Return tab**, which exists today as a disabled mockup (`AppUI/Tabs/ReturnTab.cs`, mockup
`docs/design/ui/return.png`). Nothing flies in this step: it only stores and shows where a booster should land.

## Scope

In:
1. A **list of places** (name, body, latitude, longitude), saved in a file of the mod, shared by every rocket.
2. **Built-in places**: the KSC launch pad (`KscLocation`, read from the game) and the stock Kerbin landing barge
   (fixed position, see below). They cannot be renamed or deleted.
3. **Five ways to get a place**: the current position of the vessel; typed latitude and longitude; a click on the map
   (the Land tab's picker, `ReduxPlacement`); a click in the flight view (new); an entry already in the list.
4. **One choice per rocket**: the place a vessel aims at, keyed by the vessel's GUID, saved in the same file.
5. **The Return tab's "Return point" box and its buttons become live**; the rest of the tab (booster stage, recovery
   computer, profile, budget, switches, phases, Return and Abort buttons) stays the disabled mockup and the tab keeps its
   "Planned" badge.
6. **Guards**: the place's body must be the vessel's body to be chosen; a place under the sea is allowed with a warning.

Out (later sub-projects): the Return pilot and everything it flies (R2); detection of what is under the vessel at
touchdown (R2); which stage is "the booster" and the recovery computer part (R1b, R3); the booster inheriting the
choice at the separation (R4); a waypoint drawn in the game; barges the player places (not known to be vessels, never
placed yet); the Land tab using the same list.

## Global rules

- **The altitude is never stored.** A place is a body, a latitude and a longitude. The touchdown relies on the surface
  really under the vessel (user's rule, 2026-12-11, roadmap R2), so nothing here carries a height. The terrain height
  is read only to warn about the sea.
- Pure logic (the list, the file format, rules, distance and bearing, texts) has no Unity or game types and is tested in
  EditMode. The glue (reading the vessel, the pad, the terrain; the pickers; the file) is thin.
- A new Return tab control follows the mockup and the existing `App*` components; it adds no tooltip. New controls
  beyond the mockup (list, "Here", "Pick in view") use the same style, as the VAB window did.
- Every game read is in a `try`; a failure logs one `[Return] place:` line and leaves the controls usable.
- The file is written by a temporary file then a rename; a damaged file is moved aside (`places.bad-<time>.json`) and
  the list starts again from the built-ins. Nothing is lost silently: the line says where the old file went.

## Data (`Code/Return/`, namespace `SkySpaceAgency.Return`)

`ReturnPlace`: `Id` (a GUID string, or `builtin:ksc-pad-1`, `builtin:kerbin-barge`), `Name`, `Kind`
(`Pad`, `Barge`, `Captured`, `Typed`, `Picked`), `Body` (name as the game gives it), `Latitude`, `Longitude` (degrees),
`BuiltIn` (never saved).

`PlaceStore` (pure): the saved places, the built-ins supplied by the glue, and the choices
(`vesselGuid -> placeId`). Operations: `Add`, `Rename`, `Remove` (a removed place clears the choices that named it),
`Choose(vesselGuid, placeId)`, `ChoiceFor(vesselGuid)`, `PlacesFor(body)`. Names are unique, case-insensitive, 1 to 40
characters after trimming. The built-ins are not in the file: they are added at load, with the pad only when the game
answers.

File `<mod>/places/places.json`: `{ "version": 1, "places": [...], "choices": { "<vessel guid>": "<place id>" } }`.
Unknown versions are refused (moved aside) rather than half read.

`PlaceGeometry` (pure): great-circle distance on a sphere of the body's radius, initial bearing, and the texts of the
mockup: `0.10° S · 74.56° W · 2.3 km from the pad`, and `<distance> km, bearing <n>°` from the vessel. Longitudes are
normalised to -180..180.

`PlaceRules` (pure): `Validate(name, body, lat, lon, vesselBody, terrainHeight)` returns a verdict list:
`BadName`, `DuplicateName`, `BadLatitude` (outside -90..90 or not a number), `BadLongitude`, `WrongBody` (blocks
choosing, not saving), `UnderSea` (a warning: terrain height below 0, never a refusal).

The stock barge: **Kerbin, latitude -0.8, longitude -64.0**, from `KerbinLandingBargeSpawner`
(`docs/superpowers/notes/2026-11-20-roadmap-phase0-scan.md`), about 110 km east of the pad by computation, **not
verified in game**. It is flagged in the list as "stock, position from game data".

## The five ways

| Way | Source | Notes |
|---|---|---|
| Here | the active vessel's body, latitude and longitude | before launch it is the pad; no height kept |
| Typed | two number fields, with the body of the vessel | live validation with `PlaceRules` |
| Map | `ReduxPlacement.Begin` (the Land tab uses it) | the body comes with the click |
| Flight view | **new**: a ray from the camera through the cursor | see below |
| List | the dropdown of `PlacesFor(body)` | built-ins first |

**Flight-view picker (new, unverified).** On "Pick in view" the tab asks the player to click the ground, then casts a ray
from the main camera through the cursor against the terrain and scenery colliders, converts the hit point to
latitude and longitude with the body's `GetLatLonAltFromRadius`, and stores only those two numbers. Escape or a second
press cancels. It is its own class behind the same small interface as the map picker, so the tab does not care which one
answered. What is unknown until the game runs: the right colliders and layer mask, the camera to use, and whether the
hit point is in the body's frame. The first in-game test reads the lines `[Return] place: view pick …` (hit
collider name, layer, point, resulting latitude and longitude) to settle it. Without a hit (sky, ocean far away) it says
so and stores nothing.

## The Return tab

Mockup layout kept (`return.png`): the "Return point" box shows the chosen place (name, then
`lat · lon · distance`), and under it the buttons. Beyond the mockup, in the same card:
a **dropdown** (`AppDropdown`) of the places of the vessel's body, the buttons **Pick on map**, **Pick in view**,
**Here**, **Coordinates** (reveals two fields and an Add button), and a small row to **Rename** and **Delete** the
selected place (greyed for built-ins). A note line reports the guards (wrong body, under the sea, no vessel).
The distance and bearing refresh with the active vessel, at the refresh rate other tabs use, and only while the tab is
shown (`MarkShownInNewUi`).

The tab's badge stays "Planned": the pilot is not there. The planned message says so, and says that the point is already
live ("The return point is saved; nothing flies yet").

## Logging

`[Return] place: …` lines: load (count, file, built-ins added or omitted), add (id, kind, name, body, lat, lon),
choose, remove, rename, picker result or cancel, the flight-view diagnostics above, any write or read failure.

## Tests

EditMode, `Assets/Tests/Return` (own asmdef, Newtonsoft reference like `Assets/Tests/Vab`):
- store: add, duplicate names, rename, remove clears choices, built-ins never saved, `PlacesFor`;
- file: round trip, unknown version, damaged file, a choice that names a missing place;
- geometry: known distances and bearings, antimeridian, poles, text formats;
- rules: every verdict, the sea warning does not block, the wrong body blocks choosing but not saving;
- tab model: the visible state for no vessel, no place, wrong body, a valid choice;
- the harness renders the tab (`AppUiHarness`) for a screenshot against `return.png`.

In-game list: a new **section 32** of `docs/testing/2026-10-24-transfers-in-game-checklist.md` (add by Here, by typing,
by map, by flight view; the barge position against the real barge; the choice kept after a reload; the sea warning;
the file written in `<mod>/places/`).

## Risks and unknowns

- The flight-view picker's colliders, camera and frame (above): the one real unknown.
- The stock barge's coordinates come from data, not from the game's scene.
- `KscLocation` answers only while the home world's local space is loaded: the pad entry is then omitted until it does
  (a note says "KSC pad not available here"), never faked.
- A vessel GUID changes when a vessel is split or docked: a choice made on the rocket is not inherited by the booster
  yet. That is R4's job; this step only keeps the key shape ready.
