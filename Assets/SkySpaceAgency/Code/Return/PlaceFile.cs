using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SkySpaceAgency.Return
{
    // The places file, <mod>/places/places.json (spec, "Data"):
    //   { "version": 1, "places": [ { id, name, kind, body, latitude, longitude } ],
    //     "choices": { "<vessel guid>": "<place id>" } }
    // Built-ins are never written. Pure text in, text out: reading and writing the disk is the glue's job.
    // Nothing throws: a file that cannot be read gives an error and no store.
    public static class PlaceFile
    {
        public const int CurrentVersion = 1;

        public static string ToJson(PlaceStore store)
        {
            var root = new JObject();
            root["version"] = CurrentVersion;
            var places = new JArray();
            var choices = new JObject();
            if (store != null)
            {
                foreach (ReturnPlace p in store.Saved)
                {
                    if (p.BuiltIn)
                        continue;
                    places.Add(new JObject
                    {
                        ["id"] = p.Id,
                        ["name"] = p.Name,
                        ["kind"] = p.Kind.ToString(),
                        ["body"] = p.Body,
                        ["latitude"] = p.Latitude,
                        ["longitude"] = p.Longitude,
                    });
                }
                var keys = new List<string>(store.Choices.Keys);
                keys.Sort(StringComparer.Ordinal);
                foreach (string key in keys)
                    choices[key] = store.Choices[key];
            }
            root["places"] = places;
            root["choices"] = choices;
            var sw = new StringWriter(CultureInfo.InvariantCulture);
            using (var jw = new JsonTextWriter(sw) { Formatting = Formatting.Indented })
                root.WriteTo(jw);
            return sw.ToString();
        }

        public static PlaceStore FromJson(string text, out string error)
        {
            IReadOnlyList<string> notes;
            return FromJson(text, out error, out notes);
        }

        // Returns the saved places and choices (no built-ins), or null with an error when the text is empty,
        // is not JSON, is not an object, or has a version other than 1. A place entry that cannot be used, or a
        // choice that names a place the file does not have, is dropped and reported in notes; the rest loads.
        // A choice that names a built-in is kept: the built-ins arrive later from the game.
        public static PlaceStore FromJson(string text, out string error, out IReadOnlyList<string> notes)
        {
            var noteList = new List<string>();
            notes = noteList;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "the file is empty";
                return null;
            }

            JToken rootToken;
            try
            {
                using (var jr = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
                {
                    rootToken = JToken.ReadFrom(jr);
                    if (jr.Read())
                    {
                        error = "the file has text after the JSON value";
                        return null;
                    }
                }
            }
            catch (Exception e)
            {
                error = "the file is not valid JSON: " + e.Message;
                return null;
            }

            JObject root = rootToken as JObject;
            if (root == null)
            {
                error = "the file does not hold a JSON object";
                return null;
            }

            JToken versionToken = root["version"];
            if (versionToken == null || (versionToken.Type != JTokenType.Integer) || (long)versionToken != CurrentVersion)
            {
                error = "unsupported version " + (versionToken == null ? "(none)" : versionToken.ToString(Formatting.None))
                    + " (this build reads version " + CurrentVersion + ")";
                return null;
            }

            var store = new PlaceStore();
            JArray places = root["places"] as JArray;
            if (root["places"] != null && places == null)
                noteList.Add("'places' is not a list: ignored");
            if (places != null)
            {
                for (int i = 0; i < places.Count; i++)
                    ReadPlace(store, places[i], i, noteList);
            }

            JObject choices = root["choices"] as JObject;
            if (root["choices"] != null && choices == null)
                noteList.Add("'choices' is not an object: ignored");
            if (choices != null)
            {
                foreach (KeyValuePair<string, JToken> c in choices)
                {
                    string vessel = c.Key == null ? "" : c.Key.Trim();
                    string placeId = c.Value != null && c.Value.Type == JTokenType.String ? (string)c.Value : null;
                    if (vessel.Length == 0 || string.IsNullOrEmpty(placeId))
                    {
                        noteList.Add("dropped a choice that is not 'vessel guid -> place id' (key '" + c.Key + "')");
                        continue;
                    }
                    if (placeId.StartsWith(ReturnPlace.BuiltInPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        store.SetChoiceUnchecked(vessel, placeId);
                        continue;
                    }
                    if (store.Find(placeId) == null)
                    {
                        noteList.Add("dropped the choice of vessel " + vessel + ": place " + placeId + " is not in the file");
                        continue;
                    }
                    store.SetChoiceUnchecked(vessel, store.Find(placeId).Id);
                }
            }
            return store;
        }

        static void ReadPlace(PlaceStore store, JToken token, int index, List<string> notes)
        {
            string label = "place #" + (index + 1);
            JObject o = token as JObject;
            if (o == null)
            {
                notes.Add("dropped " + label + ": not an object");
                return;
            }
            string id = Str(o["id"]);
            string name = Str(o["name"]);
            string body = Str(o["body"]);
            if (id == null || id.Trim().Length == 0)
            {
                notes.Add("dropped " + label + " ('" + name + "'): no id");
                return;
            }
            double lat, lon;
            if (!Num(o["latitude"], out lat) || !Num(o["longitude"], out lon))
            {
                notes.Add("dropped " + label + " ('" + name + "'): latitude or longitude is not a number");
                return;
            }
            PlaceKind kind;
            string kindText = Str(o["kind"]);
            if (kindText == null || !Enum.TryParse(kindText, true, out kind) || !Enum.IsDefined(typeof(PlaceKind), kind))
            {
                notes.Add(label + " ('" + name + "'): unknown kind '" + kindText + "', read as Typed");
                kind = PlaceKind.Typed;
            }
            string error;
            ReturnPlace added = store.Add(new ReturnPlace(id.Trim(), name, kind, body, lat, lon), out error);
            if (added == null)
                notes.Add("dropped " + label + " ('" + name + "'): " + error);
        }

        static string Str(JToken t)
        {
            return t != null && t.Type == JTokenType.String ? (string)t : null;
        }

        static bool Num(JToken t, out double value)
        {
            value = 0;
            if (t == null || (t.Type != JTokenType.Float && t.Type != JTokenType.Integer))
                return false;
            value = (double)t;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
