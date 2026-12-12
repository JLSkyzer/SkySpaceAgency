using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.Transfer;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>Where the stack is when the booster is cut, for the reachable-apoapsis estimate (inertial numbers, SI).</summary>
    public readonly struct CutFlightState
    {
        public readonly double Mu;                 // m^3/s^2
        public readonly double BodyRadiusM;
        public readonly double RadiusM;            // from the body's centre
        public readonly double SpeedMps;           // inertial
        /// <summary>Angle of the inertial velocity above the local horizontal, degrees (90 = straight up).</summary>
        public readonly double FlightPathAngleDeg;

        public CutFlightState(double mu, double bodyRadiusM, double radiusM, double speedMps, double flightPathAngleDeg)
        {
            Mu = mu; BodyRadiusM = bodyRadiusM; RadiusM = radiusM; SpeedMps = speedMps; FlightPathAngleDeg = flightPathAngleDeg;
        }

        public bool IsValid => Ok(Mu) && Mu > 0 && Ok(BodyRadiusM) && BodyRadiusM > 0 && Ok(RadiusM) && RadiusM >= BodyRadiusM
                               && Ok(SpeedMps) && SpeedMps >= 0 && Ok(FlightPathAngleDeg);

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }

    /// <summary>The upper stack's side of the plan (R3.1): after the booster is cut, do the stages that stay still pay for the rest of
    /// the ascent plus the goal's reserve?</summary>
    public sealed class UpperStageResult
    {
        /// <summary>False when the inputs were not numbers: nothing was decided.</summary>
        public bool Computed;
        public bool Ok;
        /// <summary>Δv of the stages that stay (m/s).</summary>
        public double AvailableMps = double.NaN;
        /// <summary>What the rest of the ascent needs plus the reserve (m/s).</summary>
        public double NeededMps = double.NaN;
        /// <summary>Needed minus available when positive, else 0.</summary>
        public double ShortfallMps = double.NaN;
        /// <summary>Available minus needed when positive, else 0.</summary>
        public double SpareMps = double.NaN;
        /// <summary>When short and a cut state was given: the apoapsis altitude (m) all the Δv in hand could raise it to, in one prograde
        /// burn from the cut state. An UPPER BOUND estimate (no gravity or steering losses, circularisation not counted). NaN when not
        /// short or not given; +Infinity when the burn escapes.</summary>
        public double ReachableApoapsisM = double.NaN;
        public string Text = "";
    }

    public static class UpperStageCheck
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Does <see cref="StageBudget.Check"/> over the stages that stay pass for <paramref name="goalDvAfterCutMps"/> (the ascent's Δv still to
        /// spend after the cut, circularisation included: <c>Result.delta_v_after_cut</c> of the ascent prediction) plus the reserve?
        /// Never throws; a bad number gives <c>Computed = false</c>.</summary>
        public static UpperStageResult Check(IReadOnlyList<StageDv> upperStagesInFiringOrder, double goalDvAfterCutMps, double reserveMps, CutFlightState? cutState = null)
        {
            var result = new UpperStageResult();
            if (upperStagesInFiringOrder == null) { result.Text = "no upper stage list"; return result; }
            if (IsBad(goalDvAfterCutMps) || goalDvAfterCutMps < 0) { result.Text = "the Δv the ascent still needs after the cut is not a valid number"; return result; }
            if (IsBad(reserveMps) || reserveMps < 0) { result.Text = "the goal reserve is not a valid number"; return result; }
            foreach (var s in upperStagesInFiringOrder)
                if (IsBad(s.DeltaVVac)) { result.Text = "a stage of the upper stack has a Δv that is not a number"; return result; }

            BudgetResult budget;
            try { budget = StageBudget.Check(upperStagesInFiringOrder, new[] { goalDvAfterCutMps }, null, reserveMps); }
            catch (Exception) { result.Text = "the upper stage budget could not be evaluated"; return result; }

            result.Computed = true;
            result.AvailableMps = budget.Available;
            result.NeededMps = budget.Needed;
            result.Ok = budget.Ok;
            result.ShortfallMps = Math.Max(0, budget.Needed - budget.Available);
            result.SpareMps = Math.Max(0, budget.Available - budget.Needed);
            if (result.Ok)
            {
                result.Text = string.Format(Inv, "the upper stack has {0:0} m/s for the {1:0} m/s the goal still needs ({2:0} m/s spare)",
                    result.AvailableMps, result.NeededMps, result.SpareMps);
                return result;
            }
            if (cutState.HasValue && cutState.Value.IsValid)
                result.ReachableApoapsisM = ApoapsisAfterDv(cutState.Value, Math.Max(0, budget.Available - reserveMps));
            result.Text = string.Format(Inv, "the upper stack falls {0:0} m/s short (has {1:0} m/s, needs {2:0} m/s)", result.ShortfallMps, result.AvailableMps, result.NeededMps)
                + (IsBad(result.ReachableApoapsisM) && !double.IsPositiveInfinity(result.ReachableApoapsisM) ? ""
                    : double.IsPositiveInfinity(result.ReachableApoapsisM) ? "; with all of it the stack would escape"
                    : string.Format(Inv, "; the Δv in hand could lift the apoapsis to about {0:0} km at best (an upper bound, circularising not counted)", result.ReachableApoapsisM / 1000.0));
            return result;
        }

        /// <summary>The apoapsis altitude (m above the surface) after adding <paramref name="dvMps"/> along the velocity from the cut state,
        /// by energy and angular momentum (no losses). NaN for a bad input; +Infinity when the new orbit is not bound.</summary>
        public static double ApoapsisAfterDv(CutFlightState s, double dvMps)
        {
            if (!s.IsValid || IsBad(dvMps) || dvMps < 0) return double.NaN;
            double v = s.SpeedMps + dvMps;
            double gamma = s.FlightPathAngleDeg * Math.PI / 180.0;
            double h = s.RadiusM * v * Math.Cos(gamma);
            double energy = v * v / 2.0 - s.Mu / s.RadiusM;
            if (energy >= 0) return double.PositiveInfinity;
            double a = -s.Mu / (2.0 * energy);
            double e = Math.Sqrt(Math.Max(0, 1.0 + 2.0 * energy * h * h / (s.Mu * s.Mu)));
            return a * (1.0 + e) - s.BodyRadiusM;
        }

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);
    }
}
