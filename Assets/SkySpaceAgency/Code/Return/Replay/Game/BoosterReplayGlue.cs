using System;
using System.Collections.Generic;
using System.Globalization;
using KSP.Game;
using KSP.Modules;
using KSP.Sim;
using KSP.Sim.impl;
using KSP.Sim.State;
using KTools;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Pilot.Game;
using SkySpaceAgency.Return.Session;
using ILogger = SpaceWarp2.API.Logging.ILogger;

namespace SkySpaceAgency.Return.Replay.Game
{
    /// <summary>
    /// R4b.2 and R4b.3 in the game (spec sections 5 and 6): owns the boosters the mission still owes the player. Each frame, for each
    /// pending booster: drive the in-flight copy along the recorded flight while it is in view, end the replay when the
    /// <see cref="ReplayRange"/> rules say so, and make the landed booster appear at its touchdown time (<see cref="LandedSwap"/>).
    /// Everything is wrapped: a failure logs once per record and leaves that record alone. Lines <c>[Replay] ...</c>.
    /// </summary>
    public static class BoosterReplayGlue
    {
        static readonly ILogger logger = ModIdentity.Logger("Replay");
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static readonly List<PendingBooster> _pending = new List<PendingBooster>();
        static readonly Dictionary<string, FlightRecord> _flights = new Dictionary<string, FlightRecord>();
        static readonly Dictionary<string, string> _lastError = new Dictionary<string, string>();
        static readonly Dictionary<string, EngineService> _engines = new Dictionary<string, EngineService>();
        static bool _loaded;

        public static int Count => _pending.Count;

        /// <summary>The merge patch hands over a new pending booster (its file is already written).</summary>
        public static void Add(PendingBooster p)
        {
            _pending.RemoveAll(x => x.RecordId == p.RecordId);
            _pending.Add(p);
        }

        /// <summary>Forget everything held in memory (campaign unload); the files stay.</summary>
        public static void Reset()
        {
            _pending.Clear();
            _flights.Clear();
            _lastError.Clear();
            _engines.Clear();
            _loaded = false;
        }

        public static void Tick()
        {
            try
            {
                GameInstance game = GeneralTools.Game;
                if (game?.UniverseModel?.Time == null || game.SpaceSimulation == null) return;
                if (!_loaded)
                {
                    _loaded = true;
                    foreach (PendingBooster p in ReplayFiles.LoadAllPending())
                        if (!_pending.Exists(x => x.RecordId == p.RecordId)) _pending.Add(p);
                    if (_pending.Count > 0) logger.LogInfo("[Replay] " + _pending.Count + " pending booster(s) read from disk");
                }
                if (_pending.Count == 0) return;
                double now = GeneralTools.Current_UT;
                for (int i = _pending.Count - 1; i >= 0; i--)
                {
                    PendingBooster p = _pending[i];
                    try
                    {
                        if (!Step(game, p, now)) { _pending.RemoveAt(i); ReplayFiles.DeletePending(p.RecordId); }
                    }
                    catch (Exception e)
                    {
                        string text = e.GetType().Name + ": " + e.Message;
                        if (!_lastError.TryGetValue(p.RecordId, out string old) || old != text)
                            logger.LogWarning("[Replay] " + p.RecordId + ": " + text + (e.StackTrace != null ? " @ " + e.StackTrace.Split('\n')[0].Trim() : ""));
                        _lastError[p.RecordId] = text;
                    }
                }
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] tick: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>One frame of one pending booster; false when the record is finished and must be dropped.</summary>
        static bool Step(GameInstance game, PendingBooster p, double now)
        {
            SwapAction action = LandedSwap.Decide(p, now);
            if (action == SwapAction.DropStale)
            {
                logger.LogInfo("[Replay] " + p.RecordId + ": record newer than the game (an older save was loaded), dropped");
                DestroyCopy(game, p, "stale");
                return false;
            }
            if (action == SwapAction.Finished) return false;
            if (action == SwapAction.Spawn)
            {
                DestroyCopy(game, p, "touchdown time");
                SpawnLanded(game, p);
                return false;
            }

            if (p.ReplayDone || !ReplaySettings.ReplayBooster.V) return true;

            VesselComponent copy = Find(game, p.VesselGuid);
            FlightRecord flight = GetFlight(p.RecordId);
            VesselComponent active = game.ViewController?.GetActiveSimVessel(true);
            if (copy != null && !p.Adopted)
            {
                p.Adopted = true;
                p.AnchorUt = now; // the flight's first sample plays now
                ReplayFiles.SavePending(p);
                logger.LogInfo("[Replay] " + p.RecordId + ": copy found, replay starts at UT " + now.ToString("0.0", Inv));
            }
            double flightUt = p.Clock.FlightUt(now);
            double distance = double.NaN;
            FlightSample pose = default;
            bool havePose = false;
            if (copy != null && flight != null && flight.IsFlight)
            {
                pose = ReplaySampler.At(flight.Samples, flightUt);
                havePose = true;
                if (active != null && active != copy && active.mainBody == copy.mainBody && active.mainBody != null)
                {
                    ITransformFrame frame = active.mainBody.transform.bodyFrame;
                    Vector3d pa = frame.ToLocalPosition(active.transform.Position);
                    double dx = pa.x - pose.Px, dy = pa.y - pose.Py, dz = pa.z - pose.Pz;
                    distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }
            }
            bool valid = copy != null && flight != null && havePose && active != copy;
            ReplayEnd end = ReplayRange.Decide(flight, flightUt, distance, valid, ReplaySettings.RangeKm.V);
            if (end == ReplayEnd.Continue)
            {
                Drive(copy, flight, pose, flightUt, p);
                return true;
            }

            p.ReplayDone = true;
            logger.LogInfo("[Replay] " + p.RecordId + ": replay ended (" + end + ") at flight time " + (flightUt - p.FlightStartUt).ToString("0.0", Inv) + " s"
                + (double.IsNaN(distance) ? "" : ", " + (distance / 1000).ToString("0.0", Inv) + " km from the active vessel"));
            if (copy != null)
            {
                if (end == ReplayEnd.Touchdown && p.WillLand)
                {
                    // The landed booster takes the copy's place right away.
                    DestroyCopy(game, p, "touchdown");
                    SpawnLanded(game, p);
                    return false;
                }
                DestroyCopy(game, p, end.ToString());
            }
            if (!p.WillLand) return false;
            ReplayFiles.SavePending(p);
            return true;
        }

        static FlightRecord GetFlight(string recordId)
        {
            if (_flights.TryGetValue(recordId, out FlightRecord f)) return f;
            f = ReplayFiles.LoadFlight(recordId);
            _flights[recordId] = f; // null remembered: a refused file is not read again every frame
            return f;
        }

        static VesselComponent Find(GameInstance game, string guid)
        {
            foreach (VesselComponent v in game.UniverseModel.GetAllVessels())
                if (v?.SimulationObject != null
                    && string.Equals(v.SimulationObject.GlobalId.Guid.ToString("D"), guid, StringComparison.OrdinalIgnoreCase))
                    return v;
            return null;
        }

        // Puts the copy on the recorded pose. The game moves a non-active vessel by itself (rails, or real physics within 2 km of
        // the observer), so the pose and the AtRest mode are set again every frame (spec 5.2).
        static void Drive(VesselComponent copy, FlightRecord flight, in FlightSample pose, double flightUt, PendingBooster p)
        {
            CelestialBodyComponent body = copy.mainBody;
            ITransformFrame frame = body.transform.bodyFrame;
            if (copy.Physics != PhysicsMode.AtRest) copy.SetModelPhysicsMode(PhysicsMode.AtRest);

            var position = new Position(frame, new Vector3d(pose.Px, pose.Py, pose.Pz));
            var rotation = new Rotation(frame, new QuaternionD(pose.Qx, pose.Qy, pose.Qz, pose.Qw));
            FlightSample next = ReplaySampler.At(flight.Samples, flightUt + 0.2);
            double dt = next.Ut - pose.Ut;
            Vector3d v = dt > 1e-3 ? new Vector3d((next.Px - pose.Px) / dt, (next.Py - pose.Py) / dt, (next.Pz - pose.Pz) / dt) : Vector3d.zero;
            var velocity = new Velocity(frame.motionFrame, v);

            SimulationObjectModel sim = copy.SimulationObject;
            sim.Rigidbody.UpdatePosition(position);
            sim.Rigidbody.UpdateRotation(rotation);
            sim.Rigidbody.UpdateVelocity(velocity);
            sim.Orbiter?.UpdateFromStateVectors(position, velocity);
            copy.transform.Position = position;
            if (copy.transform.PositionDriver != null) copy.transform.PositionDriver.UpdatePosition(position);
            if (copy.transform.RotationDriver != null) copy.transform.RotationDriver.UpdateRotation(rotation);

            ApplyEffects(copy, pose, p);
        }

        // Engines and legs: the throttle and the leg state of the recording, on the copy.
        static void ApplyEffects(VesselComponent copy, in FlightSample pose, PendingBooster p)
        {
            try
            {
                bool want = pose.Throttle > 0.02f;
                if (!_engines.TryGetValue(p.RecordId, out EngineService engines))
                    _engines[p.RecordId] = engines = new EngineService(logger);
                List<EngineInfo> list = engines.ReadEngines(copy);
                var ids = new List<string>();
                bool anyLit = false;
                foreach (EngineInfo e in list) { ids.Add(e.Id); anyLit |= e.IsLit; }
                if (want && !anyLit && ids.Count > 0) engines.Ignite(copy, ids);
                else if (!want && anyLit) engines.Cut(copy, ids, true);
                copy.ApplyFlightCtrlState(new FlightCtrlStateIncremental { mainThrottle = want ? pose.Throttle : 0f });

                List<Data_Deployable> legs = LandingGear.FindLegs(copy);
                bool extend = pose.Legs >= 0.5f;
                foreach (Data_Deployable leg in legs)
                    if (leg.toggleExtend.GetValue() != extend) leg.toggleExtend.SetValue(extend);
            }
            catch (Exception e)
            {
                string key = p.RecordId + ":fx";
                string text = e.GetType().Name + ": " + e.Message;
                if (!_lastError.TryGetValue(key, out string old) || old != text) logger.LogWarning("[Replay] effects on the copy: " + text);
                _lastError[key] = text;
            }
        }

        static void DestroyCopy(GameInstance game, PendingBooster p, string why)
        {
            VesselComponent copy = Find(game, p.VesselGuid);
            if (copy == null) return;
            try
            {
                copy.SimulationObject.Destroy();
                logger.LogInfo("[Replay] " + p.RecordId + ": copy of '" + p.VesselName + "' removed (" + why + ")");
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] " + p.RecordId + ": cannot remove the copy: " + e.GetType().Name + ": " + e.Message);
            }
        }

        // R4b.3: the terminal stage, as Redux saved it at touchdown, appears in the mission (spec section 6).
        static void SpawnLanded(GameInstance game, PendingBooster p)
        {
            if (!p.WillLand) return;
            try
            {
                SerializedAssembly serialized = KSP.IO.IOProvider.FromJson<SerializedAssembly>(p.AssemblyJson);
                if (serialized == null) throw new InvalidOperationException("the saved stage did not read back");
                if (Find(game, serialized.Guid.ToString()) != null)
                {
                    // The copy is still there (it could not be removed): the landed stage gets its own id.
                    serialized.Guid = IGGuid.NewGuid();
                    logger.LogWarning("[Replay] " + p.RecordId + ": a vessel still holds the stage's id, the landed booster gets a new one");
                }
                SimulationObjectModel sim = game.SpaceSimulation.CreateVesselSimObject(serialized, serialized.OwnerPlayerGuidString,
                    serialized.OwnerPlayerId, serialized.AuthorityPlayerId);
                sim.Vessel?.LoadedFromSaveFile();
                sim.ObservedCameraGimbal = serialized.CameraGimbalSate;
                game.OAB.GetNextPartSeedCounterValueAndAdvance();
                logger.LogInfo("[Replay] " + p.RecordId + ": landed booster '" + p.VesselName + "' appeared at UT "
                    + GeneralTools.Current_UT.ToString("0.0", Inv));
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] " + p.RecordId + ": the landed booster could not be created: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
