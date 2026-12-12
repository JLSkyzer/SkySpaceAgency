using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot.Game
{
    // Which of the game's vessels is "the upper stage" the booster just separated from? Pure choice (no game type), so it
    // is tested; ClearanceReads fills the candidates from the game. The game has no "parent" link between the two halves
    // of a split, so the choice is a rule with a source named in the log:
    //   1. the parent GUID of Redux's Stage Recovery record of the booster (when a record exists and that vessel is in
    //      the universe, whatever its distance);
    //   2. else the nearest other vessel within a search radius that is not debris, not on the ground, in the same
    //      world as the booster (same distance frame: the caller leaves out vessels it cannot measure);
    //   3. else nothing: the booster flies alone (a booster the player took, the upper stage long gone). That is "nothing
    //      nearby", not an error: the pilot treats it as clear and says so.
    // Debris is never chosen as the upper stage but is counted and its nearest distance reported (a fairing half is a
    // hazard too, the caller may check it with the same numbers).

    /// <summary>One vessel of the universe other than the booster, with its distance already measured.</summary>
    public sealed class StageCandidate
    {
        public string Id;
        public string Name;
        /// <summary>Distance from the booster (m); NaN when it could not be measured (the candidate is then ignored).</summary>
        public double DistanceM = double.NaN;
        public bool IsDebris;
        public bool Landed;
    }

    public enum StagePickStatus
    {
        /// <summary>A vessel was chosen.</summary>
        Found,
        /// <summary>Nothing to check against: no other vessel qualifies.</summary>
        NothingNearby,
    }

    public sealed class StagePick
    {
        public StagePickStatus Status;
        /// <summary>The chosen candidate's index in the input list; -1 when nothing was chosen.</summary>
        public int Index = -1;
        /// <summary>"Redux record parent" or "nearest vessel"; null when nothing was chosen.</summary>
        public string Source;
        /// <summary>Other vessels that were measured and left unchosen, within the search radius.</summary>
        public int OthersNearby;
        /// <summary>Debris pieces within the search radius, and the distance to the nearest one (NaN when none).</summary>
        public int DebrisNearby;
        public double NearestDebrisM = double.NaN;
        /// <summary>Index of the nearest debris piece within the radius; -1 when none (the pilot checks it when nothing else qualifies).</summary>
        public int NearestDebrisIndex = -1;
        /// <summary>Candidates that are not debris nor landed and whose distance could not be measured: the clearance cannot be judged while any exists.</summary>
        public int Unmeasured;
        /// <summary>Why nothing was chosen (or a note when the hint was not usable); null otherwise.</summary>
        public string Reason;
    }

    public static class UpperStagePick
    {
        public const string SourceRecordParent = "Redux record parent";
        public const string SourceNearest = "nearest vessel";

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Chooses the upper stage. Never throws.
        /// </summary>
        /// <param name="candidates">Every other vessel, distances measured; null or empty is "nothing nearby".</param>
        /// <param name="parentHintId">Parent GUID from Redux's record of the booster; null or empty when unknown.</param>
        /// <param name="searchRadiusM">Radius of the nearest-vessel search (m); NaN or negative uses 5000.</param>
        /// <param name="boosterLanded">The booster is on the ground: landed candidates are then allowed (ground vessels can be the neighbour).</param>
        public static StagePick Choose(IList<StageCandidate> candidates, string parentHintId, double searchRadiusM, bool boosterLanded = false)
        {
            var pick = new StagePick { Status = StagePickStatus.NothingNearby };
            double radius = double.IsNaN(searchRadiusM) || searchRadiusM < 0 ? 5000.0 : searchRadiusM;
            if (candidates == null || candidates.Count == 0)
            {
                pick.Reason = "no other vessel in the universe";
                return pick;
            }

            // 1. the hint, by GUID.
            string hint = Normalize(parentHintId);
            string hintNote = null;
            if (hint != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    if (c == null || Normalize(c.Id) != hint) continue;
                    if (double.IsNaN(c.DistanceM) || double.IsInfinity(c.DistanceM))
                    {
                        hintNote = "the parent vessel from Redux's record (" + (c.Name ?? c.Id) + ") could not be measured";
                        break;
                    }
                    pick.Status = StagePickStatus.Found;
                    pick.Index = i;
                    pick.Source = SourceRecordParent;
                    Count(pick, candidates, radius, i);
                    return pick;
                }
                if (hintNote == null) hintNote = "the parent vessel from Redux's record is not in the universe";
            }

            // 2. the nearest qualifying vessel within the radius.
            int best = -1;
            double bestD = double.PositiveInfinity;
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c == null || double.IsNaN(c.DistanceM) || double.IsInfinity(c.DistanceM) || c.DistanceM > radius) continue;
                if (c.IsDebris) continue;
                if (c.Landed && !boosterLanded) continue;
                if (c.DistanceM < bestD) { bestD = c.DistanceM; best = i; }
            }
            if (best >= 0)
            {
                pick.Status = StagePickStatus.Found;
                pick.Index = best;
                pick.Source = SourceNearest;
                pick.Reason = hintNote;
                Count(pick, candidates, radius, best);
                return pick;
            }

            Count(pick, candidates, radius, -1);
            pick.Reason = string.Format(Inv, "no vessel (other than debris) within {0:0} m", radius) + (hintNote != null ? "; " + hintNote : "");
            return pick;
        }

        // Counts the other candidates inside the radius and the debris, leaving the chosen one out.
        static void Count(StagePick pick, IList<StageCandidate> candidates, double radius, int chosen)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (i != chosen && c != null && (double.IsNaN(c.DistanceM) || double.IsInfinity(c.DistanceM)) && !c.Landed) pick.Unmeasured++;
                if (i == chosen || c == null || double.IsNaN(c.DistanceM) || double.IsInfinity(c.DistanceM) || c.DistanceM > radius) continue;
                if (c.IsDebris)
                {
                    pick.DebrisNearby++;
                    if (double.IsNaN(pick.NearestDebrisM) || c.DistanceM < pick.NearestDebrisM) { pick.NearestDebrisM = c.DistanceM; pick.NearestDebrisIndex = i; }
                }
                else
                    pick.OthersNearby++;
            }
        }

        /// <summary>A GUID as lower-case digits only (braces, dashes and case do not count); null for null or empty.</summary>
        public static string Normalize(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var sb = new System.Text.StringBuilder(id.Length);
            foreach (char ch in id)
                if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
            return sb.Length == 0 ? null : sb.ToString();
        }
    }
}
