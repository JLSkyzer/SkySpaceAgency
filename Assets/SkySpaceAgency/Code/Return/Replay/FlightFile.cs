using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>
    /// The flight file, <c>&lt;mod&gt;/flights/flight_&lt;recordId&gt;.json</c> (spec section 3):
    /// <c>{ "version": 1, "recordId", "vesselGuid", "vesselName", "body", "captureUt", "startUt", "sampleHz", "outcome",
    /// "endUt", "touchdownUt", "samples": [[ut, px, py, pz, qx, qy, qz, qw, throttle, legs], ...] }</c>.
    /// Text in, text out: the disk is the glue's job. Nothing throws: a file the reader refuses gives an error and no record.
    /// </summary>
    public static class FlightFile
    {
        public static string FileName(string recordId) => "flight_" + SafeId(recordId) + ".json";

        /// <summary>A record id as a file-name part (Redux ids are GUID-like, but never trust a name).</summary>
        public static string SafeId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "unknown";
            var chars = new char[id.Length];
            for (int i = 0; i < id.Length; i++)
                chars[i] = char.IsLetterOrDigit(id[i]) || id[i] == '-' || id[i] == '_' ? id[i] : '_';
            return new string(chars);
        }

        public static string ToJson(FlightRecord record)
        {
            var root = new JObject
            {
                ["version"] = FlightRecord.CurrentVersion,
                ["recordId"] = record.RecordId,
                ["vesselGuid"] = record.VesselGuid,
                ["vesselName"] = record.VesselName,
                ["body"] = record.Body,
                ["captureUt"] = record.CaptureUt,
                ["startUt"] = record.StartUt,
                ["sampleHz"] = record.SampleHz,
                ["outcome"] = record.Outcome.ToString(),
                ["endUt"] = Num(record.EndUt),
                ["touchdownUt"] = Num(record.TouchdownUt),
            };
            var samples = new JArray();
            foreach (FlightSample s in record.Samples)
                samples.Add(new JArray(s.Ut, s.Px, s.Py, s.Pz, s.Qx, s.Qy, s.Qz, s.Qw, Math.Round(s.Throttle, 3), Math.Round(s.Legs, 3)));
            root["samples"] = samples;
            var sw = new StringWriter(CultureInfo.InvariantCulture);
            using (var jw = new JsonTextWriter(sw) { Formatting = Formatting.None })
                root.WriteTo(jw);
            return sw.ToString();
        }

        // NaN is not valid JSON: it is written as null.
        static JToken Num(double v) => double.IsNaN(v) || double.IsInfinity(v) ? JValue.CreateNull() : new JValue(v);

        public static bool TryParse(string text, out FlightRecord record, out string error)
        {
            record = null;
            error = null;
            try
            {
                if (string.IsNullOrWhiteSpace(text)) { error = "the file is empty"; return false; }
                JObject root = JObject.Parse(text);
                int version = (int?)root["version"] ?? 0;
                if (version < 1) { error = "no version"; return false; }
                if (version > FlightRecord.CurrentVersion)
                {
                    error = "format version " + version + " is newer than this mod reads (" + FlightRecord.CurrentVersion + ")";
                    return false;
                }
                var r = new FlightRecord
                {
                    Version = version,
                    RecordId = (string)root["recordId"] ?? "",
                    VesselGuid = (string)root["vesselGuid"] ?? "",
                    VesselName = (string)root["vesselName"] ?? "",
                    Body = (string)root["body"] ?? "",
                    CaptureUt = (double?)root["captureUt"] ?? 0,
                    StartUt = (double?)root["startUt"] ?? 0,
                    SampleHz = (double?)root["sampleHz"] ?? FlightRecorder.DefaultHz,
                    EndUt = Read(root["endUt"]),
                    TouchdownUt = Read(root["touchdownUt"]),
                };
                if (!Enum.TryParse((string)root["outcome"], out FlightOutcome outcome)) outcome = FlightOutcome.Abandoned;
                r.Outcome = outcome;
                var array = root["samples"] as JArray;
                if (array == null) { error = "no samples"; return false; }
                double last = double.NegativeInfinity;
                foreach (JToken t in array)
                {
                    var a = t as JArray;
                    if (a == null || a.Count < 10) continue;
                    var s = new FlightSample((double)a[0], (double)a[1], (double)a[2], (double)a[3], (double)a[4], (double)a[5],
                        (double)a[6], (double)a[7], (float)a[8], (float)a[9]);
                    if (!s.IsFinite || s.Ut <= last) continue; // strictly increasing times: a repeat or a step back is dropped
                    last = s.Ut;
                    r.Samples.Add(s);
                }
                if (!r.IsFlight) { error = "fewer than " + FlightRecord.MinSamples + " usable samples (" + r.Samples.Count + ")"; return false; }
                r.StartUt = r.Samples[0].Ut;
                record = r;
                return true;
            }
            catch (Exception e)
            {
                error = e.GetType().Name + ": " + e.Message;
                return false;
            }
        }

        static double Read(JToken t) => t == null || t.Type == JTokenType.Null ? double.NaN : (double)t;
    }
}
