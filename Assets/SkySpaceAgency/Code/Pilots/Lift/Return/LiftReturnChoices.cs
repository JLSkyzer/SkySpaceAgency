using System;
using System.Globalization;
using SkySpaceAgency.Return.Plan;

namespace SkySpaceAgency.Lift
{
    /// <summary>How the three persisted choices of the return plan (lift.plan_return_margin, lift.plan_return_conflict, lift.plan_return_stage) are read
    /// by the plan and the separation (R3.4). Pure and small so a test pins each rule; with lift.plan_return off none of this is called.</summary>
    public static class LiftReturnChoices
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The stage setting's value for "the plan proposes the booster stage".</summary>
        public const int AutoStage = -1;

        /// <summary>The margin on the return budget, percent: the user's decision of 2026-12-12 (15), and the range the tab allows.</summary>
        public const float MarginDefaultPercent = 15f, MarginMinPercent = 5f, MarginMaxPercent = 40f;

        /// <summary>The player's stage for <see cref="BoosterStagePick.Pick"/>, or null for Auto (any negative value).</summary>
        public static int? PlayerStage(int setting) => setting >= 0 ? setting : (int?)null;

        /// <summary>The margin as a fraction of the budget. A number that is not one, or outside the range, gives the nearest allowed value (the default
        /// for NaN): the plan never runs with a margin the tab could not have set.</summary>
        public static double MarginFraction(double percent)
        {
            if (double.IsNaN(percent) || double.IsInfinity(percent)) percent = MarginDefaultPercent;
            percent = Math.Max(MarginMinPercent, Math.Min(MarginMaxPercent, percent));
            return percent / 100.0;
        }

        /// <summary>The plan's parameters for the player's margin and conflict choice (everything else keeps its default, as before R3.4).</summary>
        public static LiftReturnParams Params(double marginPercent, ConflictChoice choice) => new LiftReturnParams
        {
            Conflict = choice,
            Plan = new ReturnPlanParams { MarginFraction = MarginFraction(marginPercent) },
        };

        /// <summary>The apoapsis (whole km) the upper stack flies to when the player chose "recover to the lower goal" and the plan found a conflict
        /// with a recommended lower orbit around the home body that is below the original target; null otherwise, with <paramref name="why"/>
        /// saying which condition failed. Never throws.</summary>
        public static int? LowerGoalKm(ConflictChoice choice, LiftReturnPlanResult result, double originalKm, out string why)
        {
            why = null;
            if (choice != ConflictChoice.RecoverLowerGoal) { why = "the choice is not the lower goal"; return null; }
            if (result == null || result.Verdict == null || result.Verdict.Kind != ReturnPlanVerdictKind.Conflict)
            { why = "the plan found no conflict"; return null; }
            GoalSpec goal = result.FallbackGoal;
            if (goal == null) { why = "the plan has no recommended lower goal"; return null; }
            if (!goal.IsHomeBody) { why = "the recommended goal is around another body, which Lift cannot fly to from here"; return null; }
            double km = goal.OrbitAltitudeM / 1000.0;
            if (double.IsNaN(km) || double.IsInfinity(km) || km < 1) { why = "the recommended lower goal has no usable altitude"; return null; }
            int whole = (int)Math.Round(km, MidpointRounding.AwayFromZero);
            if (double.IsNaN(originalKm) || double.IsInfinity(originalKm) || whole >= originalKm)
            {
                why = string.Format(Inv, "the recommended lower goal ({0} km) is not below the target ({1:0.#} km)", whole, originalKm);
                return null;
            }
            return whole;
        }
    }
}
