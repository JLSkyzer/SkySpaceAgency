using System;
using System.Collections.Generic;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Transfer;
using KSP.Sim.impl;
using KTools;

namespace SkySpaceAgency.Return.Pilot.Game
{
    // R2.4: the end of the coast. The Return hands the vessel to the Land pilot (entry guidance steered onto the place, then the
    // landing burn onto it, then Touch Down: see LandingPilotReturnRelay.cs for why that part of Land) and from then on only
    // FOLLOWS it, read-only, so the Return tab keeps showing the run until Land ends. When Land cannot be started the Return
    // ends the way R2.3 did (throttle 0, SAS on retrograde, the player is in charge) and says why.
    //
    // The order of the relay is the safety of it (the user's rule: nothing thrusts unless Land's own checks allow it):
    //   1. the Return's own state is made safe FIRST: its burn and attitude holds released, throttle 0, the booster's throttle
    //      zeroed by its id. Starting Land resets every other pilot (SkySpaceAgencyPlugin.ResetControllers), the Return included:
    //      `relaying` tells onReset that this reset is the relay, not a failure of the run;
    //   2. engines: Land does not light engines, so when none is lit they are lit at throttle 0 (the thrust follows the throttle:
    //      none) with the same rules as the boostback, BEFORE any of the above, and the Return waits for them (8 s at most, holding
    //      retrograde at throttle 0); when none can be lit there is no relay;
    //   3. Land starts through its normal setter and its start checks. A refusal leaves nothing started: the R2.3 hand-off.
    // Warp stays at 1x: Land's own controllers hold it there.
    public sealed partial class ReturnPilot
    {
        bool following, relaying, handed_to_land;
        double relay_ignite_ut = double.NaN;
        string follow_text = ReturnFollow.HandedToLandText;
        double coast_altitude0 = double.NaN, landing_altitude0 = double.NaN, path_within = double.NaN;

        /// <summary>The run was handed to Land and Land is still flying it: the pilot only follows it.</summary>
        public bool Following => following;
        /// <summary>The coast ended with a hand-over to Land (still true after Land ended: the phase then says how).</summary>
        public bool HandedToLand => handed_to_land;
        /// <summary>Why the coast ended without a hand-over to Land (null when it did, or the run is not over).</summary>
        public string HandOffReason { get; private set; }

        /// <summary>How far along the Return path (0 at the separation, 1 at the pad) the vessel is: what the profile drawing's
        /// live marker (R2.5) needs. A phase's start is exact, how far inside it is an estimate from the altitude.</summary>
        public double PathProgress => ReturnProgress.At(state, path_within);

        void ResetRelayState()
        {
            following = false;
            handed_to_land = false;
            relaying = false;
            HandOffReason = null;
            follow_text = ReturnFollow.HandedToLandText;
            coast_altitude0 = landing_altitude0 = path_within = double.NaN;
            relay_ignite_ut = double.NaN;
        }

        // ---------------------------------------------------------------- the relay

        RelayInput ReadRelayInput(VesselComponent vessel, LandingPilot land, double now)
        {
            var body = vessel?.mainBody;
            try { burn_dV.Compute_Thrust(); } catch (Exception e) { logger.LogWarning("[Return] relay: thrust read failed: " + e.Message); }
            return new RelayInput
            {
                HasLand = land != null,
                LandRunning = land != null && land.isRunning,
                HasVessel = vessel != null,
                Landed = Safe(() => vessel.LandedOrSplashed, false),
                HasBody = body != null,
                BodyName = body?.Name,
                BodyHasAtmosphere = body != null && body.hasAtmosphere,
                PeriapsisAltitudeM = vessel != null ? PeriapsisAltitude(vessel, now) : double.NaN,
                FullAccelMps2 = burn_dV.full_dv,
                DeltaVMps = Safe(() => vessel.VesselDeltaV != null ? vessel.VesselDeltaV.TotalDeltaVActual : double.NaN, double.NaN),
                LandingReserveMps = LandingDvPlaceholder,
                Latitude = place != null ? place.Latitude : double.NaN,
                Longitude = place != null ? place.Longitude : double.NaN,
                ReduxSettingsProblem = Safe(() => ReduxImpactPrediction.AtmoSettingsProblem(), null),
            };
        }

        // The coast ended (the machine says "descent"): hand over to Land, or end the R2.3 way. `step` is the machine's step: on a
        // hand-over its state (Descent) is adopted, on a refusal the run stays where it was and ends. Returns false while it waits for
        // the engines to light (the caller keeps flying the coast and calls again next frame), true once it has decided.
        bool RelayToLand(VesselComponent vessel, double now, EngineStatus engine, ReturnStepResult step)
        {
            LandingPilot land = LandingPilot.Instance;

            // Engines first: Land does not light them, and its start check wants a thrust figure from the lit ones. None lit: light
            // the set the landing needs, at throttle 0 (the thrust follows the throttle, which stays 0), and wait for them.
            bool unlit = engine.Readable && engine.Lit == 0;
            // Starting, or lit a moment ago and not yet reported lit: wait (the timeout hands the vessel back).
            if (unlit && (engine.Starting > 0 || !double.IsNaN(relay_ignite_ut)))
                return WaitForEngines(vessel, now, step);
            RelayInput input = ReadRelayInput(vessel, land, now);
            List<string> toLight = null;
            string noEngine = null;
            if (unlit)
            {
                toLight = PlanLanding(vessel, out noEngine);
                // The thrust figure is only readable from lit engines: the rule is checked with a stand-in value, the real one is
                // checked by Land's own start check once they are lit.
                if (toLight != null)
                    input.FullAccelMps2 = 1;
            }
            RelayVerdict verdict = ReturnRelay.Check(input);
            logger.LogInfo("[Return] relay: " + verdict.Describe());
            if (noEngine != null || !verdict.May)
            {
                LogEvents(step);
                HandOff(vessel, now, noEngine != null ? "no engine is lit and none can be lit for the landing burn: " + noEngine : verdict.Reason);
                return true;
            }
            if (toLight != null)
            {
                relay_ignite_ut = now;
                ZeroThrottle();
                List<EngineActionResult> results = engines.Ignite(vessel, toLight);
                logger.LogInfo("[Return] relay: no engine lit at the end of the coast, lighting (throttle stays 0): " + string.Join(", ", results));
                return false;
            }
            relay_ignite_ut = double.NaN;

            LogEvents(step);

            // 1. The Return's own holds and throttle, before Land starts.
            try { boost?.Release(); } catch (Exception) { }
            try { flip_hold.Release(); coast_hold.Release(); } catch (Exception) { }
            ZeroThrottle();
            try { if (vessel_id != null) OwnVesselStop.Apply(vessel_id, false); } catch (Exception) { }

            // 2. Land, through its own setter and checks.
            bool started = false;
            string refusal = null;
            relaying = true;
            try
            {
                started = land.StartReturnRelay(place.Latitude, place.Longitude, out refusal);
            }
            catch (Exception e)
            {
                logger.LogError($"[Return] relay: Land threw while starting: {e}");
                refusal = $"Land failed to start ({e.GetType().Name}: {e.Message})";
                try { if (land.isRunning) land.isRunning = false; } catch (Exception) { }
            }
            finally
            {
                relaying = false;
            }
            if (!started)
            {
                try { current_vessel?.SetThrottle(0); } catch (Exception) { }
                HandOff(vessel, now, "Land refused to start: " + refusal);
                return true;
            }

            // Land owns the vessel now. The Return follows it.
            Adopt(step);
            handed_to_land = true;
            following = true;
            HandedOff = false;
            HandOffReason = null;
            Clearance = ReturnClearanceView.Unknown("handed to Land");
            follow_text = ReturnFollow.HandedToLandText;
            path_within = 0;
            logger.LogInfo($"[Return] handed to Land at {Safe(() => vessel.AltitudeFromTerrain, double.NaN):0} m, " +
                $"{Safe(() => current_vessel.VesselVehicle.SurfaceSpeed, double.NaN):0} m/s: target {place.Name} ({place.Latitude:0.000}, {place.Longitude:0.000}), " +
                "the Return only follows now (its Abort stops Land)");
            return true;
        }

        // Waiting for the engines to light (the Return keeps holding retrograde at throttle 0): a few seconds at most.
        bool WaitForEngines(VesselComponent vessel, double now, ReturnStepResult step)
        {
            ZeroThrottle();
            if (double.IsNaN(relay_ignite_ut))
                relay_ignite_ut = now;
            if (now - relay_ignite_ut <= EngineWaitSeconds)
                return false;
            // An engine that never finishes starting is no engine.
            LogEvents(step);
            HandOff(vessel, now, $"the engines were still starting after {EngineWaitSeconds:0} s");
            return true;
        }

        const double EngineWaitSeconds = 8;

        // The engines to light for the landing (the rules' pick), or null with the reason when none can be lit.
        List<string> PlanLanding(VesselComponent vessel, out string problem)
        {
            problem = null;
            List<EngineInfo> list = engines.ReadEngines(vessel);
            double weightKn = burn_dV.mass * Gravity(vessel);
            BurnPlan plan = EngineRules.PlanBurn(list, new BurnNeed("landing", Math.Max(1e-6, weightKn)));
            if (!plan.Feasible || plan.IgnitedIds.Count == 0)
            {
                problem = plan.Reason;
                logger.LogWarning("[Return] relay: nothing to light for the landing burn: " + plan.Reason);
                return null;
            }
            return new List<string>(plan.IgnitedIds);
        }

        // ---------------------------------------------------------------- following

        // Every frame while Land flies the run: the phase and the text of Land's step, and the end of the run when Land stops.
        void Follow()
        {
            double now = GeneralTools.Current_UT;
            LandingPilot land = LandingPilot.Instance;
            FollowView view = ReturnFollow.Evaluate(ReturnToLand.ReadFollow(land), state.Phase);
            follow_text = view.Text;

            if (!view.Ended)
            {
                if (view.Phase != state.Phase)
                    SetFollowPhase(view.Phase, now, "Land is in " + land.mode);
                UpdatePathWithin(PilotVessel.Active());
                return;
            }

            // Land stopped: it set the throttle to 0 itself; the Return ends with how it ended.
            following = false;
            ReturnState s = state;
            ReturnPhase from = s.Phase;
            s.LastActivePhase = from;
            s.Phase = view.Phase;
            s.PhaseStartTime = now;
            s.Warned = 0;
            if (view.Phase == ReturnPhase.Failed)
                s.FailReason = view.FailReason;
            state = s;
            try { current_vessel?.SetThrottle(0); } catch (Exception) { }
            if (view.Phase == ReturnPhase.Landed) path_within = 1;
            EndRun();
            if (view.Phase == ReturnPhase.Failed)
                logger.LogWarning($"[Return] failed: {view.FailReason} (Land ended while {from})");
            else
                logger.LogInfo($"[Return] phase {from} -> {view.Phase}: {view.Text}");
        }

        void SetFollowPhase(ReturnPhase to, double now, string why)
        {
            ReturnPhase from = state.Phase;
            ReturnState s = state;
            s.Phase = to;
            s.PhaseStartTime = now;
            s.Warned = 0;
            state = s;
            logger.LogInfo(new ReturnEvent(ReturnEventKind.PhaseChanged, from, to, now, "phase " + from + " -> " + to + ": " + why).ToLogLine());
            if (to == ReturnPhase.LandingBurn)
                landing_altitude0 = Safe(() => PilotVessel.Active().AltitudeFromTerrain, double.NaN);
        }

        // Stops Land for an Abort, a reset or a failure of the Return while it follows (Land puts the throttle at 0 and lets go of
        // its attitude). Safe to call when Land is not running.
        void StopFollowedLand()
        {
            if (!following)
                return;
            following = false;
            try
            {
                LandingPilot land = LandingPilot.Instance;
                if (land != null && land.isRunning)
                {
                    land.isRunning = false;
                    logger.LogInfo("[Return] Land stopped with the Return");
                }
            }
            catch (Exception e)
            {
                logger.LogWarning("[Return] stopping Land failed: " + e.Message);
            }
        }

        // ---------------------------------------------------------------- progress along the path

        // How far through the phase the vessel is, from its height (an estimate: a phase's start is exact).
        void UpdatePathWithin(VesselComponent vessel)
        {
            if (vessel == null)
                return;
            double alt = Safe(() => vessel.AltitudeFromTerrain, double.NaN);
            double interfaceAlt = Safe(() => vessel.mainBody.hasAtmosphere ? vessel.mainBody.atmosphereDepth : 5000.0, double.NaN);
            if (double.IsNaN(alt))
                return;
            switch (state.Phase)
            {
                case ReturnPhase.Coast:
                    path_within = Fraction(coast_altitude0 - alt, coast_altitude0 - interfaceAlt);
                    break;
                case ReturnPhase.EntryBurn:
                case ReturnPhase.Descent:
                    path_within = Fraction(interfaceAlt - alt, interfaceAlt);
                    break;
                case ReturnPhase.LandingBurn:
                    path_within = Fraction(landing_altitude0 - alt, landing_altitude0);
                    break;
            }
        }

        static double Fraction(double done, double total) =>
            double.IsNaN(done) || double.IsNaN(total) || !(total > 0) ? double.NaN : Math.Max(0, Math.Min(1, done / total));
    }
}
