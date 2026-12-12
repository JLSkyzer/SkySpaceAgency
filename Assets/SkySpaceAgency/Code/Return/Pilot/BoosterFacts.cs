using System;

namespace SkySpaceAgency.Return.Pilot
{
    // R2.5: what the Return tab shows of the booster itself, filled by the pilot once when a run starts (and at a Start refusal),
    // plus a re-read of the Redux recovery point every 2 s while none has been found. Pure: no game type, nothing throws.
    // Nothing here is invented: a number the game did not give stays unknown (-1 or NaN) and the tab says so or leaves it out.

    /// <summary>What the pilot found when it looked for the booster's recovery point in Redux's Stage Recovery.</summary>
    public enum RecoveryLookup
    {
        /// <summary>Not looked at yet (no Start since the window opened).</summary>
        NotRead,
        /// <summary>Redux's Stage Recovery could not be read (the bridge has no manager, or a name this build does not have).</summary>
        Unavailable,
        /// <summary>Readable, and no recovery point exists for this booster.</summary>
        NoRecord,
        /// <summary>A recovery point of this booster exists (Redux saves one 2 s after a separation).</summary>
        Found,
    }

    public readonly struct BoosterFacts
    {
        /// <summary>The vessel's name in the game, or null.</summary>
        public readonly string VesselName;
        /// <summary>Engines on the vessel as the pilot's engine read counts them; -1 when unknown.</summary>
        public readonly int EngineCount;
        /// <summary>Stages in the vessel's staging list; -1 when unknown.</summary>
        public readonly int StageCount;
        public readonly RecoveryLookup Recovery;
        /// <summary>Mission elapsed time (s) Redux stored with the recovery point; NaN when none or not stored.</summary>
        public readonly double RecoveryMet;
        /// <summary>Redux's status of the recovery point (Ready, Replaying, Landed...), or null.</summary>
        public readonly string RecoveryStatus;

        public BoosterFacts(string vesselName, int engineCount, int stageCount, RecoveryLookup recovery, double recoveryMet, string recoveryStatus)
        {
            VesselName = string.IsNullOrWhiteSpace(vesselName) ? null : vesselName.Trim();
            EngineCount = engineCount < 0 ? -1 : engineCount;
            StageCount = stageCount < 0 ? -1 : stageCount;
            Recovery = recovery;
            RecoveryMet = double.IsNaN(recoveryMet) || double.IsInfinity(recoveryMet) || recoveryMet < 0 ? double.NaN : recoveryMet;
            RecoveryStatus = string.IsNullOrWhiteSpace(recoveryStatus) ? null : recoveryStatus;
        }

        /// <summary>Nothing read yet.</summary>
        public static BoosterFacts None => new BoosterFacts(null, -1, -1, RecoveryLookup.NotRead, double.NaN, null);

        public BoosterFacts WithRecovery(RecoveryLookup recovery, double met, string status) =>
            new BoosterFacts(VesselName, EngineCount, StageCount, recovery, met, status);

        public bool HasVessel => VesselName != null || EngineCount >= 0 || StageCount >= 0;
        public bool HasRecoveryMet => Recovery == RecoveryLookup.Found && !double.IsNaN(RecoveryMet);
    }
}
