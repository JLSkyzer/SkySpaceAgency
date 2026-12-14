using System;
using System.Collections.Generic;
using SkySpaceAgency.Lift;
using UnityEngine;

namespace SkySpaceAgency.AppUI
{
    /// <summary>
    /// What the predicted ascent needs from the body: its radius (m), its gravitational parameter
    /// (m³/s²) and the eastward speed its rotation gives the launch site along the heading (m/s).
    /// </summary>
    public readonly struct AscentBody : IEquatable<AscentBody>
    {
        public readonly double Radius, Mu, SurfaceSpeed;

        public AscentBody(double radius, double mu, double surfaceSpeed)
        {
            Radius = radius;
            Mu = mu;
            SurfaceSpeed = surfaceSpeed;
        }

        /// <summary>Used until the tab knows the vessel's body.</summary>
        public static AscentBody Kerbin => new AscentBody(600000, 3.5316e12, 174.9);

        public bool Equals(AscentBody o) => Radius == o.Radius && Mu == o.Mu && SurfaceSpeed == o.SurfaceSpeed;
        public override bool Equals(object o) => o is AscentBody b && Equals(b);
        public override int GetHashCode() => (Radius, Mu, SurfaceSpeed).GetHashCode();
    }

    /// <summary>
    /// The pure part of the Lift tab's ascent profile: the predicted trajectory of the Guided profile,
    /// the plot's ranges and the downrange of a flown sample. All in km: x is the downrange over the
    /// ground, y the sea-level altitude.
    /// </summary>
    public static class LiftProfileModel
    {
        /// <summary>The thrust-to-weight ratio at lift-off (full throttle) of the rocket the prediction flies.</summary>
        public const float NominalTwr = 1.7f;
        const double ExhaustSpeed = 300 * 9.81, DryMassShare = 0.3;

        /// <summary>The classic LiftAscentPath.compute_elevation, from altitudes in km (degrees above the horizon).</summary>
        public static float Elevation(float altKm, float startKm, float midKm, float endKm) =>
            GuidedAscentRules.Elevation(altKm, startKm, midKm, endKm);

        /// <summary>
        /// The trajectory a Guided launch is expected to follow, from (0, 0) to the apoapsis at the
        /// target altitude (or cut at maxDownrangeKm): the powered climb, pointing where the pitch
        /// program says until the apoapsis reaches the target, then the unpowered coast up to it. The
        /// pitch program only says where the rocket points, not where it goes, so the path is computed
        /// with a nominal rocket (no drag): an estimate, not the vessel's own performance. A rocket too
        /// weak to get there is tried again with more thrust.
        /// </summary>
        public static List<Vector2> PlannedPath(float startKm, float midKm, float endKm, float targetKm, float maxDownrangeKm,
            AscentBody? body = null, float maxThrottle = 1)
        {
            var path = new List<Vector2> { Vector2.zero };
            if (!(targetKm > 0) || float.IsInfinity(targetKm) || !(maxDownrangeKm > 0))
                return path;
            AscentBody b = body ?? AscentBody.Kerbin;
            if (!(b.Radius > 0) || !(b.Mu > 0) || double.IsNaN(b.SurfaceSpeed) || double.IsInfinity(b.SurfaceSpeed))
                b = AscentBody.Kerbin;
            double cap = float.IsNaN(maxThrottle) ? 1 : Math.Max(0.05, Math.Min(1, maxThrottle));
            foreach (double twr in new[] { Math.Max(1.3, NominalTwr * cap), 2.2, 3.0 })
            {
                path = Fly(b, twr, startKm, midKm, endKm, targetKm, out bool reached);
                if (reached) break;
            }
            return Cut(path, maxDownrangeKm);
        }

        // A point mass in the launch plane (polar coordinates, inertial velocity).
        static List<Vector2> Fly(AscentBody b, double twr, float startKm, float midKm, float endKm, float targetKm, out bool reached)
        {
            var points = new List<Vector2> { Vector2.zero };
            reached = false;
            double g0 = b.Mu / (b.Radius * b.Radius);
            double dt = Math.Sqrt(b.Radius / g0) / 800;
            double r = b.Radius, turned = 0, t = 0, vr = 0, vt = b.SurfaceSpeed, spin = b.SurfaceSpeed / b.Radius;
            double mass = 1, thrust = twr * g0, target = targetKm * 1000.0, apRate = 0, x = 0;
            double spacing = Math.Max(0.02, targetKm / 150.0);
            double ap = Apoapsis(b, r, vr, vt);
            bool cut = false;
            for (int i = 0; i < 20000; i++)
            {
                double up = 0, along = 0, throttle = 0;
                if (!cut && ap >= target - Math.Min(50, target * 0.001))
                    cut = true;
                if (!cut)
                {
                    // The pilot's throttle: full until the apoapsis would reach the target in under a second.
                    throttle = apRate > 0 ? Math.Max(0.05, Math.Min(1, (target - ap) / apRate)) : 1;
                    double e = Elevation((float)((r - b.Radius) / 1000), startKm, midKm, endKm) * Math.PI / 180;
                    double accel = thrust * throttle / mass;
                    up = accel * Math.Sin(e);
                    along = accel * Math.Cos(e);
                    mass = Math.Max(DryMassShare, mass - thrust * throttle / ExhaustSpeed * dt);
                }
                vr += (up - b.Mu / (r * r) + vt * vt / r) * dt;
                vt += (along - vr * vt / r) * dt;
                r += vr * dt;
                turned += vt / r * dt;
                t += dt;

                double alt = (r - b.Radius) / 1000;
                if (double.IsNaN(alt) || alt < -0.05)
                    break;
                // Over the ground; never backwards (the body turns away under a long coast).
                x = Math.Max(x, b.Radius * (turned - spin * t) / 1000);

                double next = Apoapsis(b, r, vr, vt);
                if (throttle > 0)
                    apRate = (next - ap) / dt / throttle;
                ap = next;

                var point = new Vector2((float)x, (float)Math.Max(0, alt));
                bool top = cut && (vr <= 0 || alt >= targetKm * 1.02);
                Vector2 last = points[points.Count - 1];
                if (top)
                {
                    if (point.y < last.y) point.y = last.y;
                    points.Add(point);
                    reached = true;
                    break;
                }
                if (Vector2.Distance(point, last) >= spacing)
                    points.Add(point);
            }
            return points;
        }

        static double Apoapsis(AscentBody b, double r, double vr, double vt)
        {
            double energy = (vr * vr + vt * vt) / 2 - b.Mu / r;
            if (energy >= 0)
                return double.PositiveInfinity;
            double h = r * vt;
            double e = Math.Sqrt(Math.Max(0, 1 + 2 * energy * h * h / (b.Mu * b.Mu)));
            return -b.Mu / (2 * energy) * (1 + e) - b.Radius;
        }

        static List<Vector2> Cut(List<Vector2> path, float maxDownrangeKm)
        {
            for (int i = 1; i < path.Count; i++)
                if (path[i].x > maxDownrangeKm)
                {
                    Vector2 a = path[i - 1], c = path[i];
                    path.RemoveRange(i, path.Count - i);
                    path.Add(Vector2.Lerp(a, c, Mathf.InverseLerp(a.x, c.x, maxDownrangeKm)));
                    break;
                }
            return path;
        }

        /// <summary>The widest downrange the plot gives the planned path, in times its altitude range.</summary>
        public const float MaxPlotAspect = 8;

        /// <summary>
        /// The plotted ranges: y up to 12 % over the highest of the target, the planned and flown paths
        /// and the vessel; x at least the classic graph's (y range times the view's aspect), the whole
        /// flown path, and the planned path up to <see cref="MaxPlotAspect"/> times the y range.
        /// </summary>
        public static Vector2 Range(float targetKm, IReadOnlyList<Vector2> flown, Vector2? vessel, float aspect,
            IReadOnlyList<Vector2> planned = null)
        {
            float top = Mathf.Max(1, targetKm), right = 0, plannedRight = 0;
            if (planned != null)
                foreach (var p in planned)
                {
                    top = Mathf.Max(top, p.y);
                    plannedRight = Mathf.Max(plannedRight, p.x);
                }
            if (flown != null)
                foreach (var p in flown)
                {
                    top = Mathf.Max(top, p.y);
                    right = Mathf.Max(right, p.x);
                }
            if (vessel.HasValue)
            {
                top = Mathf.Max(top, vessel.Value.y);
                right = Mathf.Max(right, vessel.Value.x);
            }
            float yMax = top * 1.12f;
            right = Mathf.Max(right, Mathf.Min(plannedRight, yMax * MaxPlotAspect));
            float xMax = Mathf.Max(yMax * Mathf.Clamp(aspect, 0.5f, 4f), right * 1.05f);
            return new Vector2(xMax, yMax);
        }

        /// <summary>The great-circle distance between two points of a body, in km (latitudes and longitudes in degrees).</summary>
        public static float DownrangeKm(double lat0, double lon0, double lat1, double lon1, double radiusM)
        {
            double d2r = Math.PI / 180;
            double p0 = lat0 * d2r, p1 = lat1 * d2r, dp = p1 - p0, dl = (lon1 - lon0) * d2r;
            double a = Math.Sin(dp / 2) * Math.Sin(dp / 2) + Math.Cos(p0) * Math.Cos(p1) * Math.Sin(dl / 2) * Math.Sin(dl / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(Math.Max(0, 1 - a)));
            return (float)(c * radiusM / 1000);
        }

        /// <summary>
        /// Tick values for the altitude axis, from the top: the target, the atmosphere and its half when
        /// it is under the target (the mockup's 100 / 70 / 35 / 0), else two thirds and a third.
        /// </summary>
        public static int[] Ticks(float targetKm, float atmosphereKm = -1)
        {
            int t = Mathf.Max(1, Mathf.RoundToInt(targetKm));
            int a = Mathf.RoundToInt(atmosphereKm);
            if (a > 1 && a < t * 0.95f)
                return new[] { t, a, Mathf.RoundToInt(a / 2f), 0 };
            return new[] { t, Mathf.RoundToInt(t * 2 / 3f), Mathf.RoundToInt(t / 3f), 0 };
        }
    }

    /// <summary>What the Lift timeline reads to fill its current phase. NaN: not known.</summary>
    public struct LiftReadings
    {
        public double AltitudeKm, ApoapsisKm, PeriapsisKm, TargetKm;
        public double AtmosphereKm;       // &lt;= 0: no atmosphere
        public double StartAltitudeKm;    // Guided: the vertical climb ends there
        public bool GravityTurnProfile;
        public double VerticalSpeed, KickSpeed;   // Gravity Turn: the vertical climb ends at that speed
        public double Now, LaunchUT;
    }

    /// <summary>
    /// The Lift pilot's phases as the timeline shows them: LiftPilot.LiftStatus in flight order, the
    /// Ascent split into its vertical climb and its turn, the steps the goal and the settings skip left
    /// out, and the end state of the run.
    /// </summary>
    public static class LiftPhases
    {
        public const string LaunchWindow = "Launch window", VerticalClimb = "Vertical climb", GravityTurn = "Gravity turn",
            Coast = "Coast to Ap", FineTuning = "Fine tuning", Circularize = "Circularize", InOrbit = "In orbit",
            ApSet = "Ap set", PlaneTrim = "Plane trim", Handoff = "Hand-over";

        public static List<string> Steps(LiftGoal goal, bool adjust, bool autoCircularize)
        {
            var steps = new List<string>();
            if (goal != LiftGoal.Orbit) steps.Add(LaunchWindow);
            steps.Add(VerticalClimb);
            steps.Add(GravityTurn);
            steps.Add(Coast);
            if (adjust) steps.Add(FineTuning);
            bool circularize = LiftGoalRules.CircularizationForced(goal) || autoCircularize;
            if (circularize) steps.Add(Circularize);
            if (goal == LiftGoal.PrepareTransfer) steps.Add(PlaneTrim);
            else if (goal == LiftGoal.Rendezvous) steps.Add(Handoff);
            else steps.Add(circularize ? InOrbit : ApSet);
            return steps;
        }

        /// <summary>
        /// The lit step. Off: the last one after a run that ended well, the first otherwise. A step the
        /// list does not hold (Adjust with fine tuning off) lights the one before it.
        /// </summary>
        public static int Index(IReadOnlyList<string> steps, LiftPilot.LiftStatus status, bool verticalClimb, bool endedOk)
        {
            if (steps == null || steps.Count == 0) return 0;
            string name;
            switch (status)
            {
                case LiftPilot.LiftStatus.WaitLaunch: name = LaunchWindow; break;
                case LiftPilot.LiftStatus.Ascent: name = verticalClimb ? VerticalClimb : GravityTurn; break;
                case LiftPilot.LiftStatus.Coasting: name = Coast; break;
                case LiftPilot.LiftStatus.Adjust: name = FineTuning; break;
                case LiftPilot.LiftStatus.Circularize: name = Circularize; break;
                case LiftPilot.LiftStatus.PlaneTrim: name = PlaneTrim; break;
                case LiftPilot.LiftStatus.Handoff: name = Handoff; break;
                default: return endedOk ? steps.Count - 1 : 0;
            }
            int i = IndexOf(steps, name);
            if (i < 0 && status == LiftPilot.LiftStatus.Adjust) i = IndexOf(steps, Coast);
            return Mathf.Max(0, i);
        }

        /// <summary>
        /// How far through the step the flight is, from what ends that step: the launch time, the
        /// altitude or speed ending the vertical climb, the apoapsis the climb is after, the top of
        /// the atmosphere for the coast, the periapsis raised by the circularization. 0 where nothing
        /// says (plane trim, hand-over, the end states).
        /// </summary>
        public static float Progress(PhaseProgress progress, string key, string step, in LiftReadings r)
        {
            switch (step)
            {
                case LaunchWindow:
                    return progress.Toward(key, r.Now, r.LaunchUT);
                case VerticalClimb:
                    return r.GravityTurnProfile
                        ? progress.Set(key, r.VerticalSpeed / r.KickSpeed)
                        : progress.Set(key, r.AltitudeKm / r.StartAltitudeKm);
                case GravityTurn:
                case FineTuning:
                    return progress.Toward(key, r.ApoapsisKm, r.TargetKm);
                case Coast:
                    return r.AtmosphereKm > 0 ? progress.Toward(key, r.AltitudeKm, r.AtmosphereKm) : progress.Set(key, 0);
                case Circularize:
                    return progress.Toward(key, r.PeriapsisKm, r.ApoapsisKm);
                default:
                    return progress.Set(key, 0);
            }
        }

        static int IndexOf(IReadOnlyList<string> steps, string name)
        {
            for (int i = 0; i < steps.Count; i++)
                if (steps[i] == name) return i;
            return -1;
        }

        /// <summary>The Guided ascent climbs straight up below its 90° altitude; Gravity Turn says so in its Phase row.</summary>
        public static bool IsVerticalClimb(AscentProfile profile, float altitudeKm, int startAltitudeKm, string gravityTurnPhase) =>
            profile == AscentProfile.GravityTurn
                ? gravityTurnPhase == null || gravityTurnPhase == "VerticalRise"
                : altitudeKm < startAltitudeKm;
    }
}
