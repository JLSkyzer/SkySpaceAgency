using System;
using System.Collections.Generic;
using System.Globalization;
using KSP.Game;
using KSP.Modules;
using KSP.Sim;
using KSP.Sim.impl;
using KTools;
using SkySpaceAgency.Bridge;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Return.Pilot.Game;
using SkySpaceAgency.Transfer;
using ILogger = SpaceWarp2.API.Logging.ILogger;

namespace SkySpaceAgency.Return.Replay.Game
{
    /// <summary>
    /// R4b.1: writes the booster's flight while the player flies it in Redux's stage-recovery session (spec section 4).
    /// Changes nothing for the player. Called each frame from the plugin's Update (not FixedUpdate: it reads sim state).
    ///
    /// It records only while Redux's session is <c>FlyingStage</c> and the active vessel is the record's vessel. The record closes in
    /// two places: <see cref="FinishForMerge"/> (the patch on Redux's merge calls it, before the phase changes, so the flight file is
    /// ready when the merge needs it), or here when the phase leaves FlyingStage without a merge (retry, quit): outcome Abandoned.
    /// Log lines: <c>[Replay] recording ...</c>.
    /// </summary>
    public static class FlightRecordingGlue
    {
        static readonly ILogger logger = ModIdentity.Logger("Replay");
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static FlightRecorder _recorder;
        static EngineService _engines;
        static double _touchdownUt = double.NaN;
        static double _lastProgressLog;
        static string _lastError;

        /// <summary>The flight being recorded, or null (the merge patch reads it).</summary>
        public static FlightRecord Current => _recorder?.Record;

        public static void Reset()
        {
            _recorder = null;
            _touchdownUt = double.NaN;
        }

        public static void Tick()
        {
            if (!ReplaySettings.RecordFlights.V && _recorder == null) return;
            try
            {
                BridgeState bridge = StageBridge.Last;
                if (bridge == null) return;
                GameInstance game = GeneralTools.Game;
                if (game?.UniverseModel?.Time == null) return; // a load in progress

                bool flying = bridge.Available && bridge.Phase == BridgePhase.FlyingStage && !string.IsNullOrEmpty(bridge.ActiveRecordId);
                if (!flying)
                {
                    if (_recorder != null) CloseWithoutMerge(bridge);
                    return;
                }
                if (!ReplaySettings.RecordFlights.V) return;

                BridgeRecord rec = FindRecord(bridge, bridge.ActiveRecordId);
                if (rec == null) return;
                VesselComponent vessel = PilotVessel.Active();
                string guid = vessel?.SimulationObject?.GlobalId.Guid.ToString("D");
                if (vessel == null || guid == null || !string.Equals(guid, rec.VesselGuid, StringComparison.OrdinalIgnoreCase)) return;

                double ut = GeneralTools.Current_UT;
                if (_recorder == null || _recorder.RecordId != rec.Id)
                {
                    // A record that is already closed (a second session for the same record) starts a new file.
                    _recorder = new FlightRecorder(rec.Id, rec.VesselGuid, vessel.Name, vessel.mainBody?.bodyName, rec.CapturedUT);
                    _engines = new EngineService(logger);
                    _touchdownUt = double.NaN;
                    _lastProgressLog = ut;
                    logger.LogInfo("[Replay] recording started " + rec.Id + " '" + vessel.Name + "' on " + vessel.mainBody?.bodyName + " at UT " + ut.ToString("0.0", Inv));
                }

                if (double.IsNaN(_touchdownUt) && vessel.LandedOrSplashed) _touchdownUt = ut;
                // A little after the touchdown the recording stops: the booster only sits there.
                if (!double.IsNaN(_touchdownUt) && ut > _touchdownUt + 2) return;
                if (!_recorder.Due(ut)) return;

                if (TryRead(vessel, ut, out FlightSample sample)) _recorder.Offer(sample);
                if (_recorder.CapReached && ut - _lastProgressLog > 30)
                {
                    _lastProgressLog = ut;
                    logger.LogWarning("[Replay] recording hit its cap of " + _recorder.Count + " samples: the rest of this flight is not kept");
                }
                else if (ut - _lastProgressLog >= 10)
                {
                    _lastProgressLog = ut;
                    logger.LogInfo("[Replay] recording " + _recorder.Count + " samples, " + (ut - _recorder.Record.StartUt).ToString("0", Inv) + " s");
                }
                _lastError = null;
            }
            catch (Exception e)
            {
                string text = e.GetType().Name + ": " + e.Message;
                if (text != _lastError) logger.LogWarning("[Replay] recording: " + text);
                _lastError = text;
            }
        }

        /// <summary>Called by the patch on Redux's merge, when the session completes with an outcome ("Landed", "Splashed", "Recovered", "Lost").
        /// Closes and writes the flight; null when nothing usable was recorded for this stage.</summary>
        public static FlightRecord FinishForMerge(string vesselGuid, string outcomeName)
        {
            try
            {
                if (_recorder == null || !string.Equals(_recorder.VesselGuid, vesselGuid, StringComparison.OrdinalIgnoreCase)) return null;
                FlightOutcome outcome = Enum.TryParse(outcomeName, true, out FlightOutcome o) ? o : FlightOutcome.Abandoned;
                return Close(outcome);
            }
            catch (Exception e)
            {
                logger.LogWarning("[Replay] recording: closing for the merge failed: " + e.GetType().Name + ": " + e.Message);
                return null;
            }
        }

        static void CloseWithoutMerge(BridgeState bridge)
        {
            // The merge patch closes the recorder first when Redux completes the session; this is a retry, a quit, a failure.
            FlightRecorder r = _recorder;
            if (r == null) return;
            if (!r.Closed) Close(FlightOutcome.Abandoned);
            _recorder = null;
        }

        static FlightRecord Close(FlightOutcome outcome)
        {
            FlightRecorder r = _recorder;
            double end = GeneralTools.Current_UT;
            r.Close(outcome, end, _touchdownUt);
            FlightRecord record = r.Record;
            if (!record.IsFlight)
            {
                logger.LogInfo("[Replay] recording ended " + outcome + ": only " + record.Samples.Count + " sample(s), no file");
                return null;
            }
            bool saved = ReplayFiles.SaveFlight(record, out string path);
            ReplayFiles.Prune();
            logger.LogInfo("[Replay] recording ended " + outcome + ", " + record.Samples.Count + " samples over "
                + (record.LastUt - record.StartUt).ToString("0.0", Inv) + " s, touchdown UT "
                + (record.HasTouchdown ? record.TouchdownUt.ToString("0.0", Inv) : "none") + (saved ? ", written to " + path : ", NOT written"));
            return record;
        }

        static BridgeRecord FindRecord(BridgeState bridge, string id)
        {
            foreach (BridgeRecord r in bridge.Records)
                if (r != null && r.Id == id) return r;
            return null;
        }

        static bool TryRead(VesselComponent vessel, double ut, out FlightSample sample)
        {
            sample = default;
            CelestialBodyComponent body = vessel.mainBody;
            if (body == null) return false;
            ITransformFrame frame = body.transform.bodyFrame;
            Vector3d p = frame.ToLocalPosition(vessel.transform.Position);
            QuaternionD q = Rotation.Reframed(vessel.transform.Rotation, frame).localRotation;

            float throttle = 0;
            EngineStatus engines = _engines.Tick(vessel, ut);
            if (engines.Readable && engines.Lit > 0 && engines.ThrustKn > 0.01)
                throttle = UnityEngine.Mathf.Clamp01(vessel.flightCtrlState.mainThrottle);

            sample = new FlightSample(ut, p.x, p.y, p.z, q.x, q.y, q.z, q.w, throttle, LegFraction(vessel));
            return sample.IsFinite;
        }

        /// <summary>The landing legs' deployment as one number: 0 all retracted, 1 all extended, 0.5 on the way.</summary>
        internal static float LegFraction(VesselComponent vessel)
        {
            List<Data_Deployable> legs = LandingGear.FindLegs(vessel);
            if (legs.Count == 0) return 0;
            float sum = 0;
            foreach (Data_Deployable leg in legs)
            {
                switch (leg.CurrentDeployState.GetValue())
                {
                    case Data_Deployable.DeployState.Extended: sum += 1; break;
                    case Data_Deployable.DeployState.Extending:
                    case Data_Deployable.DeployState.Retracting: sum += 0.5f; break;
                }
            }
            return sum / legs.Count;
        }
    }
}
