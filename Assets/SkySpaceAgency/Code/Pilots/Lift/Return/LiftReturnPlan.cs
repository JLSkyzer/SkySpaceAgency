using System;
using System.Diagnostics;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Plan;
using KSP.Sim.impl;

namespace SkySpaceAgency.Lift
{
    /// <summary>The Lift's return plan for one run (R3.2): built once at the start, only when the option is on and a return place is chosen, then
    /// read-only. It never changes what Lift does: no early cut, no extra staging, no throttle (R3.3 acts on it, R3.4 shows it).
    /// <see cref="Result"/> carries the verdict, the lines, the warnings, the expected separation time and the fallback goal.</summary>
    public sealed class LiftReturnPlan
    {
        /// <summary>The place the plan was made for (its id is what R3.3 carries over to the booster's new vessel id).</summary>
        public string PlaceId { get; private set; } = "";
        public string PlaceName { get; private set; } = "";
        public LiftReturnPlanResult Result { get; private set; }
        /// <summary>Wall-clock time the reads and the plan took (ms): the plan runs on the main thread at the start.</summary>
        public double BuildMilliseconds { get; private set; }

        /// <summary>Builds the plan for the active vessel on the pad. Throws nothing the caller cannot handle: LiftReturnStart catches whatever does.</summary>
        internal static LiftReturnPlan Build(VesselComponent vessel, LiftSettings settings, ReturnPlace place)
        {
            var timer = Stopwatch.StartNew();
            var plan = new LiftReturnPlan { PlaceId = place.Id, PlaceName = place.Name };
            string bodyName = vessel?.mainBody?.Name;
            if (!string.Equals(place.Body, bodyName, StringComparison.OrdinalIgnoreCase))
            {
                plan.Result = new LiftReturnPlanResult
                {
                    Verdict = ReturnPlanVerdict.NotChecked("the chosen place is on " + place.Body + ", the vessel is at " + bodyName),
                    RefusalText = "Return plan: the chosen place (" + place.Name + ") is on " + place.Body + ", the vessel is at " + bodyName + ".",
                };
                plan.Result.Lines.Add("return plan: " + plan.Result.RefusalText);
            }
            else
            {
                LiftReturnInput input = LiftReturnReads.Read(vessel, settings, place, out string problem);
                plan.Result = input != null
                    ? LiftReturnPlanner.Plan(input)
                    : new LiftReturnPlanResult { Verdict = ReturnPlanVerdict.NotChecked(problem) };
                if (input == null) plan.Result.Lines.Add("return plan: " + plan.Result.Verdict.Text);
            }
            timer.Stop();
            plan.BuildMilliseconds = timer.Elapsed.TotalMilliseconds;
            plan.Result.Lines.Insert(0, string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "return plan: place {0} ({1}), built in {2:0} ms", place.Name, place.Id, plan.BuildMilliseconds));
            return plan;
        }
    }
}
