using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>What the heat policy (the game's heat difficulty, the same <c>GameHeatPolicy</c> as Land) said about the entry.</summary>
    public enum ReturnHeatVerdict
    {
        /// <summary>Heat is harmless in this game (off, or destruction off): no heat refusal, and no entry burn is bought for it.</summary>
        NotJudged = 0,
        /// <summary>Heat is judged and the predicted peak is under the limit.</summary>
        Safe,
        /// <summary>Heat is judged and the predicted peak is over the limit even with the planned entry burn.</summary>
        OverLimit,
    }

    public enum ReturnRefusalKind
    {
        InvalidInput,
        DeltaV,
        Twr,
        NoControlSource,
        NoRecoveryComputer,
        Heat,
    }

    /// <summary>One reason the booster cannot make it, with its numbers in the text.</summary>
    public readonly struct ReturnRefusal
    {
        public readonly ReturnRefusalKind Kind;
        public readonly string Text;
        public ReturnRefusal(ReturnRefusalKind kind, string text) { Kind = kind; Text = text ?? ""; }
        public override string ToString() => Text;
    }

    /// <summary>Everything the budget needs, as plain numbers (m/s, ratios). Defaults are the roadmap's.</summary>
    public class ReturnBudgetInput
    {
        /// <summary>Boostback or forward burn, m/s. 0 for the no-boostback case.</summary>
        public double BoostbackDv;
        /// <summary>Entry burn, m/s. 0 when the heat policy says heat is harmless or the burn is skipped.</summary>
        public double EntryBurnDv;
        /// <summary>Landing burn, m/s.</summary>
        public double LandingDv;
        /// <summary>Safety margin added on top of the sum, as a fraction of it.</summary>
        public double MarginFraction = 0.10;
        /// <summary>The booster's Δv at the moment of the check, m/s.</summary>
        public double AvailableDv;
        /// <summary>Maximum thrust over weight at the landing mass.</summary>
        public double ThrustToWeightAtLanding;
        public double MinLandingTwr = 1.2;
        public bool HasControlSource;
        /// <summary>Set by the caller from the R1b rules.</summary>
        public bool HasRecoveryComputer;
        /// <summary>When true, no recovery computer is a refusal.</summary>
        public bool RequireRecoveryComputer;
        public ReturnHeatVerdict Heat = ReturnHeatVerdict.NotJudged;
        /// <summary>Predicted peak heat as a fraction of the maximum temperature (0.84 = 84 %). Read only when judged.</summary>
        public double HeatPeakRatio;
        /// <summary>The limit the peak is judged against (0.70 = 70 %).</summary>
        public double HeatLimit = 0.70;
        /// <summary>Free text for the tab (why the entry burn is skipped, for instance). Never parsed.</summary>
        public string HeatNote = "";
    }

    /// <summary>The budget and its verdict.</summary>
    public class ReturnBudgetResult
    {
        /// <summary>Boostback + entry + landing, without the margin. NaN when an input is bad.</summary>
        public double SumDv = double.NaN;
        /// <summary>The margin in m/s (sum x fraction).</summary>
        public double MarginDv = double.NaN;
        /// <summary>Sum + margin: what the booster must hold at the separation.</summary>
        public double NeededDv = double.NaN;
        /// <summary>What the upper stage plan must leave the booster: the same as <see cref="NeededDv"/>.</summary>
        public double KeepDv => NeededDv;
        public double AvailableDv = double.NaN;
        /// <summary>Needed minus available when positive, else 0. NaN when an input is bad.</summary>
        public double ShortDv = double.NaN;
        /// <summary>True when there is no refusal.</summary>
        public bool Feasible;
        /// <summary>True when the heat policy said heat is harmless, so no heat refusal was made.</summary>
        public bool HeatSkipped;
        public string HeatNote = "";
        public readonly List<ReturnRefusal> Refusals = new List<ReturnRefusal>();

        /// <summary>The refusal texts, in order.</summary>
        public List<string> Reasons()
        {
            var list = new List<string>(Refusals.Count);
            foreach (var r in Refusals) list.Add(r.Text);
            return list;
        }

        public bool Has(ReturnRefusalKind kind)
        {
            foreach (var r in Refusals) if (r.Kind == kind) return true;
            return false;
        }
    }

    /// <summary>The return budget (R2 "before starting", R3 "return budget") and the separation helper. Pure; nothing throws.</summary>
    public static class ReturnBudget
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        const string DeltaV = "Δv";
        /// <summary>A shortfall below this (m/s, under what any text shows) counts as none.</summary>
        const double ShortToleranceMps = 0.005;

        /// <summary>The heat verdict from a predicted peak and a limit (both as fractions of the maximum temperature).
        /// Bad numbers give OverLimit: an unknown heat is never called safe.</summary>
        public static ReturnHeatVerdict HeatVerdictFor(double peakRatio, double limit)
        {
            if (IsBad(peakRatio) || IsBad(limit)) return ReturnHeatVerdict.OverLimit;
            return peakRatio > limit ? ReturnHeatVerdict.OverLimit : ReturnHeatVerdict.Safe;
        }

        public static ReturnBudgetResult Evaluate(ReturnBudgetInput input)
        {
            var result = new ReturnBudgetResult();
            if (input == null)
            {
                result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.InvalidInput, "No budget input."));
                return result;
            }

            result.HeatNote = input.HeatNote ?? "";
            result.HeatSkipped = input.Heat == ReturnHeatVerdict.NotJudged;
            result.AvailableDv = input.AvailableDv;

            // Bad numbers are named and stop the sums; the checks that do not need them still run.
            bool dvOk = true;
            dvOk &= CheckNonNegative(result, "boostback " + DeltaV, input.BoostbackDv);
            dvOk &= CheckNonNegative(result, "entry burn " + DeltaV, input.EntryBurnDv);
            dvOk &= CheckNonNegative(result, "landing burn " + DeltaV, input.LandingDv);
            dvOk &= CheckNonNegative(result, "margin fraction", input.MarginFraction);
            dvOk &= CheckNonNegative(result, "available " + DeltaV, input.AvailableDv);
            bool twrOk = CheckNonNegative(result, "thrust to weight", input.ThrustToWeightAtLanding)
                         & CheckNonNegative(result, "minimum landing thrust to weight", input.MinLandingTwr);

            if (dvOk)
            {
                result.SumDv = input.BoostbackDv + input.EntryBurnDv + input.LandingDv;
                result.MarginDv = result.SumDv * input.MarginFraction;
                result.NeededDv = result.SumDv + result.MarginDv;
                double gap = result.NeededDv - input.AvailableDv;
                // Float noise (620 x 1.1 is 682.0000000000001) must not make "exactly enough" a refusal.
                result.ShortDv = gap > ShortToleranceMps ? gap : 0;
                if (result.ShortDv > 0)
                    result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.DeltaV, string.Format(Inv,
                        "{0} short by {1:0} m/s (need {2:0}, have {3:0})", DeltaV, result.ShortDv, result.NeededDv, input.AvailableDv)));
            }

            if (twrOk && input.ThrustToWeightAtLanding < input.MinLandingTwr)
                result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.Twr, string.Format(Inv,
                    "TWR {0:0.0} below {1:0.0} at landing", input.ThrustToWeightAtLanding, input.MinLandingTwr)));

            if (!input.HasControlSource)
                result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.NoControlSource, "no control source"));

            if (input.RequireRecoveryComputer && !input.HasRecoveryComputer)
                result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.NoRecoveryComputer, "no recovery computer"));

            if (input.Heat != ReturnHeatVerdict.NotJudged)
            {
                if (IsBad(input.HeatPeakRatio) || input.HeatPeakRatio < 0 || IsBad(input.HeatLimit) || input.HeatLimit <= 0)
                    result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.InvalidInput, "invalid heat numbers (peak or limit)"));
                else if (input.Heat == ReturnHeatVerdict.OverLimit)
                    result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.Heat, string.Format(Inv,
                        "heat {0:0} % over the {1:0} % limit", input.HeatPeakRatio * 100, input.HeatLimit * 100)));
            }

            result.Feasible = result.Refusals.Count == 0;
            return result;
        }

        static bool CheckNonNegative(ReturnBudgetResult result, string what, double value)
        {
            if (!IsBad(value) && value >= 0) return true;
            result.Refusals.Add(new ReturnRefusal(ReturnRefusalKind.InvalidInput, "invalid " + what + " (" + value.ToString(Inv) + ")"));
            return false;
        }

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);

        /// <summary>The separation helper used by Lift (R3): the first time in [<paramref name="from"/>, <paramref name="to"/>] at which the
        /// booster's available Δv, <paramref name="availableDvAt"/>(t), equals <paramref name="neededDv"/>; null when it never does.
        /// Works whether the function falls (fuel burnt by the stack) or rises. The window is scanned in <paramref name="samples"/> steps
        /// for the first sign change of (available - needed), then bisected, so on a function that is not monotone it is the first
        /// crossing the scan sees: two crossings closer than one step can be missed. A sample where the function is not a finite number
        /// (or throws) is skipped and no crossing is claimed across it. Never throws.</summary>
        public static double? FirstTimeAvailableEquals(Func<double, double> availableDvAt, double neededDv, double from, double to,
            int samples = 256, double toleranceSeconds = 0.01)
        {
            if (availableDvAt == null || IsBad(neededDv) || neededDv < 0 || IsBad(from) || IsBad(to) || to < from) return null;
            if (samples < 1) samples = 1;
            if (samples > 100000) samples = 100000;
            if (IsBad(toleranceSeconds) || toleranceSeconds <= 0) toleranceSeconds = 0.01;

            double step = (to - from) / samples;
            double prevT = double.NaN, prevDiff = double.NaN;
            for (int i = 0; i <= samples; i++)
            {
                double t = i == samples ? to : from + step * i;
                double diff = Diff(availableDvAt, t, neededDv);
                if (IsBad(diff)) { prevT = double.NaN; continue; }
                if (diff == 0) return t;
                if (!IsBad(prevT) && (prevDiff < 0) != (diff < 0))
                    return Bisect(availableDvAt, neededDv, prevT, prevDiff, t, toleranceSeconds);
                prevT = t; prevDiff = diff;
            }
            return null;
        }

        static double Bisect(Func<double, double> f, double needed, double lo, double loDiff, double hi, double tolerance)
        {
            for (int i = 0; i < 100 && hi - lo > tolerance; i++)
            {
                double mid = lo + (hi - lo) / 2;
                double d = Diff(f, mid, needed);
                if (IsBad(d)) break; // the bracket held finite values at both ends; a hole inside is left as the answer's error bar
                if (d == 0) return mid;
                if ((d < 0) == (loDiff < 0)) { lo = mid; loDiff = d; } else hi = mid;
            }
            return lo + (hi - lo) / 2;
        }

        static double Diff(Func<double, double> f, double t, double needed)
        {
            try { return f(t) - needed; }
            catch (Exception) { return double.NaN; }
        }
    }
}
