# Return pilot (R2): design and slices (2026-12-11)

Roadmap section R2 (`docs/superpowers/roadmap-booster-return-video-scripting.md`), after R1 (return points, built the same
day). Survey of what exists: the K2-D2 boost-back port already compiled in the mod (`Pilots/Landing/BoostBack/*`,
`LandingPilotBoostBack.cs`, `Controlers/AtmoLandingBurn.cs`, `AtmoBurnPlanner.cs`, `AtmoEntryGuidance`,
`EntryLiftSteering`), disabled only by `ModIdentity.IsK2D2` (a const false), never flown in this mod. What is missing is
listed below as the slices. **Nothing flies in R2.1**: it builds the pure decision logic and tests it in EditMode.

## What Return is (recap of the decisions)

A separate **Return pilot** (registered "Return", tab Return), not a mode of Land. It starts at the separation, with the
place chosen in R1 (`ReturnPlaces.Store.ChoiceFor(vesselGuid)`), and runs: clearance, flip (rotation only), optional
boostback, coast, optional entry burn, aerodynamic descent steered to the point, landing burn, touchdown
(`FinalDescent`). Heat follows the game's difficulty through the **same `GameHeatPolicy` as Land**. The touchdown relies on the
surface really under the vessel (never a stored altitude). One component, the atmospheric powered descent to a point, is
shared with the Land tab's Propulsive precision on bodies with an atmosphere (roadmap R2: done only when both work).

## Slices

- **R2.1 Pure decision logic** (this step; EditMode only, no game):
  1. `ClearanceCheck` (`Code/Return/Pilot/Clearance*.cs`): distance from the upper stage, upper stage outside the plume
     cone, closest approach predicted over a horizon against a keep-out radius. Verdict per check, all must pass before
     any engine lights.
  2. `ReturnCase` + `ReturnBudget` (`ReturnCase*.cs`, `ReturnBudget*.cs`): from the predicted no-burn impact and the
     place, choose boostback / no boostback / short forward burn; budget = boostback + entry burn + landing burn +
     margin; refusal reasons with numbers (Δv, TWR, no control, heat).
  3. `SurfaceProbe` and `EngineRules` (`SurfaceProbe*.cs`, `EngineRules*.cs`): the rule that turns several downward
     height readings into the surface to flare to (deck-sized targets, own hits ignored, fallbacks); the pure rules for
     cutting and relighting engines (`allowRestart`, ignitions left, minimum thrust, ullage settle time).
  4. `ReturnPhases` (`ReturnPhases*.cs`): the state machine of the pilot (phases of the mockup, transitions, abort and
     divert, timeouts) and the predicted-against-actual log record.
- **R2.2 Game glue for those rules**: clearance inputs from the two vessels; engine service (real shutdown, relight,
  counts) as a helper any pilot can use; the surface probe's rays (`Physics.Raycast`, ignoring our own parts) plus
  Redux's `AltitudeFromScenery` / `AltitudeFromSurface` readings, logged side by side before anything depends on them.
- **R2.3 ReturnPilot to the end of the coast**: starts at the separation (or "Return now" on a booster the player took),
  clearance, flip, boostback through the existing `BoostBackBurn.SolveByDirection` (negative size = target ahead), coast.
  Needs the start rules of `BoostBackStart` rewritten for a booster that is still above the atmosphere.
- **R2.4 Entry burn, aerodynamic descent, landing burn**: entry burn sized by `DescentPlanner` with `GameHeatPolicy`;
  descent by `AtmoEntryGuidance` (body lift only: there is no grid-fin code in the mod and none is promised here);
  landing by `AtmoLandingBurn` on the probed surface; the shared descent component extracted so Land uses it too.
- **R2.5 The tab live**: profile, budget, clearance checks, phase line, Return and Abort, the switches of the mockup.

Each slice ends with a full EditMode run; in-game tests come at the end of the whole Return chain (the user's rule),
except what the log of an earlier slice can already settle.

## R2.1 rules

- Pure code: no Unity or game types. A small `Vec3` struct (`Code/Return/Pilot/Vec3.cs`, namespace
  `SkySpaceAgency.Return.Pilot`) carries vectors. Invariant culture for every number text.
- No function throws on bad input: it returns a verdict (NaN and infinity are bad input).
- Tests in `Assets/Tests/Return/Pilot/` (own folder, same asmdef as the other Return tests).
- Units: metres, seconds, m/s, degrees at the boundary, radians inside.
- Thresholds are parameters with the roadmap's defaults (60 m, 40 m, plume cone half-angle, 0.1 margin...), never buried.

## Known unknowns (settled later, in game)

Body lift in real conditions; Redux's impact prediction with air (needs its settings; restart above 2°); whether Redux's
`AltitudeFromScenery` sees a barge or a vehicle; the ullage and relight behaviour of Redux engines; the plume cone of a
real engine. Each is a log line in R2.2 to R2.4, not an assumption.
