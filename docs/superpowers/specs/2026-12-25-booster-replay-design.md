# R4b "Booster replay and the booster kept where it landed" - design (2026-12-25)

Roadmap item R4b of `docs/superpowers/roadmap-booster-return-video-scripting.md`. Follows R1 (return points), R2 (Return pilot),
R3 (Lift plans the return, installed and flown in game on 2026-12-14) and the stage-recovery bridge
(`2026-11-20-stage-recovery-bridge-design.md`). Status: design, nothing built.
Code root below: `Assets/SkySpaceAgency/Code/`. Tests: `Assets/Tests/` (EditMode).

## 1. What R4b is, and is not

After the player has flown the booster back (Redux's Stage Recovery session: Fly, land, return to the mission), the mission is
reloaded at the moment of the separation and the player goes on with the upper stage. R4b makes that second timeline
consistent with the first:

1. **Replay.** The booster is seen doing what the player made it do (separation, flip, start of the boostback) for as long as
   it stays in view of the upper stage, then it is gone.
2. **Landed booster at its touchdown time.** The landed booster exists from the game time at which it touched down, not
   from the reload.

R4b does NOT: record video (R5, R7), rebuild the booster's flight as a second simulation (the replay is kinematic), change
how the booster is flown (R2), or change what Redux does for a recovered or lost stage (resource credit, nothing kept).

**Decisions taken (user, 2026-12-25)**
- Observed in game: after a return, the landed booster **stays where it landed** (Redux merges it into the mission). It is not
  something R4b has to build, only to move in time (point 2 above).
- **Replay only while the booster is in view of the upper stage** (not the whole flight to the ground): separation, flip,
  start of the boostback. It then disappears; the landed booster appears at its touchdown time.
- Approach in three deliveries, with an in-game test between each (section 8).

**Decisions inherited and not reopened** (roadmap, 2026-10-30 and 2026-11-20): the real in-flight copy is driven without
physics (option (a)); a part-less ghost (b) is a fallback that needs the user's agreement again; Redux's merge is patched,
not endured; patches live in our mod; no bug reports to Redux.

## 2. Where the code and the game stand (read 2026-12-25)

- **Redux's merge** (`StageRecoveryReconciler.TryReconcile`, internal static, read in the IL of 26w47a, Phase 0 note
  section 1): edits the **mission checkpoint file**; removes every vessel with the stage's GUID, then appends the terminal
  stage when the outcome is Landed or Splashed (nothing appended for Recovered or Lost); recovered stages credit their
  resources. The checkpoint is then loaded (`LoadingMission`).
- **The checkpoint's time**: on the reload the mission resumes at its capture time (`UT 677` in the log of 2026-12-11, not `711`):
  the booster's flight does not advance the parked mission. So the booster's flight happens, in mission time, **after** the
  reload. This is what makes a replay possible.
- **The bridge** (`StageBridge/`, `StageRecoveryAccess`): reads the manager by reflection (`Instance`, `Records`, `ActiveRecord`,
  `SessionPhase`, `IsCapturePending`); records carry `Id`, `VesselGuid`, `CapturedUniversalTime`, `CapturedMissionElapsedTime`,
  `CompletedUniversalTime`, `Status`. The plugin, the pilots manager, the message center and the window survive both universe
  resets (verified in game 2026-12-11); only the `SpaceSimulation` is new.
- **The session flow** (`Return/Session/BoosterSession.cs`, glue `BoosterSessionGlue.Tick()`): pause at save, pause on booster,
  back on the upper stage. R4b hooks into it; it does not replace it.
- **Serializing, spawning, deleting** (Phase 0 note section 7, read in the IL): `SerializationUtility.VesselToSerializable` ->
  `SerializedAssembly`; `SpaceSimulation.CreateVesselSimObject(SerializedAssembly, owningPlayerGuid, ownerPlayerId,
  authorityPlayerId)`; `SimulationObjectModel.Destroy()`; two vessels cannot share a GUID.
- **Driving without physics**: building blocks, none tried for this use: `PhysicsMode.AtRest` with `AtRestRigidBodyDriver`
  (`UpdatePosition`, `UpdateRotation`), used by the game to set a vessel down under a parachute. Concerns read in the IL:
  `FloatingOrigin` defers `AtRest` vessels without ground under them; the vessel must never go `Orbital` (a non-active vessel on
  rails under the atmosphere is destroyed, the cause of the booster's loss seen on 2026-12-11).
- **Ranges** (Phase 0 note): RigidBody 2 km, view load 100 km.

**Not known, to be settled in game or in the IL before the code that depends on it** (section 9): the exact patch point and
signature of the merge, that a driven `AtRest` copy looks right in flight, that engine, plume, leg and fin states can be set
on the copy, that a landed vessel can be created mid-session, and that the GUID can be reused once the copy is destroyed.

## 3. The data: the flight record

A flight record is a file written while the booster flies its session, read after the reload. Files, not the save: the
return reloads the checkpoint, so anything in memory or in the save of the booster's universe is gone.

**Where**: `<mod>/flights/flight_<recordId>.json` (recordId = Redux's record `Id`); `<mod>/flights/` is **kept at install**, like
`plans/` and `places/`. Written in the booster's session, deleted when the record disappears (Redux deletes a record; our file
goes at the next start, by `recordId` not in `Records`) and keeps the 10 newest otherwise.

**Header**: format version, `recordId`, booster `VesselGuid`, vessel name, body name, `captureUT` (Redux's
`CapturedUniversalTime`), `startUT` (UT of the first sample), `sampleHz`, and at the end `outcome` (Landed, Splashed,
Recovered, Lost, Abandoned), `endUT`, `touchdownUT` (NaN unless landed).

**Sample** (one per `1/sampleHz` s of game time, default **5 Hz**; time is game UT so a pause costs nothing):
- `ut`;
- `p` position and `q` attitude **in the body's rotating frame** (so the replay follows the ground, whatever the body's
  rotation does between the recording and the replay);
- `engines`: throttle of the booster's engine group (0..1), `legs`: deployment fraction 0..1, `fins`: grid-fin deployment 0..1
  (best effort: a vessel without them writes 0, and the replay skips what it cannot set; section 5);
- `thrustDir` is not stored: the attitude and the engine group are enough for the plume.

**Size**: a flight of 300 s is 1500 samples at about 90 bytes: about 135 KB. The recorder keeps the whole flight (R5 and R7 need
it later); the **replay** reads only what it needs (section 5).

**Rules** (pure, `Return/Replay/FlightRecord.cs`, `FlightFile.cs`): versioned JSON; an unreadable or newer-version file is
ignored with one log line, never an exception; samples must be strictly increasing in `ut` (a repeat is dropped); a record with
fewer than 5 samples is not a flight.

## 4. Delivery R4b.1: the recorder (nothing changes for the player)

**Pure** (`Return/Replay/FlightRecorder.cs`): `Offer(sample)` keeps the sample if at least `1/sampleHz` of game time passed since
the last one; a hard cap of 600 s (3000 samples) so a forgotten session cannot grow without bound; `Close(outcome, endUT,
touchdownUT)` freezes it. Deterministic, tested with synthetic sequences (spacing, cap, pause = no sample, repeated `ut`).

**Glue** (`Return/Replay/Game/FlightRecordingGlue.cs`): called each frame from the existing session tick. It records only while
`SessionPhase == FlyingStage` **and** the active vessel is the record's `VesselGuid` (the same test the Return start uses). It
reads the position and attitude of the vessel in the body's frame, the throttle of its engines, the leg and fin states from the
part modules already read by the Return pilot (`BoosterFacts`, `EngineRules`). The outcome comes from the bridge's record
status at the end (`Landed`, `Splashed`, `Recovered`, `Lost`) and the touchdown UT from `VesselLandedGroundAtRestMessage` or
the Return pilot's own touchdown line. Any exception stops the recorder with one log line and leaves what was written
(the replay then uses it as is, or not at all, section 5).

**Log lines** (to verify in game): `[Replay] recording started <recordId> <name>`, then one line per 10 s
`[Replay] recording <n> samples, <s> s`, then `[Replay] recording ended <outcome>, <n> samples, touchdown UT <ut>, <kB> KB`.

**Setting**: `return.record_flights` (default **true**; it changes nothing visible). The control is in the Return tab, advanced
(every persisted key needs a control: `AppSettingsCoverageTests`).

**In-game check** (section 44 of the test list): fly a return, the file exists, `ut` runs from the start of the session to the
touchdown, the frames are in the body's frame (a landed booster's last samples sit at the landing place), 5 Hz.

## 5. Delivery R4b.2: the merge patch and the replay

### 5.1 Keeping the copy

A Harmony patch on `StageRecoveryReconciler.TryReconcile`, **armed only when the setting `return.replay_booster` is on and
only for a record that has a readable flight record** (otherwise Redux's merge runs unchanged). The pure decision
(`Return/Replay/MergePolicy.cs`) takes the record's outcome and whether a flight record exists:

| Outcome | Flight record | What the patch does |
|---|---|---|
| Landed / Splashed | yes | keep the in-flight copy in the checkpoint; do NOT append the terminal stage; store the terminal stage in our landed record (`<mod>/flights/landed_<recordId>.json`, the `SerializedAssembly` as the game writes it, plus the touchdown UT and the place) |
| Landed / Splashed | no | Redux's merge unchanged (the landed booster appears at once, no replay) |
| Recovered / Lost | yes or no | Redux's merge unchanged (resources credited, nothing kept); the replay may still run on the copy, which then disappears at the end of the recording |

Which of "prefix replacing the merge" or "postfix undoing it" is used is **decided at the start of R4b.2 by reading the IL**
(the signature, what the method returns, whether it reads the checkpoint from a file path). The test is the same either way:
Redux's resource credit, status update and checkpoint load behave exactly as without the patch, only the vessel list differs.

### 5.2 Driving the copy

`ReplayDriver` (glue, `Return/Replay/Game/ReplayDriver.cs`) runs after the mission is loaded (`GameLoadFinishedMessage` and
`SessionPhase == Idle`), for each pending replay:

1. **Clock** (pure, `ReplayClock`): `flightTime = checkpointUT + (sample.ut - flight.startUT)`; the replay starts when the
   mission resumes (the player unpauses). A pause is a pause: no sample is consumed.
2. **Sampler** (pure, `ReplaySampler`): linear interpolation of the position and a spherical interpolation of the attitude
   between the two samples around the time; the engine, leg and fin values interpolated; before the first or after the last
   sample, the first or last sample.
3. **Pose**: the body-frame pose is turned into a world pose with the body's rotation at the current time, then set on the
   copy through `PhysicsMode.AtRest` and the `AtRestRigidBodyDriver` (`UpdatePosition`, `UpdateRotation`) **every physics frame**.
   The copy must never reach `Orbital` mode. The driver reads the copy back each frame; if it moved on its own, it logs the
   difference once and keeps driving.
4. **States**: the engine group throttle, the legs and the fins are written to the copy's module data (the way R2's pilot reads
   them, in the other direction). **Best effort**: if setting one of them fails, the replay goes on posing only, and says so in
   one log line. The plume is the largest visual item (volumetric, tied to the engine modules): R4b.2 is not accepted until
   the plume is seen in game, or the user agrees to a pose-only replay.
5. **Range rule** (pure, `ReplayRange`): the copy is removed (`Destroy()`) at the first of: the recording ended; the touchdown
   UT; the copy is farther than `ReplayRangeM` from the active vessel (default **20 km**, setting `return.replay_range_km`,
   5 to 80); the copy is no longer a valid vessel. Within a metre of the ground and landed in the recording, the
   replay ends on the ground (a crash or touchdown inside the range ends as it did).

**Nothing the replay does may affect the active vessel**: the copy is never the active vessel, never target-able through our
pilots, and its removal is silent for Lift and the other pilots (they are barred by the vessel-change barrier, not by a vessel
loss).

### 5.3 Settings

`return.record_flights` (R4b.1), `return.replay_booster` (default **off** in R4b.2, until the in-game check; the user turns it on),
`return.replay_range_km` (20). All three in the Return tab, advanced.

## 6. Delivery R4b.3: the landed booster at its touchdown time

`LandedSwap` (pure planner, `Return/Replay/LandedSwap.cs`; glue `LandedSwapGlue`) takes the pending landed records and the
current UT and answers one of: `Wait`, `Spawn`, `DropStale`.

- `Spawn` when `UT >= touchdownUT`: destroy the copy if it is still there (it never is after R4b.2's range rule, but a
  replay turned off keeps it frozen, so the planner removes it too), then `CreateVesselSimObject(terminal)`. If Redux refuses
  the same GUID, the fallback is the terminal stage with a new GUID, the vessel name kept (open question 4, section 9).
- `Wait` while `UT < touchdownUT`. Until then there is **no booster** in the mission: the copy has been removed by the range
  rule, the landed vessel does not exist yet. The tracking station shows nothing; this is the price of the decision "it
  appears at its touchdown time".
- `DropStale` when the pending record's `captureUT` is greater than the current UT (the player quick-loaded an older save, so
  the separation has not happened): the record is deleted with its flight file.

**When the check runs**: each frame on the mission (cheap: a list of a few entries), and at every `GameLoadFinishedMessage`
(after a load, a pending record with `UT >= touchdownUT` is spawned at once, so a save made later than the touchdown still has
its booster).

**Persistence**: pending records are files, so they survive a save, a load, and a quit. They are removed once spawned, stale,
or when Redux deletes the record. A save made while a record is pending contains neither the copy nor the landed vessel (the
copy was removed, the landed one not yet created): loading that save later spawns the landed vessel as soon as the mission UT
passes the touchdown UT. This is the intended behaviour; it is checked in game.

**Outcome handling**: a crash, a loss or a recovery has no landed record; the replay ends and nothing appears.

## 7. Tests (EditMode, pure code only)

`Return/Replay/` has no game dependency except the `Game/` folder:
- `FlightRecorder`: spacing at the sample rate, the cap, a repeated or older `ut` dropped, a paused game gives nothing,
  `Close` is final.
- `FlightFile`: round trip, a corrupted file, a newer version, fewer than 5 samples, strictly increasing times.
- `ReplayClock` and `ReplaySampler`: the time map after a pause and after a reload, interpolation at a sample, between two,
  before the first and after the last, the attitude interpolation never flips (shortest arc), the body-frame to world
  conversion for a rotating body.
- `ReplayRange`: ends on the recording end, the touchdown time, the distance, and an invalid vessel.
- `MergePolicy`: every row of the table in 5.1.
- `LandedSwap`: `Wait`, `Spawn`, `DropStale`, a pending record of an older capture, two records at once.
- The `AppSettingsCoverageTests` list: the three new keys have controls.

The glue is verified in game (section 8). The patch is verified by an EditMode test that resolves the member by name against the
project's `Ksp2Redux.dll` (as `StageRecoveryAccess` is tested), so a game update that renames it fails a test, not a flight.

## 8. In-game checks, in the order of the deliveries

- **R4b.1**: the flight file exists after a return, 5 Hz, `ut` span matches the flight, body-frame samples of the landed
  booster sit at the landing place, the file is kept at install.
- **R4b.2** (the risky one): (a) after the return the copy is **still in the mission** at the separation, with its state; (b) it
  does not get destroyed by the game under the atmosphere before the driver takes it; (c) the pose follows the recording and
  looks right from the upper stage; (d) plume, legs, fins; (e) the range rule removes it; (f) nothing disturbs the active
  vessel or Lift's resume; (g) a failed patch leaves Redux's behaviour (the landed booster appears at once, no replay).
- **R4b.3**: the landed booster appears at its touchdown time, with its fuel, legs and name; a save and load in between;
  a quick-load of an older save drops the pending record; the GUID rule (section 9, question 4).

**Order of the tests (to confirm with the user).** As proposed on 2026-12-25, one in-game test per delivery, because R4b.2 is the
largest cost and the most uncertain and R4b.3 builds on what it proves. The user's usual preference is to build every part
and test once at the end (memory `build-all-then-test`): if they choose that here, the three deliveries are chained, each logs
what is needed to verify it, R4b.2 and R4b.3 stay behind their default-off setting, and a single checklist covers sections
4 to 6.

## 9. Open questions (settled where noted, never guessed)

1. **The merge patch point** (prefix replacing the method, or postfix undoing the removal): read the IL at the start of R4b.2.
2. **A driven `AtRest` copy** of a booster in flight: does it look right, does it stay out of `Orbital`, does `FloatingOrigin` defer
   it: in game, check 8 R4b.2 (a) to (c). If it fails, the fallback (b) is **not** taken without the user.
3. **Plume, legs, fins on the copy**: whether module data can be written (R4b.2 (d)).
4. **GUID after destroy** (`CreateVesselSimObject` with the terminal stage's own GUID): in game; fallback a new GUID.
5. **The replay range** (20 km) against what the camera really shows: tuned in game.
6. **A copy already destroyed by the game before the driver starts** (the 2026-12-11 booster was destroyed this way on rails):
   the driver must start in the same frame as the load; if the copy is gone, the replay is skipped with one log line, and the
   landed booster still appears at its touchdown time.

## 10. Order of work

R4b.1 (spec section 4) first: it changes nothing for the player and gives the data for everything else (and for R5, R7).
R4b.2 after the user has seen the files. R4b.3 after R4b.2 is accepted. The plan file for R4b.1 is the next step
(`docs/superpowers/plans/`), written when this spec is approved.

## 11. As built (2026-12-25)

Built in one pass on the user's request ("fais tout d'un coup et je testerai à la fin"); nothing verified in game.

- **Pure code** in `Code/Return/Replay/`: `FlightRecord`, `FlightFile`, `FlightRecorder`, `ReplayClock`, `ReplaySampler`, `ReplayRange`,
  `MergePolicy`, `PendingBooster`, `LandedSwap`, `ReplaySettings`; tests in `Assets/Tests/Return/ReplayTests.cs`.
- **Game glue** in `Code/Return/Replay/Game/`: `FlightRecordingGlue`, `ReplayMergePatch`, `BoosterReplayGlue`, `ReplayFiles`; ticks and the
  patch are armed in `SkySpaceAgencyPlugin` (`FlightsFolder` = `<mod>/flights`, to keep at install).
- **Patch** (question 1): a Harmony **prefix** keeps the in-flight copy found in `mission.Vessels` (same GUID as the stage), a **postfix**
  puts it back in place of the terminal stage and stores that terminal stage in `pending_<record>.json`. The original method always runs,
  so resources, status and the checkpoint load stay Redux's. A test resolves the method and its parameter names in the project's `Ksp2Redux.dll`.
- **Driver** (question 2): the copy is forced to `AtRest` and its pose, rotation and velocity are written every frame (Rigidbody, orbiter,
  position and rotation drivers), because `FloatingOrigin` may switch an `AtRest` vessel with ground under it and within 2 km to real physics.
- **Effects** (question 3): throttle through `ApplyFlightCtrlState` plus `EngineService` ignite/cut, legs through `toggleExtend`. **Grid fins are not
  recorded** (always 0): nothing in the game exposes them as a state worth replaying yet.
- **Clock**: the anchor is the UT at which the driver first finds the copy (`Adopted`), saved in the pending file so a reload keeps the mapping.
- **Spawn** (question 4): `CreateVesselSimObject` with the stored terminal stage; if a vessel still has its GUID, a new GUID is used.
- **Question 6**: if the copy is gone when the driver starts, the replay ends (`CopyInvalid`) and the landed booster still appears at its time.
- **Settings**: `return.record_flights` (on), `return.replay_booster` (off), `return.replay_range_km` (20), `return.start_on_control` (off), all with
  controls in the Return tab.
