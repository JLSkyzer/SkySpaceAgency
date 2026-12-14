using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;

namespace SkySpaceAgency.Lift
{
    // R3.2: the pure half of the Lift's return plan. LiftReturnReads (the game) fills these plain records from the live vessel; the
    // functions here turn them into the R3.1 inputs (BoosterModel, BoosterStageCandidate, AscentSample...). No game type in this file:
    // it is tested in EditMode and outside Unity.

    /// <summary>One part the separation stage drops, as read from the game: the masses and the few facts the plan needs. A part the
    /// glue could not read is simply absent: the model then says what is unknown.</summary>
    public sealed class RawPart
    {
        public string Id = "", Name = "";
        /// <summary>PartComponent.TotalMass: dry + resources + green mass (t).</summary>
        public double TotalMassT;
        /// <summary>The stored mass of the resources the booster's engines burn (t); already in TotalMassT.</summary>
        public double PropellantT;
        /// <summary>ElectricCharge held by the part (units).</summary>
        public double ElectricUnits;
        public bool IsCommand, NeedsCrew;
        /// <summary>A panel, generator or fuel cell: something that makes charge.</summary>
        public bool MakesElectricity;
        /// <summary>A reaction wheel or an RCS thruster.</summary>
        public bool HasTorque;
    }

    /// <summary>One engine of a dropped part (deduplicated by the glue: an engine listed in several stages counts once).</summary>
    public sealed class RawEngine
    {
        public string PartId = "";
        public double ThrustAslKn, ThrustVacKn, IspVacS;
        public bool Gimbals;
    }

    /// <summary>The booster's reading for one candidate separation stage: the R3.1 candidate, its model, and what the prediction needs to
    /// know about how that stage burns.</summary>
    public sealed class StageCase
    {
        public BoosterStageCandidate Candidate;
        /// <summary>Never null; invalid (with a Problem) when the parts could not be read.</summary>
        public BoosterModel Model = BoosterModel.Create(0, 0, 0, 0, 0, default(BoosterFlags));
        /// <summary>The Δv-readout stage in which the booster's engines fire first (the game's stage number), or int.MinValue when none.</summary>
        public int BurnReadoutStage = int.MinValue;
        /// <summary>Engines of the part that stays are lit in the same readout stage as the booster's: the plan cannot model that.</summary>
        public bool ParallelBurn;
        /// <summary>That readout stage's start mass (t) and vacuum Δv (m/s), for the cross-check; NaN when unknown.</summary>
        public double BurnStartMassT = double.NaN, BurnDvVac = double.NaN;
        /// <summary>The same stage would pass the existing StagingGuard once the booster's own command part is allowed (R3.3 stages with it).</summary>
        public bool MayStage;
        public string MayStageReason = "";
        public string Note = "";
        /// <summary>The stage the booster is named by (LiftStageNames.BoosterStage, int.MinValue when unknown) and its S number on the
        /// Lift tab's stage list (0 when not listed).</summary>
        public int NameStage = int.MinValue;
        public int SNumber;
        /// <summary>Parts that leave at this separation and have not left at an earlier one (0 when unknown).</summary>
        public int OwnPartCount;
        /// <summary>The parts that leave with it, as shown.</summary>
        public int ShownPartCount => OwnPartCount > 0 ? OwnPartCount : Candidate.DroppedPartCount;
    }

    public static class LiftReturnMapping
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ------------------------------------------------------------------ the booster model

        /// <summary>The booster's model from the parts the stage drops and their engines. Dry mass = everything but the propellant (so the
        /// non-propellant resources and the green mass are counted as dry). Thrust is the sea-level sum (landing TWR is judged at the
        /// surface, the conservative figure); Isp is the vacuum one, weighted by thrust (the boostback happens high). Never throws.</summary>
        public static BoosterModel BuildBooster(IList<RawPart> dropped, IList<RawEngine> engines, out string note)
        {
            note = "";
            if (dropped == null || dropped.Count == 0) return BoosterModel.Create(0, 0, 0, 0, 0, default(BoosterFlags));
            double total = 0, prop = 0, ec = 0;
            bool command = false, crew = false, makes = false, torque = false;
            foreach (RawPart p in dropped)
            {
                if (p == null) continue;
                total += p.TotalMassT;
                prop += p.PropellantT;
                ec += p.ElectricUnits;
                command |= p.IsCommand;
                crew |= p.IsCommand && p.NeedsCrew;
                makes |= p.MakesElectricity;
                torque |= p.HasTorque;
            }
            double thrustAsl = 0, thrustVac = 0, flowSum = 0;
            var engineParts = new HashSet<string>();
            if (engines != null)
                foreach (RawEngine e in engines)
                {
                    if (e == null || !(e.ThrustVacKn > 0) || !(e.IspVacS > 0)) continue;
                    engineParts.Add(e.PartId ?? "");
                    thrustAsl += Math.Max(0, e.ThrustAslKn);
                    thrustVac += e.ThrustVacKn;
                    flowSum += e.ThrustVacKn / e.IspVacS;
                    torque |= e.Gimbals;
                }
            double isp = flowSum > 0 ? thrustVac / flowSum : double.NaN;
            bool hasEcSource = ec > 0 || makes;
            // The command part runs on the charge the dropped parts hold or make: the plan cannot tell which battery feeds which part.
            var flags = new BoosterFlags(command, command && hasEcSource, crew, hasEcSource, torque);
            note = string.Format(Inv, "dropped {0} part(s) {1:0.00} t, propellant {2:0.00} t, {3} engine part(s) {4:0} kN (sea level) {5:0} kN (vacuum) Isp {6:0.0} s, charge {7:0} units",
                dropped.Count, total, prop, engineParts.Count, thrustAsl, thrustVac, isp, ec);
            // The thrust the model carries is the sea-level one; a stage with no sea-level figure (a vacuum engine) falls back to vacuum.
            double thrust = thrustAsl > 0 ? thrustAsl : thrustVac;
            return BoosterModel.Create(total - prop, prop, thrust, isp, engineParts.Count, flags);
        }

        /// <summary>The stage's Δv for the whole stack, as the booster model sees it: Isp g ln(m0 / (m0 - propellant)). NaN when unknown.</summary>
        public static double StackDv(BoosterModel booster, double stackMassT)
        {
            if (booster == null || !booster.IsValid || !(stackMassT > booster.PropellantT) || !(booster.PropellantT >= 0)) return double.NaN;
            return booster.ExhaustVelocity * Math.Log(stackMassT / (stackMassT - booster.PropellantT));
        }

        /// <summary>The cross-check of the part-based model against the game's own Δv readout for the stage: the relative difference
        /// (model - game) / game, NaN when either is missing. Logged only.</summary>
        public static double DvDifference(double modelDv, double gameDv)
        {
            if (double.IsNaN(modelDv) || double.IsNaN(gameDv) || !(gameDv > 0)) return double.NaN;
            return (modelDv - gameDv) / gameDv;
        }

        // ------------------------------------------------------------------ guards

        /// <summary>May the stage be fired for a booster separation? The StagingGuard of the transfer burns, with ONE change made here and
        /// nowhere else: what belongs to the booster does not stop it, that is its own command part, parachutes and landing legs (it is meant
        /// to leave with them and land with them). A docking port still does.</summary>
        public static bool MayStageBooster(StageDropResult drop, out string reason)
        {
            StageDv flags = drop.Flags;
            flags.HasCommandPart = false;
            flags.HasParachute = false;
            flags.HasLandingLeg = false;
            if (drop.DroppedIds == null || drop.DroppedIds.Count == 0)
            {
                reason = drop.Reason ?? "it drops nothing";
                return false;
            }
            return StagingGuard.MayDrop(flags, out reason);
        }

        /// <summary>The R3.1 candidate for a stage from what StageDrop found and the engines among the dropped parts.</summary>
        public static BoosterStageCandidate Candidate(int stage, StageDropResult drop, bool dropsControlOwner, int droppedEngineParts)
        {
            return new BoosterStageCandidate
            {
                Stage = stage,
                DroppedPartCount = drop.DroppedIds == null ? 0 : drop.DroppedIds.Count,
                DroppedEngineCount = droppedEngineParts,
                DropsControlOwner = dropsControlOwner,
                DropsDockingPort = drop.Flags.HasDockingPort,
                DropsParachute = drop.Flags.HasParachute,
                DropsLandingLeg = drop.Flags.HasLandingLeg,
                DropsCommandPart = drop.Flags.HasCommandPart,
                BurnoutAltitudeM = double.NaN,
            };
        }

        // ------------------------------------------------------------------ the predicted ascent as samples

        /// <summary>The index in the predictor's list of burning stages (CutOptions.booster_stage_index) of the game's stage number, or -1.</summary>
        public static int PredictorIndex(IList<AscentPredictor.StageReading> readings, int gameStage)
        {
            List<AscentPredictor.StageReading> burning = AscentPredictor.BurningStages(readings);
            for (int i = 0; i < burning.Count; i++)
                if (burning[i].stage == gameStage) return i;
            return -1;
        }

        /// <summary>The altitude and time at which the predictor's stage <paramref name="boosterIndex"/> has burned out in the flight (the first
        /// sample of a later stage), or NaN.</summary>
        public static bool Burnout(IList<AscentPredictor.FlySample> flight, int boosterIndex, out double altitudeM, out double timeS)
        {
            altitudeM = timeS = double.NaN;
            if (flight == null || boosterIndex < 0) return false;
            foreach (AscentPredictor.FlySample s in flight)
                if (s.stage_index > boosterIndex)
                {
                    altitudeM = s.altitude;
                    timeS = s.t;
                    return true;
                }
            return false;
        }

        /// <summary>The booster's propellant (t) at a point of the flight: full before its stage burns, the mass lost since its stage began
        /// while it burns (the stage burns the booster's tanks), nothing once it has burned out.</summary>
        public static double BoosterPropellant(double propellant0T, double massAtBurnStartT, int stageIndex, int boosterIndex, double massT)
        {
            if (stageIndex < boosterIndex) return propellant0T;
            if (stageIndex > boosterIndex) return 0;
            return Math.Max(0, Math.Min(propellant0T, propellant0T - (massAtBurnStartT - massT)));
        }

        /// <summary>The planar flight as the R3.1 samples: a few tens of them, from the start up to the booster's burn-out (the first sample of
        /// a later stage, included), each state put in 3-D and expressed in the body-fixed axes of its own time (the solver reads a state as
        /// fixed to the body at its UT, and the place is fixed to the body, so the planar inertial plane is turned back by the rotation since
        /// the start). Times stay strictly increasing. Empty for an unusable flight.</summary>
        public static List<AscentSample> BuildSamples(IList<AscentPredictor.FlySample> flight, int boosterIndex, double boosterPropellant0T,
            double ut0, Vec3 up0, Vec3 downrange, Vec3 spinAxis, double spinRate, int maxSamples)
        {
            var samples = new List<AscentSample>();
            if (flight == null || flight.Count < 2 || boosterIndex < 0 || maxSamples < 2) return samples;
            int end = flight.Count - 1;
            for (int i = 0; i < flight.Count; i++)
                if (flight[i].stage_index > boosterIndex) { end = i; break; }
            double massAtStart = flight[0].mass;
            for (int i = 0; i < flight.Count; i++)
                if (flight[i].stage_index >= boosterIndex) { massAtStart = flight[i].mass; break; }
            int stride = Math.Max(1, (int)Math.Ceiling((end + 1) / (double)maxSamples));
            double lastT = double.NegativeInfinity;
            for (int i = 0; i <= end; i++)
            {
                if (i % stride != 0 && i != end) continue;
                AscentPredictor.FlySample f = flight[i];
                if (!(f.t > lastT)) continue;
                lastT = f.t;
                SeparationState planar = SeparationState.FromPlanar(ut0 + f.t, f.x, f.y, f.vx, f.vy, up0, downrange);
                double angle = -spinRate * f.t;
                var state = new SeparationState(planar.UT, RotateAbout(planar.Position, spinAxis, angle), RotateAbout(planar.Velocity, spinAxis, angle));
                samples.Add(new AscentSample(f.t, state, BoosterPropellant(boosterPropellant0T, massAtStart, f.stage_index, boosterIndex, f.mass)));
            }
            return samples;
        }

        /// <summary>The vector turned by <paramref name="angle"/> about the unit axis (Rodrigues); unchanged for a zero axis.</summary>
        public static Vec3 RotateAbout(Vec3 v, Vec3 axis, double angle)
        {
            if (!axis.IsFinite || axis.LengthSquared <= 0) return v;
            double c = Math.Cos(angle), s = Math.Sin(angle);
            return v * c + Vec3.Cross(axis, v) * s + axis * (Vec3.Dot(axis, v) * (1 - c));
        }

        /// <summary>The flight state at time <paramref name="timeS"/> as the upper-stage check wants it (the flight sample at or just after the
        /// time), or null.</summary>
        public static CutFlightState? CutState(IList<AscentPredictor.FlySample> flight, double timeS, double mu, double bodyRadiusM)
        {
            if (flight == null || flight.Count == 0) return null;
            AscentPredictor.FlySample pick = flight[flight.Count - 1];
            foreach (AscentPredictor.FlySample s in flight)
                if (s.t >= timeS) { pick = s; break; }
            double r = Math.Sqrt(pick.x * pick.x + pick.y * pick.y), v = Math.Sqrt(pick.vx * pick.vx + pick.vy * pick.vy);
            if (!(r > 0) || !(v > 0)) return null;
            double sinGamma = Math.Max(-1, Math.Min(1, (pick.x * pick.vx + pick.y * pick.vy) / (r * v)));
            var state = new CutFlightState(mu, bodyRadiusM, r, v, Math.Asin(sinGamma) * 180.0 / Math.PI);
            return state.IsValid ? state : (CutFlightState?)null;
        }

        // ------------------------------------------------------------------ the pad frame

        /// <summary>The heading direction in the model's axes: cos(h) north + sin(h) east, east = spin x up. Null when there is no spin to tell north from
        /// east (a body that does not turn, or the pole): the caller says so; the rotation speed is then 0 anyway. Assumes a body that turns the
        /// usual way (every body of the stock system does).</summary>
        public static Vec3? Downrange(Vec3 up, Vec3 spinAxis, double headingDeg)
        {
            Vec3 east = Vec3.Cross(spinAxis, up);
            if (!east.IsFinite || east.Length < 1e-6) return null;
            east = east.Normalized;
            Vec3 north = Vec3.Cross(up, east).Normalized;
            double h = headingDeg * Math.PI / 180.0;
            return (north * Math.Cos(h) + east * Math.Sin(h)).Normalized;
        }

        // ------------------------------------------------------------------ the goals

        /// <summary>The upper stack: the stages that fire at or after the separation stage (numbers at or below it), in firing order.</summary>
        public static List<StageDv> UpperStages(IList<StageDv> all, int separationStage)
        {
            var list = new List<StageDv>();
            if (all == null) return list;
            foreach (StageDv s in all)
                if (s.Stage <= separationStage) list.Add(s);
            return list;
        }
    }
}
