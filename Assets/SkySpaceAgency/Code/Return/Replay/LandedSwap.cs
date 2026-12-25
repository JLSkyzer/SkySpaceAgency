using System;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>What to do with a pending booster at the current time (spec section 6).</summary>
    public enum SwapAction
    {
        /// <summary>Nothing yet: before the touchdown (or a replay-only record whose replay is still going).</summary>
        Wait,
        /// <summary>The touchdown time came: destroy the copy if it is still there, create the landed stage.</summary>
        Spawn,
        /// <summary>The record is newer than the game (an older save was loaded): delete it.</summary>
        DropStale,
        /// <summary>A replay-only record whose replay is over: nothing to do, delete it.</summary>
        Finished,
    }

    public static class LandedSwap
    {
        /// <summary>Tolerance when comparing the capture time to the current UT (seconds).</summary>
        public const double StaleSlackS = 1.0;

        public static SwapAction Decide(PendingBooster record, double nowUt)
        {
            if (record == null) return SwapAction.Finished;
            if (record.CaptureUt > nowUt + StaleSlackS) return SwapAction.DropStale;
            if (!record.WillLand) return record.ReplayDone ? SwapAction.Finished : SwapAction.Wait;
            return nowUt >= record.MissionTouchdownUt ? SwapAction.Spawn : SwapAction.Wait;
        }
    }
}
