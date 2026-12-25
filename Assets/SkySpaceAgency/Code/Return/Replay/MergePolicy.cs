using System;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>What the patch on Redux's merge does for one finished booster session (spec 5.1).</summary>
    public enum MergeDecision
    {
        /// <summary>Redux's merge, untouched.</summary>
        ReduxDefault,
        /// <summary>Keep the in-flight copy in the mission, and keep the terminal stage in our own record to appear at its touchdown time.</summary>
        KeepCopyStoreTerminal,
        /// <summary>Keep the in-flight copy for the replay only: the stage is recovered or lost, nothing appears afterwards.</summary>
        KeepCopyReplayOnly,
    }

    public static class MergePolicy
    {
        /// <summary>
        /// The table of spec 5.1. Redux's own merge runs unchanged without a readable flight record, with the replay switched off,
        /// or for an outcome we do not know. Landed and splashed stages are kept for the touchdown swap; recovered and lost ones
        /// only for the replay (Redux still credits the recovered resources: the patch never touches that).
        /// </summary>
        /// <param name="outcome">Redux's outcome name: Landed, Splashed, Recovered, Lost.</param>
        public static MergeDecision Decide(string outcome, bool hasFlightRecord, bool replayEnabled)
        {
            if (!replayEnabled || !hasFlightRecord || string.IsNullOrEmpty(outcome)) return MergeDecision.ReduxDefault;
            if (outcome.Equals("Landed", StringComparison.OrdinalIgnoreCase)
                || outcome.Equals("Splashed", StringComparison.OrdinalIgnoreCase))
                return MergeDecision.KeepCopyStoreTerminal;
            if (outcome.Equals("Recovered", StringComparison.OrdinalIgnoreCase)
                || outcome.Equals("Lost", StringComparison.OrdinalIgnoreCase))
                return MergeDecision.KeepCopyReplayOnly;
            return MergeDecision.ReduxDefault;
        }
    }
}
