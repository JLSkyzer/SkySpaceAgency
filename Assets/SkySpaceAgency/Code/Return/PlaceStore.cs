using System;
using System.Collections.Generic;

namespace SkySpaceAgency.Return
{
    // The shared list of places and the choice of each rocket (spec, "Data"). Pure.
    //  - saved places: what the file holds; built-ins: supplied by the game glue, never saved;
    //  - choices: vessel GUID -> place id (a built-in's id may be kept while the built-in is absent).
    // Names are unique across saved places and built-ins, case-insensitive, trimmed, 1 to 40 characters.
    // Nothing throws: failures return null / false with a reason.
    public sealed class PlaceStore
    {
        readonly List<ReturnPlace> saved = new List<ReturnPlace>();
        List<ReturnPlace> builtIns = new List<ReturnPlace>();
        readonly Dictionary<string, string> choices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Saved places, in the order they were added.
        public IReadOnlyList<ReturnPlace> Saved { get { return saved; } }

        public IReadOnlyList<ReturnPlace> BuiltIns { get { return builtIns; } }

        // Built-ins first, then saved places.
        public IReadOnlyList<ReturnPlace> All
        {
            get
            {
                var all = new List<ReturnPlace>(builtIns.Count + saved.Count);
                all.AddRange(builtIns);
                all.AddRange(saved);
                return all;
            }
        }

        // vessel GUID -> place id, as kept (including ids of built-ins that are absent right now).
        public IReadOnlyDictionary<string, string> Choices { get { return choices; } }

        // Replaces the built-ins. Each is marked BuiltIn; entries that are null, have an empty id or an id
        // already listed are ignored. Saved places and choices are untouched.
        public void SetBuiltIns(IEnumerable<ReturnPlace> list)
        {
            var next = new List<ReturnPlace>();
            if (list != null)
            {
                foreach (ReturnPlace p in list)
                {
                    if (p == null || p.Id.Length == 0)
                        continue;
                    if (next.Exists(x => SameId(x.Id, p.Id)))
                        continue;
                    next.Add(p.WithBuiltIn(true));
                }
            }
            builtIns = next;
        }

        public ReturnPlace Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (ReturnPlace p in builtIns)
                if (SameId(p.Id, id))
                    return p;
            foreach (ReturnPlace p in saved)
                if (SameId(p.Id, id))
                    return p;
            return null;
        }

        // Places of a body (names compared without case): built-ins first, then saved places in order.
        public List<ReturnPlace> PlacesFor(string body)
        {
            var result = new List<ReturnPlace>();
            if (string.IsNullOrWhiteSpace(body))
                return result;
            foreach (ReturnPlace p in builtIns)
                if (PlaceRules.SameBody(p.Body, body))
                    result.Add(p);
            foreach (ReturnPlace p in saved)
                if (PlaceRules.SameBody(p.Body, body))
                    result.Add(p);
            return result;
        }

        // Adds a saved place. The stored place has the trimmed name, and a fresh GUID when its id is empty.
        // Returns it, or null with a reason. Built-ins, ids that start with "builtin:", an id already used,
        // an empty body, a bad or duplicate name, and a latitude or longitude out of range are refused.
        public ReturnPlace Add(ReturnPlace place, out string error)
        {
            error = null;
            if (place == null)
            {
                error = "no place given";
                return null;
            }
            if (place.BuiltIn)
            {
                error = "a built-in place cannot be added";
                return null;
            }
            if (place.Id.StartsWith(ReturnPlace.BuiltInPrefix, StringComparison.OrdinalIgnoreCase))
            {
                error = "the id '" + place.Id + "' is reserved for built-in places";
                return null;
            }
            if (place.Id.Length > 0 && Find(place.Id) != null)
            {
                error = "a place with the id '" + place.Id + "' already exists";
                return null;
            }
            if (place.Body.Trim().Length == 0)
            {
                error = "the place has no body";
                return null;
            }
            // The body is compared with itself: only the name and the coordinates can fail here.
            PlaceVerdict v = PlaceRules.Validate(place.Name, place.Body, place.Latitude, place.Longitude,
                place.Body, null, AllNames());
            if (!PlaceRules.CanSave(v))
            {
                error = PlaceRules.Describe(v & PlaceRules.SaveBlockers);
                return null;
            }
            string id = place.Id.Length > 0 ? place.Id : ReturnPlace.NewId();
            ReturnPlace stored = new ReturnPlace(id, PlaceRules.CleanName(place.Name), place.Kind, place.Body.Trim(),
                place.Latitude, place.Longitude, false);
            saved.Add(stored);
            return stored;
        }

        // Renames a saved place. Built-ins and unknown ids are refused; the same name in another case is allowed
        // for the place itself.
        public bool Rename(string id, string newName, out string error)
        {
            error = null;
            ReturnPlace p = Find(id);
            if (p == null)
            {
                error = "no place with the id '" + id + "'";
                return false;
            }
            if (p.BuiltIn)
            {
                error = "a built-in place cannot be renamed";
                return false;
            }
            PlaceVerdict v = PlaceRules.NameVerdict(newName, AllNames(), p.Name);
            if (v != PlaceVerdict.None)
            {
                error = PlaceRules.Describe(v);
                return false;
            }
            int index = saved.IndexOf(p);
            saved[index] = p.WithName(PlaceRules.CleanName(newName));
            return true;
        }

        // Removes a saved place and clears the choices that named it. Built-ins and unknown ids: false.
        public bool Remove(string id)
        {
            ReturnPlace p = Find(id);
            if (p == null || p.BuiltIn)
                return false;
            saved.Remove(p);
            var stale = new List<string>();
            foreach (KeyValuePair<string, string> c in choices)
                if (SameId(c.Value, p.Id))
                    stale.Add(c.Key);
            foreach (string key in stale)
                choices.Remove(key);
            return true;
        }

        // The rocket aims at this place. False (nothing changed) when the vessel GUID is empty or the place is
        // unknown. A built-in must be present. The body guard is the caller's (PlaceRules).
        public bool Choose(string vesselGuid, string placeId)
        {
            if (string.IsNullOrWhiteSpace(vesselGuid))
                return false;
            ReturnPlace p = Find(placeId);
            if (p == null)
                return false;
            choices[vesselGuid.Trim()] = p.Id;
            return true;
        }

        // Forgets the rocket's choice. True when there was one.
        public bool ClearChoice(string vesselGuid)
        {
            return !string.IsNullOrWhiteSpace(vesselGuid) && choices.Remove(vesselGuid.Trim());
        }

        // The place the rocket aims at, or null: no choice, or the place is absent (a built-in not supplied now).
        public ReturnPlace ChoiceFor(string vesselGuid)
        {
            string id = ChoiceIdFor(vesselGuid);
            return id == null ? null : Find(id);
        }

        // The id kept for the rocket, even when the place itself is absent right now.
        public string ChoiceIdFor(string vesselGuid)
        {
            if (string.IsNullOrWhiteSpace(vesselGuid))
                return null;
            string id;
            return choices.TryGetValue(vesselGuid.Trim(), out id) ? id : null;
        }

        // Used by the file reader: keeps a choice without checking the place (see PlaceFile).
        internal void SetChoiceUnchecked(string vesselGuid, string placeId)
        {
            choices[vesselGuid] = placeId;
        }

        IEnumerable<string> AllNames()
        {
            foreach (ReturnPlace p in builtIns)
                yield return p.Name;
            foreach (ReturnPlace p in saved)
                yield return p.Name;
        }

        static bool SameId(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
