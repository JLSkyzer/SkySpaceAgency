using System;
using SkySpaceAgency.Landing;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>
    /// R2.4: the Return's reads of the Land pilot (game side; the rules are ReturnRelay and ReturnFollow, pure and tested). The start
    /// itself is LandingPilot.StartReturnRelay: it starts Land at its entry guidance with the chosen place as its target, through
    /// the same isRunning setter the Land tab's button uses, so Land's own checks and its own throttle rules apply.
    /// </summary>
    internal static class ReturnToLand
    {
        /// <summary>Where Land is, as the Return's phase strip counts it.</summary>
        public static LandStep StepOf(LandingPilot land)
        {
            if (land == null) return LandStep.Other;
            switch (land.mode)
            {
                case LandingPilot.Mode.AtmoReentry:
                    return land.heat_guard.Active ? LandStep.EntryHeatGuard : LandStep.Entry;
                case LandingPilot.Mode.Brake:
                    return LandStep.LandingBurn;
                case LandingPilot.Mode.TouchDown:
                    return LandStep.FinalDescent;
                default:
                    return LandStep.Other;
            }
        }

        /// <summary>What the follow needs of Land this frame.</summary>
        public static FollowInput ReadFollow(LandingPilot land)
        {
            if (land == null)
                return new FollowInput { Step = LandStep.Other, LandRunning = false, LandError = "the Land pilot is gone" };
            string status = null;
            try { status = land.current_executor?.status_line; }
            catch (Exception) { /* a controller mid-change: no status this frame */ }
            return new FollowInput
            {
                Step = StepOf(land),
                LandRunning = land.isRunning,
                LandedFinish = land.landed_finish,
                LandError = land.last_error,
                LandStatus = status,
            };
        }
    }
}
