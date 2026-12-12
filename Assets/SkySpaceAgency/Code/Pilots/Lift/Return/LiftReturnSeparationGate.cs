using System;
using SkySpaceAgency.Return.Plan;

namespace SkySpaceAgency.Lift
{
    /// <summary>What the arming of the cut-and-separate sequence decided (R3.3).</summary>
    public readonly struct SeparationArming
    {
        /// <summary>Build the sequence and act during the ascent.</summary>
        public readonly bool Arm;
        /// <summary>One line for the log (why it is armed, or why not); null when nothing is to be said (the option is off).</summary>
        public readonly string Message;

        public SeparationArming(bool arm, string message) { Arm = arm; Message = message; }
    }

    /// <summary>The gate of the in-flight separation (R3.3), pure so a test can pin it: with the option off or no plan, Lift gets no sequence at all
    /// (nothing is read, nothing is logged, no tick costs more than a null check); with a plan, only a verdict that plans the return for the
    /// player's choice, a booster stage that passes the guard once its own command part is allowed, and a valid booster model arm it. Any doubt
    /// does not arm: the failure direction is "no early separation", today's Lift.</summary>
    public static class LiftReturnSeparationGate
    {
        /// <summary>The player's answer to "the booster cannot come back without the upper stage falling short" while the choice has no control yet
        /// (R3.4 binds the tab's choice here). The user's decision of 2026-12-12: recover the booster anyway, and warn.</summary>
        public const ConflictChoice DefaultConflictChoice = ConflictChoice.RecoverOriginalGoal;

        public static SeparationArming Decide(bool optionOn, LiftReturnPlanResult plan, ConflictChoice choice)
        {
            if (!optionOn || plan == null) return new SeparationArming(false, null);
            ReturnPlanVerdict verdict = plan.Verdict;
            if (verdict == null)
                return new SeparationArming(false, "return: not armed: the plan has no verdict");
            if (!verdict.PlansReturn(choice))
            {
                string why = verdict.Kind == ReturnPlanVerdictKind.Conflict
                    ? "the plan is a conflict and the choice is to expend the booster"
                    : "the verdict is " + verdict.Kind + (string.IsNullOrEmpty(verdict.Reason) ? "" : " (" + verdict.Reason + ")");
                return new SeparationArming(false, "return: not armed: " + why + "; Lift flies as usual");
            }
            StageCase booster = plan.Booster;
            if (booster == null || !plan.Pick.HasStage)
                return new SeparationArming(false, "return: not armed: no booster stage was picked");
            if (booster.Model == null || !booster.Model.IsValid)
                return new SeparationArming(false, "return: not armed: the booster model is not valid (" + (booster.Model?.Problem ?? "none") + ")");
            if (booster.ParallelBurn)
                return new SeparationArming(false, "return: not armed: the booster burns together with engines that stay (parallel staging): it cannot be cut alone");
            if (!booster.MayStage)
                return new SeparationArming(false, "return: not armed: stage " + plan.Pick.Stage + " may not be fired for the separation (" +
                    (string.IsNullOrEmpty(booster.MayStageReason) ? "the guard refuses it" : "it would drop " + booster.MayStageReason) + "); the ascent goes on without an early separation");
            if (booster.Candidate.Stage != plan.Pick.Stage)
                return new SeparationArming(false, "return: not armed: the booster read does not match the picked stage");
            return new SeparationArming(true, "return: armed for stage " + plan.Pick.Stage + " (" + verdict.Kind + ", choice " + choice + ")");
        }
    }
}
