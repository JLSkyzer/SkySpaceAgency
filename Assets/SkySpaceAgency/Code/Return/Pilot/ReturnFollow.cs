using System;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    // R2.4: after the hand-over the Return pilot keeps a read-only "following Land" state, so the Return tab keeps showing the run.
    // This file is the pure part: where Land is (a plain enum the glue fills from LandingPilot.mode), which Return phase and
    // phase-strip step that is, the text, and how the run ends. No game type, nothing throws.

    /// <summary>Where the Land pilot is, as far as the Return tab cares. The glue maps LandingPilot.Mode to it (ReturnToLand.StepOf).</summary>
    public enum LandStep
    {
        /// <summary>A mode with no Return counterpart (starting up, Off...): the Return phase does not change.</summary>
        Other,
        /// <summary>Entry guidance: the coast to the atmosphere, then the lift steering in the air (no engine).</summary>
        Entry,
        /// <summary>Entry guidance with our heat guard pushing against the airflow (the engines are on to protect the vessel).</summary>
        EntryHeatGuard,
        /// <summary>The landing burn steered onto the place.</summary>
        LandingBurn,
        /// <summary>Touch Down's final descent (legs, contact speed).</summary>
        FinalDescent,
    }

    /// <summary>What the glue reads of Land each frame while following.</summary>
    public struct FollowInput
    {
        public LandStep Step;
        public bool LandRunning;
        /// <summary>Land ended on the ground (LandingPilot.FinishLanding ran).</summary>
        public bool LandedFinish;
        /// <summary>Land's own end text (last_error): why a run that did not land stopped. Null or empty: none.</summary>
        public string LandError;
        /// <summary>Land's current status line (its controller's), may be empty.</summary>
        public string LandStatus;
    }

    /// <summary>What the Return shows for one frame of following.</summary>
    public readonly struct FollowView
    {
        /// <summary>The Return phase to show (Descent / EntryBurn / LandingBurn while Land runs, Landed / Failed / Aborted at its end).</summary>
        public readonly ReturnPhase Phase;
        /// <summary>Land stopped: the follow is over.</summary>
        public readonly bool Ended;
        /// <summary>The status line of the tab.</summary>
        public readonly string Text;
        /// <summary>For Failed: the reason (Land's), else null.</summary>
        public readonly string FailReason;

        public FollowView(ReturnPhase phase, bool ended, string text, string failReason)
        {
            Phase = phase; Ended = ended; Text = text ?? ""; FailReason = failReason;
        }
    }

    public static class ReturnFollow
    {
        public const string HandedToLandText = "Handed to Land: its entry guidance steers the stage to the place";
        public const string LandStoppedText = "Land stopped without landing";

        /// <summary>The Return phase of a Land step while Land runs; <paramref name="current"/> for a step with no counterpart.</summary>
        public static ReturnPhase PhaseOf(LandStep step, ReturnPhase current)
        {
            switch (step)
            {
                case LandStep.Entry: return ReturnPhase.Descent;
                case LandStep.EntryHeatGuard: return ReturnPhase.EntryBurn;
                case LandStep.LandingBurn:
                case LandStep.FinalDescent: return ReturnPhase.LandingBurn;
                default: return current;
            }
        }

        /// <summary>The sentence of the status line for a Land step (Land's own status line, when it has one, is appended).</summary>
        public static string TextOf(LandStep step, string landStatus)
        {
            string head;
            switch (step)
            {
                case LandStep.Entry: head = "Land: entry guidance steering to the place"; break;
                case LandStep.EntryHeatGuard: head = "Land: heat guard on, engines against the airflow"; break;
                case LandStep.LandingBurn: head = "Land: landing burn onto the place"; break;
                case LandStep.FinalDescent: head = "Land: final descent"; break;
                default: head = HandedToLandText; break;
            }
            return string.IsNullOrEmpty(landStatus) ? head : head + " | " + landStatus;
        }

        /// <summary>
        /// One frame of following. While Land runs: the phase of its step. When it stops: Landed if it touched the ground, else
        /// Failed with its own reason, or Aborted when it left none (stopped by hand).
        /// </summary>
        public static FollowView Evaluate(FollowInput input, ReturnPhase current)
        {
            if (input.LandRunning)
                return new FollowView(PhaseOf(input.Step, current), false, TextOf(input.Step, input.LandStatus), null);
            if (input.LandedFinish)
                return new FollowView(ReturnPhase.Landed, true, "Landed (flown by Land)", null);
            if (!string.IsNullOrWhiteSpace(input.LandError))
                return new FollowView(ReturnPhase.Failed, true, "Land stopped: " + input.LandError, "Land stopped: " + input.LandError);
            return new FollowView(ReturnPhase.Aborted, true, LandStoppedText, null);
        }
    }

    /// <summary>
    /// How far along the Return path (0 at the separation, 1 at the pad) a phase is: what the live marker of the profile drawing
    /// (R2.5) will need. The anchors are the drawing's (ReturnProfileGeometry.Return(): 12, 16, 16 and 8 samples between
    /// separation, flip, entry burn, landing burn and pad, 52 in all), not metres: the marker is placed along the same polyline.
    /// </summary>
    public static class ReturnProgress
    {
        public const double FlipAt = 12.0 / 52.0;
        public const double EntryBurnAt = 28.0 / 52.0;
        public const double LandingBurnAt = 44.0 / 52.0;

        /// <summary>The path range [from, to] a phase covers. Idle, Separation and Clearance sit at 0, Landed at 1.</summary>
        public static void Range(ReturnPhase phase, out double from, out double to)
        {
            double midway = (FlipAt + EntryBurnAt) / 2;
            switch (phase)
            {
                case ReturnPhase.Flip: from = 0; to = FlipAt; return;
                case ReturnPhase.Boostback: from = FlipAt; to = midway; return;
                case ReturnPhase.Coast: from = midway; to = EntryBurnAt; return;
                case ReturnPhase.EntryBurn:
                case ReturnPhase.Descent: from = EntryBurnAt; to = LandingBurnAt; return;
                case ReturnPhase.LandingBurn: from = LandingBurnAt; to = 1; return;
                case ReturnPhase.Landed: from = 1; to = 1; return;
                default: from = 0; to = 0; return;
            }
        }

        /// <summary>
        /// The progress inside a phase: <paramref name="within"/> is how far through the phase the vessel is (0..1; NaN or out of
        /// range is read as 0 or 1). Aborted and Failed keep the place of the phase that was running (use the state overload).
        /// </summary>
        public static double At(ReturnPhase phase, double within)
        {
            Range(phase, out double from, out double to);
            double w = double.IsNaN(within) ? 0 : Math.Max(0, Math.Min(1, within));
            return from + (to - from) * w;
        }

        /// <summary>Same, for a state: Aborted and Failed use the phase that was running.</summary>
        public static double At(ReturnState state, double within)
        {
            ReturnPhase ph = state.Phase == ReturnPhase.Aborted || state.Phase == ReturnPhase.Failed ? state.LastActivePhase : state.Phase;
            return At(ph, within);
        }
    }
}
