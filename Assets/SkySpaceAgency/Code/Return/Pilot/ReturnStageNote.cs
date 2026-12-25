using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>One stage of the vessel as the game's Δv tool lists it.</summary>
    public readonly struct StageDvLine
    {
        public readonly int Stage;
        public readonly double DeltaV;
        public StageDvLine(int stage, double deltaV) { Stage = stage; DeltaV = deltaV; }
    }

    /// <summary>
    /// The per-stage line that goes with a Δv refusal of the Return: which stage has how much, and how far each one goes toward
    /// what the Return needs, so the player sees where the shortfall is. Pure; the pilot reads the stage list.
    /// </summary>
    public static class ReturnStageNote
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// "By stage: stage 3 310 m/s (45 % of the 682 needed); stage 1 150 m/s (22 %)". Null when nothing useful can be said
        /// (no stage, no valid need). Stages are listed in firing order (highest number first); a stage without Δv is counted
        /// in a closing "n stage(s) without Δv" instead of a line of zeros; a Δv that is not a number is skipped.
        /// </summary>
        public static string Build(IReadOnlyList<StageDvLine> stages, double neededDv)
        {
            if (stages == null || stages.Count == 0 || double.IsNaN(neededDv) || double.IsInfinity(neededDv) || neededDv <= 0) return null;
            var ordered = new List<StageDvLine>(stages);
            ordered.Sort((a, b) => b.Stage.CompareTo(a.Stage));
            var sb = new StringBuilder("By stage: ");
            int shown = 0, empty = 0;
            foreach (StageDvLine s in ordered)
            {
                if (double.IsNaN(s.DeltaV) || double.IsInfinity(s.DeltaV)) continue;
                if (s.DeltaV < 0.5) { empty++; continue; }
                if (shown > 0) sb.Append("; ");
                sb.Append("stage ").Append(s.Stage.ToString(Inv)).Append(' ').Append(s.DeltaV.ToString("0", Inv)).Append(" m/s (")
                    .Append((100 * s.DeltaV / neededDv).ToString("0", Inv)).Append(" % of the ").Append(neededDv.ToString("0", Inv)).Append(" needed)");
                shown++;
            }
            if (shown == 0 && empty == 0) return null;
            if (empty > 0)
            {
                if (shown > 0) sb.Append("; ");
                sb.Append(empty.ToString(Inv)).Append(empty == 1 ? " stage" : " stages").Append(" without Δv");
            }
            return sb.ToString();
        }
    }
}
