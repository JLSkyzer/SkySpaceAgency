using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>A Lift goal as plain numbers: an orbit around a body, and the Δv the upper stack needs to reach it from the cut state
    /// (circularisation included), as the ascent prediction and the transfer search give it. The glue builds the candidate list.</summary>
    public sealed class GoalSpec
    {
        public string Id = "";
        public string Label = "";
        public string BodyName = "";
        /// <summary>The body this one orbits (Kerbol for Kerbin); empty when unknown.</summary>
        public string ParentName = "";
        /// <summary>Semi-major axis of the body's orbit around its parent (m); 0 or NaN when unknown.</summary>
        public double BodySemiMajorAxisM;
        public double BodyRadiusM;
        /// <summary>Altitude of the circular orbit above the body's surface (m).</summary>
        public double OrbitAltitudeM;
        /// <summary>Δv the upper stack needs for this goal from the cut state (m/s).</summary>
        public double NeededDvMps;
        /// <summary>The orbit is around the body the rocket launches from ("an orbit around Kerbin").</summary>
        public bool IsHomeBody;
    }

    public sealed class GoalFallbackParams
    {
        /// <summary>Δv kept in hand beyond a goal's need (m/s).</summary>
        public double ReserveMps = 0;
        /// <summary>A home orbit must clear the atmosphere by this much (m).</summary>
        public double MinHomeClearanceM = 10000;
        /// <summary>The atmosphere depth of the home body (m); 0 without air.</summary>
        public double HomeAtmosphereDepthM = 70000;
        /// <summary>Added to the distance of a goal around another body than the original's.</summary>
        public double OtherBodyPenalty = 1.0;
        /// <summary>The distance of a goal around another body when the two orbits cannot be compared (parent or axis unknown).</summary>
        public double UnknownBodyDistance = 4.0;

        public bool IsValid => Ok(ReserveMps) && Ok(MinHomeClearanceM) && Ok(HomeAtmosphereDepthM) && Ok(OtherBodyPenalty) && Ok(UnknownBodyDistance);
        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }

    public enum FallbackKind
    {
        /// <summary>The inputs were not usable (see <see cref="GoalFallbackResult.Text"/>).</summary>
        BadInput = 0,
        /// <summary>The original goal fits in the Δv left: no fallback is needed.</summary>
        OriginalReachable,
        /// <summary>A lower goal is recommended.</summary>
        Recommended,
        /// <summary>No candidate fits: expending the booster is the only way to the original goal (or to any goal).</summary>
        NothingReachable,
    }

    public sealed class GoalOption
    {
        public GoalSpec Goal;
        public bool Reachable;
        /// <summary>How far this goal is from the original (0 = the same); see <see cref="GoalFallback.Distance"/>.</summary>
        public double Distance;
        /// <summary>Why it was set aside (not reachable, below the atmosphere, not a number); empty when it is reachable.</summary>
        public string Note = "";
    }

    public sealed class GoalFallbackResult
    {
        public FallbackKind Kind;
        /// <summary>The goal the plan recommends (the reachable one nearest to the original); null unless Recommended.</summary>
        public GoalSpec Recommended;
        /// <summary>The nearest reachable orbit around the home body, or null.</summary>
        public GoalSpec BestHomeOrbit;
        /// <summary>The nearest reachable orbit around another body, or null.</summary>
        public GoalSpec NearestOtherBody;
        public readonly List<GoalOption> Considered = new List<GoalOption>();
        public string Text = "";
    }

    /// <summary>The goal to offer when the booster's budget and the upper stack's goal do not fit together (R3.1, the user's decision of
    /// 2026-12-12): of the candidate goals, the ones the upper stack can still reach after the early separation, and the one nearest to the
    /// original. Pure; never throws.
    ///
    /// The rule (an ASSUMPTION until the user sees it in the tab): a candidate is reachable when its Δv plus the reserve fits in the Δv the
    /// upper stack has; a home orbit must also clear the atmosphere by <c>MinHomeClearanceM</c>. The distance to the original goal is
    /// |ln((h + R) / (h0 + R0))| for an orbit around the same body (relative change of the orbit radius), and for another body
    /// <c>OtherBodyPenalty</c> + |ln(a / a0)| where a is the body's semi-major axis around a shared parent (<c>UnknownBodyDistance</c> when
    /// they do not share a known parent). The recommendation is the reachable candidate with the smallest distance; ties go to the home
    /// body, then the higher orbit, then the id. The candidate list is the caller's: typically a ladder of lower orbits around the home body
    /// (see <see cref="LadderAltitudes"/>) and one orbit per body the transfer search finds reachable.</summary>
    public static class GoalFallback
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Evenly spaced orbit altitudes from <paramref name="fromAltitudeM"/> down to <paramref name="minAltitudeM"/>, highest first, the original
        /// altitude left out. <paramref name="steps"/> values (fewer when the range is empty). Empty for a bad input.</summary>
        public static List<double> LadderAltitudes(double fromAltitudeM, double minAltitudeM, int steps)
        {
            var list = new List<double>();
            if (IsBad(fromAltitudeM) || IsBad(minAltitudeM) || steps < 1 || fromAltitudeM <= minAltitudeM) return list;
            double step = (fromAltitudeM - minAltitudeM) / steps;
            for (int i = 1; i <= steps; i++) list.Add(fromAltitudeM - step * i);
            return list;
        }

        /// <summary>The distance between two goals (0 = the same orbit); NaN when a number needed for it is missing.</summary>
        public static double Distance(GoalSpec original, GoalSpec candidate, GoalFallbackParams parameters = null)
        {
            parameters = parameters ?? new GoalFallbackParams();
            if (original == null || candidate == null) return double.NaN;
            if (string.Equals(original.BodyName, candidate.BodyName, StringComparison.OrdinalIgnoreCase))
            {
                double r0 = original.BodyRadiusM + original.OrbitAltitudeM, r1 = candidate.BodyRadiusM + candidate.OrbitAltitudeM;
                if (IsBad(r0) || IsBad(r1) || r0 <= 0 || r1 <= 0) return double.NaN;
                return Math.Abs(Math.Log(r1 / r0));
            }
            bool comparable = !string.IsNullOrEmpty(original.ParentName)
                              && string.Equals(original.ParentName, candidate.ParentName, StringComparison.OrdinalIgnoreCase)
                              && !IsBad(original.BodySemiMajorAxisM) && original.BodySemiMajorAxisM > 0
                              && !IsBad(candidate.BodySemiMajorAxisM) && candidate.BodySemiMajorAxisM > 0;
            double spread = comparable ? Math.Abs(Math.Log(candidate.BodySemiMajorAxisM / original.BodySemiMajorAxisM)) : parameters.UnknownBodyDistance;
            return parameters.OtherBodyPenalty + spread;
        }

        /// <summary>The fallback for an upper stack holding <paramref name="upperAvailableDvMps"/> after the early separation.</summary>
        public static GoalFallbackResult Choose(GoalSpec original, double upperAvailableDvMps, IList<GoalSpec> candidates, GoalFallbackParams parameters = null)
        {
            parameters = parameters ?? new GoalFallbackParams();
            var result = new GoalFallbackResult();
            if (original == null || IsBad(original.NeededDvMps) || original.NeededDvMps < 0)
            { result.Text = "the original goal has no valid Δv"; return result; }
            if (IsBad(upperAvailableDvMps) || upperAvailableDvMps < 0)
            { result.Text = "the upper stack's Δv is not a valid number"; return result; }
            if (!parameters.IsValid) { result.Text = "the fallback settings are not valid numbers"; return result; }

            if (original.NeededDvMps + parameters.ReserveMps <= upperAvailableDvMps)
            {
                result.Kind = FallbackKind.OriginalReachable;
                result.Text = string.Format(Inv, "The original goal needs {0:0} m/s and the upper stack has {1:0} m/s: no lower goal is needed.",
                    original.NeededDvMps, upperAvailableDvMps);
                return result;
            }

            GoalOption best = null, bestHome = null, bestOther = null;
            if (candidates != null)
            {
                foreach (GoalSpec c in candidates)
                {
                    var option = new GoalOption { Goal = c, Distance = double.NaN };
                    result.Considered.Add(option);
                    if (c == null) { option.Note = "empty candidate"; continue; }
                    if (IsBad(c.NeededDvMps) || c.NeededDvMps < 0) { option.Note = "its Δv is not a valid number"; continue; }
                    double distance = Distance(original, c, parameters);
                    option.Distance = distance;
                    if (IsBad(distance)) { option.Note = "it cannot be compared with the original goal"; continue; }
                    if (c.IsHomeBody && parameters.HomeAtmosphereDepthM > 0 && c.OrbitAltitudeM < parameters.HomeAtmosphereDepthM + parameters.MinHomeClearanceM)
                    {
                        option.Note = string.Format(Inv, "an orbit at {0:0} km is not clear of the atmosphere ({1:0} km + {2:0} km)",
                            c.OrbitAltitudeM / 1000.0, parameters.HomeAtmosphereDepthM / 1000.0, parameters.MinHomeClearanceM / 1000.0);
                        continue;
                    }
                    if (c.NeededDvMps + parameters.ReserveMps > upperAvailableDvMps)
                    {
                        option.Note = string.Format(Inv, "needs {0:0} m/s, the upper stack has {1:0} m/s", c.NeededDvMps, upperAvailableDvMps);
                        continue;
                    }
                    option.Reachable = true;
                    if (Better(option, best)) best = option;
                    if (c.IsHomeBody) { if (Better(option, bestHome)) bestHome = option; }
                    else if (Better(option, bestOther)) bestOther = option;
                }
            }

            if (best == null)
            {
                result.Kind = FallbackKind.NothingReachable;
                result.Text = string.Format(Inv, "No lower goal fits: the original needs {0:0} m/s and the upper stack has {1:0} m/s. Only expending the booster reaches a goal.",
                    original.NeededDvMps, upperAvailableDvMps);
                return result;
            }
            result.Kind = FallbackKind.Recommended;
            result.Recommended = best.Goal;
            result.BestHomeOrbit = bestHome?.Goal;
            result.NearestOtherBody = bestOther?.Goal;
            result.Text = string.Format(Inv, "The original goal needs {0:0} m/s and the upper stack has {1:0} m/s. Recommended: {2} (needs {3:0} m/s).",
                original.NeededDvMps, upperAvailableDvMps, string.IsNullOrEmpty(best.Goal.Label) ? best.Goal.Id : best.Goal.Label, best.Goal.NeededDvMps);
            return result;
        }

        // The smaller distance wins; a tie goes to the home body, then the higher orbit, then the smaller id (so the answer never depends on list order).
        static bool Better(GoalOption a, GoalOption b)
        {
            if (b == null) return true;
            const double Tie = 1e-9;
            if (a.Distance < b.Distance - Tie) return true;
            if (a.Distance > b.Distance + Tie) return false;
            if (a.Goal.IsHomeBody != b.Goal.IsHomeBody) return a.Goal.IsHomeBody;
            if (a.Goal.OrbitAltitudeM != b.Goal.OrbitAltitudeM) return a.Goal.OrbitAltitudeM > b.Goal.OrbitAltitudeM;
            return string.CompareOrdinal(a.Goal.Id, b.Goal.Id) < 0;
        }

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);
    }
}
