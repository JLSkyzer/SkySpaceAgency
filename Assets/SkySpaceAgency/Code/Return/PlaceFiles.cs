using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SkySpaceAgency.Return
{
    // The places file in the game folder (R1, task 4): <mod>/places/places.json, owned by one static holder.
    //  - loaded at first use (and again at each campaign load);
    //  - saved after every change, by a temporary file then a rename;
    //  - a file the reader refuses is moved to places.bad-<yyyyMMdd-HHmmss>.json and the list starts again from the
    //    built-ins; nothing is lost silently, the log line says where the old file went;
    //  - the built-ins (the stock barge, the KSC pad when the game answers) are refreshed here, never saved.
    // The holder also owns the two pickers, so that the plugin can tick and cancel them without the tab.
    // Every "[Return] place:" log line of the feature goes through Log / Warn.
    public static class ReturnPlaces
    {
        public const string FileName = "places.json";
        const float PadRetrySeconds = 1f;

        static PlaceStore _store;
        static bool _loadFailed;
        static float _nextBuiltInRetry;
        static IPlacePicker _map, _view;

        // Set when the last save failed (or saving is off): the tab shows it. Null when all is well.
        public static string SaveWarning { get; private set; }

        public static IPlacePicker Map => _map ??= new MapPlacePicker();
        public static IPlacePicker View => _view ??= new ViewPlacePicker();

        static string Folder => SkySpaceAgencyPlugin.PlacesFolder;
        static string FilePath => Path.Combine(Folder, FileName);

        public static void Log(string text) => SkySpaceAgencyPlugin.logger?.LogInfo("[Return] place: " + text);
        public static void Warn(string text) => SkySpaceAgencyPlugin.logger?.LogWarning("[Return] place: " + text);

        // The store, loaded on first use.
        public static PlaceStore Store => _store ?? Load();

        // Campaign load: forget what is in memory and read the file again.
        public static void Reload()
        {
            CancelPickers("places reloaded");
            _store = null;
            _loadFailed = false;
            SaveWarning = null;
            Load();
        }

        // ---- changes: each one logs, then saves ----

        public static ReturnPlace Add(ReturnPlace place, out string error)
        {
            ReturnPlace stored = Store.Add(place, out error);
            if (stored == null)
            {
                Warn("add refused: " + error);
                return null;
            }
            Log(string.Format(CultureInfo.InvariantCulture, "add {0} {1} '{2}' on {3}, latitude {4:0.00000}, longitude {5:0.00000}",
                stored.Id, stored.Kind, stored.Name, stored.Body, stored.Latitude, stored.Longitude));
            Save();
            return stored;
        }

        public static bool Rename(string id, string name, out string error)
        {
            if (!Store.Rename(id, name, out error))
            {
                Warn("rename of " + id + " refused: " + error);
                return false;
            }
            Log("rename " + id + " to '" + PlaceRules.CleanName(name) + "'");
            Save();
            return true;
        }

        public static bool Remove(string id, out string error)
        {
            error = null;
            ReturnPlace p = Store.Find(id);
            if (p == null)
            {
                error = "no such place";
                Warn("remove of " + id + " refused: " + error);
                return false;
            }
            if (p.BuiltIn)
            {
                error = "a built-in place cannot be deleted";
                Warn("remove of " + id + " refused: " + error);
                return false;
            }
            if (!Store.Remove(id))
            {
                error = "the place could not be removed";
                Warn("remove of " + id + " refused: " + error);
                return false;
            }
            Log("remove " + id + " '" + p.Name + "' (the choices that named it are cleared)");
            Save();
            return true;
        }

        public static bool Choose(string vesselGuid, string placeId)
        {
            if (!Store.Choose(vesselGuid, placeId))
            {
                Warn("choose refused: vessel " + vesselGuid + ", place " + placeId);
                return false;
            }
            Log("choose: vessel " + vesselGuid + " aims at " + placeId);
            Save();
            return true;
        }

        public static bool ClearChoice(string vesselGuid)
        {
            if (!Store.ClearChoice(vesselGuid))
                return false;
            Log("choose: vessel " + vesselGuid + " has no return point any more");
            Save();
            return true;
        }

        // ---- built-ins ----

        // Asks the game for the built-ins. The barge is fixed; the KSC pad only answers while the home world's local
        // space is loaded, so while it is missing the read is retried once a second at most. force: read now.
        public static void RefreshBuiltIns(bool force = false)
        {
            PlaceStore store = _store;
            if (store == null)
                return;
            bool hadPad = store.Find(ReturnPlace.PadId) != null;
            float now = Time.realtimeSinceStartup;
            if (!force)
            {
                if (hadPad || now < _nextBuiltInRetry)
                    return;
            }
            _nextBuiltInRetry = now + PadRetrySeconds;
            List<ReturnPlace> list = PlaceReads.BuiltIns();
            bool hasPad = list.Exists(p => p.Id == ReturnPlace.PadId);
            store.SetBuiltIns(list);
            if (force || hasPad != hadPad)
                Log("built-ins: stock barge" + (hasPad ? ", KSC pad" : "; the KSC pad is not available here, omitted until the game answers"));
        }

        // ---- pickers ----

        // Called every frame by the plugin; only a waiting picker is ticked.
        public static void TickPickers()
        {
            try
            {
                if (_map != null && _map.Waiting)
                    _map.Tick();
                if (_view != null && _view.Waiting)
                    _view.Tick();
            }
            catch (Exception e)
            {
                Warn("picker tick failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        // Window closed, vessel changed, scene changed: abandons any pending pick (silent for the pickers).
        public static void CancelPickers(string reason)
        {
            try
            {
                bool any = (_map != null && _map.Waiting) || (_view != null && _view.Waiting);
                _map?.Cancel();
                _view?.Cancel();
                if (any)
                    Log("picker cancelled (" + reason + ")");
            }
            catch (Exception e)
            {
                Warn("picker cancel failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        // ---- the file ----

        static PlaceStore Load()
        {
            string path = FilePath;
            PlaceStore store = null;
            try
            {
                if (!File.Exists(path))
                {
                    Log("no places file yet at " + path + ": starting with the built-ins only");
                }
                else
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    string error;
                    IReadOnlyList<string> notes;
                    store = PlaceFile.FromJson(text, out error, out notes);
                    if (store == null)
                    {
                        MoveAside(path, error);
                    }
                    else
                    {
                        foreach (string note in notes)
                            Warn("load: " + note);
                        if (notes.Count > 0)
                            CopyAside(path, "entries were dropped");
                        Log(string.Format(CultureInfo.InvariantCulture, "loaded {0} place(s) and {1} choice(s) from {2}",
                            store.Saved.Count, store.Choices.Count, path));
                    }
                }
            }
            catch (Exception e)
            {
                // Unreadable right now (locked, no rights): keep working in memory and never overwrite the file.
                _loadFailed = true;
                SaveWarning = "The places file could not be read, so changes are not saved: " + e.Message;
                Warn("could not read " + path + ": " + e.GetType().Name + ": " + e.Message + "; changes will not be saved");
            }
            _store = store ?? new PlaceStore();
            RefreshBuiltIns(true);
            return _store;
        }

        static string BadName()
        {
            return "places.bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json";
        }

        static void MoveAside(string path, string reason)
        {
            string bad = Path.Combine(Folder, BadName());
            try
            {
                File.Move(path, bad);
                Warn("the places file was refused (" + reason + "); it was moved to " + bad + " and the list starts again from the built-ins");
            }
            catch (Exception e)
            {
                _loadFailed = true;
                SaveWarning = "The places file is damaged and could not be moved aside, so changes are not saved.";
                Warn("the places file was refused (" + reason + ") and could not be moved to " + bad + ": " + e.Message + "; changes will not be saved");
            }
        }

        // Entries were dropped while reading: the next save rewrites the file without them, so keep a copy first.
        static void CopyAside(string path, string reason)
        {
            string bad = Path.Combine(Folder, BadName());
            try
            {
                File.Copy(path, bad, false);
                Warn("a copy of the places file (" + reason + ") was kept at " + bad);
            }
            catch (Exception e)
            {
                Warn("could not keep a copy of the places file at " + bad + ": " + e.Message);
            }
        }

        static bool Save()
        {
            if (_loadFailed)
                return false;   // SaveWarning already says why
            SaveWarning = null;
            try
            {
                Directory.CreateDirectory(Folder);
                string path = FilePath;
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, PlaceFile.ToJson(Store), new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null); }
                    catch (Exception)
                    {
                        File.Copy(tmp, path, true);
                        File.Delete(tmp);
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
                return true;
            }
            catch (Exception e)
            {
                SaveWarning = "The places could not be saved: " + e.Message;
                Warn("save failed: " + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }
    }
}
