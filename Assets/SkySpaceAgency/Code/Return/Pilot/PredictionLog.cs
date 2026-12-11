using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    /// <summary>One predicted landing (or impact) point, and later the real one. Latitude and longitude in degrees.</summary>
    public readonly struct PredictionRecord
    {
        /// <summary>The phase the pilot was in when it made the prediction.</summary>
        public readonly ReturnPhase Phase;
        /// <summary>Game time of the prediction.</summary>
        public readonly double Time;
        public readonly double PredictedLat, PredictedLon;
        /// <summary>True once the real point is known.</summary>
        public readonly bool Resolved;
        public readonly double ActualLat, ActualLon;
        /// <summary>Great-circle distance between predicted and actual, metres (NaN until resolved).</summary>
        public readonly double ErrorMetres;
        /// <summary>Game time of the real touchdown (NaN until resolved).</summary>
        public readonly double ActualTime;

        public PredictionRecord(ReturnPhase phase, double time, double predLat, double predLon)
        {
            Phase = phase; Time = time; PredictedLat = predLat; PredictedLon = predLon;
            Resolved = false; ActualLat = double.NaN; ActualLon = double.NaN; ErrorMetres = double.NaN; ActualTime = double.NaN;
        }

        PredictionRecord(PredictionRecord r, double actLat, double actLon, double actTime, double error)
        {
            Phase = r.Phase; Time = r.Time; PredictedLat = r.PredictedLat; PredictedLon = r.PredictedLon;
            Resolved = true; ActualLat = actLat; ActualLon = actLon; ErrorMetres = error; ActualTime = actTime;
        }

        internal PredictionRecord WithActual(double actLat, double actLon, double actTime, double error) =>
            new PredictionRecord(this, actLat, actLon, actTime, error);
    }

    /// <summary>Count, mean and largest error of the resolved predictions (all zero or NaN when there are none).</summary>
    public readonly struct PredictionSummary
    {
        public readonly int Count;
        public readonly double MeanErrorMetres;
        public readonly double MaxErrorMetres;

        public PredictionSummary(int count, double mean, double max)
        {
            Count = count; MeanErrorMetres = mean; MaxErrorMetres = max;
        }

        /// <summary>"[Return] prediction error: n=3, mean 120 m, max 340 m", or "... none resolved yet".</summary>
        public string ToLogLine()
        {
            if (Count == 0) return "[Return] prediction error: none resolved yet";
            return "[Return] prediction error: n=" + Count.ToString(CultureInfo.InvariantCulture)
                + ", mean " + PredictionLog.Metres(MeanErrorMetres) + ", max " + PredictionLog.Metres(MaxErrorMetres);
        }
    }

    /// <summary>The predicted-against-actual landing record of a return: the pilot logs each prediction as it makes it, and
    /// when the real touchdown is known <see cref="Resolve"/> measures every prediction against it. The running mean and
    /// largest error are what a later calibration (a drag scale, like <c>reentry_drag_scale</c>) will read. Pure: no game
    /// type, nothing here throws.</summary>
    public sealed class PredictionLog
    {
        /// <summary>Kerbin's radius, metres: the default when no body radius is given.</summary>
        public const double KerbinRadius = 600000.0;

        readonly List<PredictionRecord> _records = new List<PredictionRecord>();

        /// <summary>Radius of the body the points are on, metres.</summary>
        public double BodyRadius { get; }

        public PredictionLog(double bodyRadius = KerbinRadius)
        {
            BodyRadius = ReturnPhases.IsFinite(bodyRadius) && bodyRadius > 0 ? bodyRadius : KerbinRadius;
        }

        public IReadOnlyList<PredictionRecord> Records => _records;

        public int ResolvedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _records.Count; i++) if (_records[i].Resolved) n++;
                return n;
            }
        }

        /// <summary>Great-circle distance in metres between two points (haversine), or NaN for a bad latitude, longitude or
        /// radius. Latitude -90..90, longitude -180..180.</summary>
        public static double GreatCircleMetres(double lat1, double lon1, double lat2, double lon2, double radius)
        {
            if (!ValidPoint(lat1, lon1) || !ValidPoint(lat2, lon2) || !ReturnPhases.IsFinite(radius) || radius <= 0)
                return double.NaN;
            double p1 = lat1 * Math.PI / 180.0, p2 = lat2 * Math.PI / 180.0;
            double dp = p2 - p1, dl = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dp / 2) * Math.Sin(dp / 2) + Math.Cos(p1) * Math.Cos(p2) * Math.Sin(dl / 2) * Math.Sin(dl / 2);
            a = Math.Max(0, Math.Min(1, a));
            return 2.0 * radius * Math.Asin(Math.Sqrt(a));
        }

        internal static bool ValidPoint(double lat, double lon) =>
            ReturnPhases.IsFinite(lat) && ReturnPhases.IsFinite(lon) && lat >= -90.0 && lat <= 90.0 && lon >= -180.0 && lon <= 180.0;

        /// <summary>Adds a prediction. Returns false (and adds nothing) for a bad point or time.</summary>
        public bool Predict(ReturnPhase phase, double time, double lat, double lon)
        {
            if (!ReturnPhases.IsFinite(time) || !ValidPoint(lat, lon)) return false;
            _records.Add(new PredictionRecord(phase, time, lat, lon));
            return true;
        }

        /// <summary>Measures every still-unresolved prediction against the real touchdown. Returns how many were resolved
        /// (0 for a bad point or time, which leaves everything as it was).</summary>
        public int Resolve(double actualLat, double actualLon, double actualTime)
        {
            if (!ReturnPhases.IsFinite(actualTime) || !ValidPoint(actualLat, actualLon)) return 0;
            int n = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                PredictionRecord r = _records[i];
                if (r.Resolved) continue;
                double err = GreatCircleMetres(r.PredictedLat, r.PredictedLon, actualLat, actualLon, BodyRadius);
                _records[i] = r.WithActual(actualLat, actualLon, actualTime, err);
                n++;
            }
            return n;
        }

        /// <summary>Mean and largest error of the resolved predictions.</summary>
        public PredictionSummary Summary() => Summarize(null);

        /// <summary>Same, for the predictions made in one phase only.</summary>
        public PredictionSummary SummaryFor(ReturnPhase phase) => Summarize(phase);

        PredictionSummary Summarize(ReturnPhase? only)
        {
            int n = 0;
            double sum = 0, max = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                PredictionRecord r = _records[i];
                if (!r.Resolved || (only.HasValue && r.Phase != only.Value)) continue;
                n++;
                sum += r.ErrorMetres;
                if (r.ErrorMetres > max) max = r.ErrorMetres;
            }
            return n == 0 ? new PredictionSummary(0, double.NaN, double.NaN) : new PredictionSummary(n, sum / n, max);
        }

        /// <summary>The line logged when a prediction is made: "[Return] predicted lat 12.3456 lon -74.5000 in Boostback at UT 123.4 s".</summary>
        public static string FormatPrediction(PredictionRecord r) =>
            "[Return] predicted lat " + Deg(r.PredictedLat) + " lon " + Deg(r.PredictedLon)
            + " in " + r.Phase + " at UT " + Num1(r.Time) + " s";

        /// <summary>The line logged when it is resolved: "[Return] predicted lat .. lon .. in Descent at UT .. s, actual lat .. lon ..,
        /// error 123 m" (a prediction not resolved yet gets the prediction line).</summary>
        public static string FormatResolved(PredictionRecord r)
        {
            if (!r.Resolved) return FormatPrediction(r);
            return FormatPrediction(r) + ", actual lat " + Deg(r.ActualLat) + " lon " + Deg(r.ActualLon)
                + ", error " + Metres(r.ErrorMetres);
        }

        internal static string Metres(double m) =>
            !ReturnPhases.IsFinite(m) ? "unknown" : Math.Round(m).ToString("0", CultureInfo.InvariantCulture) + " m";

        static string Deg(double d) => d.ToString("0.0000", CultureInfo.InvariantCulture);
        static string Num1(double d) => d.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
