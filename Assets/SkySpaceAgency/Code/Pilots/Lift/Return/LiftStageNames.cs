using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Lift
{
    /// <summary>
    /// How the Lift tab names the vessel's stages, shared by the stage list on its right panel and by the "Booster to recover" choice and
    /// rows of the return plan, so both say the same: "S1 · stage 3" is the first Δv stage to fire (S1) and the game's stage number (3).
    /// </summary>
    public static class LiftStageNames
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>A stage with less Δv than this (m/s) is not listed.</summary>
        public const double MinDvMps = 0.5;

        /// <summary>Adds a stage of the game's Δv readout to the list: its actual Δv, or the vacuum one when that is not a number;
        /// a stage with no Δv is left out.</summary>
        public static void Add(List<(int stage, double dv)> rows, int stage, double actualDv, double vacuumDv)
        {
            double dv = actualDv;
            if (double.IsNaN(dv) || double.IsInfinity(dv)) dv = vacuumDv;
            if (double.IsNaN(dv) || double.IsInfinity(dv) || dv < MinDvMps) return;
            rows.Add((stage, dv));
        }

        static readonly Comparison<(int stage, double dv)> ByStageDown = (a, b) => b.stage.CompareTo(a.stage);

        /// <summary>Firing order: the highest stage number first.</summary>
        public static void Sort(List<(int stage, double dv)> rows) => rows.Sort(ByStageDown);

        /// <summary>The S number (1-based) of a stage in a sorted list, 0 when it is not listed.</summary>
        public static int SNumber(List<(int stage, double dv)> rows, int stage)
        {
            if (rows != null)
                for (int i = 0; i < rows.Count; i++)
                    if (rows[i].stage == stage) return i + 1;
            return 0;
        }

        /// <summary>"S1 · stage 3", or "stage 3" for a stage without an S number.</summary>
        public static string Name(int sNumber, int stage) =>
            (sNumber > 0 ? "S" + sNumber.ToString(Inv) + " · " : "") + "stage " + stage.ToString(Inv);

        /// <summary>
        /// The stage a booster is named by: the last one it burns in before it is separated by firing <paramref name="activation"/> (the
        /// lowest stage above it with its engines lit; for a core that outlives side boosters, the stage where it burns alone).
        /// Without one, the first stage it burns in; int.MinValue when it burns in none.
        /// </summary>
        public static int BoosterStage(IEnumerable<int> stagesItBurnsIn, int activation)
        {
            int last = int.MaxValue, first = int.MinValue;
            if (stagesItBurnsIn != null)
                foreach (int s in stagesItBurnsIn)
                {
                    if (s > first) first = s;
                    if (s > activation && s < last) last = s;
                }
            return last != int.MaxValue ? last : first;
        }
    }
}
