using System;
using System.Collections.Generic;
using SkySpaceAgency.Bridge;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>
    /// Which of Redux's Stage Recovery records belong to a booster (pure choice, so it is tested; the game read is
    /// ClearanceReads.LookupBooster). A record's VesselGuid is the booster's GUID; the newest capture wins.
    /// </summary>
    public static class BoosterRecordPick
    {
        /// <summary>The newest record of the booster whatever its parent, or null.</summary>
        public static BridgeRecord Newest(IReadOnlyList<BridgeRecord> records, string boosterId)
        {
            string want = UpperStagePick.Normalize(boosterId);
            if (want == null || records == null) return null;
            BridgeRecord found = null;
            double newest = double.NegativeInfinity;
            foreach (BridgeRecord r in records)
            {
                if (r == null || UpperStagePick.Normalize(r.VesselGuid) != want) continue;
                double t = double.IsNaN(r.CapturedUT) ? double.NegativeInfinity : r.CapturedUT;
                if (found == null || t >= newest) { found = r; newest = t; }
            }
            return found;
        }

        /// <summary>The parent GUID of the booster's newest record that has one (the upper stage's), or null.</summary>
        public static string NewestParent(IReadOnlyList<BridgeRecord> records, string boosterId)
        {
            string want = UpperStagePick.Normalize(boosterId);
            if (want == null || records == null) return null;
            string found = null;
            double newest = double.NegativeInfinity;
            foreach (BridgeRecord r in records)
            {
                if (r == null || UpperStagePick.Normalize(r.VesselGuid) != want || string.IsNullOrEmpty(r.ParentVesselGuid)) continue;
                double t = double.IsNaN(r.CapturedUT) ? double.NegativeInfinity : r.CapturedUT;
                if (found == null || t >= newest) { found = r.ParentVesselGuid; newest = t; }
            }
            return found;
        }

        /// <summary>The recovery facts of a booster for the tab: what the newest record says, or why there is none.</summary>
        public static RecoveryLookup Describe(bool available, BridgeRecord newest, out double met, out string status)
        {
            met = double.NaN;
            status = null;
            if (!available) return RecoveryLookup.Unavailable;
            if (newest == null) return RecoveryLookup.NoRecord;
            if (newest.CapturedMET.HasValue) met = newest.CapturedMET.Value;
            status = newest.Status == BridgeStatus.Unknown ? null : newest.Status.ToString();
            return RecoveryLookup.Found;
        }
    }
}
