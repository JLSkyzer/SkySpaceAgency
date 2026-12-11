# Roadmap: booster return, flight recording, scripting

Status: **phase 0 done on 2026-11-20** (`notes/2026-11-20-roadmap-phase0-scan.md`), no code yet. Written on
2026-10-30 from the user's ideas; revised on 2026-11-20 after the scan (section "Phase 0 result and decisions"
below, which wins over the older R-sections where they differ). This is a roadmap, not an implementation plan. Each sub-project below gets its own spec, then its own plan
(`specs/` and `plans/`), when its turn comes.

## When

This comes **after everything already open**:
1. the in-game tests still pending (`docs/testing/2026-10-24-transfers-in-game-checklist.md`,
   sections 0–16) and the fixes they bring;
2. sub-projects 4.4 (Lift for a rendezvous), 4.5 (one button: transfer + rendezvous + dock) and 4.6
   (gravity assist) of `specs/2026-10-22-transfers-rendezvous-docking-design.md`.

Follow the user's working rule: build every part, and the user tests in game at the end.

## What the user wants (2026-10-30)

- **Booster return, flown by the player's switch.** A booster (or any dropped stage) comes back and
  lands at a chosen point, the KSC or anywhere.
  - Landing **without anyone watching** (real physics far from the active vessel) is **dropped**: too
    hard for now, see "Rejected" below. The player switches to the booster to land it.
  - Background simulation in the StageRecovery style was **rejected**: the user wants a real flight.
- **A return point** set in the K2D2 window, for players who do not write scripts (as a KSP1 mod
  did). Three ways:
  - capture the current position;
  - type the coordinates;
  - pick with the picker, in the flight view (in game) or on the map.
- **Lift plans the return**: it keeps the fuel the booster needs to come back, and drops the stage at
  the right moment so the booster can land at the chosen point instead of crashing.
- **At separation**:
  - the game pauses;
  - the mod makes sure Redux's stage recovery system has saved;
  - the mod tells the player to take control of the booster.
- **A "Return" tab** lands the booster at the chosen point.
- **Flight recording (opt-in)**: a video of the whole flight, Lift and landing included, from the
  point of view of one or several cameras, capped at 720p or 1080p. The user considers it necessary
  for realism and immersion. Recording starts with the Lift when the option is on, and goes on
  through the booster's return.
- **Our own scripting language**, not Redux's Lua surface. An onboard "computer" part (on the rocket,
  or on the booster to recover it) runs what was coded.

## Phase 0: scan the game and Redux first (mandatory)

Before any spec, read everything available, so nothing is missing and nothing is rebuilt that the game
already has. Sources, in this order:
- `Modding-Docs/` (grep);
- `API-Documentation/xml/<latest beta>/Ksp2Redux.xml`. Never search API-Documentation recursively;
- the IL of `Ksp2Redux.dll` of the installed game. The existing IL tools are Mono.Cecil scripts in
  the session scratchpad (`il5/il.ps1`, `recon/cecil.ps1`, `find.ps1`); rebuild them if gone;
- the installed game files: settings, `mods/`, Redux's own UI.

Write the findings to `.research/booster-return/NOTES.md` (not versioned): one line per fact, with the
type or member name, what was read, and what stays a guess. Then add here, or to the specs, every
missing item the scan reveals.

### Said on the Redux Discord (2026-10-30, not verified)

A community member said that Redux already plans two things on this roadmap:
- **A built-in replay mode with flight recording**, "talked about for months". It overlaps R5
  (recording), and maybe the replay of R4b.
- **Built-in Lua scripting support.** It overlaps R6.

**Result (2026-11-20)**: no replay and no flight or video recording in Redux 26w47a (code, XML, release notes); the
Discord claim is not confirmed. Runtime Lua for mods **is** released (build 0.2.9.0.103836); see the decision below.

Phase 0 checks this first, in the Redux docs, the IL and the changelogs:
- what exists already;
- what is announced;
- whether it can be hooked into, instead of rebuilt.

**User's decision (2026-10-30)**: as long as Redux has released nothing, we build our own flight
recording (R5, R7) and our own scripting language (R6), as planned. The user expects ours to go
further on these features. Only a feature Redux has actually released counts. If one lands, compare
it with ours in Phase 0 or at that point, and decide with the user whether to hook into it. Never
drop ours on an announcement alone.

### Questions the scan must answer

**Stage recovery and separation**
- What is Redux's "stage recovery" exactly? Look for recovery, debris, staging save, FMRS-like flows:
  - when does it save, and what?
  - does it let the player fly one stage, then come back to the other?
  - does it expose events or an API we can call or wait on?
  - how do we know "it has saved"?
- What happens to the vessel the player leaves when switching to the booster: the upper stage, still
  suborbital or in the air?
  - does it go on rails, and is it destroyed when unloaded in the atmosphere (KSP1 behaviour)?
  - at what distance and altitude?
  - This decides whether the flow is "switch and come back", or "fly one, then reload the save at
    separation to fly the other".
- What is the physics range, and the load/unload and pack/unpack rules for non-active vessels?
- Vessel switching while paused: is it allowed? Does it change the warp state, or the SAS and
  throttle states? We already know the throttle is not cleared on the old vessel; see `OwnVesselStop`.
- Staging events, and how a separated stage becomes a vessel: id, name, control source, the
  `ControlOwner` rule already read in the IL for the jettison.

**Control of the booster**
- What a dropped stage needs to be controllable: probe core or command part, SAS level, electric
  charge, RCS.
- Can the mod detect at the Lift start that the booster cannot be controlled, and refuse or warn?
- Grid fins and control surfaces: how KSP2 drives them (`Data_ControlSurface`, deploy states), their
  authority and drag, and whether the SAS uses them.
- Landing legs (already handled by `LandingGear`), engine relight limits (ignitions, ullage), and
  throttle limits (minimum throttle) of booster engines.

**Atmospheric descent physics**
- Aerodynamic lift of a falling booster: can we steer the impact point with attitude?
- Wind: none expected in KSP2. Verify.
- Terrain at the landing point, the KSC pads (`KscLocation`), and a "landing pad" surface object if
  any.
- Reuse what we have: the drag model and atmosphere (`ReentryPredictor`, `AtmosphericPredictor`,
  `VesselAeroLookup`, `ReentryContext`), the heating model of 2026-10-30 (`Pilots/Landing/Heating/`),
  the braking simulation, and the precision terminal guidance (`TerminalGuidance`).

**Picker and positions**
- Flight-view picking: raycast on the terrain from the mouse. Which terrain colliders exist, and which
  layer?
  - The map picker exists already (`ReduxPlacement`).
  - The current position comes from lat/lon/altitude, as `KscLocation` reads them.
- Can Redux's waypoints (`ReduxWaypoints`) store the return point so it shows in game?

**Cameras and recording**
- Redux's camera system: the views and modes, the active camera, any extra or part cameras, their
  API, and whether a second camera can render to a `RenderTexture` without breaking the main view
  (URP renderer, post-processing, UI layers).
- Is there any camera part (hull camera)? If not, does a point of view need a new part (with the
  Redux-Modeling-Kit) or a free camera attached to a part transform?
- The cost of an extra render in URP, and the frame pacing when the game runs below the recording
  rate.
- Can the UI be kept out of the recorded image?
- Audio: is it possible and wanted? It is not asked for. Note what Wwise allows.
- The pause and time warp states during a recording.
- For the overlay (R7):
  - reading per-engine ignition and thrust, and engine part positions;
  - propellant amounts per stage;
  - composing an overlay into a captured frame under URP.

**Scripting**
- What runs on an unloaded vessel: `PartComponentModule` updates ("executed even on unloaded
  vessels", `Modding-Docs/Game reference/Part modules/General overview of custom modules.md`).
- Saving per-part module data in the save (our own `Data_` class, with `[KSPState]`), so a script
  and its state survive save and load.
- Creating a new part (the computer):
  - `Modding-Docs/Part modding guides/`;
  - Redux-Modeling-Kit;
  - the Patch Manager for the part definition;
  - tech-tree placement in campaigns, and campaign features.

## Phase 0 result and decisions (2026-11-20)

Everything here is read from the IL of Redux 26w47a, not seen in game. Details, sources and the proof level of each
fact are in `notes/2026-11-20-roadmap-phase0-scan.md`.

### Decisions of the user (2026-11-20)

1. **Booster return: we keep our own replay (R4b).** The flow of R3/R4/R4c is built on **Redux's Stage Recovery
   capture** (stage saved in the campaign, two universe resets), which avoids the destruction of the upper stage on
   rails. But **Redux's merge step is patched, not endured**: `StageRecoveryReconciler.TryReconcile` (internal
   static, Harmony patch in our mod) no longer removes the in-flight booster nor adds the landed one at once.
   The booster appears landed at its touchdown time and is replayed on screen until then.
2. **Scripting (R6): our own language, without MoonSharp.** No dependency on Redux's Lua (released since build
   0.2.9.0.103836, 2026-08-04) nor on `MoonSharp.Interpreter.dll`. The interpreter is ours.

### Why the flow changes (facts of the scan)

- **Redux already has a Stage Recovery** (`Redux.StageRecovery.StageRecoveryManager`, internal, no public API):
  after a `VesselSplitMessage` it waits the "Recovery Save Delay" (default 2 s of game time, 0 to 30) and saves the
  whole game as `stage-<id>.json`. The candidate is the new or remaining vessel that is controllable, has a
  `Module_Command` and is not the active vessel (**any** pod or probe qualifies). "Fly" (`StartReplay`) saves a mission
  checkpoint, resets the universe, loads the stage snapshot with the stage as active vessel, and at the end loads the
  checkpoint back. The merge edits the checkpoint file.
- **A non-active vessel more than 2 km away goes on rails, and a vessel on rails that enters the atmosphere is
  destroyed** (unless parachutes can set it down). Switching to the booster in the same session would lose a
  suborbital upper stage. The parked mission avoids that.
- **Today the merge removes the booster's in-flight copy (same GUID) and adds the landed one at once.** That is what
  decision 1 patches.
- Redux **does not pause**, and the capture only happens once game time has passed the delay: pausing at the
  separation would block the save.
- Redux blocks every save, load and flight revert it did not start during a session.

### Revised flow (replaces R4c; R3, R4 and R4b follow it)

1. **At the Lift start** (R3): refuse or warn when Redux's recovery points are off, when the booster has no command
   module with power and no crew need, or when the save delay is large. Say what `AllowQuickLoad` off means (a failed
   attempt is final).
2. **Lift flies the ascent.** At the separation Redux makes its stage save by itself.
3. **The mod waits until the record exists** (`IsCapturePending` false, a `Ready` record for the booster's GUID in
   `Records`; log line `[Stage Recovery] Saved …`), **then pauses**. At that moment the mod writes **its own Lift
   resume file** (goal, phase, plan, staging, upper stage's vessel GUID, Redux record `Id`), outside the game save.
   Lift does not survive a universe reset, so this file is not optional.
4. **Fly**: the player presses Fly in Redux's window, or the mod calls `StartReplay` (reflection). Redux saves the
   mission checkpoint, resets the universe and loads the booster. **Return** starts by itself when "Start Return on
   taking control" is ticked (detected as `SessionPhase == FlyingStage` with the active vessel equal to the record's
   `VesselGuid`), otherwise the player presses Return.
5. **During the booster's flight** the mod records its flight in game time (position and attitude in the body's frame,
   engine, leg and fin states, touchdown time and outcome) to a file in the mod folder. This file is the replay of
   R4b and the telemetry of R7. It lives in files, not in the save, because the return reloads the checkpoint.
6. **At the end of the session** (`CompleteActiveLanding`, recovery, loss) our patch of `TryReconcile` runs: the
   in-flight copy stays in the mission checkpoint, the terminal stage is kept in our **booster-landed record**
   (file: serialized terminal stage, landing place, touchdown UT, outcome), and the outcome is still reported to
   Redux's record. Recovered resources and a lost stage keep Redux's behaviour.
7. **Redux loads the mission checkpoint.** The mod waits for `GameLoadFinishedMessage` **and** `SessionPhase ==
   Idle`, makes sure the game is paused (pauses it if not), then lets the player take the upper stage.
8. **Lift resumes** from its resume file, only if the active vessel is the upper stage of that flight (barrier:
   refuse on the booster's GUID, in plain words, never fire an engine).
9. **Replay and appearance**: the booster's in-flight copy in the checkpoint is driven along the recording (R4b
   option (a), kinematic, no second simulation) until it is out of the physics and render range. When game time
   reaches the touchdown time, it is swapped for the real landed vessel (`CreateVesselSimObject`, GUID clash to
   settle: the copy is removed first). A crash or a recovery ends as it did, then the copy disappears.
10. **Recording (R5)**: at the reload of step 7, every frame of the upper stage's recording at or after the
    checkpoint's UT is dropped; the recording goes on from there. This happens at **every** return, it is not an
    edge case.

### Phase 0 points that change the order or the risks

- **Pause only after the recovery record exists** (step 3). Showing a clear message when the delay is large.
- **Lift state is stored at the separation** (step 3): it does not survive a universe reset (the mod listens to no
  load message today), and whether the plugin objects survive `ResetUniverse` is unknown. The mod must also
  subscribe to `GameLoadFinishedMessage` and `QuitToMainMenuStartedMessage`.
- **R1 flight-view picker**: use Redux's `PlayerWaypointManager.BeginPlacement` (terrain raycast on layer 28, fallback
  `PQS.RaycastTerrainWorld`, works in `FlightView` and `Map3DView`); no new raycast and no switch to the map. Return
  point storage: a Redux waypoint (visible), a `ModSaves` block, or `[KSPState]` data on our computer part; all of
  these live in the save and follow Redux's snapshots.
- **R1b**: Redux makes any pod or probe eligible. If only our recovery computer may qualify, that is a Harmony patch
  on the internal `StageRecoveryCandidateSelector`; decide when R1b is specced.
- **R2**: no SAS levels (a powered `Module_Command` is enough), no wind for vessels, lift exists (`BodyLiftEnabled`),
  no grid-fin concept in Redux, no ignition counter or ullage (only `allowRestart`, `minThrust`). Redux's impact
  prediction is already read by the mod; the K2-D2 boost-back code is already in the repo (`Pilots/Landing/BoostBack/`,
  inactive): read it before designing the flip.
- **R4b**: patching the merge is the largest remaining cost: Harmony on an internal static, a deferred spawn, and a
  kinematic drive of a real vessel (`AtRest` + `UpdatePosition` is the only precedent in the game, never tested for
  this). Fallback (b), a ghost, stays a fallback to agree with the user again.
- **R5 and R7 stay ours**: nothing to record or replay video in Redux; `Unity.Recorder*.dll` are stubs; no
  encoder in the game folder. Part cameras (`Module_Camera`) are shot overrides of the single flight camera, so
  **no second camera is known**: "one video per camera" is sequential unless a second render to a `RenderTexture`
  works in game. Redux's screenshot pipeline (`HdrOutput.CaptureScreenshot` + `AsyncGPUReadback`) is the reusable
  part; it captures the final screen with the UI, and plumes and clouds are temporally refined.
- **R6**: the interpreter is ours (decision 2). Per-part state fits a `[KSPState]` field; a `PartComponentModule`
  updates on unloaded vessels.

### First code task and in-game confirmations

- **First code task: the bridge to Redux's Stage Recovery** (**done 2026-11-20**, zip built, not installed, not run in game; spec and plan `2026-11-20-stage-recovery-bridge`, in-game list section 31), no behaviour change for the player. Extend
  `ReduxStageRecovery.cs` (reflection) to read `Records`, `IsCapturePending`, `IsTransitioning`, `CanRetryRecovery`,
  `ActiveRecord`, `SessionPhase` and to call `StartReplay`, `CompleteActiveLanding`, `ReturnToMission`; subscribe to
  `GameLoadFinishedMessage` and `QuitToMainMenuStartedMessage`; log whether the plugin and its pilots survive the
  universe resets (`[StageBridge]` lines). Pure parts (record matching, "has it saved" rule, barrier rule) tested in
  EditMode. It gates the design of R3/R4/R4b/R5, so its in-game check comes first.
- **To confirm in game, before each phase**:
  - *before R4, R3*: pausing right after the record exists, and that pausing before it blocks the save; `StartReplay`
    from our code behaves like the window's Fly; plugin and state survive `ResetUniverse`; the duration of the two
    loads; the game is paused (or not) when the mission is back; switching vessel while paused.
  - *before R4b*: that the patched merge leaves the in-flight copy alive; kinematic driving of the real copy; spawning
    the landed vessel mid-flight; the GUID clash.
  - *before R1*: flight-view placement without the map.
  - *before R2, R3*: body lift of a booster; SAS driving control surfaces at speed; the booster's EC for the whole return.
  - *before R5, R7*: a second camera to a `RenderTexture` in URP and its cost; hiding the UI (windows included); plume
    and cloud quality in a continuous capture; Wwise output capture if audio is ever wanted.

## Sub-projects (proposed order)

Read each R-section together with "Phase 0 result and decisions" above: R3, R4, R4b and R4c are revised there.

### R1. Return point in the K2D2 window
- A return point per vessel and per stage, with a name, body, latitude, longitude and terrain
  height. It is saved; say where (plan store or part module data) once the scan is done.
- Set it by:
  - capturing the current position;
  - typing it in;
  - the map picker (existing);
  - the flight-view picker (new: a raycast on the terrain);
  - choosing the KSC pads, or a saved list.
- Show it: a waypoint if Redux allows it, and the distance and bearing in the tab.
- **Only one booster counts**: the real booster, the stage that takes the rocket out of the atmosphere
  or nearly. Other stages (upper stages, side boosters, anything dropped later) get no return point
  and no recovery: never handle them.
- Missing item added: the body must match, and the point must not be under the sea unless that is
  asked.

### R1b. Our parts: the recovery computer and the script computer
- **Recovery computer**: our own probe core, made for the recovery system.
  - **Required**: it is the only part that makes a booster eligible for the recovery system. No
    recovery computer, no Return, no replay, no landed-booster persistence.
  - **Sizes**: every size, from the smallest to the largest. Use size variants (V-SwiFT) or one part
    per size: to settle in Phase 0.
  - **Shape**: flat and cylindrical, so it stacks between parts in the VAB. Not the ball shape of
    the stock probe, which is awkward to build with.
  - **Mass**: very light, so it barely costs Δv.
  - **Function**: a control source with SAS, enough for the Return pilot.
- **Script computer** (R6): same style, a flat, light cylinder in every size.
- Phase 0 must answer:
  - how to make a part in Redux (`Modding-Docs/Part modding guides/`, Redux-Modeling-Kit, Patch
    Manager definition, V-SwiFT size variants);
  - which modules a probe core needs (`Module_Command`, SAS level, EC use);
  - its tech node in campaigns;
  - and how our pilot detects the part on a vessel.

### R2. Return tab: propulsive return landing in an atmosphere
This is the big new piece. Precision landing today works only on airless bodies, or under
parachutes.
- **Separation safety, at any cost** (user's demand, 2026-10-30). The booster must never hit the
  upper stage, nor fire its plume at it.
  - **Turning** is done by the SAS, reaction wheels, RCS and fins only. They never do the boostback
    itself. A slight rotation, or a larger one, turns the booster away from the upper stage before
    any engine lights.
  - **The boostback** is done by the main engine(s). They light only once the clearance checks pass:
    - a minimum distance from the upper stage;
    - the upper stage outside the plume cone;
    - the relative paths, predicted over the next seconds, never closing under a keep-out radius.
    The engines then carry out the turn.
  - If a check fails, wait and drift apart. Never fire. Log every check (`[Return] clearance: …`).
- **Phases**:
  1. clearance, then flip (rotation only, see above);
  2. boostback burn toward the point (closed loop, `TargetOrbitBurn`-style guidance on the impact
     point);
  3. coast with the engines first;
  4. optional entry burn, sized by the heating model and the heat guard (2026-10-30);
  5. aerodynamic descent steered to the point (grid fins if any);
  6. landing burn with terminal guidance (reuse `TerminalGuidance`, `FinalDescent` and the legs).
- **The boostback is optional, and has no fixed direction** (user's question, 2026-12-11). The guidance first
  predicts where the booster comes down with no burn, then picks:
  - point behind that impact, back towards the launch site: boostback (flip, burn backwards);
  - point close to it (a barge downrange, the Falcon 9 drone-ship case): no boostback at all, only the entry burn,
    steering and landing burn;
  - point beyond it: a short forward burn, without reversing. It pushes the booster towards the upper stage, so the
    clearance checks above matter even more here; wait for distance first.
  R3's return budget follows the same case: a downrange point costs little, which leaves more to the upper stage.
  K2-D2's solver (`BoostBackBurn.SolveByDirection`) already accepts a negative size for a target ahead.
- **Barges are targets** (user, 2026-12-11, seen in game): a booster can land on a barge, and unlocking them in R&D
  gives 5 barge items that the player places wherever they want. Redux ships the part
  `probe_9v_inline_landing_barge` (a probe core, so a placed barge is probably a vessel: **not confirmed**). The
  Return tab and the return point should offer the player's placed barges as targets, and read their position at
  each use (a barge may float or be moved). Check how the 5 items are placed before designing R1.
  The stock Kerbin barge (already there) is **not** a vessel (user, 2026-12-11): it is scenery, so the target list needs
  its fixed position (lat -0.8, lon -64.0). Whether a player-placed barge is a vessel is still unknown (never placed yet).
- **Land on what is really under the vessel** (user's demand, 2026-12-11), for Return and for Land. During the whole
  descent, detect the ground, a building or a vehicle (a barge) below, and flare to that surface. The altitude stored
  with a target is never what the touchdown relies on.
  - Redux has `VesselComponent.AltitudeFromScenery` (its XML: above the highest scenery collider beneath the vessel)
    and `AltitudeFromSurface`, which takes it into account. **Unverified**: whether a barge or another vessel counts.
  - Where they do not, cast our own rays downwards (several around the footprint, ignoring the vessel itself), as a
    deck is small and a single central ray can fall past its edge.
  - Today the descent simulation uses the terrain height at coordinates (`GetAltitudeFromTerrain`), relief only.
- **The game's heat difficulty applies to Return too** (user's question, 2026-12-11). Land already reads it
  (`DescentContext.ReadGameHeat`, `Heating/GameHeat.cs`: `HeatEnabled`, `HeatPartDestruction`, `HeatScaling`, and the
  no-thermodynamics cheat): heat off means nothing to plan and no heat guard; destruction off means the heating is still
  predicted and logged with a warning, but it neither refuses nor costs Δv. Return must use the **same policy object**
  (`GameHeatPolicy`) for its entry burn, its heat guard and its refusal check, never a second reading of those options:
  with heat off the entry burn is skipped (it only costs fuel), and the budget on the tab says why.
- **Before starting**, refuse with numbers when the booster cannot make it:
  - Δv, with a margin;
  - TWR;
  - no control;
  - heat.
- Also usable alone: drop a booster by hand, switch, then press Return. This tests R2 without R3.
- **Shared guidance, two users** (user's decision, 2026-11-15):
  - the atmospheric powered descent to a point (aerodynamic descent steered to the target, then
    the landing burn) is built as a shared component, not inside the Return tab;
  - Return uses it for boosters;
  - the **Land tab** uses it for precision landing in Propulsive mode on bodies with an
    atmosphere (a Duna lander, for example). That mode is greyed out until then.
  - R2 is done only when both work.
- Warp: 1x or low physics warp only, per the user's rule for landings and reentry.
- Missing items added:
  - an abort and divert mode (land anywhere safe, or ditch in the sea) when the margin runs out;
  - a log of predicted against actual impact point, to calibrate the drag, as `reentry_drag_scale`
    does.

### R3. Lift plans the return
- At the Lift start, with a return point set, compute the booster's return budget. Its total is the
  sum of:
  - the boostback, depending on the speed and downrange at separation;
  - the entry burn;
  - the landing burn;
  - a margin.
- During the ascent, predict this budget again from the current state. Cut the booster engines and
  separate when its fuel left equals the budget, or earlier if the ascent would no longer be
  recoverable.
- Also check that the upper stage can still reach its goal: orbit, transfer, rendezvous. If both
  cannot be met, say so before the launch and let the player choose: recover the booster, or expend
  it.
- Reuse the per-stage Δv and staging tools: `StageBudget`, `StagedBrakePlan`, `LandingStages`,
  `BurnStaging`.
- Missing items added:
  - "the booster" is the stage that takes the rocket out of the atmosphere (see R1); propose it
    automatically, the player can change it in the tab;
  - fuel crossfeed, which can drain the booster's reserve: check it.

### R4. Separation: pause, save, switch
- At the planned separation:
  1. separate;
  2. pause;
  3. wait for, or trigger, Redux's stage recovery save (depending on Phase 0);
  4. show a message: take control of the booster, then open Return.
- What happens to the upper stage while the player flies the booster depends on Phase 0. It may need
  the upper stage left in a stable state (orbit, or a safe coast) before the switch, or the flow "fly
  the booster, then reload the separation save".
- The upper stage's own pilot (Lift) must stop cleanly when the active vessel changes, and must be
  resumable. Lift does not resume today: check it.
- **Option "Return at once on taking control"** (user's request, 2026-10-30):
  - **On**: when the player takes control of the booster after the separation, the mod detects the
    vessel change to a booster carrying a recovery computer (load of Redux's recovery save, then
    switch). It starts Return without delay.
  - **Off**: the player opens the Return tab and presses "Return".
  - **Replay**: either way, the delay between the separation and the start of Return is part of the
    booster's flight, recorded in game time. The replay from the upper stage's point of view (R4b)
    must keep this delay exactly as it was flown.

### R4c. The exact flow, step by step (user's, 2026-10-31)

**Revised on 2026-11-20: the "Revised flow" of the section "Phase 0 result and decisions" replaces the steps
below** (it keeps the user's intent: pause at the separation, fly the booster, come back to the upper stage with Lift
resuming behind a barrier, replay of the booster). The original text is kept as the record of the intent.

This section is the reference for R3, R4 and R4b.

1. **Lift flies the ascent.** At the booster separation, Redux's recovery system makes its save by
   itself. The mod pauses the game.
2. **No reload at this point**: the game is already in the separation state. The player takes
   control of the booster, then unpauses.
3. **Return**: it starts by itself when "Start Return on taking control" is ticked; otherwise the
   player presses Return.
4. **Once the booster has landed**, the mod writes a local **booster-landed record**, outside the
   game save, in the mod's own folder:
   - the flight, the separation-save identity, the booster vessel id;
   - the landing place and time, and its state (fuel, intact or not).

   This record is the safety barrier of step 7, and the data R4b needs to keep the booster where it
   landed.
5. **The player opens Redux's recovery menu and loads the separation save**, as a normal load from
   the Escape menu. When the load ends, the mod makes sure the game is paused, and pauses it itself
   if not.
6. **The player takes control of the upper stage, not the booster**, then unpauses.
7. **Lift resumes at once where it stopped before the separation**, with the same goal and plan.
   - **Barrier**: Lift resumes only if the active vessel is the upper stage of that flight. It refuses
     when the player controls the booster, in particular the booster vessel named in the
     booster-landed record. The refusal is said in plain words ("This is the booster that already
     landed: switch to the upper stage to resume the ascent"), and Lift never fires its engines.
   - Recognising the upper stage: by vessel id against the ids recorded at the separation, with the
     record as a cross-check. Phase 0 must confirm that vessel ids are stable across a save and a
     reload.
8. **The booster's replay and the landed booster** then follow R4b.

Phase 0 must answer:
- Does Lift's state survive the reload, or must the mod store its own Lift resume state at the
  separation (goal, phase, plan, staging)? Lift does not resume today.
- Is there a message for "load finished", to pause and to arm the resume?
- Where does Redux's recovery save live, and how does the mod identify it?
- What if the player loads an older save, or another flight? The resume must then not start: match on
  the flight and the separation-save identity.

### R4b. Two branches of one flight: booster replay and the booster kept where it landed
The flow the user wants (2026-10-30), as a KSP1 recovery mod did it. That mod is probably FMRS; the
user said "recovery system": confirm which one, and read how it did it.
1. At separation, the automatic save is made. Redux's recovery system should already do it: verify
   in Phase 0.
2. The game pauses. The player takes the booster and flies it: boostback, return, landing. Or a crash.
3. Once the booster has landed, the player can recover it, or leave it where it stands.
4. The player goes back to the separation save to go on with the upper stage.
5. **Replay**: after that reload, the player sees the booster in the game doing what it did when the
   player flew it (separation, flip, boostback, moving away), until it leaves the game's physics
   range. This makes the upper stage's video consistent.
   - It is a **visual ghost**, without physics, driven by the booster's flight recording:
     - position and attitude in the body's rotating frame, in game time;
     - engine states, for the plumes;
     - legs and grid fins.
   - It is never a second simulation.
6. **The booster stays where it landed**. If it was not recovered, it exists in the tracking station
   at the place where it was put down, with its fuel. Later, the player can switch to it, and recover
   it for real or fly it back to the KSC.
   - At touchdown, take the booster's vessel state: our own serialization, or the game's.
   - **Never remove the booster's in-flight copy at the reload** (user's decision, 2026-10-30). The
     copy from the separation save stays in the game and moves away from the upper stage, replaying
     what the player did with it, for consistency and immersion. Two ways, to choose in Phase 0:
     - **(a)** drive that real copy along the recording: kinematic, no physics, position and
       attitude set each frame, with the engine, plume, leg and fin states set from the recording;
     - **(b)** hide it and show a ghost built from its models.
     **The user chose (a)** on 2026-10-30, because a ghost would not look as good. Phase 0 must find
     how to drive the real copy without physics. (b) is only a fallback, if (a) proves impossible,
     and must then be agreed with the user again. Only once it is out of the physics and
     render range is it removed. Unloaded, it would otherwise fall on rails or be destroyed. The ghost
     or the driven copy must never be simulated a second time.
   - **The landed booster appears when the game time reaches its touchdown time** (decided by the
     user on 2026-10-30). Until then, the replay flies. If the time is reached while the replay is
     still in range, the replay ends on the ground at the same place, and is swapped for the real
     landed vessel.
   - Create the landed booster from the stored state.
   - A booster that crashed, or that was recovered, gives nothing: the replay ends as it did (crash,
     or recovery at touchdown), then disappears.
7. Phase 0 must answer:
   - can a vessel be serialized, then created again, at a surface position: the game's
     `SerializationUtility`, the vessel spawn API, or Redux's own recovery code?
   - how is a vessel deleted cleanly?
   - can a part-less visual ghost be created, by cloning the booster's models and plume effects?
   - what is the render and physics range for a ghost?
   - which save does Redux make at separation, and how does a reload behave?

### R5. Flight recording
- Opt-in in the K2D2 window:
  - resolution 720p or 1080p;
  - frame rate;
  - one or several points of view;
  - an output folder under `<mod>/recordings/`.
- Recording covers the Lift, the separation, the switch to the booster and its landing. It follows
  the active vessel, or a chosen vessel when the camera allows it.
- **Encoding**: Unity has no runtime video encoder. Render to a `RenderTexture`, read it back
  asynchronously (`AsyncGPUReadback`), and pipe the frames to an external encoder (ffmpeg).
  Points to settle:
  - ffmpeg's licence and how the player gets it: shipping it, or the player installs it;
  - disk space;
  - a game-time frame clock, so the video plays at the right speed whatever the fps;
  - pause and warp: stop, or skip frames;
  - keeping the UI out.
- The performance cost of each extra render must be measured in game, never assumed. Show it in
  the tab.
- **Two recordings**, one per vessel: the booster's and the upper stage's (the rocket that goes on to
  orbit). Both start with the Lift, when the option is on.
- **Several cameras per vessel.** The user said "a camera on the upper stage", but meant one or
  more, for several points of view. This holds for the booster too. Each camera is a point of view
  placed on a part, with a position, a direction and a field of view. The output is one video per
  camera, or a cut between cameras: to decide in the spec.
- **Filming the separation from the upper stage.** The upper stage's cameras film the separation
  and the booster moving away:
  - live, up to the vessel switch;
  - then, after the reload of the separation save, through the booster's replay (R4b), until it
    leaves the physics range.
  - While the player flies the booster, the upper stage's recording is paused. It goes on when the
    upper stage's flight resumes.
- **Never record the separation twice in the upper stage's video.** The rule works on game time:
  each instant of the upper stage's flight appears only once.
  - Before the switch, the recording may run from the separation to the pause.
  - After the reload, the flight restarts at the separation time.
  - At the reload, every frame of the upper stage's recording whose game time is at or after the
    separation-save time is dropped. The recording then goes on from that point. The separation is
    shown once, in the resumed flight, where the booster's replay is visible.
  - The same rule holds for any reload during a recording: frames recorded in game time after the
    reloaded point are replaced, never kept twice.
  - The booster's own video is another vessel and another point of view. It keeps its own view of
    the separation.
- **The booster's recording** stops by itself 10 to 20 s after the booster has landed.
- **The upper stage's recording** goes on until the player stops it. Constraints:
  - it can only be stopped once the booster has landed and its own recording has stopped. Before
    that, the stop button is refused, with the reason;
  - after that, the player stops it whenever they want;
  - for the rest of the mission, the player can start a new recording at any time, for as long as
    they want.
- **No file size or duration limit** (decided by the user on 2026-10-30). Only show the size and the
  free disk space, and warn when the disk is nearly full.
- **The recording pauses with the game.** It follows the game, not the wall clock: nothing is
  recorded while the game is paused, and the video carries on as soon as the game runs again.
- **Timeline at the vessel switch** (to settle with Phase 0 and R4). The player flies the booster to
  the ground first, then comes back to the upper stage, by reloading the separation save if Redux's
  stage recovery works that way. When the upper stage's flight resumes, its recording continues from
  the separation point, and its overlay replays the booster's telemetry recorded during its landing
  (see R7), in sync with the game time, up to touchdown.
- Missing item added: the recording must survive the vessel switch, the pause and a save reload.

### R6. Our own scripting language and computer part
- A small language interpreted in C# inside the mod:
  - sandboxed: no file or network access, an instruction budget per frame;
  - its syntax is ours, to design in its own spec.
- Library: the mod's pilots as functions (`lift`, `circularize`, `transfer`, `rendezvous`, `dock`,
  `deorbit`, `land`, `return`, `record`), plus state reads (altitude, speed, fuel, stage) and waits
  (`wait until …`).
- A "computer" part that holds and runs a script:
  - a new part: mesh, Patch Manager definition, tech node;
  - its own module data, saved with the vessel.
- An editor in the K2D2 window, with errors and a log.
- Scripts run on the loaded vessel. Use on unloaded vessels is limited to what Phase 0 shows is safe.
  Autonomous landing out of view stays out of scope (see "Rejected").
- Missing items added: example scripts (booster return, launch to orbit), and versioned scripts
  stored per vessel.

### R7. Finishing: SpaceX-style video overlay
This comes last, after R1–R6. It adds a broadcast overlay on the recorded videos, like SpaceX's
Starship webcasts.
- **Both vehicles on screen**: the booster on one side, the upper stage on the other.
- **Per vehicle**:
  - speed and altitude;
  - fuel, per propellant, as a gauge;
  - inclination;
  - an **engine diagram as seen from below**, like Starship's. Each engine is a dot, lit or off,
    placed from the real engine positions projected onto the stage's base plane.
- **In the booster's video**, the upper stage shows **"SIGNAL LOST"**: no data for it, by design.
- **In the upper stage's video**, the booster's data come from the telemetry recorded while the
  player flew it (game time, speed, altitude, fuel, engine states, landed). They are replayed in sync
  up to the booster's touchdown, then the booster panel shows "LANDED".
- **Telemetry recorder**: a time series per vessel, stored in game time, written during the flight
  and saved next to the videos, so a save reload does not lose it. The same file can later feed a
  post-flight replay or a chart.
- **Rendering**: the overlay is drawn into the recorded frames only, not over the player's screen,
  unless an option shows it live too. Scan for:
  - how to compose UI Toolkit or a `RenderTexture` overlay into the captured frame;
  - fonts and licences (the overlay must not copy SpaceX's assets; it only takes the style).
- Mission clock: T+ from liftoff on both panels.

## Rejected (2026-10-30)

- **Autonomous landing out of view, with real physics.** It runs into the physics range, float
  precision far from the active vessel, terrain colliders loaded only around the active vessel, and
  rails warp being blocked. The user dropped it for now. It may come back later as an option with a
  performance cost.
- **Background simulation, StageRecovery style.** It is not a real flight, and there is nothing to
  film.
- **Redux's Lua surface for scripting.** We write our own language. Confirmed on 2026-11-20 after the scan of the
  released Lua: **no MoonSharp either**, the interpreter is ours.

## Rules that apply

- CC BY-SA 4.0; add a CHANGELOG entry for every visible change.
- Pure code tested in EditMode; thin glue.
- No Redux bug reports: changes to the game go through Harmony patches in our mod.
- Never commit game DLLs.
- Every in-game finding goes into the parent `CLAUDE.md` with its date. Anything not verified in game
  stays marked "not verified".
