using System;
using System.Collections.Generic;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>How a recorded booster flight ended.</summary>
    public enum FlightOutcome
    {
        /// <summary>Still being recorded (never in a finished file).</summary>
        Recording,
        Landed,
        Splashed,
        Recovered,
        Lost,
        /// <summary>The session ended without Redux saying how (the player quit, went back to the mission).</summary>
        Abandoned
    }

    /// <summary>One recorded instant of the booster: its pose in the body's rotating frame and what its effects were doing.</summary>
    public readonly struct FlightSample
    {
        /// <summary>Game universal time, seconds.</summary>
        public readonly double Ut;
        /// <summary>Position of the vessel in the body's rotating frame, metres.</summary>
        public readonly double Px, Py, Pz;
        /// <summary>Rotation of the vessel in the body's rotating frame (unit quaternion).</summary>
        public readonly double Qx, Qy, Qz, Qw;
        /// <summary>The throttle the lit engines ran at, 0..1 (0 when none was lit).</summary>
        public readonly float Throttle;
        /// <summary>Landing legs, 0 retracted to 1 extended.</summary>
        public readonly float Legs;

        public FlightSample(double ut, double px, double py, double pz, double qx, double qy, double qz, double qw,
            float throttle, float legs)
        {
            Ut = ut; Px = px; Py = py; Pz = pz; Qx = qx; Qy = qy; Qz = qz; Qw = qw; Throttle = throttle; Legs = legs;
        }

        public bool IsFinite => Ok(Ut) && Ok(Px) && Ok(Py) && Ok(Pz) && Ok(Qx) && Ok(Qy) && Ok(Qz) && Ok(Qw)
                                && Ok(Throttle) && Ok(Legs);

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        /// <summary>Distance between two samples' positions, metres.</summary>
        public static double Distance(in FlightSample a, in FlightSample b)
        {
            double dx = a.Px - b.Px, dy = a.Py - b.Py, dz = a.Pz - b.Pz;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }

    /// <summary>A booster's flight as the Return pilot flew it, for the replay (spec 2026-12-25-booster-replay-design.md, section 3).</summary>
    public sealed class FlightRecord
    {
        public const int CurrentVersion = 1;
        /// <summary>A record with fewer samples than this is not a flight.</summary>
        public const int MinSamples = 5;

        public int Version = CurrentVersion;
        /// <summary>Redux's recovery record id.</summary>
        public string RecordId = "";
        /// <summary>The booster's vessel GUID (the one its in-flight copy keeps in the mission).</summary>
        public string VesselGuid = "";
        public string VesselName = "";
        public string Body = "";
        /// <summary>Redux's CapturedUniversalTime for the record.</summary>
        public double CaptureUt;
        /// <summary>UT of the first sample.</summary>
        public double StartUt;
        public double SampleHz = 5;
        public FlightOutcome Outcome = FlightOutcome.Recording;
        public double EndUt = double.NaN;
        /// <summary>UT at which the booster touched down (NaN unless it landed or splashed).</summary>
        public double TouchdownUt = double.NaN;
        public readonly List<FlightSample> Samples = new List<FlightSample>();

        public bool HasTouchdown => !double.IsNaN(TouchdownUt);

        /// <summary>UT of the last sample (NaN without samples).</summary>
        public double LastUt => Samples.Count > 0 ? Samples[Samples.Count - 1].Ut : double.NaN;

        public bool IsFlight => Samples.Count >= MinSamples;
    }
}
