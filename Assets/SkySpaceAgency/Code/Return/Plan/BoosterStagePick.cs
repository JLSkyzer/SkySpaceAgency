using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Plan
{
    /// <summary>One stage the booster could be separated at, as the glue read it (the part tree through StageDrop, the Δv readout and the
    /// ascent prediction). The glue lists the stages in firing order (the first to fire first).</summary>
    public struct BoosterStageCandidate
    {
        /// <summary>The game's stage number.</summary>
        public int Stage;
        /// <summary>Parts the drop would leave behind (0 = the stage drops nothing).</summary>
        public int DroppedPartCount;
        /// <summary>Engines among the dropped parts (a booster without an engine cannot fly back).</summary>
        public int DroppedEngineCount;
        /// <summary>The drop would take the part that holds the player's control (the upper side's command part).</summary>
        public bool DropsControlOwner;
        public bool DropsDockingPort;
        public bool DropsParachute;
        public bool DropsLandingLeg;
        /// <summary>A command part leaves with the booster. That is the booster's own control source and is allowed (it is
        /// what lets the booster fly back); only the control owner staying with the upper side matters.</summary>
        public bool DropsCommandPart;
        /// <summary>Altitude (m above the surface) at which the stage's engines burn out in the ascent prediction; NaN when unknown.</summary>
        public double BurnoutAltitudeM;
    }

    public enum BoosterPickKind
    {
        /// <summary>No stage can be proposed (see <see cref="BoosterPick.Reasons"/>).</summary>
        None = 0,
        /// <summary>The plan proposes this stage; the player has not confirmed it.</summary>
        Proposed,
        /// <summary>The player chose this stage and it passes the guards.</summary>
        Chosen,
        /// <summary>The player chose a stage that cannot be separated (see <see cref="BoosterPick.Reasons"/>).</summary>
        Refused,
    }

    public sealed class BoosterPick
    {
        public BoosterPickKind Kind;
        /// <summary>The stage, or -1 when there is none.</summary>
        public int Stage = -1;
        /// <summary>Why a stage was set aside or refused, or why nothing was proposed. One line per stage.</summary>
        public readonly List<string> Reasons = new List<string>();
        /// <summary>Things the player should know that do not stop the pick (the heuristic did not apply, the booster takes a command part).</summary>
        public readonly List<string> Notes = new List<string>();
        public bool HasStage => Kind == BoosterPickKind.Proposed || Kind == BoosterPickKind.Chosen;
        /// <summary>True when the player chose the stage (no further confirmation is needed).</summary>
        public bool Confirmed => Kind == BoosterPickKind.Chosen;
    }

    public sealed class BoosterPickParams
    {
        /// <summary>The altitude the atmosphere ends at (m); 0 on a body without air. A stage that burns out above it is not proposed.</summary>
        public double AtmosphereDepthM = 70000;
        /// <summary>Burning out at or below this share of the atmosphere depth counts as "inside the atmosphere".</summary>
        public double BurnoutLimitFraction = 1.0;
    }

    /// <summary>Picks the stage to separate the booster at (R3.1). Pure; nothing throws.</summary>
    public static class BoosterStagePick
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The guards every separation stage passes, whoever picked it: it drops something, drops an engine, leaves the control
        /// owner on the other side, and drops no docking port, parachute or landing leg. Null when the stage passes, else the reason.</summary>
        public static string HardRefusal(BoosterStageCandidate c)
        {
            if (c.DroppedPartCount <= 0) return "stage " + c.Stage + " drops nothing";
            if (c.DropsControlOwner) return "stage " + c.Stage + " would drop the part that holds the control (the upper stage's command part)";
            if (c.DropsDockingPort) return "stage " + c.Stage + " would drop a docking port";
            if (c.DropsParachute) return "stage " + c.Stage + " would drop a parachute";
            if (c.DropsLandingLeg) return "stage " + c.Stage + " would drop landing legs";
            if (c.DroppedEngineCount <= 0) return "stage " + c.Stage + " drops no engine, so nothing could fly back";
            return null;
        }

        /// <summary>The proposal, or the player's choice when <paramref name="playerStage"/> is set.
        /// The proposal is the first stage in firing order (the lowest one) that passes the guards and whose engines burn out
        /// inside the atmosphere; one whose burn-out altitude is unknown is accepted with a note. The player's stage skips the
        /// heuristic (the player wins) but never the guards.</summary>
        public static BoosterPick Pick(IList<BoosterStageCandidate> stagesInFiringOrder, int? playerStage, BoosterPickParams parameters = null)
        {
            var pick = new BoosterPick();
            if (stagesInFiringOrder == null || stagesInFiringOrder.Count == 0)
            {
                pick.Reasons.Add("no stage list to choose a booster stage from");
                if (playerStage.HasValue) pick.Kind = BoosterPickKind.Refused;
                return pick;
            }
            parameters = parameters ?? new BoosterPickParams();

            if (playerStage.HasValue)
            {
                foreach (var c in stagesInFiringOrder)
                {
                    if (c.Stage != playerStage.Value) continue;
                    string refusal = HardRefusal(c);
                    if (refusal != null)
                    {
                        pick.Kind = BoosterPickKind.Refused;
                        pick.Reasons.Add(refusal);
                        return pick;
                    }
                    pick.Kind = BoosterPickKind.Chosen;
                    pick.Stage = c.Stage;
                    NoteFor(pick, c, parameters, true);
                    return pick;
                }
                pick.Kind = BoosterPickKind.Refused;
                pick.Reasons.Add("stage " + playerStage.Value + " is not in the stage list");
                return pick;
            }

            double limit = parameters.AtmosphereDepthM * parameters.BurnoutLimitFraction;
            foreach (var c in stagesInFiringOrder)
            {
                string refusal = HardRefusal(c);
                if (refusal != null)
                {
                    pick.Reasons.Add(refusal);
                    continue;
                }
                bool altitudeKnown = !double.IsNaN(c.BurnoutAltitudeM) && !double.IsInfinity(c.BurnoutAltitudeM);
                if (altitudeKnown && parameters.AtmosphereDepthM > 0 && c.BurnoutAltitudeM > limit)
                {
                    pick.Reasons.Add(string.Format(Inv, "stage {0} burns out at {1:0} km, above the atmosphere ({2:0} km): too fast and too high to bring back",
                        c.Stage, c.BurnoutAltitudeM / 1000.0, limit / 1000.0));
                    continue;
                }
                pick.Kind = BoosterPickKind.Proposed;
                pick.Stage = c.Stage;
                if (!altitudeKnown) pick.Notes.Add("the burn-out altitude of stage " + c.Stage + " is not known, so it is proposed without that check");
                NoteFor(pick, c, parameters, false);
                return pick;
            }
            pick.Reasons.Insert(0, "no stage qualifies as a booster");
            return pick;
        }

        static void NoteFor(BoosterPick pick, BoosterStageCandidate c, BoosterPickParams p, bool player)
        {
            if (c.DropsCommandPart) pick.Notes.Add("the booster takes a command part with it (its own control source)");
            bool altitudeKnown = !double.IsNaN(c.BurnoutAltitudeM) && !double.IsInfinity(c.BurnoutAltitudeM);
            if (player && altitudeKnown && p.AtmosphereDepthM > 0 && c.BurnoutAltitudeM > p.AtmosphereDepthM * p.BurnoutLimitFraction)
                pick.Notes.Add(string.Format(Inv, "chosen stage {0} burns out at {1:0} km, above the atmosphere: the return may not be possible",
                    c.Stage, c.BurnoutAltitudeM / 1000.0));
        }
    }
}
