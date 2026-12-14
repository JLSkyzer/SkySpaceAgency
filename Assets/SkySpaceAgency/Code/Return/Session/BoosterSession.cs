using System;
using System.Collections.Generic;
using SkySpaceAgency.Bridge;

namespace SkySpaceAgency.Return.Session
{
    /// <summary>What the flow of a booster's return asks for now.</summary>
    public enum BoosterAction
    {
        None,
        /// <summary>Redux has saved the booster: pause, so the player can take it.</summary>
        PauseAtSave,
        /// <summary>The player is now on the booster: pause until the Return is started.</summary>
        PauseOnBooster,
        /// <summary>Back in the parked mission, on the upper stage: pause and let Lift go on.</summary>
        BackOnUpper,
        /// <summary>No recovery point came: nothing more is expected.</summary>
        NoSave
    }

    /// <summary>What the flow reads each time.</summary>
    public struct BoosterRead
    {
        public BridgeState Bridge;
        public string ActiveGuid;
        public double UT, RealTime;
        /// <summary>The active vessel's engine and Δv figures are there.</summary>
        public bool VesselReady;
    }

    /// <summary>From Lift's booster separation to the return in the parked mission (Redux's Stage Recovery flies the booster
    /// in between). Pure: the glue reads the game and applies the actions.</summary>
    public sealed class BoosterSession
    {
        /// <summary>Game seconds after the separation before giving up on a recovery point.</summary>
        public const double RecordWaitS = 60;
        /// <summary>Real seconds on the booster before the pause (its figures need time to be worked out), and at most.</summary>
        public const double SettleS = 2, SettleMaxS = 6;
        /// <summary>Real seconds back on the upper stage before Lift goes on: a vessel change that arrives just after the
        /// load would stop it again.</summary>
        public const double BackSettleS = 1;

        enum Stage { Idle, AwaitingSave, Parked }

        Stage stage = Stage.Idle;
        string upperGuid, parentGuid, boosterGuid;
        double separationUT, onBoosterSince = double.NaN, backSince = double.NaN;
        bool left, pausedOnBooster;

        public bool Active => stage != Stage.Idle;

        public void Reset()
        {
            stage = Stage.Idle;
            upperGuid = parentGuid = boosterGuid = null;
            onBoosterSince = backSince = double.NaN;
            left = pausedOnBooster = false;
        }

        /// <summary>Lift's separation was seen; <paramref name="upper"/> is the vessel that goes on.</summary>
        public void Separated(string upper, double ut)
        {
            Reset();
            if (string.IsNullOrEmpty(upper)) return;
            stage = Stage.AwaitingSave;
            upperGuid = upper;
            separationUT = ut;
        }

        public BoosterAction Step(BoosterRead read)
        {
            BridgeState bridge = read.Bridge;
            if (stage == Stage.Idle || bridge == null || !bridge.Available || bridge.Phase == BridgePhase.Unknown) return BoosterAction.None;

            if (stage == Stage.AwaitingSave)
            {
                BridgeRecord saved = bridge.IsCapturePending || bridge.Phase != BridgePhase.Idle ? null : FindSave(bridge.Records);
                if (saved != null)
                {
                    stage = Stage.Parked;
                    boosterGuid = saved.VesselGuid;
                    parentGuid = saved.ParentVesselGuid;
                    return BoosterAction.PauseAtSave;
                }
                // The player may have gone to the booster before the record was read here.
                if (bridge.Phase != BridgePhase.Idle)
                {
                    BridgeRecord flown = ActiveRecord(bridge);
                    if (flown == null || !Same(flown.ParentVesselGuid, upperGuid)) return BoosterAction.None;
                    stage = Stage.Parked;
                    boosterGuid = flown.VesselGuid;
                    parentGuid = flown.ParentVesselGuid;
                }
                else
                {
                    if (read.UT - separationUT > RecordWaitS)
                    {
                        Reset();
                        return BoosterAction.NoSave;
                    }
                    return BoosterAction.None;
                }
            }

            if (bridge.Phase != BridgePhase.Idle)
            {
                backSince = double.NaN;
                left = true;
                if (bridge.Phase != BridgePhase.FlyingStage || !Same(read.ActiveGuid, boosterGuid) || pausedOnBooster)
                    return BoosterAction.None;
                if (double.IsNaN(onBoosterSince)) onBoosterSince = read.RealTime;
                double there = read.RealTime - onBoosterSince;
                if (there < SettleS || (!read.VesselReady && there < SettleMaxS)) return BoosterAction.None;
                pausedOnBooster = true;
                return BoosterAction.PauseOnBooster;
            }

            onBoosterSince = double.NaN;
            pausedOnBooster = false;
            // Back in the mission, and only on the upper stage: never on the booster.
            if (!left || Same(read.ActiveGuid, boosterGuid) || (!Same(read.ActiveGuid, upperGuid) && !Same(read.ActiveGuid, parentGuid)))
            {
                backSince = double.NaN;
                return BoosterAction.None;
            }
            if (double.IsNaN(backSince)) backSince = read.RealTime;
            if (read.RealTime - backSince < BackSettleS) return BoosterAction.None;
            Reset();
            return BoosterAction.BackOnUpper;
        }

        // The recovery point of this separation: a ready one, saved about now, whose parent is the upper stage.
        BridgeRecord FindSave(IReadOnlyList<BridgeRecord> records)
        {
            if (records == null) return null;
            foreach (BridgeRecord r in records)
                if (r != null && r.Status == BridgeStatus.Ready && Same(r.ParentVesselGuid, upperGuid) && !Same(r.VesselGuid, upperGuid)
                    && !(r.CapturedUT < separationUT - RecordWaitS))
                    return r;
            return null;
        }

        static BridgeRecord ActiveRecord(BridgeState bridge)
        {
            if (bridge.Records == null || string.IsNullOrEmpty(bridge.ActiveRecordId)) return null;
            foreach (BridgeRecord r in bridge.Records)
                if (r != null && r.Id == bridge.ActiveRecordId)
                    return r;
            return null;
        }

        /// <summary>Two vessel ids, whatever their writing.</summary>
        public static bool Same(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            if (Guid.TryParse(a, out Guid ga) && Guid.TryParse(b, out Guid gb)) return ga == gb;
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
