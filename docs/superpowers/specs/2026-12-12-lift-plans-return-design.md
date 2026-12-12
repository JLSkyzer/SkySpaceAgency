# R3 "Lift plans the return" - design (2026-12-12)

Roadmap item R3 of `docs/superpowers/roadmap-booster-return-video-scripting.md`. Follows R1 (return points, `Code/Return/`)
and R2 (Return pilot, finished up to the live tab, spec `2026-12-11-return-pilot-design.md`). Status: design, nothing built.
Code root below: `Assets/SkySpaceAgency/Code/`. Tests: `Assets/Tests/` (EditMode).

## 1. What R3 is, and is not

At the Lift start, with a return point set, Lift works out whether the booster can come back (boostback + entry + landing
Δv, plus a margin), checks that the upper stage can still reach the Lift goal without the booster's last propellant, and
says so before launch. During the ascent it measures the booster's remaining propellant, and when it equals the budget
(or earlier if the ascent would otherwise stop being recoverable) it cuts the booster engines and separates.

R3 does NOT: pause the game, switch vessel, wait for Redux's record, write a Lift resume file, or fly the booster (all R4);
replay anything (R4b); record video (R5). **R3 alone is usable by hand**: Lift cuts and separates at the right moment, the
player switches to the booster and presses Return (R2 Start rules: altitude 1000 to 400000 m, surface speed <= 4500 m/s,
periapsis < 0, return point chosen). R4 later automates the switch.

Decisions already taken (not reopened): the flow rides on Redux's stage-recovery capture, our replay is R4b, the script
language is ours (2026-11-20); booster return point, barges as targets, land on the surface really under the vessel, the same
`GameHeatPolicy` as Land (2026-12-11).

## 2. Where the code stands (read 2026-12-12)

- **Lift never separates a booster on purpose.** Staging happens only through `Pilots/StagingPilot.cs` auto-staging
  (`staging.auto_staging`, default false): when a lit engine runs dry it calls `vessel_component.ActivateNextStage()`. That would drop a spent booster, not a
  recoverable one. `Pilots/Lift/LiftPilot.cs`: `OnStartController()` freezes goal and profile and sets the first status;
  refusal pattern is `EndLiftPilot(false, text)`; `Update()` runs `ascent.computeValues`, then the current controller
  (`Controlers/Ascent.cs` Guided, `ReactiveAscent.cs` Gravity Turn, `Adjust`, `Coasting`, `FinalCircularize`, `WaitLaunch*`).
  Settings: `LiftSettings.cs` (`lift.*`, `Setting<T>`); the tab: `AppUI/Tabs/LiftTab.cs` (every persisted key needs a control:
  `AppSettingsCoverageTests`).
- **Reusable as is** (pure): `Return/Pilot/ReturnBudget.cs` (`Evaluate`, `ReturnBudgetInput`, and
  **`FirstTimeAvailableEquals`, written for this slice**), `ReturnCase.Decide`, `ReturnGeometry.AlongCross`,
  `Pilots/Landing/BoostBack/BoostBackBurn.SolveByDirection` + `GroundTrackBack` (any `r, v, UT`, over `ImpactModel` on
  `IImpactBody`, so it runs on a predicted separation state, no vessel needed), `Pilots/Transfer/StageBudget.Check`,
  `StageDrop.Decide` (which parts a stage drops, from the part tree; kept side = the control owner), `StageList`,
  `StagingGuard.MayDrop`, `Pilots/Lift/Controlers/AscentPredictor.cs` (airless-plus-drag ascent simulation with stage list).
- **Bound to the active vessel, must be generalised**: `Return/Pilot/Game/ReturnPilot.Reads.cs` (`Prepare`, `ComputeCase`
  use `vessel.Orbit`, `burn_dV`, `PilotVessel.Active()`). R3 needs the same computation from `(r, v, UT, body, booster mass,
  thrust, Isp)`. The refactor must leave R2 behaviour identical (R2 tests are the proof).
- **Placeholders carried by R2**: entry burn counts 0 (Land's heat guard decides), landing = `BoostBackBurn.landing_reserve_mps`
  = 600 m/s. R3 must use the SAME numbers, so a plan that passes at Lift also passes at Return Start (principle:
  one budget function, one set of inputs, two callers).
- **Stage Bridge** (`Code/StageBridge/`): `StageRecoveryAccess.Read()` already returns `CreatePoints` (Redux "Create Recovery
  Points") and `SaveDelaySeconds` (NaN when the setting name is absent). `AllowQuickLoad` is not read yet. Redux saves a record
  `SaveDelay` seconds of universe time after a `VesselSplitMessage`, only for a controllable non-active vessel with
  `Module_Command`; pausing before the record exists blocks the save. Section 31 of the in-game list is still open.
- **Separation facts** (Phase 0 note): a split gives the booster a new vessel GUID; the active vessel stays the piece that
  holds the player's control owner. `ActivateNextStage` does nothing while paused or in on-rails warp (`BurnStaging` stops the
  warp first). Stage numbering is cross-checked in `Pilots/Nodes/BurnStaging.cs` (`DeltaVStageCheck`).
- **Return point choice is keyed by the pad vessel's GUID** (`ReturnPlaces.Store.ChoiceFor(guid)`); the booster will have a new
  GUID after separation.

## 3. Design in one page

Three pieces, all of them gated by `lift.plan_return` AND a chosen return point.

**A. Booster description (game read, then pure).** The booster is the set of parts the separation stage drops
(`StageDrop.Decide` on the part tree at the Lift start, flags: command part with power, crew need, engines, EC source,
torque sources). Proposed automatically: the lowest stage whose drop leaves the control owner on the other side and whose
engines burn out below the atmosphere exit (heuristic from the ascent prediction; the player changes it in the tab).
Measured, not predicted: its dry mass, its propellant mass (resources stored in the dropped parts), its engines' thrust and
vacuum Isp. Booster-alone Δv = `Isp * g0 * ln(m_wet / m_dry)` from those numbers; cross-checked against the game's
`VesselDeltaV.StageInfo` and both logged. This also covers fuel crossfeed: what counts is what is physically in the
booster's tanks at that instant.

**B. Needed Δv from a state.** `ReturnPlanner.Needed(state)`: case choice and boostback Δv by the R2 code on a given
`(r, v, UT, body)` (the separation state equals the stack's state at that instant), entry and landing as R2 (placeholders),
`ReturnBudget.Evaluate` with the Lift margin, landing TWR from booster thrust over (dry + reserve propellant) mass. Result:
a verdict (R2's refusal kinds) and `NeededDv`.

**C. Trigger.** Every tick (>= 4 Hz): `margin = available_now - needed_now`. Cut when `margin <= lead`, where `lead` covers
the rate at which available falls and needed rises over the actuation latency (a few seconds). Before launch,
`FirstTimeAvailableEquals` over the predicted ascent (AscentPredictor samples) gives the expected separation time and state,
which feed the upper-stage check and the tab. In flight the same helper only gives the "separation in ~N s" estimate; the
decision uses the measured margin.

## 4. Slices

Each slice ends with the full EditMode run; in-game tests come at the end of the whole chain (R4 included), as for R2.

### R3.1 Pure planning (`Code/Return/Plan/`, namespace `SkySpaceAgency.Return.Plan`; tests `Assets/Tests/Return/Plan/`)

No Unity or game types, `Vec3` as in `SkySpaceAgency.Return.Pilot`, invariant culture, never throws (NaN/inf are bad input and
give a verdict), thresholds as parameters with the defaults below.
- `BoosterModel`: dry mass, propellant, thrust, Isp, flags (HasCommand, CommandPowered, NeedsCrew, HasEcSource, ControlTorque,
  EngineCount). `AloneDv(propellant)`, `MassFlow(throttle)`, `PropellantAfter(t)`. Rejects zero dry mass, no engine, NaN.
- `BoosterStagePick`: from `StageDv` list + dropped-part flags: proposed separation stage, with reasons; the player's override
  wins; refuses a stage whose drop would take the command part of the upper side, a docking port, a parachute (as
  `StagingGuard`), or that drops nothing.
- `ReturnPlanner`: `Needed(SeparationState, BoosterModel, place, params) -> ReturnPlanResult` (case, boostback, entry,
  landing, margin, `NeededDv`, `Available`, `ReturnBudget` verdict). Uses `ReturnCase`, `BoostBackBurn.SolveByDirection`,
  `ReturnBudget.Evaluate`; takes the body through `IImpactBody` so tests use the fake body of the R2 tests.
- `SeparationTrigger`: the decision `Wait / Cut / GiveUp(reason)` from margin, lead, the rate of both, debounce (the condition
  must hold for 3 consecutive ticks except when the margin is already negative by more than the lead), min dynamic pressure
  and min altitude rules, one-shot state. Pure state machine, no clock reads.
- `UpperStageCheck`: with the expected cut time and the predictor's result after the cut, does `StageBudget.Check` over the
  upper stages (plus goal reserve) pass? Returns the shortfall in m/s and the reachable apoapsis when it does not.
- `StartWarnings`: pure list from facts (Redux recovery points off, no powered command module on the booster, crew need, save
  delay above the threshold, AllowQuickLoad off or unknown, no crossfeed info, booster stage proposed but not confirmed).
  Each warning has a kind (Info, Warn, Block), text and, for AllowQuickLoad, the explanation (a failed attempt then is final).
- `ReturnPlanVerdict`: Recoverable / RecoverableTight / Conflict (budget vs upper stage) / NotRecoverable(reason) / NotChecked.
- Predictor hook (touches `Controlers/AscentPredictor.cs`, additive): optional state samples along `Fly`, and an optional "cut at
  t" (drop the booster's mass, skip its stage) with `Δv spent after the cut` in `Result`. With the option off or the parameter
  null the output must be byte-identical (a test pins it on the existing predictor tests).
- Tests: every verdict, every warning, trigger debounce, a synthetic ascent where available falls and needed rises (cut time
  matches `FirstTimeAvailableEquals`), a conflict case, NaN inputs, and a parity test: `ReturnPlanner.Needed` on the state of an
  R2 test case gives the same `NeededDv` as `ReturnPilot` (guards the "one budget, two callers" principle).
- Untested in game: every number.

### R3.2 Game glue and Lift start check (`Code/Pilots/Lift/Return/`, namespace `SkySpaceAgency.Lift`)

- `LiftReturnReads`: builds the `BoosterModel` and flags from the vessel (part tree through `ReentryContext.ReadParts` as
  `BurnStaging.Stage` does, `StageDrop`, resources of the dropped parts, engines from the stage readout, command and EC
  modules); reads the Redux facts through `StageRecoveryAccess` (extend it with a soft `AllowQuickLoad` read, `LastProblem`
  on a missing name, never throws); reads the choice with `ReturnPlaces.Store.ChoiceFor(guid)`; reads the state at the
  separation instant.
- `ReturnPilot.Reads` refactor: `ComputeCase` and the TWR/Δv inputs take an explicit state instead of the active vessel;
  `ReturnPilot` passes the live one, so R2 behaviour does not change.
- `LiftReturnPlan` (one per run): holds the verdict, the booster stage, the place id (not the GUID), the expected cut time and
  state, the warnings, the player's policy on conflict. Built in `OnStartController()` BEFORE the first status, only when the
  option is on and a place is set; otherwise nothing is built and Lift is exactly today's Lift.
- Start check: a `Block` warning or a verdict that the policy refuses ends the run with `EndLiftPilot(false, text)` (same
  path as the other refusals, no new refusal mechanism). Conflict with policy Expend: Lift flies as today and the plan reads
  "booster expended". Logs, one decision line each: `[Lift] return plan: ...` (inputs, case, budget, margin, verdict, warnings,
  proposed stage and why).
- Place carry-over: the plan stores the place id; at separation (R3.3) the pilot tries `ReturnPlaces.Store.Choose(newGuid,
  placeId)` for the booster's new vessel (found by the dropped part ids). Failure is logged and harmless: R4 owns the real
  hand-over.
- Tests: reads that can be pure are tested through fakes (stage list, flags, resources); the game-bound read has no editor test.
- Untested in game: part-tree reads on a real rocket, the AllowQuickLoad name, resource reading, stage numbering vs
  `ActivateNextStage`.

### R3.3 Separation trigger in the ascent (`LiftReturnSeparation.cs`, called from `LiftPilot.Update`)

- Runs before the ascent controller, only while status is Ascent and a plan exists. Reads the margin each tick through
  `LiftReturnReads` + `ReturnPlanner` + `SeparationTrigger`. Any failed read (state not ready, NaN, stage list not ready,
  vessel changed, paused, on rails, Redux read failed) = no decision this tick, never an action.
- Action on `Cut`, in this order, once: (1) throttle 0 for the booster (if the booster engines are the only lit ones; if the
  upper stage engines are also lit, see risk 4: the cut is refused and logged, the run continues as today); (2) guard
  with `StageDrop.Decide` + `StagingGuard.MayDrop` on the stage `ActivateNextStage` would fire (same numbering rule as
  `BurnStaging.Stage`), refuse if it drops anything but the booster; (3) `vessel.ActivateNextStage()`; (4) check the split
  on the next frames (stage count or active flag changed, as `LiftGoalRules.StageFired`); (5) restore throttle control to the
  ascent controller; (6) if no engine of the upper stack is lit after 1.5 s and the separation stage had none, fire the
  next stage ONCE, only if `StageDrop` says it drops nothing and it holds engines (open decision 7).
- StagingPilot interplay: while a cut is in progress the auto-staging is told to stand down (as Land does with a chosen
  stage); after a successful separation it returns to normal. A run where the cut is refused or fails leaves auto-staging
  exactly as the player set it.
- After the separation Lift continues for the upper stack with the existing controllers; its goal logic is unchanged. The
  plan is marked Done; its log line carries predicted vs actual (separation UT, altitude, speed, booster propellant,
  predicted needed Δv) so R3 can be tuned from the first real flight.
- Recoverability lost mid-ascent: the monitor says so once (`[Lift] return plan: no longer recoverable: ...`), the plan goes
  to Expended, Lift flies as today. It never cuts early "to save" a booster that cannot be saved.
- Tests: the trigger is pure (R3.1). Glue: no editor test beyond the refusal paths that can be driven by fakes.
- Untested in game: that the cut happens, the throttle hand-back, the second stage rule, split detection, the booster's state
  right after the split (R2 Start conditions met?).

### R3.4 UI

- Lift tab (`AppUI/Tabs/LiftTab.cs`, view model in a new `LiftReturnModel.cs`, pure text rules, tested like
  `ReturnLiveModel`): switch "Plan the return" (default off, key `lift.plan_return`), field "Return margin %"
  (`lift.return_margin_pct`), dropdown "Booster stage" (Auto + the stages), segmented "If the booster cannot come back"
  (`lift.return_on_conflict`: Expend / Recover / Refuse), a pre-flight row (verdict pill, budget line, expected separation T+
  and altitude, upper-stage line, warnings one per line), and in flight the live margin and "separation in ~N s". Frozen while
  running like the goal controls. Each key gets its control (`AppSettingsCoverageTests`).
- Return tab: the budget tiles show the plan's numbers when a Lift plan exists (labelled "from Lift plan"); the "Planned"
  badge stays (nothing has flown in game). Tab code is not runnable in the editor with a pilot, so only the models are tested.
- Tests: model text for every verdict and warning, setting keys and clamps, coverage test.

### R3.5 Logging and test list

- Extend `PredictionLog` usage for the separation prediction vs actual, add section 33 to the in-game checklist
  (`docs/testing/2026-12-12-lift-return-in-game-checklist.md`), update CHANGELOG at the first visible change (the option exists,
  default off), roadmap status. No new game behaviour.

## 5. Rules (safety)

1. Default off. With `lift.plan_return` false OR no return point set, Lift runs exactly today's code path: no read, no log
   except one line "return plan: off" at most once per run. A test pins this (same calls, same result).
2. Never cut engines or separate on a failed read. Failure direction is today's behaviour: no early separation.
3. One shot per run: after a cut attempt (success, refusal or failure) the trigger is dead for the run. No retry loop.
4. `StageDrop` and `StagingGuard` must agree before `ActivateNextStage`; a drop of anything but the planned booster parts,
   a command part, a docking port, a parachute or landing legs refuses.
5. Not while paused, not on rails (stop the warp first and wait a tick, never fire into a rails warp), not within the first
   `MinCutSeconds` after liftoff, not while dynamic pressure is above `CutMaxQKpa` unless the margin is already below zero
   (then the cut is refused and the plan says "unrecoverable in atmosphere").
6. The cut is never earlier than the budget requires, except by the lead term. No cutting "to be safe".
7. The player stays in charge: Stop on the Lift tab, the player staging by hand, or a vessel change cancels the plan at once.
8. Warp 1x around the cut (as the roadmap says for powered phases).
9. The conflict verdict is shown before launch; the player's policy is the only thing that decides it, never a hidden default
   at flight time.
10. Every decision logs one line with the numbers; every threshold is a parameter; invariant culture.
11. Return/Land safety (clearance gate, heat policy, engine rules) is untouched; the Lift plan only decides WHEN to separate.

Parameter defaults (assumptions, tune in game): lead 3 s, debounce 3 ticks, tick 0.25 s, `MinCutSeconds` 20 s,
`CutMaxQKpa` 8, landing TWR 1.2 (R2), landing reserve 600 m/s (R2), entry 0 (R2), Δv cross-check tolerance 5 %.

## 6. Open decisions (the user's)

1. **Budget versus upper stage conflict.** Options: **Expend** (fly as today, say so) / Recover anyway (upper stage may fall
   short, show how far) / Refuse to launch. Recommended default: Expend, because the mission is the payload. Always shown before launch.
2. **Margin.** 10 % (R2's Return default) / **15 %** / 25 %. Recommended 15 %: the cut is decided before separation from a
   prediction that ignores drag and uses placeholder entry and landing numbers, while Return re-checks at its Start with 10 %.
3. **Option default.** **Off** (recommended: nothing changes for existing users) / on when a return point is set.
4. **Entry and landing Δv.** **Same placeholders as Return now** (600 m/s landing, 0 entry; one budget for both callers;
   replace both together by a real `DescentPlanner` estimate in a later item) / real estimate in R3 for Lift only (the two
   would disagree). Recommended: same placeholders, flagged on the tab.
5. **Booster stage proposal.** **Auto-propose, the player may change it, no confirmation needed** (recommended) / the player
   must confirm every run.
6. **Redux recovery points off or save delay large.** **Warn only in R3** (recommended: the by-hand flow of section 1 works
   without them; R4 will refuse) / refuse now. Large delay threshold: 5 s (default Redux 2 s). AllowQuickLoad off: warn with
   the explanation that a failed attempt is final, and ask nothing else.
7. **Upper stack ignition.** If the separation stage lights no upper engine: **Lift fires the next stage once (guarded)**
   (recommended) / never (the player stages; Lift only separates).
8. **Early cut when recoverability is lost mid-ascent.** **Never cut early, continue as expend** (recommended) / cut at the
   last moment the booster was still recoverable.

### Decisions taken by the user (2026-12-12), they replace the recommended defaults above

1. **Conflict (decision 1): recover anyway, warn, and offer a lower goal.** When the booster's budget and the upper stage's goal are
   incompatible, Lift separates early enough for the booster to come back (budget first), warns before launch with the numbers
   (how far short the upper stage falls) and **offers an alternative goal for the payload**: an orbit around Kerbin, or around the
   reachable body nearest to the original goal, "recommended" by the plan, so the player can fly refuelling-style missions with the
   payload. The player picks in the Lift tab before launch (original goal / recommended lower goal / expend the booster). New pure
   piece in R3.1: `GoalFallback` (the nearest reachable goal for the upper stage's Δv after the early separation; tested; the
   candidate list and "nearest" rule are listed in the slice, an assumption until the user sees them in the tab).
2. **Margin (2): 15 %.**
3. **Option default (3): off.**
4. **Recoverability lost mid-ascent (8): cut at the last moment the booster was still recoverable** (not "never cut early").
   Safety unchanged: a failed read means no decision; the cut is one-shot, guarded by `StageDrop`/`StagingGuard`, and logged with
   predicted versus actual. The ascent's Δv spent after the cut is recomputed for the upper stage and the tab says what was lost.
5. Decisions 4, 5, 6, 7 keep the recommended defaults (same placeholders as Return, auto-propose booster stage, warn only,
   fire the next stage once guarded).

## 7. Assumptions (not facts)

A1. `DeltaVStageInfo.DecoupledMass`, `StartMass`, `EndMass` describe what the stage drops (read in the predictor log line, not proved). The
    booster model uses part masses and stored resources instead and logs both.
A2. The separation state equals the stack's state at that instant, and the airless `ImpactModel` is a fair model of the
    booster's coast although it is still in thin air at 30 to 40 km (the boostback solver was designed for that).
A3. The booster burns at full throttle in the prediction; the Guided ascent can throttle down, so the measured margin (not the
    prediction) decides in flight.
A4. Booster-alone Δv with the vacuum Isp of its engines is close enough; thrust-weighted mean over its engines.
A5. `ActivateNextStage` numbering matches the Δv stage list (cross-check line exists in `BurnStaging`, never confirmed for Lift).
A6. A new vessel holding the dropped part ids can be found after the split.
A7. The first split leaves the player's control owner on the upper stack.
A8. The AllowQuickLoad setting is readable by name in Redux 26w47a (not yet looked up); unknown means "cannot tell", shown as such.
A9. Resource containers of the dropped parts can be summed per resource and converted to mass the way `StagingPilot` reads them.

## 8. Risks

1. Airless prediction versus drag and a booster still in air: boostback Δv may be under- or over-estimated at the cut.
2. Placeholders (600 m/s landing, 0 entry): a plan that passes can still fail at Land. Mitigated by the 15 % margin, not removed.
3. Wrong stage fired by `ActivateNextStage` (stage numbering), parachutes or docking port dropped. Guarded by `StageDrop`.
4. Hot staging and a single throttle: the upper stage's engines may be lit with the booster's (parallel stages). Then no cut
   is possible without cutting the upper engines; R3 refuses and logs (first version: serial boosters only; parallel
   boosters are a later extension).
5. Fuel crossfeed draining the booster reserve or feeding from the upper tanks: measured propellant covers it, the start check warns.
6. Redux record does not exist yet at separation (needs the delay, no pause in R3): the by-hand flow is unaffected, R4's problem.
7. Lift does not survive a universe reset: no resume file in R3; fine because R3 never resets the universe.
8. Δv readout not ready or NaN: no decision (rule 2).
9. The booster GUID changes: place choice must be carried over (R3.2 best effort, R4 certain).
10. Booster loses control after the split (no powered command part): caught by the static check as a warning, confirmed by Return's own refusal.

## 9. Known unknowns (settled later, in game)

- Does the cut happen when the margin hits zero, and how large is the real lead? (log: predicted vs actual line)
- Predicted versus actual boostback Δv at the separation state (Return's Prepare line right after the split).
- Does the booster meet R2's Start conditions at the instant of separation (altitude, speed, periapsis < 0)?
- Whether the upper stage ignites by itself with the separation stage; the one-shot next stage rule.
- Stage numbering of the separation stage and what `StageDrop` reports on a real rocket.
- AllowQuickLoad name and meaning; recovery-points setting read; the save delay in practice.
- The cost of the part-tree and resource reads at 4 Hz on a large rocket (cache the part list, re-read resources only).
- The hold of A2 and A3 on a real Kerbin ascent.

## 10. Build order

R3.1 (pure, including the predictor hook and its identity test) -> R3.2 (refactor of `ReturnPilot.Reads` with R2 tests green,
then the Lift start check) -> R3.3 -> R3.4 -> R3.5. Compile check without Unity as in `CLAUDE.md` for parallel agents; full
EditMode run at the end of each slice; zip and install only after R3.5; in-game tests with the end of the chain.

Files to read first: `Code/Return/Pilot/ReturnBudget.cs`, `Code/Return/Pilot/Game/ReturnPilot.Reads.cs`,
`Code/Pilots/Lift/LiftPilot.cs` (with `Controlers/Ascent.cs` and `Controlers/AscentPredictor.cs`),
`Code/Pilots/Transfer/StageDrop.cs` with `SnapshotHelpers.cs` / `VesselSnapshot.cs`, and
`Code/Pilots/Landing/BoostBack/BoostBackBurn.cs` with `Landing/ImpactModel.cs`. Also `Code/Pilots/Nodes/BurnStaging.cs`
(the model of a guarded in-flight stage), `Code/Pilots/StagingPilot.cs`, `Code/StageBridge/StageRecoveryAccess.cs`.
