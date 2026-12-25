using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SkySpaceAgency.Return.Replay.Game
{
    /// <summary>The flights folder (<c>&lt;mod&gt;/flights</c>, kept at install): flight files and pending-booster files.
    /// Every write goes through a temporary file then a rename. Nothing here throws; a failure is returned as text.</summary>
    public static class ReplayFiles
    {
        /// <summary>The flight files kept (the newest by write time).</summary>
        public const int KeepFlights = 10;

        public static string Folder => SkySpaceAgencyPlugin.FlightsFolder;

        static void Log(string text) => SkySpaceAgencyPlugin.logger?.LogInfo("[Replay] " + text);
        static void Warn(string text) => SkySpaceAgencyPlugin.logger?.LogWarning("[Replay] " + text);

        public static bool SaveFlight(FlightRecord record, out string path)
        {
            path = Path.Combine(Folder, FlightFile.FileName(record.RecordId));
            return Write(path, FlightFile.ToJson(record));
        }

        public static FlightRecord LoadFlight(string recordId)
        {
            string path = Path.Combine(Folder, FlightFile.FileName(recordId));
            if (!File.Exists(path)) return null;
            try
            {
                if (FlightFile.TryParse(File.ReadAllText(path), out FlightRecord record, out string error)) return record;
                Warn("flight file " + Path.GetFileName(path) + " refused: " + error);
            }
            catch (Exception e) { Warn("flight file " + Path.GetFileName(path) + " unreadable: " + e.GetType().Name + ": " + e.Message); }
            return null;
        }

        public static bool SavePending(PendingBooster pending) =>
            Write(Path.Combine(Folder, PendingBooster.FileName(pending.RecordId)), pending.ToJson());

        public static void DeletePending(string recordId)
        {
            try
            {
                string path = Path.Combine(Folder, PendingBooster.FileName(recordId));
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e) { Warn("cannot delete the pending file of " + recordId + ": " + e.Message); }
        }

        public static List<PendingBooster> LoadAllPending()
        {
            var result = new List<PendingBooster>();
            try
            {
                if (!Directory.Exists(Folder)) return result;
                foreach (string path in Directory.GetFiles(Folder, "pending_*.json"))
                {
                    try
                    {
                        if (PendingBooster.TryParse(File.ReadAllText(path), out PendingBooster p, out string error)) result.Add(p);
                        else Warn("pending file " + Path.GetFileName(path) + " refused: " + error);
                    }
                    catch (Exception e) { Warn("pending file " + Path.GetFileName(path) + " unreadable: " + e.Message); }
                }
            }
            catch (Exception e) { Warn("cannot list the flights folder: " + e.GetType().Name + ": " + e.Message); }
            return result;
        }

        /// <summary>Keeps the newest <see cref="KeepFlights"/> flight files.</summary>
        public static void Prune()
        {
            try
            {
                if (!Directory.Exists(Folder)) return;
                var files = new DirectoryInfo(Folder).GetFiles("flight_*.json").OrderByDescending(f => f.LastWriteTimeUtc).ToList();
                for (int i = KeepFlights; i < files.Count; i++)
                {
                    files[i].Delete();
                    Log("pruned old flight file " + files[i].Name);
                }
            }
            catch (Exception e) { Warn("prune failed: " + e.Message); }
        }

        static bool Write(string path, string text)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllText(temp, text);
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                Warn("cannot write " + Path.GetFileName(path) + ": " + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }
    }
}
