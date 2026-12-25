using System;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>The clock of a replay: maps the game time of the resumed mission onto the recorded flight's time (spec 5.2).</summary>
    public readonly struct ReplayClock
    {
        public readonly double FlightStartUt;
        public readonly double AnchorUt;

        /// <param name="flightStartUt">UT of the flight's first sample.</param>
        /// <param name="anchorUt">The mission's UT at the moment the replay began (the flight's first sample plays then).</param>
        public ReplayClock(double flightStartUt, double anchorUt)
        {
            FlightStartUt = flightStartUt;
            AnchorUt = anchorUt;
        }

        /// <summary>The recorded flight's time that plays at mission time <paramref name="nowUt"/>.</summary>
        public double FlightUt(double nowUt) => FlightStartUt + (nowUt - AnchorUt);

        /// <summary>The mission time at which the recorded time <paramref name="flightUt"/> plays.</summary>
        public double MissionUt(double flightUt) => AnchorUt + (flightUt - FlightStartUt);
    }

    /// <summary>Reads a pose out of a flight at a given recorded time: linear position, shortest-arc rotation (spec 5.2).</summary>
    public static class ReplaySampler
    {
        /// <summary>The sample at <paramref name="ut"/>: before the first or after the last sample, that sample; between two, the blend.
        /// Needs at least one sample.</summary>
        public static FlightSample At(System.Collections.Generic.IReadOnlyList<FlightSample> samples, double ut)
        {
            int n = samples.Count;
            if (n == 0) throw new ArgumentException("no samples");
            if (ut <= samples[0].Ut) return samples[0];
            if (ut >= samples[n - 1].Ut) return samples[n - 1];
            int lo = 0, hi = n - 1; // samples[lo].Ut <= ut < samples[hi].Ut
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (samples[mid].Ut <= ut) lo = mid; else hi = mid;
            }
            return Blend(samples[lo], samples[hi], ut);
        }

        public static FlightSample Blend(in FlightSample a, in FlightSample b, double ut)
        {
            double span = b.Ut - a.Ut;
            double f = span > 0 ? Math.Min(1, Math.Max(0, (ut - a.Ut) / span)) : 0;
            Slerp(a, b, f, out double qx, out double qy, out double qz, out double qw);
            return new FlightSample(ut,
                a.Px + (b.Px - a.Px) * f, a.Py + (b.Py - a.Py) * f, a.Pz + (b.Pz - a.Pz) * f,
                qx, qy, qz, qw,
                (float)(a.Throttle + (b.Throttle - a.Throttle) * f), (float)(a.Legs + (b.Legs - a.Legs) * f));
        }

        // Spherical interpolation along the shortest arc; the result is normalised.
        static void Slerp(in FlightSample a, in FlightSample b, double f, out double x, out double y, out double z, out double w)
        {
            double bx = b.Qx, by = b.Qy, bz = b.Qz, bw = b.Qw;
            double dot = a.Qx * bx + a.Qy * by + a.Qz * bz + a.Qw * bw;
            if (dot < 0) { dot = -dot; bx = -bx; by = -by; bz = -bz; bw = -bw; }
            double ka, kb;
            if (dot > 0.9995)
            {
                ka = 1 - f; kb = f; // nearly equal: a plain blend, normalised below, is stable
            }
            else
            {
                double theta = Math.Acos(Math.Min(1, dot));
                double sin = Math.Sin(theta);
                ka = Math.Sin((1 - f) * theta) / sin;
                kb = Math.Sin(f * theta) / sin;
            }
            x = ka * a.Qx + kb * bx; y = ka * a.Qy + kb * by; z = ka * a.Qz + kb * bz; w = ka * a.Qw + kb * bw;
            double len = Math.Sqrt(x * x + y * y + z * z + w * w);
            if (len > 0) { x /= len; y /= len; z /= len; w /= len; }
            else { x = 0; y = 0; z = 0; w = 1; }
        }
    }

    /// <summary>Why a replay goes on or ends (spec 5.2, point 5).</summary>
    public enum ReplayEnd
    {
        Continue,
        /// <summary>The recording's last sample was played.</summary>
        RecordingEnded,
        /// <summary>The booster touched down in the recording: the landed vessel takes over.</summary>
        Touchdown,
        /// <summary>The copy is farther from the active vessel than the replay range.</summary>
        OutOfRange,
        /// <summary>The copy is gone or no longer a vessel.</summary>
        CopyInvalid
    }

    public static class ReplayRange
    {
        public const double DefaultKm = 20;
        public const double MinKm = 5;
        public const double MaxKm = 80;

        public static double ClampKm(double km) => double.IsNaN(km) ? DefaultKm : Math.Min(MaxKm, Math.Max(MinKm, km));

        /// <summary>Order of the answers: an invalid copy first, then the end of the recording, the touchdown, the range.</summary>
        /// <param name="flightUt">The recorded time that plays now.</param>
        /// <param name="distanceM">Distance from the active vessel to the copy; NaN when unknown (treated as in range).</param>
        public static ReplayEnd Decide(FlightRecord flight, double flightUt, double distanceM, bool copyValid, double rangeKm)
        {
            if (!copyValid) return ReplayEnd.CopyInvalid;
            if (flight == null || !flight.IsFlight) return ReplayEnd.RecordingEnded;
            if (flight.HasTouchdown && flightUt >= flight.TouchdownUt) return ReplayEnd.Touchdown;
            if (flightUt >= flight.LastUt) return ReplayEnd.RecordingEnded;
            if (!double.IsNaN(distanceM) && distanceM > ClampKm(rangeKm) * 1000.0) return ReplayEnd.OutOfRange;
            return ReplayEnd.Continue;
        }
    }
}
