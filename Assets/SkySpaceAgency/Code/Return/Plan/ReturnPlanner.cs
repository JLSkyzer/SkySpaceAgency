using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Return.Pilot;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>The booster's state at a (possible) separation: where the whole stack is at that instant. The vectors are in the
    /// axes of <c>ImpactModel</c> (the body frame at the model's epoch), the same as the Return pilot's case computation uses.</summary>
    public readonly struct SeparationState
    {
        public readonly double UT;
        public readonly Vec3 Position;   // m, from the body's centre
        public readonly Vec3 Velocity;   // m/s, inertial

        public SeparationState(double ut, Vec3 position, Vec3 velocity) { UT = ut; Position = position; Velocity = velocity; }

        public bool IsFinite => !double.IsNaN(UT) && !double.IsInfinity(UT) && Position.IsFinite && Velocity.IsFinite;

        /// <summary>A state from the planar numbers AscentPredictor flies (x along "up at the start", y downrange; velocities inertial),
        /// put into 3-D by two unit vectors: <paramref name="up0"/> (up at the start) and <paramref name="downrange"/>.</summary>
        public static SeparationState FromPlanar(double ut, double x, double y, double vx, double vy, Vec3 up0, Vec3 downrange) =>
            new SeparationState(ut, up0 * x + downrange * y, up0 * vx + downrange * vy);
    }

    public enum BoostbackEstimateStatus
    {
        /// <summary>The case and (when the case burns) the boostback were solved.</summary>
        Ok = 0,
        /// <summary>Something could not be read or measured now (no ground track, a bad state): no decision should follow from it.</summary>
        NotReady,
        /// <summary>The coast from this state never comes down to the surface (the stack is on or near an orbit): nothing to bring back.</summary>
        NoImpact,
        /// <summary>The coast comes down but no boostback burn reaches the place.</summary>
        NoSolution,
    }

    /// <summary>What a <see cref="IBoostbackSolver"/> found.</summary>
    public readonly struct BoostbackEstimate
    {
        public readonly BoostbackEstimateStatus Status;
        public readonly string Problem;
        public readonly ReturnCaseResult Case;
        /// <summary>The size of the boostback burn (m/s); meaningful when the case lights an engine, else 0. NaN when not solved.</summary>
        public readonly double BoostbackDvMps;
        public readonly double ImpactLatitude, ImpactLongitude;

        public BoostbackEstimate(BoostbackEstimateStatus status, string problem, ReturnCaseResult caseResult, double boostbackDv,
            double impactLat, double impactLon)
        {
            Status = status; Problem = problem; Case = caseResult; BoostbackDvMps = boostbackDv;
            ImpactLatitude = impactLat; ImpactLongitude = impactLon;
        }

        public static BoostbackEstimate Failed(BoostbackEstimateStatus status, string problem) =>
            new BoostbackEstimate(status, problem, default(ReturnCaseResult), double.NaN, double.NaN, double.NaN);
    }

    /// <summary>The seam between the pure planner and the airless impact model: given a state and a place, which return case
    /// applies and what the boostback costs. <see cref="ImpactBoostbackSolver"/> is the real one; a test can hand over any other.
    /// Implementations must not throw (the planner guards them anyway).</summary>
    public interface IBoostbackSolver
    {
        BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings);
    }

    public enum PlanStatus
    {
        /// <summary>Computed: the budget verdict in <see cref="ReturnPlanResult.Budget"/> is real.</summary>
        Computed = 0,
        /// <summary>An input was missing or not a finite number. No decision should follow.</summary>
        BadInput,
        /// <summary>A read the solver needs was not ready (see <see cref="ReturnPlanResult.Reason"/>). No decision should follow.</summary>
        NotReady,
        /// <summary>The coast does not come down: not recoverable from this state.</summary>
        NoImpact,
        /// <summary>No boostback reaches the place: not recoverable from this state.</summary>
        NoSolution,
    }

    /// <summary>The numbers of the plan. The defaults are the ones the Return pilot uses at its Start, so a plan that passes at Lift
    /// passes the same budget at Return (one budget function, one set of inputs, two callers), except the margin: Lift decides
    /// before the separation from a prediction, so it keeps 15 % where Return re-checks with 10 %.</summary>
    public sealed class ReturnPlanParams
    {
        public double MarginFraction = 0.15;
        /// <summary>Entry burn, m/s: 0 as in the Return pilot (Land's heat guard decides).</summary>
        public double EntryBurnDv = 0;
        /// <summary>Landing burn, m/s: Land's boost-back reserve, as in the Return pilot.</summary>
        public double LandingDv = BoostBackBurn.landing_reserve_mps;
        public double MinLandingTwr = 1.2;
        /// <summary>Gravity at the surface of the body, m/s² (mu / radius²). Required.</summary>
        public double SurfaceGravity = double.NaN;
        public ReturnCaseSettings CaseSettings = new ReturnCaseSettings();
        /// <summary>The note kept with the budget, so a tab or a log says why the entry is not counted.</summary>
        public string HeatNote = "heat is not judged by the plan: Land's heat guard handles the entry";

        public bool IsValid =>
            Ok(MarginFraction) && Ok(EntryBurnDv) && Ok(LandingDv) && Ok(MinLandingTwr)
            && !double.IsNaN(SurfaceGravity) && !double.IsInfinity(SurfaceGravity) && SurfaceGravity > 0
            && CaseSettings != null && CaseSettings.IsValid;

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }

    /// <summary>The return budget of the booster from one state (R3.1).</summary>
    public sealed class ReturnPlanResult
    {
        public PlanStatus Status = PlanStatus.BadInput;
        /// <summary>Why the status is not Computed (the solver's text or the bad input), else null.</summary>
        public string Reason;
        public ReturnCaseResult Case;
        public double BoostbackDv = double.NaN, EntryDv = double.NaN, LandingDv = double.NaN;
        /// <summary>What the booster must hold at the separation, with the margin (m/s).</summary>
        public double NeededDv = double.NaN;
        /// <summary>What the booster holds now, alone (m/s).</summary>
        public double AvailableDv = double.NaN;
        /// <summary>Available minus needed (m/s): positive = spare, negative = short. NaN unless Computed. This is the number the trigger watches.</summary>
        public double SlackDv = double.NaN;
        public double LandingTwr = double.NaN;
        public double ImpactLatitude = double.NaN, ImpactLongitude = double.NaN;
        /// <summary>The Return pilot's budget function applied to these numbers; null unless Computed.</summary>
        public ReturnBudgetResult Budget;

        public bool IsComputed => Status == PlanStatus.Computed;
        /// <summary>Computed and the budget has no refusal.</summary>
        public bool Feasible => IsComputed && Budget != null && Budget.Feasible;
        /// <summary>The coast or the burn says there is nothing to bring back from this state.</summary>
        public bool IsGeometryLost => Status == PlanStatus.NoImpact || Status == PlanStatus.NoSolution;
    }

    /// <summary>A point of the predicted ascent: time since liftoff, the stack's state and what the booster still holds.</summary>
    public sealed class AscentSample
    {
        public double TimeS;
        public SeparationState State;
        /// <summary>Propellant left in the booster's tanks at this point (t).</summary>
        public double BoosterPropellantT;
        public AscentSample() { }
        public AscentSample(double timeS, SeparationState state, double boosterPropellantT)
        {
            TimeS = timeS; State = state; BoosterPropellantT = boosterPropellantT;
        }
    }

    public enum PredictionOutcome
    {
        /// <summary>The prediction could not be made (see <see cref="SeparationPrediction.Reason"/>).</summary>
        NoData = 0,
        /// <summary>The slack reaches 0 in the predicted ascent: there is an expected cut.</summary>
        Found,
        /// <summary>The booster never holds enough Δv for its return anywhere in the predicted ascent.</summary>
        NeverEnough,
        /// <summary>The slack stays positive over the whole prediction: no cut is needed within it.</summary>
        KeepsSpare,
        /// <summary>Samples are missing around the crossing, so no clean answer.</summary>
        Unclear,
    }

    /// <summary>Where along the predicted ascent the booster's Δv falls to what its return needs (R3.1, "expected separation").</summary>
    public sealed class SeparationPrediction
    {
        public bool Found;
        public PredictionOutcome Outcome = PredictionOutcome.NoData;
        /// <summary>Why not (when not found).</summary>
        public string Reason;
        /// <summary>Time since liftoff of the expected cut: the crossing minus the lead (s). NaN when not found.</summary>
        public double CutTimeS = double.NaN;
        /// <summary>The cut is due because the ascent burn is over with the booster still attached, not because the margin ran out.</summary>
        public bool AtAscentEnd;
        /// <summary>Time of the crossing itself (s).</summary>
        public double CrossingTimeS = double.NaN;
        public SeparationState State;
        public double BoosterPropellantT = double.NaN;
        /// <summary>The plan evaluated at the cut state; null when not found.</summary>
        public ReturnPlanResult AtCut;
        public int SamplesUsed, SamplesSkipped;
    }

    /// <summary>The booster's return budget from an explicit separation state, and the expected separation along a predicted ascent
    /// (R3.1). Pure: the airless impact model comes through <see cref="IBoostbackSolver"/>; nothing here reads or moves a vessel,
    /// and nothing throws (a bad input gives a status).</summary>
    public static class ReturnPlanner
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>What the booster must hold at <paramref name="state"/> to come back to <paramref name="place"/>, against what it holds.
        /// The case choice, the boostback, the entry and landing numbers and the budget are those of the Return pilot's Start.
        /// <paramref name="previousCase"/> is the last case of this run (default = none yet) for the hysteresis.</summary>
        public static ReturnPlanResult Needed(SeparationState state, BoosterModel booster, ReturnPlace place, IBoostbackSolver solver,
            ReturnPlanParams parameters, ReturnCaseResult previousCase = default(ReturnCaseResult))
        {
            var result = new ReturnPlanResult();
            if (parameters == null) parameters = new ReturnPlanParams();
            string bad = null;
            if (booster == null) bad = "no booster model";
            else if (!booster.IsValid) bad = booster.Problem ?? "the booster model is not valid";
            else if (place == null) bad = "no return place";
            else if (double.IsNaN(place.Latitude) || double.IsInfinity(place.Latitude) || double.IsNaN(place.Longitude) || double.IsInfinity(place.Longitude)
                     || Math.Abs(place.Latitude) > 90.0 || Math.Abs(place.Longitude) > 360.0)
                bad = "the return place has no valid latitude and longitude";
            else if (!state.IsFinite) bad = "the separation state is not a finite number";
            else if (solver == null) bad = "no boostback solver";
            else if (!parameters.IsValid) bad = "the plan parameters are not valid numbers (surface gravity is required)";
            if (bad != null)
            {
                result.Status = PlanStatus.BadInput;
                result.Reason = bad;
                return result;
            }

            BoostbackEstimate estimate;
            try { estimate = solver.Estimate(state, place, previousCase, parameters.CaseSettings); }
            catch (Exception e)
            {
                result.Status = PlanStatus.NotReady;
                result.Reason = "the boostback solver failed: " + e.GetType().Name;
                return result;
            }

            result.Case = estimate.Case;
            result.ImpactLatitude = estimate.ImpactLatitude;
            result.ImpactLongitude = estimate.ImpactLongitude;
            if (estimate.Status != BoostbackEstimateStatus.Ok)
            {
                result.Status = estimate.Status == BoostbackEstimateStatus.NoImpact ? PlanStatus.NoImpact
                    : estimate.Status == BoostbackEstimateStatus.NoSolution ? PlanStatus.NoSolution : PlanStatus.NotReady;
                result.Reason = estimate.Problem ?? estimate.Status.ToString();
                return result;
            }
            if (!estimate.Case.IsValid)
            {
                result.Status = PlanStatus.NotReady;
                result.Reason = string.IsNullOrEmpty(estimate.Case.Reason) ? "the return case is not valid" : estimate.Case.Reason;
                return result;
            }
            double boostback = estimate.Case.HasBoostPhase ? estimate.BoostbackDvMps : 0;
            if (double.IsNaN(boostback) || double.IsInfinity(boostback) || boostback < 0)
            {
                result.Status = PlanStatus.NotReady;
                result.Reason = "the boostback burn is not a valid number";
                return result;
            }

            double twr = booster.LandingTwr(parameters.LandingDv, parameters.SurfaceGravity);
            var input = new ReturnBudgetInput
            {
                BoostbackDv = boostback,
                EntryBurnDv = parameters.EntryBurnDv,
                LandingDv = parameters.LandingDv,
                MarginFraction = parameters.MarginFraction,
                AvailableDv = booster.AloneDv(),
                ThrustToWeightAtLanding = twr,
                MinLandingTwr = parameters.MinLandingTwr,
                HasControlSource = booster.HasControlSource,
                Heat = ReturnHeatVerdict.NotJudged,
                HeatNote = parameters.HeatNote ?? "",
            };
            var budget = ReturnBudget.Evaluate(input);
            result.Status = PlanStatus.Computed;
            result.Budget = budget;
            result.BoostbackDv = boostback;
            result.EntryDv = parameters.EntryBurnDv;
            result.LandingDv = parameters.LandingDv;
            result.NeededDv = budget.NeededDv;
            result.AvailableDv = budget.AvailableDv;
            result.SlackDv = double.IsNaN(budget.NeededDv) || double.IsNaN(budget.AvailableDv) ? double.NaN : budget.AvailableDv - budget.NeededDv;
            result.LandingTwr = twr;
            return result;
        }

        /// <summary>The one-line log text of a plan result (numbers, case, verdict).</summary>
        public static string Describe(ReturnPlanResult r)
        {
            if (r == null) return "no plan";
            if (!r.IsComputed) return "plan not computed (" + r.Status + "): " + (r.Reason ?? "-");
            return string.Format(Inv,
                "case {0}, boostback {1:0} m/s, entry {2:0} m/s, landing {3:0} m/s, needed {4:0} m/s with the margin, booster holds {5:0} m/s, slack {6:0} m/s, landing TWR {7:0.00} -> {8}",
                r.Case.Kind, r.BoostbackDv, r.EntryDv, r.LandingDv, r.NeededDv, r.AvailableDv, r.SlackDv, r.LandingTwr,
                r.Budget.Feasible ? "feasible" : string.Join("; ", r.Budget.Reasons()));
        }

        /// <summary>The expected separation along a predicted ascent: the slack (available minus needed) is evaluated at each sample,
        /// interpolated in time, and the first time it reaches 0 is found with <see cref="ReturnBudget.FirstTimeAvailableEquals"/>.
        /// The cut is that time minus <paramref name="leadSeconds"/> (the actuation lead), never before the first sample. A sample
        /// where the plan is not computed is skipped, and no crossing is claimed across it. <paramref name="samples"/> must have
        /// strictly increasing times. Each sample is one call to the solver: the caller keeps the list short (a few tens of points).</summary>
        public static SeparationPrediction PredictSeparation(IList<AscentSample> samples, BoosterModel booster, ReturnPlace place,
            IBoostbackSolver solver, ReturnPlanParams parameters, double leadSeconds = 3.0)
        {
            var prediction = new SeparationPrediction();
            if (samples == null || samples.Count < 2) { prediction.Reason = "fewer than two ascent samples"; return prediction; }
            if (booster == null || !booster.IsValid) { prediction.Reason = "no valid booster model"; return prediction; }
            if (double.IsNaN(leadSeconds) || double.IsInfinity(leadSeconds) || leadSeconds < 0) { prediction.Reason = "invalid lead"; return prediction; }
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                if (s == null || double.IsNaN(s.TimeS) || double.IsInfinity(s.TimeS) || (i > 0 && !(s.TimeS > samples[i - 1].TimeS)))
                {
                    prediction.Reason = "the ascent samples are not in strictly increasing time";
                    return prediction;
                }
            }

            int n = samples.Count;
            var times = new double[n];
            var slack = new double[n];
            bool anyPositive = false, anyNegative = false;
            for (int i = 0; i < n; i++)
            {
                times[i] = samples[i].TimeS;
                var plan = Needed(samples[i].State, booster.WithPropellant(samples[i].BoosterPropellantT), place, solver, parameters);
                slack[i] = plan.IsComputed ? plan.SlackDv : double.NaN;
                if (double.IsNaN(slack[i])) prediction.SamplesSkipped++;
                else
                {
                    prediction.SamplesUsed++;
                    if (slack[i] > 0) anyPositive = true;
                    if (slack[i] < 0) anyNegative = true;
                }
            }
            if (prediction.SamplesUsed == 0) { prediction.Reason = "the plan could not be computed at any sample of the ascent"; return prediction; }

            double Slack(double t) => Interpolate(times, slack, t);
            double from = times[0], to = times[n - 1];
            double? crossing = ReturnBudget.FirstTimeAvailableEquals(Slack, 0, from, to, Math.Max(256, 20 * n));
            if (!crossing.HasValue)
            {
                prediction.Outcome = !anyNegative ? PredictionOutcome.KeepsSpare : !anyPositive ? PredictionOutcome.NeverEnough : PredictionOutcome.Unclear;
                prediction.Reason = prediction.Outcome == PredictionOutcome.KeepsSpare ? "the booster keeps spare Δv over the whole predicted ascent: no cut is needed before it burns out"
                    : prediction.Outcome == PredictionOutcome.NeverEnough ? "the booster never holds enough Δv for its return in the predicted ascent"
                    : "the slack has no clean crossing in the predicted ascent (samples missing around it)";
                return prediction;
            }

            double cut = Math.Max(from, crossing.Value - leadSeconds);
            prediction.Found = true;
            prediction.Outcome = PredictionOutcome.Found;
            prediction.CrossingTimeS = crossing.Value;
            prediction.CutTimeS = cut;
            int k = 0;
            while (k < n - 2 && times[k + 1] < cut) k++;
            double u = Math.Max(0, Math.Min(1, (cut - times[k]) / (times[k + 1] - times[k])));
            var a = samples[k]; var b = samples[k + 1];
            prediction.State = new SeparationState(
                a.State.UT + (b.State.UT - a.State.UT) * u,
                a.State.Position + (b.State.Position - a.State.Position) * u,
                a.State.Velocity + (b.State.Velocity - a.State.Velocity) * u);
            prediction.BoosterPropellantT = a.BoosterPropellantT + (b.BoosterPropellantT - a.BoosterPropellantT) * u;
            prediction.AtCut = Needed(prediction.State, booster.WithPropellant(prediction.BoosterPropellantT), place, solver, parameters);
            return prediction;
        }

        /// <summary>The separation at the end of the ascent burn, from the state then (the first one the trigger's gates let through):
        /// the trigger separates there when the margin has not run out before, since any further burn would spend the booster's
        /// reserve.</summary>
        public static SeparationPrediction AtAscentEnd(AscentSample cut, BoosterModel booster, ReturnPlace place, IBoostbackSolver solver,
            ReturnPlanParams parameters)
        {
            var prediction = new SeparationPrediction();
            if (cut == null || booster == null || !booster.IsValid) { prediction.Reason = "no state or booster model at the end of the ascent burn"; return prediction; }
            prediction.Found = true;
            prediction.Outcome = PredictionOutcome.Found;
            prediction.AtAscentEnd = true;
            prediction.CutTimeS = cut.TimeS;
            prediction.State = cut.State;
            prediction.BoosterPropellantT = cut.BoosterPropellantT;
            prediction.AtCut = Needed(cut.State, booster.WithPropellant(cut.BoosterPropellantT), place, solver, parameters);
            return prediction;
        }

        // Linear interpolation of y over increasing x; NaN when t is outside, or either neighbour is NaN.
        static double Interpolate(double[] x, double[] y, double t)
        {
            int n = x.Length;
            if (t < x[0] || t > x[n - 1]) return double.NaN;
            int k = 0;
            while (k < n - 2 && x[k + 1] < t) k++;
            double y0 = y[k], y1 = y[k + 1];
            if (double.IsNaN(y0) || double.IsNaN(y1)) return t == x[k] ? y0 : t == x[k + 1] ? y1 : double.NaN;
            double u = (t - x[k]) / (x[k + 1] - x[k]);
            return y0 + (y1 - y0) * u;
        }
    }
}
