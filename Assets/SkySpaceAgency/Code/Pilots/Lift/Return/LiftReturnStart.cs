using System;
using SkySpaceAgency.Return;

namespace SkySpaceAgency.Lift
{
    /// <summary>What the Lift's start learned from the return plan (R3.2).</summary>
    public sealed class LiftReturnStartOutcome
    {
        /// <summary>The option was on and the plan ran (or tried to).</summary>
        public bool Planned;
        /// <summary>The plan, or null (option off, no place, a read that failed).</summary>
        public LiftReturnPlanResult Plan;
        /// <summary>Why the run must not start, or null. Only ever set when the option is on.</summary>
        public string Refusal;
    }

    /// <summary>The gate of the Lift's start check, apart from the game so a test can pin it: with the option off NOTHING is read (neither the
    /// place nor the vessel) and nothing is logged, so Lift starts exactly as it did before the plan existed. Every failure of the plan is caught
    /// here and logged: the run then goes on as it always did.</summary>
    public static class LiftReturnStart
    {
        /// <param name="optionOn">The persisted option lift.plan_return.</param>
        /// <param name="readPlace">The chosen return place of the active vessel, or null; called only when the option is on.</param>
        /// <param name="plan">The plan for that place; called only when there is one.</param>
        /// <param name="log">The sink for the log lines (called only when the option is on).</param>
        /// <param name="airborne">The vessel is already flying: the plan never refuses then (the booster may be gone already, and a
        /// stopped ascent has to be startable again).</param>
        public static LiftReturnStartOutcome Run(bool optionOn, Func<ReturnPlace> readPlace, Func<ReturnPlace, LiftReturnPlanResult> plan, Action<string> log, bool airborne = false)
        {
            var outcome = new LiftReturnStartOutcome();
            if (!optionOn) return outcome;
            outcome.Planned = true;
            ReturnPlace place;
            try
            {
                place = readPlace();
            }
            catch (Exception e)
            {
                Say(log, "return plan: the return place could not be read (" + e.GetType().Name + ": " + e.Message + "); Lift starts as usual");
                return outcome;
            }
            if (place == null)
            {
                Say(log, "return plan: no return place is chosen for this vessel (Return tab); nothing to plan, Lift starts as usual");
                return outcome;
            }
            try
            {
                outcome.Plan = plan(place);
            }
            catch (Exception e)
            {
                Say(log, "return plan: failed (" + e.GetType().Name + ": " + e.Message + "); Lift starts as usual");
                return outcome;
            }
            if (outcome.Plan == null) return outcome;
            foreach (string line in outcome.Plan.Lines) Say(log, line);
            outcome.Refusal = outcome.Plan.RefusalText;
            if (outcome.Refusal != null && airborne)
            {
                Say(log, "return plan: the vessel is already flying, Lift starts anyway (" + outcome.Refusal + ")");
                outcome.Refusal = null;
            }
            else if (outcome.Refusal != null) Say(log, "return plan: the start is refused: " + outcome.Refusal);
            return outcome;
        }

        static void Say(Action<string> log, string line)
        {
            try { log?.Invoke(line); }
            catch (Exception) { /* a log sink must never stop a launch */ }
        }
    }
}
