using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.Return.Pilot;

namespace SkySpaceAgency.AppUI
{
    /// <summary>
    /// What the Return tab writes in its live boxes (R2.5), as pure text rules: no UI element, no game type, so they are tested.
    /// Nothing is invented: a figure the pilot did not read is left out or shown as a dash, and a placeholder is called one.
    /// </summary>
    public static class ReturnLiveModel
    {
        public const string Dash = "—";
        public const string IdleStageTitle = "Booster";
        public const string IdleStageDetail = "Start reads the active vessel";
        public const string NoCountsDetail = "engine and stage counts could not be read";

        /// <summary>The recovery line when Redux's Stage Recovery has not been looked at: Return never depends on it.</summary>
        public const string RecoveryNotUsed = "Recovery computer: not used (Return flies the booster itself)";

        // ---- the Booster box ----

        public static string StageTitle(BoosterFacts f) => f.VesselName ?? IdleStageTitle;

        public static string StageDetail(BoosterFacts f)
        {
            if (!f.HasVessel) return IdleStageDetail;
            var parts = new List<string>(2);
            if (f.EngineCount >= 0) parts.Add(f.EngineCount == 1 ? "1 engine" : f.EngineCount.ToString(CultureInfo.InvariantCulture) + " engines");
            if (f.StageCount >= 0) parts.Add(f.StageCount == 1 ? "1 stage" : f.StageCount.ToString(CultureInfo.InvariantCulture) + " stages");
            return parts.Count == 0 ? NoCountsDetail : string.Join(" · ", parts);
        }

        /// <summary>The recovery-computer line and whether it is a positive finding (green) or only information (neutral).</summary>
        public static string RecoveryLine(BoosterFacts f, out bool found)
        {
            found = false;
            switch (f.Recovery)
            {
                case RecoveryLookup.Found:
                    found = true;
                    var detail = new List<string>(2);
                    if (f.HasRecoveryMet) detail.Add("T+" + Met(f.RecoveryMet));
                    if (f.RecoveryStatus != null) detail.Add(f.RecoveryStatus);
                    return "Redux recovery point found" + (detail.Count > 0 ? " (" + string.Join(", ", detail) + ")" : "")
                        + "; Return flies the booster itself";
                case RecoveryLookup.NoRecord:
                    return "Redux stage recovery: no recovery point for this booster. Not used: Return flies the booster itself";
                case RecoveryLookup.Unavailable:
                    return "Redux stage recovery: not readable here. Not used: Return flies the booster itself";
                default:
                    return RecoveryNotUsed;
            }
        }

        // ---- the budget tiles ----

        /// <summary>A delta-v in whole m/s, or a dash for a number that is not there.</summary>
        public static string Dv(double v) =>
            double.IsNaN(v) || double.IsInfinity(v) ? Dash : Math.Round(v).ToString("0", CultureInfo.InvariantCulture);

        /// <summary>Mission elapsed time as m:ss (h:mm:ss from an hour); a dash for a number that is not there.</summary>
        public static string Met(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || seconds > 359999) return Dash;
            long s = (long)Math.Round(seconds);
            long h = s / 3600, m = s % 3600 / 60, sec = s % 60;
            return h > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", h, m, sec)
                : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", m, sec);
        }

        /// <summary>"Separate at": the T+ Redux stored with the booster's recovery point, else a dash (the pilot does not time the separation itself).</summary>
        public static string SeparateAt(BoosterFacts f) => f.HasRecoveryMet ? Met(f.RecoveryMet) : Dash;

        public const string LandingUnit = "m/s*";

        /// <summary>The note under the tiles: what Keep counts and that the landing figure is a placeholder.</summary>
        public static string BudgetNote(double landingDv) =>
            "* Landing is a placeholder: " + (double.IsNaN(landingDv) || double.IsInfinity(landingDv) ? "Land's boost-back reserve" : Dv(landingDv) + " m/s, Land's boost-back reserve")
            + ", not a computed landing burn. Keep counts it and no entry burn: Land flies the entry and the landing and sizes its own burns.";

        // ---- the live marker ----

        /// <summary>
        /// The progress (0..1 along the Return path) where the marker sits, or NaN to hide it. Hidden while the pilot has no run
        /// (Idle: never started, or the last Start was refused). An ended run (Landed, Aborted, Failed, a hand-off) keeps its last
        /// place: the end state is in the status line.
        /// </summary>
        public static double MarkerProgress(ReturnPhase phase, double pathProgress)
        {
            if (phase == ReturnPhase.Idle) return double.NaN;
            if (double.IsNaN(pathProgress) || double.IsInfinity(pathProgress)) return double.NaN;
            return Math.Max(0, Math.Min(1, pathProgress));
        }

        // ---- the timeline ----

        /// <summary>
        /// How far through the timeline's step the run is: the coast, the entry and the landing burn from the pilot's path
        /// progress (an estimate from the altitude); the Boostback step's first half from the share of the boostback Δv spent,
        /// its second half from the coast. 0 where the pilot gives no figure (separation, clearance, flip).
        /// </summary>
        public static float PhaseFill(ReturnPhase phase, double pathProgress, float boostbackSpent)
        {
            if (phase == ReturnPhase.Boostback) return 0.5f * PhaseProgress.Clamp(boostbackSpent);
            if (phase != ReturnPhase.Coast && phase != ReturnPhase.EntryBurn && phase != ReturnPhase.Descent
                && phase != ReturnPhase.LandingBurn)
                return 0;
            ReturnProgress.Range(phase, out double from, out double to);
            float within = PhaseProgress.Between(from, pathProgress, to);
            return phase == ReturnPhase.Coast ? 0.5f + 0.5f * within : within;
        }

        // ---- the planned switches ----

        public const string PlannedSwitchesNote =
            "Planned, not built: starting on taking control, recording the booster, ditching at sea. Return flies from the Start button, once a place is chosen.";

        public const string PlannedPillText =
            "Start flies the return, then Land takes it down (untested in game). Planned: auto-start, recording, ditching";

        /// <summary>The tooltip of a switch that belongs to a later step of the roadmap.</summary>
        public const string PlannedSwitchTip = "Planned: not built yet, so this switch does nothing";
    }
}
