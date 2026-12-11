using System;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    // R2.1, slice 1: the separation clearance checks of the Return pilot (spec 2026-12-11-return-pilot-design.md,
    // roadmap R2 "Separation safety, at any cost"). The booster must never hit the upper stage nor fire its plume at it.
    // Pure code: no Unity or game type, no exception on bad input (a failing result with a reason instead).
    //
    // Frame and units: the booster frame, metres and m/s. "Position" is the upper stage position relative to the
    // booster (upper minus booster), "velocity" is its rate of change, "acceleration" is the (assumed constant)
    // relative acceleration. The plume direction is the unit vector the booster's plume goes along, from the engines
    // outwards, **as it will be when the engines light** (after the flip); it is held fixed in this frame.

    /// <summary>Thresholds of the clearance checks, with the roadmap defaults. A plain settable bag of numbers.</summary>
    public sealed class ClearanceParams
    {
        /// <summary>Check 1: the upper stage must be at least this far away (m).</summary>
        public double MinDistance = 60.0;
        /// <summary>Check 2: half angle of the plume cone (degrees). Inside the cone means at an angle of at most this.</summary>
        public double PlumeHalfAngleDeg = 20.0;
        /// <summary>Check 2: beyond this distance along any direction the plume is harmless (m).</summary>
        public double PlumeRange = 80.0;
        /// <summary>Check 3: the relative path must never come closer than this (m).</summary>
        public double KeepOutRadius = 40.0;
        /// <summary>Check 3: how far ahead the relative path is predicted (s).</summary>
        public double Horizon = 12.0;
        /// <summary>Sampling step of the predicted path (s); the closest approach is then refined between samples.</summary>
        public double Step = 0.25;
        /// <summary>Delay until the planned ignition (s); the plume cone is also tested on the position predicted then.</summary>
        public double IgnitionDelay = 0.0;

        /// <summary>Null when every number is usable, otherwise a short description of the first bad one.</summary>
        public string Problem()
        {
            if (!Ok(MinDistance) || MinDistance < 0) return "MinDistance must be a finite number >= 0";
            if (!Ok(PlumeHalfAngleDeg) || PlumeHalfAngleDeg < 0 || PlumeHalfAngleDeg > 180) return "PlumeHalfAngleDeg must be in 0..180";
            if (!Ok(PlumeRange) || PlumeRange < 0) return "PlumeRange must be a finite number >= 0";
            if (!Ok(KeepOutRadius) || KeepOutRadius < 0) return "KeepOutRadius must be a finite number >= 0";
            if (!Ok(Horizon) || Horizon < 0) return "Horizon must be a finite number >= 0";
            if (!Ok(Step) || Step <= 0) return "Step must be a finite number > 0";
            if (!Ok(IgnitionDelay) || IgnitionDelay < 0) return "IgnitionDelay must be a finite number >= 0";
            if (Horizon / Step > ClearanceCheck.MaxSamples) return "Horizon / Step is too large";
            return null;
        }

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }

    /// <summary>The outcome of the three clearance checks, with the numbers behind each verdict.</summary>
    public sealed class ClearanceResult
    {
        /// <summary>True when the input (vectors or parameters) was unusable: every verdict is then false.</summary>
        public bool BadInput;

        /// <summary>Check 1: distance now >= MinDistance.</summary>
        public bool DistanceOk;
        /// <summary>Check 2: outside the plume cone now and at the planned ignition.</summary>
        public bool ConeOk;
        /// <summary>Check 3: the predicted relative path stays at least KeepOutRadius away over the horizon.</summary>
        public bool PathOk;
        /// <summary>The three checks all pass (never true on bad input).</summary>
        public bool AllPass;

        /// <summary>Check 1: current distance (m).</summary>
        public double Distance = double.NaN;
        public double MinDistance = double.NaN;

        /// <summary>Check 2 now: the cone verdict on the current position.</summary>
        public bool ConeOkNow;
        /// <summary>Check 2 at the planned ignition: the cone verdict on the predicted position.</summary>
        public bool ConeOkAtIgnition;
        /// <summary>Angle between the plume axis and the upper stage now (degrees; NaN at zero distance).</summary>
        public double ConeAngleNowDeg = double.NaN;
        /// <summary>Same, on the position predicted at the planned ignition.</summary>
        public double ConeAngleAtIgnitionDeg = double.NaN;
        /// <summary>Distance at the planned ignition (m).</summary>
        public double DistanceAtIgnition = double.NaN;
        public double PlumeHalfAngleDeg = double.NaN;
        public double PlumeRange = double.NaN;
        public double IgnitionDelay = double.NaN;

        /// <summary>Check 3: smallest predicted distance over [0, Horizon] (m).</summary>
        public double ClosestApproach = double.NaN;
        /// <summary>Time of that closest approach (s from now).</summary>
        public double ClosestApproachTime = double.NaN;
        public double KeepOutRadius = double.NaN;
        public double Horizon = double.NaN;

        /// <summary>Short English reason of the first failing check (distance, then cone, then path); null when all pass.</summary>
        public string Reason;

        /// <summary>
        /// One line with all three verdicts and their numbers, for the "[Return] clearance: ..." log line and the tab.
        /// Invariant culture.
        /// </summary>
        public string Describe()
        {
            var c = CultureInfo.InvariantCulture;
            if (BadInput) return "BAD INPUT: " + Reason;
            return string.Format(c,
                "{0}; distance {1:0.#} m (min {2:0.#}) {3}; cone {4}/{5} deg now/at ignition, {6:0.#} m at ignition (half angle {7:0.#}, range {8:0.#}) {9}; closest {10:0.#} m at t+{11:0.##} s (keep-out {12:0.#}, horizon {13:0.#} s) {14}",
                AllPass ? "CLEAR" : "NOT CLEAR: " + Reason,
                Distance, MinDistance, DistanceOk ? "ok" : "FAIL",
                Num(ConeAngleNowDeg), Num(ConeAngleAtIgnitionDeg), DistanceAtIgnition, PlumeHalfAngleDeg, PlumeRange, ConeOk ? "ok" : "FAIL",
                ClosestApproach, ClosestApproachTime, KeepOutRadius, Horizon, PathOk ? "ok" : "FAIL");
        }

        static string Num(double v) =>
            double.IsNaN(v) ? "n/a" : v.ToString("0.#", CultureInfo.InvariantCulture);
    }

    public static class ClearanceCheck
    {
        /// <summary>Upper bound on the number of path samples (a larger Horizon / Step is refused as bad input).</summary>
        public const int MaxSamples = 100000;

        /// <summary>
        /// Runs the three checks. Never throws: a NaN or infinite number, a zero-length plume direction or unusable
        /// parameters give BadInput = true, every verdict false and a reason.
        /// </summary>
        /// <param name="relPosition">Upper stage position minus booster position (m).</param>
        /// <param name="relVelocity">Rate of change of that vector (m/s).</param>
        /// <param name="plumeDirection">Direction the plume goes, from the engines outwards (any non-zero length).</param>
        /// <param name="parameters">Thresholds; null for the defaults.</param>
        /// <param name="relAcceleration">Constant relative acceleration (m/s^2); null for none.</param>
        public static ClearanceResult Evaluate(Vec3 relPosition, Vec3 relVelocity, Vec3 plumeDirection,
            ClearanceParams parameters = null, Vec3? relAcceleration = null)
        {
            var p = parameters ?? new ClearanceParams();
            Vec3 acc = relAcceleration ?? Vec3.Zero;

            string bad = BadInputReason(relPosition, relVelocity, plumeDirection, acc, p);
            if (bad != null) return Bad(bad);

            var r = new ClearanceResult
            {
                MinDistance = p.MinDistance,
                PlumeHalfAngleDeg = p.PlumeHalfAngleDeg,
                PlumeRange = p.PlumeRange,
                KeepOutRadius = p.KeepOutRadius,
                Horizon = p.Horizon,
                IgnitionDelay = p.IgnitionDelay,
            };
            Vec3 axis = plumeDirection.Normalized;

            // 1: distance now.
            r.Distance = relPosition.Length;
            r.DistanceOk = r.Distance >= p.MinDistance;

            // 2: the cone, on the position now and on the position predicted at the planned ignition.
            r.ConeOkNow = OutsideCone(axis, relPosition, p, out r.ConeAngleNowDeg);
            Vec3 atIgnition = PositionAt(relPosition, relVelocity, acc, p.IgnitionDelay);
            r.DistanceAtIgnition = atIgnition.Length;
            r.ConeOkAtIgnition = OutsideCone(axis, atIgnition, p, out r.ConeAngleAtIgnitionDeg);
            r.ConeOk = r.ConeOkNow && r.ConeOkAtIgnition;

            // 3: closest approach of the relative path over the horizon.
            r.ClosestApproach = ClosestApproach(relPosition, relVelocity, acc, p.Horizon, p.Step, out r.ClosestApproachTime);
            r.PathOk = r.ClosestApproach >= p.KeepOutRadius;

            if (double.IsNaN(r.Distance) || double.IsNaN(r.DistanceAtIgnition) || double.IsNaN(r.ClosestApproach))
                return Bad("the numbers overflow (values too large)");

            r.AllPass = r.DistanceOk && r.ConeOk && r.PathOk;
            r.Reason = r.AllPass ? null : FirstReason(r, p);
            return r;
        }

        /// <summary>
        /// Would waiting help? Nobody fires and the stages keep drifting (same relative velocity and acceleration, plume
        /// axis held): the earliest time t in [0, searchHorizon] (steps of p.Step) at which all three checks would pass
        /// when evaluated from the state at t, provided the drift up to t never brings the stages closer than the
        /// smaller of the keep-out radius and today's distance (an upper stage that passes through the keep-out zone
        /// on the way is not "clear"). Null when there is no such time or the input is bad. The checks keep their own
        /// Horizon and IgnitionDelay, counted from t.
        /// </summary>
        /// <param name="searchHorizon">How far ahead to look (s); NaN or negative uses p.Horizon.</param>
        public static double? TimeUntilClear(Vec3 relPosition, Vec3 relVelocity, Vec3 plumeDirection,
            ClearanceParams parameters = null, Vec3? relAcceleration = null, double searchHorizon = double.NaN)
        {
            var p = parameters ?? new ClearanceParams();
            Vec3 acc = relAcceleration ?? Vec3.Zero;
            if (BadInputReason(relPosition, relVelocity, plumeDirection, acc, p) != null) return null;
            double window = double.IsNaN(searchHorizon) || searchHorizon < 0 ? p.Horizon : searchHorizon;
            if (double.IsInfinity(window) || window / p.Step > MaxSamples) return null;

            int n = (int)Math.Floor(window / p.Step + 1e-9);
            // Drifting must not mean "passing through first": the path from now to t may never get closer than the
            // smaller of the keep-out radius and the distance now (a stage that is already inside the keep-out
            // radius but moving away is allowed to keep moving away).
            double floor = Math.Min(p.KeepOutRadius, relPosition.Length);
            double floorSq = floor * floor * (1 - 1e-9);
            for (int i = 0; i <= n; i++)
            {
                double t = i * p.Step;
                if (i > 0)
                {
                    double tPrev = (i - 1) * p.Step;
                    double segMin = ClosestApproach(PositionAt(relPosition, relVelocity, acc, tPrev), relVelocity + acc * tPrev, acc,
                        p.Step, p.Step, out _);
                    if (double.IsNaN(segMin) || segMin * segMin < floorSq) return null;
                }
                var res = Evaluate(PositionAt(relPosition, relVelocity, acc, t), relVelocity + acc * t, plumeDirection, p, acc);
                if (res.AllPass) return t;
            }
            return null;
        }

        // ---- internals ----

        static bool OutsideCone(Vec3 axis, Vec3 pos, ClearanceParams p, out double angleDeg)
        {
            double dist = pos.Length;
            angleDeg = Vec3.AngleDegrees(axis, pos);
            if (dist > p.PlumeRange) return true;               // beyond the range the plume is harmless
            if (double.IsNaN(angleDeg)) return false;           // on top of the booster: no direction, never "outside"
            return angleDeg > p.PlumeHalfAngleDeg + 1e-9;   // tiny tolerance: exactly the half angle counts as inside
        }

        static Vec3 PositionAt(Vec3 pos, Vec3 vel, Vec3 acc, double t) =>
            pos + vel * t + acc * (0.5 * t * t);

        static double ClosestApproach(Vec3 pos, Vec3 vel, Vec3 acc, double horizon, double step, out double atTime)
        {
            int n = (int)Math.Floor(horizon / step + 1e-9);
            double bestT = 0, best = pos.LengthSquared;
            for (int i = 1; i <= n; i++)
            {
                double t = i * step, d = PositionAt(pos, vel, acc, t).LengthSquared;
                if (double.IsNaN(d)) { atTime = double.NaN; return double.NaN; }   // overflow in the prediction
                if (d < best) { best = d; bestT = t; }
            }
            // The horizon itself, when it is not a multiple of the step.
            double dEnd = PositionAt(pos, vel, acc, horizon).LengthSquared;
            if (double.IsNaN(dEnd)) { atTime = double.NaN; return double.NaN; }
            if (dEnd < best) { best = dEnd; bestT = horizon; }

            // Refine around the best sample (golden-section search, the path is smooth between two samples).
            double lo = Math.Max(0, bestT - step), hi = Math.Min(horizon, bestT + step);
            const double g = 0.6180339887498949;
            double a = lo, b = hi;
            double c = b - g * (b - a), d2 = a + g * (b - a);
            double fc = PositionAt(pos, vel, acc, c).LengthSquared, fd = PositionAt(pos, vel, acc, d2).LengthSquared;
            for (int k = 0; k < 60 && b - a > 1e-9; k++)
            {
                if (fc < fd) { b = d2; d2 = c; fd = fc; c = b - g * (b - a); fc = PositionAt(pos, vel, acc, c).LengthSquared; }
                else { a = c; c = d2; fc = fd; d2 = a + g * (b - a); fd = PositionAt(pos, vel, acc, d2).LengthSquared; }
            }
            double tm = 0.5 * (a + b), dm = PositionAt(pos, vel, acc, tm).LengthSquared;
            if (dm < best) { best = dm; bestT = tm; }
            atTime = bestT;
            return Math.Sqrt(best);
        }

        static string FirstReason(ClearanceResult r, ClearanceParams p)
        {
            var c = CultureInfo.InvariantCulture;
            if (!r.DistanceOk)
                return string.Format(c, "upper stage too close: {0:0.#} m, minimum {1:0.#} m", r.Distance, p.MinDistance);
            if (!r.ConeOkNow)
                return string.Format(c, "upper stage inside the plume cone now: {0} deg off the plume axis (half angle {1:0.#}), {2:0.#} m away (range {3:0.#} m)",
                    Num(r.ConeAngleNowDeg), p.PlumeHalfAngleDeg, r.Distance, p.PlumeRange);
            if (!r.ConeOkAtIgnition)
                return string.Format(c, "upper stage would be inside the plume cone at ignition (t+{0:0.##} s): {1} deg off the plume axis (half angle {2:0.#}), {3:0.#} m away (range {4:0.#} m)",
                    p.IgnitionDelay, Num(r.ConeAngleAtIgnitionDeg), p.PlumeHalfAngleDeg, r.DistanceAtIgnition, p.PlumeRange);
            return string.Format(c, "predicted path comes within {0:0.#} m of the upper stage at t+{1:0.##} s, keep-out radius {2:0.#} m",
                r.ClosestApproach, r.ClosestApproachTime, p.KeepOutRadius);
        }

        static string Num(double v) =>
            double.IsNaN(v) ? "n/a" : v.ToString("0.#", CultureInfo.InvariantCulture);

        static string BadInputReason(Vec3 pos, Vec3 vel, Vec3 plume, Vec3 acc, ClearanceParams p)
        {
            if (!pos.IsFinite) return "upper stage position is not a finite vector";
            if (!vel.IsFinite) return "upper stage velocity is not a finite vector";
            if (!acc.IsFinite) return "relative acceleration is not a finite vector";
            if (!plume.IsFinite) return "plume direction is not a finite vector";
            double l = plume.Length;
            if (double.IsNaN(l) || double.IsInfinity(l) || l <= 0 || plume.Normalized.LengthSquared <= 0) return "plume direction has zero length";
            string pp = p.Problem();
            if (pp != null) return "bad parameters: " + pp;
            return null;
        }

        static ClearanceResult Bad(string reason) => new ClearanceResult { BadInput = true, Reason = "bad input: " + reason };
    }
}
