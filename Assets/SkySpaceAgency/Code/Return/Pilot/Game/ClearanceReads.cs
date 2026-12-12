using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.Bridge;
using SkySpaceAgency.Transfer;
using KSP.Api;
using KSP.Modules;
using KSP.Sim;
using KSP.Sim.DeltaV;
using KSP.Sim.impl;
using KTools;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>Whether the clearance inputs could be read.</summary>
    public enum ClearanceReadStatus
    {
        /// <summary>An upper stage was found and its state read: RelPosition, RelVelocity and PlumeUsed are set.</summary>
        Found,
        /// <summary>No other vessel to clear (a booster the player took, the upper stage long gone). Not an error: the pilot treats it as clear and says so.</summary>
        NothingNearby,
        /// <summary>The game could not be read (no vessel, an exception, the plume direction unknown). Reason says which. The pilot must NOT fire.</summary>
        Failed,
    }

    /// <summary>The inputs of ClearanceCheck.Evaluate, read from the game, with where they came from.</summary>
    public sealed class ClearanceRead
    {
        public ClearanceReadStatus Status = ClearanceReadStatus.Failed;
        public bool Found => Status == ClearanceReadStatus.Found;
        /// <summary>Why nothing was read (NothingNearby, Failed), or a note about the choice; null otherwise.</summary>
        public string Reason;

        public string UpperId, UpperName;
        /// <summary>"Redux record parent" or "nearest vessel" (UpperStagePick).</summary>
        public string Source;
        public int OthersNearby, DebrisNearby;
        public double NearestDebrisM = double.NaN;

        /// <summary>Upper stage position minus booster position (m), in the booster's body celestial frame, Zup axes (see ClearanceReads).</summary>
        public Vec3 RelPosition;
        /// <summary>Upper stage velocity minus booster velocity (m/s), same frame.</summary>
        public Vec3 RelVelocity;
        /// <summary>The direction the plume goes right now (engines outwards), same frame; Zero when unreadable.</summary>
        public Vec3 PlumeNow;
        /// <summary>The direction given to ClearanceCheck: the plume of the planned burn when one was passed, else PlumeNow.</summary>
        public Vec3 PlumeUsed;
        /// <summary>Where the plume came from: "N active engine(s)", "N engine(s) (none lit)" or "planned burn direction".</summary>
        public string PlumeSource;
        /// <summary>A cross-check of the position and velocity against the orbits (same body only); null when not done.</summary>
        public string FrameCheck;

        public double Distance => RelPosition.Length;

        /// <summary>One line about what was read, for the log.</summary>
        public string Describe()
        {
            var c = CultureInfo.InvariantCulture;
            switch (Status)
            {
                case ClearanceReadStatus.Found:
                    return string.Format(c, "upper stage '{0}' ({1}), {2:0.#} m away, rel vel {3:0.##} m/s; plume {4} {5}{6}{7}",
                        UpperName ?? UpperId, Source, Distance, RelVelocity.Length, PlumeUsed, PlumeSource,
                        OthersNearby > 0 || DebrisNearby > 0
                            ? string.Format(c, "; also nearby: {0} vessel(s), {1} debris (nearest {2})", OthersNearby, DebrisNearby,
                                double.IsNaN(NearestDebrisM) ? "n/a" : NearestDebrisM.ToString("0.#", c) + " m") : "",
                        FrameCheck != null ? "; " + FrameCheck : "");
                case ClearanceReadStatus.NothingNearby:
                    return "no upper stage to clear: " + Reason;
                default:
                    return "READ FAILED: " + Reason;
            }
        }
    }

    // R2.2 game glue for the Return clearance checks (pure rules: Clearance.cs; the choice of the upper stage: UpperStagePick).
    // Update-time only, main thread only, nothing here writes to the game. Every read is inside a try: a failure is a
    // ClearanceReadStatus.Failed with a reason, never an exception into the game loop.
    //
    // FRAME (one for everything): the celestial frame of the BOOSTER's reference body, which is body-centred and does NOT
    // turn with the body (CelestialBodyComponent.SimulationObject.transform.celestialFrame, what RendezvousSnapshot and
    // GameImpactBody use as the inertial frame), with the axes swapped y<->z ("Zup", as DockingReads.ZupFromYup does for
    // every vector of the Rendezvous code). Swapping axes keeps lengths and angles, which is all ClearanceCheck uses.
    //   - position = Position.Reframed(vessel.CenterOfMass, celestial).localPosition (centre of mass, as DockState);
    //   - velocity = Velocity.Reframed(vessel.Velocity, celestialFrame.motionFrame, centreOfMass), its relativeVelocity
    //     reframed to the celestial coordinate system (the same call chain as RendezvousSnapshot.AngularVelocity);
    //   - plume = minus the engines' thrust direction. Data_Engine.ThrustDirRelativePartWorldSpace is, in the IL of Redux
    //     26w47a (Module_Engine.OnCenterOfThrustQuery): minus the sum of (rotation * forward * multiplier) of the thrust
    //     transforms, in Unity physics space (the thrust FORCE direction, opposite to the exhaust). It is taken to the
    //     celestial frame with IPhysicsSpaceProvider.PhysicsToVector(v, celestial), the call Module_Engine itself uses
    //     (followed by ToLocalVector) for the gimbal. Per engine the direction is normalised and weighted by its max thrust.
    // Everything is "at this frame": the two vessels are read in the same call, so one physics step at most separates the
    // two samples (not verified in game: the orbit cross-check in FrameCheck is there to show a mismatch).
    //
    // The plume direction is the CURRENT one. ClearanceCheck wants the plume "as it will be when the engines light, after
    // the flip": pass the planned burn direction (same frame, see ZupFromBodyFrame for ImpactModel axes) as burnDirection
    // and the plume used is minus that.
    public static class ClearanceReads
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Default radius of the nearest-vessel search (m).</summary>
        public const double DefaultSearchRadiusM = 5000.0;

        // ---- the whole read ----

        /// <summary>
        /// Finds the upper stage of <paramref name="booster"/> (the active vessel when null) and reads the clearance inputs.
        /// </summary>
        /// <param name="burnDirection">Planned thrust direction after the flip, in the celestial Zup frame; null: the current plume.</param>
        /// <param name="parentHintId">Parent vessel GUID, if the caller knows it; null: looked up in Redux's records.</param>
        public static ClearanceRead Read(VesselComponent booster = null, double searchRadiusM = DefaultSearchRadiusM,
            Vec3? burnDirection = null, string parentHintId = null)
        {
            try
            {
                booster = booster ?? PilotVessel.Active();
                if (booster == null) return Failed("no vessel to read");
                if (!TryFrame(booster, out ICoordinateSystem celestial, out ITransformFrame celestialFrame, out string frameError))
                    return Failed(frameError);

                var candidates = new List<StageCandidate>();
                var vessels = new List<VesselComponent>();
                List<VesselComponent> all = GeneralTools.Game?.UniverseModel?.GetAllVessels();
                string boosterId = PilotVessel.IdOf(booster);
                if (all != null)
                    foreach (VesselComponent v in all)
                    {
                        if (v?.SimulationObject == null) continue;
                        string id = PilotVessel.IdOf(v);
                        if (id == null || id == boosterId) continue;
                        vessels.Add(v);
                        candidates.Add(new StageCandidate
                        {
                            Id = id,
                            Name = SafeName(v),
                            DistanceM = DistanceBetween(booster, v, celestial),
                            IsDebris = Safe(() => v.IsDebris(), false),
                            Landed = Safe(() => v.LandedOrSplashed, false),
                        });
                    }

                string hint = parentHintId ?? ParentHint(boosterId);
                bool boosterLanded = Safe(() => booster.LandedOrSplashed, false);
                StagePick pick = UpperStagePick.Choose(candidates, hint, searchRadiusM, boosterLanded);
                if (pick.Status != StagePickStatus.Found && pick.Unmeasured > 0)
                    return Failed(pick.Unmeasured + " vessel(s) could not be measured: the clearance cannot be judged");
                if (pick.Status != StagePickStatus.Found && pick.NearestDebrisIndex >= 0)
                {
                    // Nothing but debris near: a fairing half or an upper stage the game counts as debris is still a hazard.
                    ClearanceRead debris = ReadFor(booster, vessels[pick.NearestDebrisIndex], burnDirection);
                    debris.Source = "nearest debris";
                    debris.DebrisNearby = pick.DebrisNearby;
                    debris.NearestDebrisM = pick.NearestDebrisM;
                    return debris;
                }
                if (pick.Status != StagePickStatus.Found)
                    return new ClearanceRead
                    {
                        Status = ClearanceReadStatus.NothingNearby,
                        Reason = pick.Reason,
                        DebrisNearby = pick.DebrisNearby,
                        NearestDebrisM = pick.NearestDebrisM,
                    };

                ClearanceRead read = ReadFor(booster, vessels[pick.Index], burnDirection);
                read.Source = pick.Source;
                read.OthersNearby = pick.OthersNearby;
                read.DebrisNearby = pick.DebrisNearby;
                read.NearestDebrisM = pick.NearestDebrisM;
                if (pick.Reason != null && read.Reason == null) read.Reason = pick.Reason;
                return read;
            }
            catch (Exception e)
            {
                return Failed("exception: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>The clearance inputs for a known pair of vessels (no search). Never throws.</summary>
        public static ClearanceRead ReadFor(VesselComponent booster, VesselComponent upper, Vec3? burnDirection = null)
        {
            try
            {
                if (booster == null || upper == null) return Failed("a vessel is missing");
                if (!TryFrame(booster, out ICoordinateSystem celestial, out ITransformFrame celestialFrame, out string frameError))
                    return Failed(frameError);

                Vector3d pb = ZupPosition(booster, celestial), pu = ZupPosition(upper, celestial);
                Vector3d vb = ZupVelocity(booster, celestial, celestialFrame), vu = ZupVelocity(upper, celestial, celestialFrame);
                Vec3 relPos = ToVec(pu - pb), relVel = ToVec(vu - vb);
                if (!relPos.IsFinite || !relVel.IsFinite) return Failed("the relative position or velocity is not a finite number");

                var read = new ClearanceRead
                {
                    Status = ClearanceReadStatus.Found,
                    UpperId = PilotVessel.IdOf(upper),
                    UpperName = SafeName(upper),
                    Source = "given",
                    RelPosition = relPos,
                    RelVelocity = relVel,
                    FrameCheck = OrbitCheck(booster, upper, relPos, relVel),
                };

                bool havePlume = TryPlumeNow(booster, celestial, out Vec3 plume, out string plumeSource);
                read.PlumeNow = havePlume ? plume : Vec3.Zero;
                if (burnDirection.HasValue && burnDirection.Value.IsFinite && burnDirection.Value.Length > 0)
                {
                    read.PlumeUsed = -burnDirection.Value.Normalized;
                    read.PlumeSource = "planned burn direction" + (havePlume ? " (now: " + plume + ", " + plumeSource + ")" : "");
                }
                else if (havePlume)
                {
                    read.PlumeUsed = plume;
                    read.PlumeSource = plumeSource;
                }
                else
                {
                    return Failed("the plume direction is unknown: " + plumeSource);
                }
                return read;
            }
            catch (Exception e)
            {
                return Failed("exception: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>
        /// Runs ClearanceCheck.Evaluate on a read and returns the "[Return] clearance: ..." log line. <paramref name="result"/> is
        /// null when there was nothing to evaluate (NothingNearby or Failed). A Failed read is NOT clear: the caller must
        /// not fire; NothingNearby is clear (nothing to hit).
        /// </summary>
        public static string LogLine(ClearanceRead read, out ClearanceResult result, ClearanceParams parameters = null, Vec3? relAcceleration = null)
        {
            result = null;
            if (read == null) return "[Return] clearance: READ FAILED: no read";
            if (!read.Found) return "[Return] clearance: " + read.Describe();
            result = ClearanceCheck.Evaluate(read.RelPosition, read.RelVelocity, read.PlumeUsed, parameters, relAcceleration);
            return "[Return] clearance: " + result.Describe() + " | " + read.Describe();
        }

        // ---- the pieces (public: the pilot and the tab reuse them) ----

        /// <summary>The frame and its swap: a vector of the celestial frame (Yup) as the Zup vector this class uses.</summary>
        public static Vector3d SwapYZ(Vector3d v) => new Vector3d(v.x, v.z, v.y);

        /// <summary>
        /// A direction given in the axes of a body's frame (body.transform.bodyFrame, the axes of ImpactModel and
        /// BoostBackBurn) as a Zup direction of the celestial frame this class uses. Valid for a vector computed in the
        /// same frame, so in the same game frame (the body turns, the model's epoch is that frame's).
        /// </summary>
        public static Vec3 ZupFromBodyFrame(Vector3d direction, CelestialBodyComponent body)
        {
            ITransformFrame bodyFrame = body.transform.bodyFrame;
            ICoordinateSystem celestial = body.SimulationObject.transform.celestialFrame;
            return ToVec(SwapYZ(Vector.Reframed(new Vector(bodyFrame, direction), celestial).vector));
        }

        /// <summary>The Redux record's parent GUID for the booster (the newest record of that booster), or null.</summary>
        public static string ParentHint(string boosterId) => LookupBooster(boosterId).ParentHint;

        /// <summary>What one read of Redux's Stage Recovery says about a booster (R2.5: the tab's recovery line and "Separate at" tile).</summary>
        public readonly struct BoosterLookup
        {
            public readonly string ParentHint;
            public readonly RecoveryLookup Recovery;
            public readonly double Met;
            public readonly string Status;
            public BoosterLookup(string parentHint, RecoveryLookup recovery, double met, string status)
            {
                ParentHint = parentHint; Recovery = recovery; Met = met; Status = status;
            }
        }

        /// <summary>One read of the Stage Recovery records for a booster: the upper stage's GUID and the recovery point's facts. Never throws.</summary>
        public static BoosterLookup LookupBooster(string boosterId)
        {
            try
            {
                if (UpperStagePick.Normalize(boosterId) == null)
                    return new BoosterLookup(null, RecoveryLookup.NotRead, double.NaN, null);
                BridgeState state = StageRecoveryAccess.Read();
                RecoveryLookup kind = BoosterRecordPick.Describe(state.Available, state.Available ? BoosterRecordPick.Newest(state.Records, boosterId) : null,
                    out double met, out string status);
                return new BoosterLookup(state.Available ? BoosterRecordPick.NewestParent(state.Records, boosterId) : null, kind, met, status);
            }
            catch (Exception)
            {
                return new BoosterLookup(null, RecoveryLookup.Unavailable, double.NaN, null);
            }
        }

        // ---- internals ----

        static bool TryFrame(VesselComponent booster, out ICoordinateSystem celestial, out ITransformFrame celestialFrame, out string error)
        {
            celestial = null;
            celestialFrame = null;
            error = null;
            CelestialBodyComponent body = booster.Orbit?.referenceBody;
            celestial = body?.SimulationObject?.transform?.celestialFrame;
            celestialFrame = celestial as ITransformFrame;
            if (celestial == null || celestialFrame == null || celestialFrame.motionFrame == null)
            {
                error = "the booster's body has no celestial frame";
                return false;
            }
            return true;
        }

        static Vector3d ZupPosition(VesselComponent v, ICoordinateSystem celestial) =>
            SwapYZ(Position.Reframed(v.CenterOfMass, celestial).localPosition);

        static Vector3d ZupVelocity(VesselComponent v, ICoordinateSystem celestial, ITransformFrame celestialFrame)
        {
            Velocity w = Velocity.Reframed(v.Velocity, celestialFrame.motionFrame, v.CenterOfMass);
            return SwapYZ(Vector.Reframed(w.relativeVelocity, celestial).vector);
        }

        static double DistanceBetween(VesselComponent a, VesselComponent b, ICoordinateSystem celestial)
        {
            try
            {
                return (ZupPosition(b, celestial) - ZupPosition(a, celestial)).magnitude;
            }
            catch (Exception)
            {
                return double.NaN;
            }
        }

        // The current plume: minus the (max-thrust weighted) mean thrust direction of the lit engines, else of all engines.
        static bool TryPlumeNow(VesselComponent booster, ICoordinateSystem celestial, out Vec3 plume, out string source)
        {
            plume = Vec3.Zero;
            List<DeltaVEngineInfo> engines = booster.VesselDeltaV?.EngineInfo;
            if (engines == null || engines.Count == 0) { source = "the vessel has no engine info"; return false; }

            UnityEngine.Vector3 lit = UnityEngine.Vector3.zero, any = UnityEngine.Vector3.zero;
            int litCount = 0, anyCount = 0;
            for (int i = 0; i < engines.Count; i++)
            {
                Data_Engine e = engines[i]?.Engine;
                if (e == null) continue;
                try
                {
                    UnityEngine.Vector3 d = e.ThrustDirRelativePartWorldSpace;
                    if (d.sqrMagnitude < 1e-12f || float.IsNaN(d.x) || float.IsNaN(d.y) || float.IsNaN(d.z)) continue;
                    float w = 1f;
                    try { w = Math.Max(1e-3f, e.MaxThrustOutputVac()); } catch (Exception) { /* unweighted */ }
                    UnityEngine.Vector3 weighted = d.normalized * w;
                    if (!e.EngineShutdown) { any += weighted; anyCount++; }
                    if (e.EngineIgnited && !e.EngineShutdown) { lit += weighted; litCount++; }
                }
                catch (NullReferenceException)
                {
                    // An engine destroyed this frame: the game's getters throw on its missing data; it counts for nothing.
                }
            }

            UnityEngine.Vector3 sum = litCount > 0 ? lit : any;
            if (sum.sqrMagnitude < 1e-12f) { source = "no engine has a thrust direction yet"; return false; }
            source = litCount > 0 ? litCount + " active engine(s)" : anyCount + " engine(s) (none lit)";

            IPhysicsSpaceProvider space = GeneralTools.Game?.UniverseView?.PhysicsSpace;
            if (space == null) { source = "no physics space"; return false; }
            Vector3d thrustCelestial = space.PhysicsToVector(new Vector3d(sum.x, sum.y, sum.z), celestial);
            Vec3 thrust = ToVec(SwapYZ(thrustCelestial));
            if (!thrust.IsFinite || thrust.Length <= 0) { source = "the thrust direction is not usable"; return false; }
            plume = -thrust.Normalized;
            return true;
        }

        // Position and velocity from the two orbits at the same UT (the proven Zup reads of RendezvousSnapshot.TryRead),
        // against the physics-state reads above. Same reference body only.
        static string OrbitCheck(VesselComponent booster, VesselComponent upper, Vec3 relPos, Vec3 relVel)
        {
            try
            {
                IKeplerPatch a = booster.Orbit, b = upper.Orbit;
                if (a == null || b == null || !ReferenceEquals(a.referenceBody, b.referenceBody)) return "orbit check: not done (other body)";
                double ut = GeneralTools.Current_UT;
                Vec3 dp = ToVec(b.GetRelativePositionAtUTZup(ut) - a.GetRelativePositionAtUTZup(ut));
                Vec3 dv = ToVec(b.GetOrbitalVelocityAtUTZup(ut) - a.GetOrbitalVelocityAtUTZup(ut));
                return string.Format(Inv, "orbit check: position differs {0:0.#} m, velocity {1:0.##} m/s", (dp - relPos).Length, (dv - relVel).Length);
            }
            catch (Exception e)
            {
                return "orbit check: failed (" + e.GetType().Name + ")";
            }
        }

        static Vec3 ToVec(Vector3d v) => new Vec3(v.x, v.y, v.z);

        static string SafeName(VesselComponent v)
        {
            try { return v.Name; }
            catch (Exception) { return null; }
        }

        static T Safe<T>(Func<T> read, T fallback)
        {
            try { return read(); }
            catch (Exception) { return fallback; }
        }

        static ClearanceRead Failed(string reason) => new ClearanceRead { Status = ClearanceReadStatus.Failed, Reason = reason };
    }
}
