using System;
using System.Globalization;
using KTools;

namespace SkySpaceAgency.Landing
{
    // R2.4: the Return pilot hands a booster to Land at the end of its coast, with the chosen return place as the target.
    //
    // What Land has for this, found by reading it: in this mod a normal propulsive landing on a body with air flies "without
    // target" (LandingSettings.PrecisionAllowed; CheckCanStartDescent logs it). The only part of Land that steers to a target is
    // the K2-D2 boost-back's second half: the entry guidance (AtmoEntryGuidance, Mode.AtmoReentry: retrograde to the atmosphere,
    // lift steered onto the target with Redux's impact prediction, our heat guard in charge of the engines), then the landing
    // burn steered onto it (AtmoLandingBurn, steer_to_target), then Touch Down. The Return has flown its own boostback, so it
    // starts Land AT the entry guidance: this run is a boost-back run (boost_back_run, which makes the rest of the sequence the
    // existing one) that skips the BoostBack mode.
    //
    // Nothing here changes a normal Land run: every branch is behind return_relay_run / relay_requested, which only
    // StartReturnRelay sets. The target does not touch the player's saved Land target: the relay's own point is read through
    // TargetLatitude / TargetLongitude (a transient override, gone when the run stops), never written to the settings, so a
    // crash, a reload or the Land tab cannot find the Return's place in the player's target.
    public partial class LandingPilot
    {
        // This run was started by the Return pilot: it begins at the entry guidance and aims at the relay's own target.
        internal bool return_relay_run = false;
        // StartReturnRelay is starting the run right now (read by CheckCanStart, then cleared).
        bool relay_requested = false;
        double relay_latitude = double.NaN, relay_longitude = double.NaN;
        // The last run ended on the ground (FinishLanding): how the Return tells "landed" from "stopped".
        internal bool landed_finish = false;

        // The landing target the entry guidance and the landing burn aim at: the relay's point during a relay run, else the
        // player's (Land tab) target, as before.
        internal double TargetLatitude => return_relay_run ? relay_latitude : settings.target_latitude.V;
        internal double TargetLongitude => return_relay_run ? relay_longitude : settings.target_longitude.V;

        /// <summary>
        /// Starts Land at its entry guidance for the Return pilot, aimed at (latitude, longitude). False with the reason when Land
        /// refuses (nothing moved: throttle untouched, no run). The caller leaves the vessel in a safe state first (throttle 0, its
        /// own attitude holds released): starting Land resets the other pilots (SkySpaceAgencyPlugin.ResetControllers).
        /// </summary>
        public bool StartReturnRelay(double latitude, double longitude, out string refusal)
        {
            refusal = null;
            if (isRunning)
            {
                refusal = "Land is already running";
                return false;
            }
            relay_requested = true;
            relay_latitude = latitude;
            relay_longitude = longitude;
            try
            {
                isRunning = true;   // CheckCanStart -> CheckCanStartRelay
            }
            finally
            {
                relay_requested = false;
            }
            if (!isRunning)
            {
                refusal = string.IsNullOrEmpty(last_error) ? "Land refused to start" : last_error;
                return_relay_run = false;
                return false;
            }
            return true;
        }

        // CheckCanStart, for a relay: the start checks that make sense at the end of a coast (the atmospheric profile, a coast that
        // comes down, thrust, Redux's prediction, a valid place). The Δv is not refused here: the Return judged its budget at its start.
        bool CheckCanStartRelay()
        {
            relay_requested = false;
            return_relay_run = false;
            if (!LandingProfile.IsAtmospheric)
            {
                last_error = "Return hand-over: the entry guidance needs a body with an atmosphere.";
                return false;
            }
            if (!TargetPoint.TryNormalize(relay_latitude, relay_longitude, out double lat, out double lon))
            {
                last_error = "Return hand-over: the place is not a valid latitude and longitude.";
                return false;
            }
            string redux = ReduxImpactPrediction.AtmoSettingsProblem();
            if (redux != null)
            {
                last_error = "Return hand-over: " + redux;
                return false;
            }
            if (!IsSuborbital())
            {
                last_error = "Return hand-over: the coast does not come down (the periapsis is above the surface).";
                return false;
            }
            burn_dV.Compute_Thrust();
            LogEngines();
            if (!(burn_dV.full_dv > 0))
            {
                last_error = "Return hand-over: the engines give no thrust figure.";
                return false;
            }
            relay_latitude = lat;
            relay_longitude = lon;
            return_relay_run = true;
            boost_back_run = true;     // the rest of the run is the boost-back's: entry guidance, landing burn, Touch Down
            landed_finish = false;
            logger.LogInfo(string.Format(CultureInfo.InvariantCulture,
                "[Landing] return hand-over: start check ok, target {0:0.000}, {1:0.000}, thrust {2:0.00} m/s², starting at the entry guidance (the Return flew the boost-back)",
                lat, lon, burn_dV.full_dv));
            return true;
        }
    }
}
