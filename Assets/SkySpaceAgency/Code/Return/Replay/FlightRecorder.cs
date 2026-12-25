using System;

namespace SkySpaceAgency.Return.Replay
{
    /// <summary>
    /// Keeps the samples of one booster flight at the chosen rate, and closes the record (spec section 4).
    /// Pure: the glue reads the game and offers each frame; time is game UT, so a pause costs nothing.
    /// </summary>
    public sealed class FlightRecorder
    {
        public const double DefaultHz = 5;
        public const double DefaultMaxSeconds = 600;

        readonly double interval;
        readonly int maxSamples;
        readonly FlightRecord record;

        public FlightRecorder(string recordId, string vesselGuid, string vesselName, string body, double captureUt,
            double hz = DefaultHz, double maxSeconds = DefaultMaxSeconds)
        {
            if (hz <= 0 || double.IsNaN(hz)) hz = DefaultHz;
            if (maxSeconds <= 0 || double.IsNaN(maxSeconds)) maxSeconds = DefaultMaxSeconds;
            interval = 1.0 / hz;
            maxSamples = Math.Max(FlightRecord.MinSamples, (int)Math.Ceiling(maxSeconds * hz));
            record = new FlightRecord
            {
                RecordId = recordId ?? "",
                VesselGuid = vesselGuid ?? "",
                VesselName = vesselName ?? "",
                Body = body ?? "",
                CaptureUt = captureUt,
                SampleHz = hz,
            };
        }

        public bool Closed { get; private set; }
        /// <summary>True once the hard cap stopped the recording (a forgotten session cannot grow without bound).</summary>
        public bool CapReached { get; private set; }
        public int Count => record.Samples.Count;
        public string RecordId => record.RecordId;
        public string VesselGuid => record.VesselGuid;
        /// <summary>The record so far (also the finished one after <see cref="Close"/>).</summary>
        public FlightRecord Record => record;

        /// <summary>True when a sample at <paramref name="ut"/> would be kept (so the glue reads the vessel only when due).</summary>
        public bool Due(double ut)
        {
            if (Closed || record.Samples.Count >= maxSamples) return false;
            if (record.Samples.Count == 0) return true;
            double last = record.Samples[record.Samples.Count - 1].Ut;
            return ut > last && ut - last >= interval - 1e-9;
        }

        /// <summary>Offers a sample; true when it was kept. Refused: not finite, older than or equal to the last one,
        /// closer to the last than the sample interval, past the cap, after <see cref="Close"/>.</summary>
        public bool Offer(in FlightSample sample)
        {
            if (Closed || !sample.IsFinite) return false;
            if (record.Samples.Count >= maxSamples)
            {
                CapReached = true;
                return false;
            }
            if (record.Samples.Count > 0)
            {
                double last = record.Samples[record.Samples.Count - 1].Ut;
                if (sample.Ut <= last) return false;
                if (sample.Ut - last < interval - 1e-9) return false;
            }
            else
            {
                record.StartUt = sample.Ut;
            }
            record.Samples.Add(sample);
            return true;
        }

        /// <summary>Freezes the record. Final: a second call changes nothing.</summary>
        public void Close(FlightOutcome outcome, double endUt, double touchdownUt)
        {
            if (Closed) return;
            Closed = true;
            record.Outcome = outcome == FlightOutcome.Recording ? FlightOutcome.Abandoned : outcome;
            record.EndUt = endUt;
            record.TouchdownUt = outcome == FlightOutcome.Landed || outcome == FlightOutcome.Splashed ? touchdownUt : double.NaN;
        }
    }
}
