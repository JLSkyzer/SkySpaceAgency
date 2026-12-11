using System;
using System.Collections.Generic;
using SkySpaceAgency.Return;

namespace SkySpaceAgency.AppUI
{
    public enum ReturnPointState
    {
        NoVessel,      // no active vessel: nothing to choose for
        NoPlace,       // the rocket has no return point
        PlaceMissing,  // a choice is kept but the place is absent now (the KSC pad before the game answers)
        WrongBody,     // the chosen place is not on the rocket's body (the rocket changed body)
        Chosen,        // a valid choice
        UnderSea,      // a valid choice whose terrain is below 0 (a warning, never a refusal)
    }

    public enum ReturnNoteKind { None, Info, Warning }

    /// <summary>What the game glue read, handed to the pure model (return points, R1, task 6).</summary>
    public sealed class ReturnPointInput
    {
        public bool HasVessel;
        public string VesselBody;
        public double VesselLatitude, VesselLongitude;
        /// <summary>The place the rocket aims at, null when there is none or the place is absent.</summary>
        public ReturnPlace Chosen;
        /// <summary>The place id kept for the rocket, even when the place itself is absent right now.</summary>
        public string ChosenId;
        /// <summary>The KSC pad when the game answers, else null.</summary>
        public ReturnPlace Pad;
        /// <summary>Radius of the chosen place's body, NaN when unknown (no distance is shown then).</summary>
        public double ChosenBodyRadius = double.NaN;
        /// <summary>Terrain height under the chosen place, null or NaN when unknown (no sea warning).</summary>
        public double? TerrainHeight;
    }

    /// <summary>What the "Return point" box shows.</summary>
    public sealed class ReturnPointView
    {
        public ReturnPointState State;
        public string Title = "";
        /// <summary>Second line of the mockup box: "0.10° S · 74.56° W · 2.3 km from the pad".</summary>
        public string Detail = "";
        /// <summary>Empty when there is no distance to show.</summary>
        public string FromVessel = "";
        public string Note = "";
        public ReturnNoteKind NoteKind;
        public bool CanRename;
        public bool CanDelete;
    }

    /// <summary>The Return tab's dropdown: entry 0 is "no return point", then the places of the rocket's body.</summary>
    public sealed class ReturnDropdownModel
    {
        public readonly List<string> Labels = new List<string>();
        /// <summary>Aligned with Labels; entry 0 is null (clears the choice).</summary>
        public readonly List<ReturnPlace> Places = new List<ReturnPlace>();
        public int Selected;
    }

    /// <summary>
    /// Pure rules of the Return point block: what the box shows, the dropdown entries, the automatic names
    /// and the sentences after an add. No Unity or game types (EditMode tests: ReturnPlacesModelTests).
    /// </summary>
    public static class ReturnPlacesModel
    {
        public const string NoneLabel = "(none)";
        public const string BargeNote = "Stock barge: position taken from game data, not checked in game.";

        public static ReturnPointView Build(ReturnPointInput input)
        {
            var v = new ReturnPointView();
            if (input == null || !input.HasVessel)
            {
                v.State = ReturnPointState.NoVessel;
                v.Title = "No active vessel";
                v.Detail = "the return point belongs to a rocket: open one in flight";
                return v;
            }

            ReturnPlace place = input.Chosen;
            if (place == null)
            {
                if (string.IsNullOrEmpty(input.ChosenId))
                {
                    v.State = ReturnPointState.NoPlace;
                    v.Title = "No return point";
                    v.Detail = "choose a place in the list, or pick one on the map, in the view, or here";
                    return v;
                }
                v.State = ReturnPointState.PlaceMissing;
                v.Title = "Return point not available";
                v.Detail = string.Equals(input.ChosenId, ReturnPlace.PadId, StringComparison.OrdinalIgnoreCase)
                    ? "KSC pad not available here"
                    : "the saved place is not in the list any more";
                v.Note = "The rocket's choice is kept; it shows again once the place is available.";
                v.NoteKind = ReturnNoteKind.Info;
                return v;
            }

            v.Title = place.Name;
            v.Detail = PlaceText.Summary(place, DistanceFromPad(place, input));
            v.CanRename = !place.BuiltIn;
            v.CanDelete = !place.BuiltIn;

            if (!PlaceRules.SameBody(place.Body, input.VesselBody))
            {
                v.State = ReturnPointState.WrongBody;
                v.Note = "This point is on " + place.Body + " but the rocket is at " + Shown(input.VesselBody)
                    + ": choose a place on " + Shown(input.VesselBody) + ".";
                v.NoteKind = ReturnNoteKind.Warning;
                return v;
            }

            v.State = ReturnPointState.Chosen;
            double r = input.ChosenBodyRadius;
            if (!double.IsNaN(r) && r > 0)
            {
                double meters = PlaceGeometry.DistanceMeters(input.VesselLatitude, input.VesselLongitude,
                    place.Latitude, place.Longitude, r);
                double bearing = PlaceGeometry.BearingDegrees(input.VesselLatitude, input.VesselLongitude,
                    place.Latitude, place.Longitude);
                if (!double.IsNaN(meters))
                    v.FromVessel = "From the vessel: " + PlaceText.FromVessel(meters, bearing);
            }

            if (UnderSea(place, input.TerrainHeight))
            {
                v.State = ReturnPointState.UnderSea;
                v.Note = SeaWarning(input.TerrainHeight.Value);
                v.NoteKind = ReturnNoteKind.Warning;
            }
            else if (place.Id == ReturnPlace.BargeId)
            {
                v.Note = BargeNote;
                v.NoteKind = ReturnNoteKind.Info;
            }
            return v;
        }

        // A barge is at sea on purpose: no sea warning for it.
        static bool UnderSea(ReturnPlace place, double? terrainHeight)
        {
            if (place.Kind == PlaceKind.Barge)
                return false;
            return terrainHeight.HasValue && !double.IsNaN(terrainHeight.Value) && terrainHeight.Value < 0.0;
        }

        public static bool HasSeaWarning(ReturnPlace place, double? terrainHeight)
        {
            return place != null && UnderSea(place, terrainHeight);
        }

        public static string SeaWarning(double terrainHeight)
        {
            return "This point is under the sea (terrain "
                + Math.Round(terrainHeight).ToString("0", System.Globalization.CultureInfo.InvariantCulture)
                + " m): a booster can only splash down there.";
        }

        static double DistanceFromPad(ReturnPlace place, ReturnPointInput input)
        {
            ReturnPlace pad = input.Pad;
            if (pad == null || place.Id == ReturnPlace.PadId || !PlaceRules.SameBody(pad.Body, place.Body))
                return double.NaN;
            double r = input.ChosenBodyRadius;
            if (double.IsNaN(r) || r <= 0)
                return double.NaN;
            return PlaceGeometry.DistanceMeters(pad.Latitude, pad.Longitude, place.Latitude, place.Longitude, r);
        }

        static string Shown(string body)
        {
            return string.IsNullOrWhiteSpace(body) ? "?" : body.Trim();
        }

        // ---- the dropdown ----

        /// <summary>
        /// Entry 0 clears the choice; the places of the rocket's body follow (built-ins first, as given). A chosen place
        /// on another body is added at the end ("Name · Body") so that the list shows the real choice.
        /// </summary>
        public static ReturnDropdownModel Dropdown(IReadOnlyList<ReturnPlace> forBody, ReturnPlace chosen)
        {
            var m = new ReturnDropdownModel();
            m.Labels.Add(NoneLabel);
            m.Places.Add(null);
            int selected = 0;
            if (forBody != null)
            {
                foreach (ReturnPlace p in forBody)
                {
                    if (p == null)
                        continue;
                    if (chosen != null && string.Equals(p.Id, chosen.Id, StringComparison.OrdinalIgnoreCase))
                        selected = m.Labels.Count;
                    m.Labels.Add(p.Name);
                    m.Places.Add(p);
                }
            }
            if (chosen != null && selected == 0)
            {
                m.Labels.Add(chosen.Name + " · " + chosen.Body);
                m.Places.Add(chosen);
                selected = m.Labels.Count - 1;
            }
            m.Selected = selected;
            return m;
        }

        /// <summary>Null when the rocket can choose this place; else the sentence that says why not.</summary>
        public static string ChooseRefusal(ReturnPlace place, string vesselBody)
        {
            if (place == null)
                return null;
            PlaceVerdict v = PlaceRules.Validate(place.Name, place.Body, place.Latitude, place.Longitude, vesselBody, null);
            if (PlaceRules.CanChoose(v))
                return null;
            if ((v & PlaceVerdict.WrongBody) != 0)
                return "'" + place.Name + "' is on " + place.Body + " but the rocket is at " + Shown(vesselBody) + ": it cannot be chosen.";
            return PlaceRules.Describe(v & PlaceRules.ChooseBlockers);
        }

        // ---- names and sentences ----

        /// <summary>"Here Kerbin 1", "Picked Mun 2", "Point Kerbin 1": the lowest number not taken (names are compared without case).</summary>
        public static string AutoName(PlaceKind kind, string body, IEnumerable<string> existingNames)
        {
            string prefix = kind == PlaceKind.Captured ? "Here" : kind == PlaceKind.Picked ? "Picked" : "Point";
            string b = Shown(body);
            if (b.Length > 20)
                b = b.Substring(0, 20).TrimEnd();
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (existingNames != null)
                foreach (string n in existingNames)
                    taken.Add(PlaceRules.CleanName(n));
            for (int i = 1; i < 10000; i++)
            {
                string candidate = prefix + " " + b + " " + i;
                if (!taken.Contains(candidate))
                    return candidate;
            }
            return prefix + " " + b + " " + Guid.NewGuid().ToString("N").Substring(0, 6);
        }

        /// <summary>The note after a place was added: saved, chosen or not, and the sea warning.</summary>
        public static string AddedNote(ReturnPlace added, bool chosen, string vesselBody, double? terrainHeight)
        {
            if (added == null)
                return "";
            string text = "Added '" + added.Name + "'";
            if (chosen)
                text += " and chosen for this rocket.";
            else
                text += ". It is on " + added.Body + " but the rocket is at " + Shown(vesselBody) + ", so it is not chosen.";
            if (HasSeaWarning(added, terrainHeight))
                text += " " + SeaWarning(terrainHeight.Value);
            return text;
        }
    }
}
