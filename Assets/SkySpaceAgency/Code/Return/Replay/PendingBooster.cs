using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>
    /// A booster the mission still owes the player: its in-flight copy is replayed from <see cref="AnchorUt"/>, and (when it landed)
    /// the terminal stage appears at <see cref="TouchdownUt"/> (spec sections 5 and 6). One file per record, <c>pending_&lt;id&gt;.json</c>.
    /// </summary>
    public sealed class PendingBooster
    {
        public const int CurrentVersion = 1;

        public string RecordId = "";
        public string VesselGuid = "";
        public string VesselName = "";
        /// <summary>Mission UT at which the checkpoint resumes: the recorded flight's first sample plays then.</summary>
        public double AnchorUt;
        /// <summary>The recorded flight's first-sample UT.</summary>
        public double FlightStartUt;
        /// <summary>The stage's capture time in Redux's record (a pending record newer than the current UT is stale).</summary>
        public double CaptureUt;
        /// <summary>UT of the touchdown; NaN for a replay-only record.</summary>
        public double TouchdownUt = double.NaN;
        /// <summary>The terminal stage as the game serialises a vessel (IOProvider JSON), or empty for a replay-only record.</summary>
        public string AssemblyJson = "";
        /// <summary>True once the replay has ended (or never started): only the landed swap is left to do.</summary>
        public bool ReplayDone;
        /// <summary>True once the driver found the copy and fixed <see cref="AnchorUt"/> on the real game time (a reload keeps that mapping).</summary>
        public bool Adopted;

        public bool WillLand => !double.IsNaN(TouchdownUt) && !string.IsNullOrEmpty(AssemblyJson);
        /// <summary>The touchdown time on the mission's clock (NaN without a touchdown).</summary>
        public double MissionTouchdownUt => double.IsNaN(TouchdownUt) ? double.NaN : Clock.MissionUt(TouchdownUt);
        public ReplayClock Clock => new ReplayClock(FlightStartUt, AnchorUt);

        public static string FileName(string recordId) => "pending_" + FlightFile.SafeId(recordId) + ".json";

        public string ToJson()
        {
            var root = new JObject
            {
                ["version"] = CurrentVersion,
                ["recordId"] = RecordId,
                ["vesselGuid"] = VesselGuid,
                ["vesselName"] = VesselName,
                ["anchorUt"] = AnchorUt,
                ["flightStartUt"] = FlightStartUt,
                ["captureUt"] = CaptureUt,
                ["touchdownUt"] = double.IsNaN(TouchdownUt) ? JValue.CreateNull() : new JValue(TouchdownUt),
                ["replayDone"] = ReplayDone,
                ["adopted"] = Adopted,
                ["assembly"] = AssemblyJson ?? "",
            };
            var sw = new StringWriter(CultureInfo.InvariantCulture);
            using (var jw = new JsonTextWriter(sw) { Formatting = Formatting.None })
                root.WriteTo(jw);
            return sw.ToString();
        }

        public static bool TryParse(string text, out PendingBooster pending, out string error)
        {
            pending = null;
            error = null;
            try
            {
                if (string.IsNullOrWhiteSpace(text)) { error = "the file is empty"; return false; }
                JObject root = JObject.Parse(text);
                int version = (int?)root["version"] ?? 0;
                if (version < 1 || version > CurrentVersion) { error = "unsupported format version " + version; return false; }
                var p = new PendingBooster
                {
                    RecordId = (string)root["recordId"] ?? "",
                    VesselGuid = (string)root["vesselGuid"] ?? "",
                    VesselName = (string)root["vesselName"] ?? "",
                    AnchorUt = (double?)root["anchorUt"] ?? 0,
                    FlightStartUt = (double?)root["flightStartUt"] ?? 0,
                    CaptureUt = (double?)root["captureUt"] ?? 0,
                    ReplayDone = (bool?)root["replayDone"] ?? false,
                    Adopted = (bool?)root["adopted"] ?? false,
                    AssemblyJson = (string)root["assembly"] ?? "",
                };
                JToken td = root["touchdownUt"];
                p.TouchdownUt = td == null || td.Type == JTokenType.Null ? double.NaN : (double)td;
                if (string.IsNullOrEmpty(p.RecordId) || string.IsNullOrEmpty(p.VesselGuid)) { error = "no record or vessel id"; return false; }
                pending = p;
                return true;
            }
            catch (Exception e)
            {
                error = e.GetType().Name + ": " + e.Message;
                return false;
            }
        }
    }
}
