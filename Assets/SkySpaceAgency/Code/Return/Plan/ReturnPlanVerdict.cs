using System;
using System.Globalization;
using SkySpaceAgency.Return.Pilot;

namespace SkySpaceAgency.Return.Plan
{
    public enum ReturnPlanVerdictKind
    {
        /// <summary>Not checked (the option is off, or something needed was not readable): no claim either way.</summary>
        NotChecked = 0,
        /// <summary>The booster can come back and the upper stack still reaches the goal.</summary>
        Recoverable,
        /// <summary>As Recoverable, but with little room: the cut falls close to the earliest allowed moment, or the upper stack has little spare.</summary>
        RecoverableTight,
        /// <summary>The booster can come back but the upper stack then falls short of the goal.</summary>
        Conflict,
        /// <summary>The booster cannot come back (see <see cref="ReturnPlanVerdict.Reason"/>).</summary>
        NotRecoverable,
    }

    /// <summary>What the player chose for a Conflict (the user's decision of 2026-12-12: recover anyway and warn, with a lower goal on offer,
    /// or expend the booster).</summary>
    public enum ConflictChoice
    {
        /// <summary>Separate early for the booster (budget first); the upper stack may fall short of the original goal.</summary>
        RecoverOriginalGoal = 0,
        /// <summary>Separate early for the booster and fly the upper stack to the recommended lower goal (see <see cref="GoalFallback"/>).</summary>
        RecoverLowerGoal,
        /// <summary>Fly as today and give the booster up.</summary>
        ExpendBooster,
    }

    public sealed class VerdictParams
    {
        /// <summary>A cut within this many seconds of the earliest allowed moment counts as tight.</summary>
        public double TightCutWindowSeconds = 20.0;
        /// <summary>The earliest allowed cut after liftoff (the trigger's MinCutSeconds).</summary>
        public double MinCutSeconds = 20.0;
        /// <summary>An upper stack with less spare than this (m/s) counts as tight.</summary>
        public double TightUpperSpareMps = 50.0;
    }

    /// <summary>The pre-flight verdict of the return plan (R3.1): one word and the numbers behind it.</summary>
    public sealed class ReturnPlanVerdict
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public ReturnPlanVerdictKind Kind = ReturnPlanVerdictKind.NotChecked;
        /// <summary>For NotRecoverable and NotChecked: why. Otherwise empty.</summary>
        public string Reason = "";
        /// <summary>One or two lines for the tab and the log.</summary>
        public string Text = "";
        public SeparationPrediction Prediction;
        public UpperStageResult Upper;
        /// <summary>For a Conflict: how far the upper stack falls short (m/s); else 0.</summary>
        public double ShortfallMps;

        public bool BoosterCanReturn => Kind == ReturnPlanVerdictKind.Recoverable || Kind == ReturnPlanVerdictKind.RecoverableTight || Kind == ReturnPlanVerdictKind.Conflict;

        /// <summary>Whether Lift plans the return (separates early for the booster) under this verdict and choice.
        /// A Conflict plans it unless the player chose to expend the booster; NotChecked and NotRecoverable never do.</summary>
        public bool PlansReturn(ConflictChoice choice)
        {
            switch (Kind)
            {
                case ReturnPlanVerdictKind.Recoverable:
                case ReturnPlanVerdictKind.RecoverableTight:
                    return true;
                case ReturnPlanVerdictKind.Conflict:
                    return choice != ConflictChoice.ExpendBooster;
                default:
                    return false;
            }
        }

        public static ReturnPlanVerdict NotChecked(string reason) => new ReturnPlanVerdict
        {
            Kind = ReturnPlanVerdictKind.NotChecked, Reason = reason ?? "", Text = "Not checked: " + (reason ?? "no reason given") + ".",
        };

        /// <summary>The verdict from the expected separation and the upper stack's check. <paramref name="upper"/> may be null (not checked: a
        /// recoverable booster is then reported as such, with a note). Never throws.</summary>
        public static ReturnPlanVerdict Decide(SeparationPrediction prediction, UpperStageResult upper, VerdictParams parameters = null)
        {
            parameters = parameters ?? new VerdictParams();
            if (prediction == null) return NotChecked("no separation prediction");
            var verdict = new ReturnPlanVerdict { Prediction = prediction, Upper = upper };

            switch (prediction.Outcome)
            {
                case PredictionOutcome.NeverEnough:
                    return Make(verdict, ReturnPlanVerdictKind.NotRecoverable, prediction.Reason, "The booster cannot come back: " + prediction.Reason + ".");
                case PredictionOutcome.NoData:
                case PredictionOutcome.Unclear:
                    return NotChecked(prediction.Reason ?? "the separation could not be predicted");
                case PredictionOutcome.Found:
                    if (prediction.AtCut == null || !prediction.AtCut.IsComputed)
                    {
                        if (prediction.AtCut != null && prediction.AtCut.IsGeometryLost)
                            return Make(verdict, ReturnPlanVerdictKind.NotRecoverable, prediction.AtCut.Reason, "The booster cannot come back: " + prediction.AtCut.Reason);
                        return NotChecked("the plan could not be evaluated at the expected cut");
                    }
                    // A refusal other than "Δv short" (which is the lead's few m/s at the cut): the control source, the landing TWR, bad numbers.
                    foreach (var refusal in prediction.AtCut.Budget.Refusals)
                        if (refusal.Kind != ReturnRefusalKind.DeltaV)
                            return Make(verdict, ReturnPlanVerdictKind.NotRecoverable, refusal.Text, "The booster cannot come back: " + refusal.Text + ".");
                    // At the end of the ascent burn the cut is not timed by the margin, so a short booster is possible there.
                    if (prediction.AtAscentEnd && prediction.AtCut.SlackDv < 0)
                    {
                        string short_ = string.Format(Inv, "it is short by {0:0} m/s when the ascent burn ends", -prediction.AtCut.SlackDv);
                        return Make(verdict, ReturnPlanVerdictKind.NotRecoverable, short_, "The booster cannot come back: " + short_ + ".");
                    }
                    break;
            }

            string where = prediction.Outcome == PredictionOutcome.Found
                ? string.Format(Inv, "The booster is cut about {0:0} s after liftoff{3} (it then holds {1:0} m/s and needs {2:0} m/s).",
                    prediction.CutTimeS, prediction.AtCut.AvailableDv, prediction.AtCut.NeededDv,
                    prediction.AtAscentEnd ? ", when the ascent burn ends" : "")
                : "The booster keeps spare Δv over the whole predicted ascent.";

            if (upper == null)
                return Make(verdict, ReturnPlanVerdictKind.Recoverable, "", where + " The upper stack was not checked.");
            if (!upper.Computed)
                return Make(verdict, ReturnPlanVerdictKind.Recoverable, "", where + " The upper stack could not be checked (" + upper.Text + ").");
            if (!upper.Ok)
            {
                verdict.ShortfallMps = upper.ShortfallMps;
                return Make(verdict, ReturnPlanVerdictKind.Conflict, "", where + " But " + upper.Text + ".");
            }
            bool tightCut = prediction.Outcome == PredictionOutcome.Found
                            && prediction.CutTimeS < parameters.MinCutSeconds + parameters.TightCutWindowSeconds;
            bool tightUpper = upper.SpareMps < parameters.TightUpperSpareMps;
            if (tightCut || tightUpper)
                return Make(verdict, ReturnPlanVerdictKind.RecoverableTight, "", where + " " + Capitalise(upper.Text) + ". Little room: "
                    + (tightCut && tightUpper ? "an early cut and little spare on the upper stack" : tightCut ? "the cut falls close to the earliest allowed moment" : "the upper stack has little spare") + ".");
            return Make(verdict, ReturnPlanVerdictKind.Recoverable, "", where + " " + Capitalise(upper.Text) + ".");
        }

        static ReturnPlanVerdict Make(ReturnPlanVerdict v, ReturnPlanVerdictKind kind, string reason, string text)
        {
            v.Kind = kind; v.Reason = reason ?? ""; v.Text = text ?? "";
            return v;
        }

        static string Capitalise(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
