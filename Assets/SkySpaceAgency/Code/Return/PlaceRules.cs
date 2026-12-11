using System;
using System.Collections.Generic;

namespace SkySpaceAgency.Return
{
    // What a place check can find (spec, "Data"). Flags: several can be set at once.
    [Flags]
    public enum PlaceVerdict
    {
        None = 0,
        BadName = 1,        // empty after trimming, longer than 40 characters, or has a control character
        DuplicateName = 2,  // another place already has this name (case-insensitive)
        BadLatitude = 4,    // not a number, or outside -90..90
        BadLongitude = 8,   // not a number, or outside -180..180
        WrongBody = 16,     // the place is not on the vessel's body (blocks choosing, not saving)
        UnderSea = 32,      // warning only: the terrain under the place is below 0
    }

    // Pure checks for a place. None of them throws.
    public static class PlaceRules
    {
        public const int MaxNameLength = 40;

        // A place with any of these cannot be saved.
        public const PlaceVerdict SaveBlockers =
            PlaceVerdict.BadName | PlaceVerdict.DuplicateName | PlaceVerdict.BadLatitude | PlaceVerdict.BadLongitude;

        // A place with any of these cannot be chosen for a rocket.
        public const PlaceVerdict ChooseBlockers = SaveBlockers | PlaceVerdict.WrongBody;

        public static string CleanName(string name)
        {
            return name == null ? "" : name.Trim();
        }

        // body names are compared without case and without surrounding spaces; empty never matches.
        public static bool SameBody(string a, string b)
        {
            string x = a == null ? "" : a.Trim();
            string y = b == null ? "" : b.Trim();
            return x.Length > 0 && string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
        }

        // existingNames: the names already taken (saved places and built-ins); ignoreName: the place's own
        // current name when it is renamed or re-saved. terrainHeight: null or NaN when unknown (no warning).
        // vesselBody: null or empty when there is no vessel, which counts as WrongBody (nothing to choose for).
        public static PlaceVerdict Validate(string name, string body, double lat, double lon,
            string vesselBody, double? terrainHeight,
            IEnumerable<string> existingNames = null, string ignoreName = null)
        {
            PlaceVerdict v = NameVerdict(name, existingNames, ignoreName);
            if (double.IsNaN(lat) || double.IsInfinity(lat) || lat < -90.0 || lat > 90.0)
                v |= PlaceVerdict.BadLatitude;
            if (double.IsNaN(lon) || double.IsInfinity(lon) || lon < -180.0 || lon > 180.0)
                v |= PlaceVerdict.BadLongitude;
            if (!SameBody(body, vesselBody))
                v |= PlaceVerdict.WrongBody;
            if (terrainHeight.HasValue && !double.IsNaN(terrainHeight.Value) && terrainHeight.Value < 0.0)
                v |= PlaceVerdict.UnderSea;
            return v;
        }

        // Only the name part (BadName, DuplicateName).
        public static PlaceVerdict NameVerdict(string name, IEnumerable<string> existingNames, string ignoreName)
        {
            string n = CleanName(name);
            if (n.Length < 1 || n.Length > MaxNameLength || HasControl(n))
                return PlaceVerdict.BadName;
            if (existingNames != null)
            {
                string ignore = ignoreName == null ? null : CleanName(ignoreName);
                foreach (string other in existingNames)
                {
                    string o = CleanName(other);
                    if (ignore != null && string.Equals(o, ignore, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (string.Equals(o, n, StringComparison.OrdinalIgnoreCase))
                        return PlaceVerdict.DuplicateName;
                }
            }
            return PlaceVerdict.None;
        }

        public static bool CanSave(PlaceVerdict v)
        {
            return (v & SaveBlockers) == 0;
        }

        public static bool CanChoose(PlaceVerdict v)
        {
            return (v & ChooseBlockers) == 0;
        }

        // One short English sentence per flag set in v, joined by "; ". Empty for None.
        public static string Describe(PlaceVerdict v)
        {
            var parts = new List<string>();
            if ((v & PlaceVerdict.BadName) != 0)
                parts.Add("the name must be 1 to " + MaxNameLength + " characters");
            if ((v & PlaceVerdict.DuplicateName) != 0)
                parts.Add("a place with this name already exists");
            if ((v & PlaceVerdict.BadLatitude) != 0)
                parts.Add("latitude must be between -90 and 90");
            if ((v & PlaceVerdict.BadLongitude) != 0)
                parts.Add("longitude must be between -180 and 180");
            if ((v & PlaceVerdict.WrongBody) != 0)
                parts.Add("the place is not on the vessel's body");
            if ((v & PlaceVerdict.UnderSea) != 0)
                parts.Add("the place is under the sea");
            return string.Join("; ", parts.ToArray());
        }

        static bool HasControl(string s)
        {
            foreach (char c in s)
                if (char.IsControl(c))
                    return true;
            return false;
        }
    }
}
