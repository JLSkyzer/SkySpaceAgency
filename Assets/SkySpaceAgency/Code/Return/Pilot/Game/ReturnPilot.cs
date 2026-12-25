using System;
using System.Collections.Generic;
using System.Globalization;
using SkySpaceAgency.KSPService;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Rendezvous;
using SkySpaceAgency.Transfer;
using KSP.Sim;
using KSP.Sim.impl;
using KTools;
using PilotBase = SkySpaceAgency.Controller.Pilot;
using ILogger = SpaceWarp2.API.Logging.ILogger;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>One of the three clearance checks, as the tab shows it.</summary>
    public enum CheckState { Unknown, Pass, Fail }

    /// <summary>What the tab shows of the clearance: the three checks and a sentence.</summary>
    public readonly struct ReturnClearanceView
    {
        public readonly CheckState Distance, Plume, Path;
        public readonly string Text;

        public ReturnClearanceView(CheckState distance, CheckState plume, CheckState path, string text)
        {
            Distance = distance; Plume = plume; Path = path; Text = text ?? "";
        }

        public static ReturnClearanceView Unknown(string text = "") => new ReturnClearanceView(CheckState.Unknown, CheckState.Unknown, CheckState.Unknown, text);
    }

    /// <summary>
    /// R2.3/R2.4: the Return pilot. Flies a booster that is in the air through Separation, Clearance, Flip, the boostback
    /// (or forward) burn when the case needs one, and the Coast. At the end of the coast it hands the vessel to the Land pilot
    /// (entry guidance steered onto the place, landing burn, touch down: ReturnPilot.Relay.cs) and from then on only FOLLOWS it,
    /// so the tab keeps showing the run; its Abort stops Land. When Land cannot be started it ends with the R2.3 hand-off
    /// (throttle 0, SAS on retrograde, the player flies it) and says why.
    ///
    /// The phase is ReturnPhases' alone (pure, tested): this class reads the game, feeds the machine, and acts for the phase.
    /// The burn itself is BoostBackBurn, driven through a BoostBackContext that supplies the chosen place, an unpowered flip
    /// and two gates.
    ///
    /// THE SAFETY RULE (the user's demand: never hit or burn the upper stage): the throttle is never above 0 unless this
    /// cycle's clearance read says the upper stage is out of the way of the burn that is planned now (every check passes), or
    /// that nothing is near. The read is made every Update with the plume direction of the CURRENT planned burn; the gate
    /// (ReturnGate.Fire) also refuses a read that failed, is older than 0.5 s, or was made for a direction that has since moved
    /// by more than 5 degrees. BoostBackBurn asks the gate every frame and cuts the throttle the frame it shuts. During the
    /// flip, RCS is on and the main engine may give a very small push so its gimbal helps the turn (ReturnGate.Flip: the upper
    /// stage farther than the standoff and not on a collision path). Every other phase sets the throttle to 0 each Update; an
    /// exception, a reset, a vessel change or an abort cuts it too.
    ///
    /// Warp is held at 1x for the whole run (the burn and the flip are flown, never warped).
    /// </summary>
    public sealed partial class ReturnPilot : PilotBase
    {
        public static ReturnPilot Instance { get; private set; }

        /// <summary>The throttle of the main engine during the flip: enough for the gimbal to help, hardly any push.</summary>
        // The flip's push: an acceleration to give, raised while the nose turns too slowly (FlipAssist).
        readonly FlipAssist flip_assist = new FlipAssist();
        double flip_log_UT = double.NaN;
        bool flip_rcs_was_on;
        bool flip_powered, flip_rcs_set;

        readonly ILogger logger = ModIdentity.Logger("Return");
        readonly BurndV burn_dV = new BurndV();
        readonly EngineService engines = new EngineService();
        readonly ReturnPhaseParams phase_params = new ReturnPhaseParams();
        readonly ReturnCaseSettings case_settings = new ReturnCaseSettings();
        readonly ClearanceParams fire_clearance = ReturnGate.FireParams(new ClearanceParams(), new GateParams());
        readonly ClearanceParams rotate_clearance = new ClearanceParams();
        readonly GateParams gate_params = new GateParams();
        // No burn ahead: nose retrograde. The roll is left as it is (a long booster with its engines off cannot be asked to
        // roll), and each run gets a new hold so the kept roll is this booster's.
        AtmoAttitudeHold flip_hold = NewFlipHold();
        static AtmoAttitudeHold NewFlipHold() => new AtmoAttitudeHold { keep_roll = true };
        readonly AtmoAttitudeHold coast_hold = new AtmoAttitudeHold();
        readonly KSPVessel current_vessel;

        // ---------------------------------------------------------------- what the tab reads

        public ReturnState State => state;
        public ReturnPhase Phase => state.Phase;
        public ReturnCaseResult CaseResult => case_result;
        public ReturnBudgetResult Budget { get; private set; }
        public ReturnClearanceView Clearance { get; private set; } = ReturnClearanceView.Unknown();
        /// <summary>The first reason the last Start was refused (null when it started, or no Start yet).</summary>
        public string StartRefusal { get; private set; }
        /// <summary>Every reason of the last refusal, one sentence each (the start rules, then the budget).</summary>
        public IReadOnlyList<string> Refusals => refusals;
        /// <summary>The run ended at the end of the coast WITHOUT a hand-over to Land: the vessel is the player's (see <see cref="HandOffReason"/>).</summary>
        public bool HandedOff { get; private set; }
        public string Place => place?.Name;
        public double BoostbackDv { get; private set; } = double.NaN;
        /// <summary>The Δv of the landing burn the budget used (still a placeholder in R2.4: Land's 600 m/s boost-back reserve).</summary>
        public double LandingDvPlaceholder { get; private set; } = double.NaN;
        public int UiStep => ReturnPhases.UiStep(state);
        /// <summary>
        /// R2.5, read-only for the tab: what the pilot read of the booster at the last Start or refusal (vessel name, engine and stage
        /// counts), and of Redux's recovery point for it (looked at again every 2 s while none is found). Never written per frame.
        /// </summary>
        public BoosterFacts Booster { get; private set; } = BoosterFacts.None;

        public const string HandOffText = "Return coast complete: Land was not started. Throttle 0, SAS on retrograde.";

        /// <summary>The status line of the tab: the phase line, or the hand-off, or the last refusal.</summary>
        public string StatusText
        {
            get
            {
                if (following) return follow_text;
                if (HandedOff) return string.IsNullOrEmpty(HandOffReason) ? HandOffText : HandOffText + " (" + HandOffReason + ")";
                if (state.Phase == ReturnPhase.Idle && StartRefusal != null) return "Not started: " + StartRefusal;
                string line = ReturnPhases.StatusLine(state);
                if (state.IsRunning && boost != null && state.Phase == ReturnPhase.Boostback && !string.IsNullOrEmpty(boost.status_line))
                    line = boost.status_line;
                return line;
            }
        }

        // ---------------------------------------------------------------- state

        ReturnState state;
        ReturnCaseResult case_result;
        bool running, starting, abort_requested, flip_held, rejected_logged, ignited_once;
        string vessel_id, body_name, parent_hint;
        double next_hint_UT;
        ReturnPlace place;
        BoostBackBurn boost;
        PredictionLog predictions;
        readonly List<string> refusals = new List<string>();

        // The last clearance read, what the gate looks at.
        GateRead gate_read = GateRead.Failed;
        ClearanceResult gate_result;
        double read_UT = double.NaN, next_read_UT, next_case_UT;
        double read_plume_error_deg = double.NaN; // angle between the plume the engines have now and the planned one (NaN: unknown)
        Vec3? read_direction;          // the planned plume direction's thrust axis (Zup) the read was made for
        string last_clearance_key;
        double last_clearance_log_UT = double.NegativeInfinity;
        string last_gate_key;
        string last_engine_note;

        public ReturnPilot()
        {
            Instance = this;
            debug_mode_only = false;
            current_vessel = SkySpaceAgencyPlugin.Instance.current_vessel;
            sub_contollers.Add(burn_dV);
            SkySpaceAgencyPilotsMgr.Instance.RegisterPilot("Return", this);
        }

        // ---------------------------------------------------------------- running

        public override bool isRunning
        {
            get => running;
            set
            {
                if (value == running)
                    return;
                if (!value)
                {
                    // Setting it false by hand (the tab's abort, a manager) is an abort, never a silent stop.
                    Abort("stopped");
                    return;
                }
                running = true;
                base.isRunning = true;
            }
        }

        void EndRun()
        {
            RestoreFlipRcs();
            running = false;
            base.isRunning = false;
        }

        public override void onReset()
        {
            // `starting`: this Return is starting another run; `relaying`: the Return itself is starting Land (R2.4), and Land's
            // start resets every pilot: that reset is the hand-over, not a failure of the run.
            if (!starting && !relaying && SkySpaceAgencyPlugin.CurrentResetCause != ResetCause.VesselChange)
                start_wait.Cancel();
            if (starting || relaying || !running)
                return;
            // A separation or a staging during the run may send a vessel change: the booster that stays the active vessel
            // is the same run.
            if (SkySpaceAgencyPlugin.CurrentResetCause == ResetCause.VesselChange && vessel_id != null && PilotVessel.ActiveId() == vessel_id)
                return;
            string cause = SkySpaceAgencyPlugin.CurrentResetCause?.ToString() ?? "reset";
            logger.LogWarning($"[Return] stopped by a reset ({cause}) in {state.Phase}");
            AbortNow("a reset stopped the Return (" + cause + ")");
        }

        /// <summary>Stops the run for a reason of the player's (the Abort button): throttle 0, SAS released, the machine says "aborted".</summary>
        public void Abort(string why = "the player aborted")
        {
            start_wait.Cancel();
            if (!running)
                return;
            logger.LogInfo($"[Return] abort requested in {state.Phase}: {why}");
            AbortNow(why);
        }

        void AbortNow(string why)
        {
            SafeStop();
            var step = ReturnPhases.Step(state, new ReturnInput { Time = SafeUT(), AbortRequested = true }, phase_params);
            Adopt(step);
            LogEvents(step);
            EndRun();
            logger.LogInfo($"[Return] ended: {why}");
        }

        static double SafeUT()
        {
            double t = GeneralTools.Current_UT;
            return double.IsNaN(t) || double.IsInfinity(t) ? 0 : t;
        }

        /// <summary>Throttle 0 and the SAS lock off: the safe state every stop leaves the vessel in.</summary>
        void SafeStop()
        {
            RestoreFlipRcs();
            StopFollowedLand();   // a Return that follows Land stops it first (Land zeroes the throttle and lets go of the attitude)
            try { boost?.Release(); } catch (Exception e) { logger.LogWarning("[Return] release of the burn failed: " + e.Message); }
            try { flip_hold.Release(); coast_hold.Release(); } catch (Exception e) { logger.LogWarning("[Return] release of the holds failed: " + e.Message); }
            // The booster by its id first: when the player switched to the upper stage, current_vessel is no longer the booster
            // and the game keeps the throttle of a vessel it left.
            try { if (vessel_id != null) OwnVesselStop.Apply(vessel_id, false); } catch (Exception e) { logger.LogWarning("[Return] zero throttle of the booster failed: " + e.Message); }
            try { current_vessel?.SetThrottle(0); } catch (Exception e) { logger.LogWarning("[Return] zero throttle failed: " + e.Message); }
        }

        void Adopt(ReturnStepResult step)
        {
            state = step.State;
        }

        void LogEvents(ReturnStepResult step)
        {
            foreach (ReturnEvent e in step.Events)
            {
                if (e.Kind == ReturnEventKind.Warning || e.Kind == ReturnEventKind.Failed) logger.LogWarning(e.ToLogLine());
                else logger.LogInfo(e.ToLogLine());
            }
        }

        // ---------------------------------------------------------------- start

        readonly StartWait start_wait = new StartWait();
        bool start_was_paused;
        string start_vessel_id;

        /// <summary>
        /// Starts the Return of the active vessel. False with <see cref="StartRefusal"/> and <see cref="Refusals"/> when it is
        /// refused (the start rules, the case, the budget, the engines): nothing has moved and no engine has lit. From a paused
        /// game (the pause on taking the booster) or before the game has the vessel's figures, the start unpauses and goes a
        /// moment later (true meanwhile); refused then, the game is paused again.
        /// </summary>
        public bool TryStart()
        {
            if (running)
            {
                SetRefusal("a Return is already running", null);
                return false;
            }
            if (start_wait.Pending)
                return true;

            VesselComponent asked = null;
            bool was_paused = false;
            try { asked = PilotVessel.Active(); was_paused = GamePaused(); }
            catch (Exception e) { logger.LogWarning("[Return] start: the game is not read: " + e.Message); }
            if (asked == null || (!was_paused && FiguresReady(asked)))
                return StartNow(false);

            try { if (was_paused) TimeWarpTools.SetIsPaused(false); }
            catch (Exception e) { logger.LogWarning("[Return] unpause failed: " + e.Message); }
            start_was_paused = was_paused;
            start_vessel_id = PilotVessel.IdOf(asked);
            start_wait.Begin(UnityEngine.Time.realtimeSinceStartup);
            StartRefusal = null;
            refusals.Clear();
            logger.LogInfo("[Return] start: waiting for the game to work out the engines' figures" + (was_paused ? " (unpaused)" : ""));
            return true;
        }

        static bool FiguresReady(VesselComponent vessel) => vessel?.VesselDeltaV != null && vessel.VesselDeltaV.TotalDeltaVActual > 0;

        void TickStartWait()
        {
            VesselComponent vessel = PilotVessel.Active();
            if (vessel == null)
                return;
            if (PilotVessel.IdOf(vessel) != start_vessel_id)
            {
                start_wait.Cancel();
                logger.LogInfo("[Return] start: dropped, the active vessel changed");
                return;
            }
            if (start_wait.Due(UnityEngine.Time.realtimeSinceStartup, GamePaused(), FiguresReady(vessel)))
                StartNow(start_was_paused);
        }

        bool StartNow(bool was_paused)
        {
            HandedOff = false;
            ResetRelayState();
            state = new ReturnState();
            case_result = default;
            Budget = null;
            Clearance = ReturnClearanceView.Unknown();
            BoostbackDv = double.NaN;
            LandingDvPlaceholder = double.NaN;
            Booster = BoosterFacts.None;
            refusals.Clear();
            StartRefusal = null;

            try
            {
                if (!Prepare(out VesselComponent vessel, out string refusal, out List<string> all))
                {
                    SetRefusal(refusal, all);
                    if (was_paused) TimeWarpTools.SetIsPaused(true);
                    return false;
                }
            }
            catch (Exception e)
            {
                if (was_paused) try { TimeWarpTools.SetIsPaused(true); } catch (Exception) { }
                logger.LogError($"[Return] start failed: {e}");
                SetRefusal($"internal error while reading the game ({e.GetType().Name}: {e.Message})", null);
                return false;
            }

            starting = true;
            try
            {
                SkySpaceAgencyPlugin.ResetControllers(); // one pilot at a time
            }
            finally
            {
                starting = false;
            }

            // Nothing may thrust while the Return waits for its clearance: the booster may still be at the throttle it separated at.
            try { current_vessel?.SetThrottle(0); } catch (Exception e) { logger.LogWarning("[Return] zero throttle failed: " + e.Message); }
            double now = SafeUT();
            state = ReturnPhases.Begin(now);
            flip_held = false;
            flip_hold = NewFlipHold();
            flip_powered = false;
            rejected_logged = false;
            ignited_once = false;
            abort_requested = false;
            gate_read = GateRead.Failed;
            gate_result = null;
            read_UT = double.NaN;
            read_direction = null;
            read_plume_error_deg = double.NaN;
            next_read_UT = 0;
            next_case_UT = 0;
            last_clearance_key = null;
            last_gate_key = null;
            HandedOff = false;
            running = true;
            base.isRunning = true;
            logger.LogInfo($"[Return] started: {place.Name} ({place.Latitude:0.000}, {place.Longitude:0.000}) on {body_name}, case {case_result.Kind}, " +
                $"vessel {vessel_id}, warp held at 1x");
            return true;
        }

        void SetRefusal(string first, IReadOnlyList<string> all)
        {
            StartRefusal = first;
            refusals.Clear();
            if (all != null && all.Count > 0) refusals.AddRange(all);
            else if (first != null) refusals.Add(first);
            logger.LogInfo($"[Return] start refused: {string.Join(" | ", refusals)}");
        }

        // ---------------------------------------------------------------- the run

        public override void Update()
        {
            base.Update();
            if (start_wait.Pending)
                TickStartWait();
            if (!running)
                return;
            try
            {
                if (following)
                    Follow();
                else
                    Fly();
            }
            catch (Exception e)
            {
                logger.LogError($"[Return] {e}");
                FailNow($"internal error ({e.GetType().Name}: {e.Message})");
            }
        }

        bool GamePaused()
        {
            var g = Game;
            return g == null || g.UniverseModel == null || g.UniverseModel.Time.IsPaused;
        }

        void FailNow(string reason)
        {
            SafeStop();
            var s = state;
            s.LastActivePhase = s.Phase;
            s.Phase = ReturnPhase.Failed;
            s.FailReason = reason;
            state = s;
            EndRun();
            logger.LogWarning($"[Return] failed: {reason}");
        }

        void Fly()
        {
            VesselComponent vessel = PilotVessel.Active();
            if (vessel == null || PilotVessel.IdOf(vessel) != vessel_id)
            {
                FailNow("the active vessel changed");
                return;
            }
            if (GamePaused())
            {
                // Nothing moves while the game is paused; the throttle goes to 0 now so that the first physics step after the
                // pause cannot run with the old one (the gate decides again at the next Update).
                try { current_vessel?.SetThrottle(0); } catch (Exception) { }
                return;
            }

            double now = GeneralTools.Current_UT;
            TimeWarpTools.SetRateIndex(0, false); // 1x for every phase of the Return
            EngineStatus engine = engines.Tick(vessel, now);

            // 1. Where the place is against the no-burn impact: re-read until the flip ends (the case then stays).
            if (state.Phase == ReturnPhase.Separation || state.Phase == ReturnPhase.Clearance || state.Phase == ReturnPhase.Flip)
                UpdateCase(vessel, now);

            // 2. The clearance read of this cycle, for the plume of the burn planned now.
            UpdateClearance(vessel, now);

            // 3. The machine.
            var input = BuildInput(vessel, now);
            ReturnState before = state;
            ReturnStepResult step = ReturnPhases.Step(state, input, phase_params);
            if (step.InputRejected)
            {
                if (!rejected_logged)
                    logger.LogWarning($"[Return] a number the {state.Phase} phase reads is not finite: waiting ({DescribeInput(input)})");
                rejected_logged = true;
            }
            else
            {
                rejected_logged = false;
            }

            if (before.Phase == ReturnPhase.Coast && (step.State.Phase == ReturnPhase.Descent || step.State.Phase == ReturnPhase.EntryBurn))
            {
                // The end of the Return's own flight (R2.4): Land takes over, or the vessel goes back to the player in a safe state.
                // On a hand-over RelayToLand adopts the step; on a refusal the run stays in Coast and ends.
                if (RelayToLand(vessel, now, engine, step))
                    return;
                // Waiting for the engines to light: the coast goes on (retrograde hold, throttle 0).
                step = new ReturnStepResult(before, null, false);
            }

            Adopt(step);
            LogEvents(step);
            if (before.Phase != state.Phase)
                OnPhaseChanged(before.Phase, state.Phase, vessel, now);
            if (state.IsTerminal)
            {
                SafeStop();
                EndRun();
                return;
            }

            // 4. Act for the phase.
            UpdatePathWithin(vessel);
            Act(vessel, now, engine);
            if (boost != null && boost.finished && boost.failure_reason != null && state.Phase != ReturnPhase.Coast)
                FailNow("boostback: " + boost.failure_reason);
        }

        void Act(VesselComponent vessel, double now, EngineStatus engine)
        {
            switch (state.Phase)
            {
                case ReturnPhase.Separation:
                case ReturnPhase.Clearance:
                    ZeroThrottle();
                    boost?.Update();   // solves the burn (its direction is what the clearance needs); does not turn, does not fire
                    break;

                case ReturnPhase.Flip:
                    if (boost != null)
                    {
                        boost.Update();                       // turns; the engine gives a very small push when the flip gate allows it
                        if (flip_powered)
                            LightEnginesIfNeeded(vessel, engine);
                    }
                    else
                    {
                        ZeroThrottle();
                        flip_hold.Hold(0, 0);                 // no burn ahead: nose retrograde to the airflow
                        flip_held = true;
                    }
                    break;

                case ReturnPhase.Boostback:
                    if (boost == null)
                    {
                        FailNow("the boostback phase has no burn");
                        return;
                    }
                    boost.Update();
                    LightEnginesIfNeeded(vessel, engine);
                    break;

                case ReturnPhase.Coast:
                    ZeroThrottle();
                    coast_hold.HoldBallistic();
                    break;
            }
        }

        void ZeroThrottle()
        {
            current_vessel.SetThrottle(0);
        }

        // An engine is lit only for the flip's push or inside the burn, and only when the gate is open (the booster's engines are
        // usually still lit after the separation, and then nothing is done).
        void LightEnginesIfNeeded(VesselComponent vessel, EngineStatus engine)
        {
            if (ignited_once || boost == null || (state.Phase != ReturnPhase.Flip && !boost.InBurnStep) || engine.Lit > 0 || !engine.Readable)
                return;
            if (!FireGate().Open)
                return;
            ignited_once = true;
            List<EngineInfo> list = engines.ReadEngines(vessel);
            double weightKn = burn_dV.mass * Gravity(vessel);
            BurnPlan plan = EngineRules.PlanBurn(list, new BurnNeed("boostback", Math.Max(1e-6, 0.5 * weightKn)));
            string note = $"[Return] engines: none lit at the burn; plan {plan.Reason}";
            if (!plan.Feasible || plan.IgnitedIds.Count == 0)
            {
                logger.LogWarning(note + " -> nothing to light");
                return;
            }
            List<EngineActionResult> results = engines.Ignite(vessel, plan.IgnitedIds);
            logger.LogInfo(note + " -> lighting " + string.Join(", ", results));
        }

        void OnPhaseChanged(ReturnPhase from, ReturnPhase to, VesselComponent vessel, double now)
        {
            if (to == ReturnPhase.Flip)
            {
                flip_held = false;
                StartFlipAids(vessel);
            }
            else if (to == ReturnPhase.Coast)
            {
                // The burn is over (or never was): the coast holds retrograde with the engines at 0.
                coast_altitude0 = Safe(() => vessel.AltitudeFromTerrain, double.NaN);
                try { boost?.Release(); } catch (Exception e) { logger.LogWarning("[Return] release failed: " + e.Message); }
                ZeroThrottle();
                LogPrediction(vessel, now, "coast start");
            }
        }

        // The flip's helpers: RCS on (kept for the descent too, restored when the run ends), and the decision whether the main engine
        // may give its small push. An engine that cannot throttle low would push hard: then the flip stays rotation only.
        void StartFlipAids(VesselComponent vessel)
        {
            flip_powered = false;
            flip_log_UT = double.NaN;
            flip_assist.Begin(0);
            try
            {
                double min = 0, max = 0;
                foreach (EngineInfo e in engines.ReadEngines(vessel))
                {
                    if (!e.IsValid) continue;
                    min += e.MinThrust;
                    max += e.MaxThrust;
                }
                double base_throttle = FlipAssist.BaseThrottle(min, max, vessel.totalMass);
                flip_assist.Begin(base_throttle, FlipAssist.Accel(base_throttle, min, max, vessel.totalMass));
                flip_powered = base_throttle > 0;
                logger.LogInfo(flip_powered
                    ? string.Format(Inv, "[Return] flip: a small push of the main engine once the upper stage is {0:0} m away: throttle {1:0.00} ({2:0} to {3:0} kN, {4:0.0} t), at most {5:0} m/s",
                        gate_params.FlipStandoffMeters, base_throttle, min, max, vessel.totalMass, FlipAssist.MaxDvMps)
                    : string.Format(Inv, "[Return] flip: rotation only (the engines cannot push gently: minimum {0:0} of {1:0} kN)", min, max));
            }
            catch (Exception e)
            {
                logger.LogWarning("[Return] flip: engines not read, rotation only: " + e.Message);
            }
            try
            {
                flip_rcs_was_on = DockingParts.RcsState(vessel) == KSPActionGroupState.True;
                DockingParts.SetRcs(vessel, true);
                flip_rcs_set = true;
                logger.LogInfo("[Return] flip: RCS on");
            }
            catch (Exception e) { logger.LogWarning("[Return] flip: RCS not switched on: " + e.Message); }
        }

        // The throttle cap of the flip, every time the burn asks for it.
        double FlipCap()
        {
            double now = SafeUT();
            bool pushing = false;
            try { pushing = FireGate().Open; } catch (Exception) { }
            double error = boost != null ? boost.AttitudeErrorDeg : double.NaN;
            double throttle = flip_assist.Step(now, pushing);
            if (double.IsNaN(flip_log_UT) || now - flip_log_UT >= 2)
            {
                flip_log_UT = now;
                logger.LogInfo(string.Format(Inv, "[Return] flip: {0:0}° to go, throttle {1:0.00}{2}, {3:0} m/s spent",
                    error, throttle, pushing ? "" : " (held by the gate)", flip_assist.SpentMps));
            }
            return throttle;
        }

        void RestoreFlipRcs()
        {
            if (!flip_rcs_set)
                return;
            flip_rcs_set = false;
            try
            {
                VesselComponent own = OwnVesselStop.Find(vessel_id);
                DockingParts.RestoreRcs(own);
                // A group never used reads as neither on nor off, which the restore above leaves alone: off again.
                if (!flip_rcs_was_on) own?.SetActionGroup(KSPActionGroup.RCS, false);
            }
            catch (Exception e) { logger.LogWarning("[Return] flip: RCS not restored: " + e.Message); }
        }

        // The end of the coast WITHOUT a hand-over to Land: nothing lights, SAS holds retrograde, the vessel is the player's (or the
        // Land tab's) again. `why` is what stopped the hand-over (the first problem of the relay rule, or Land's refusal).
        void HandOff(VesselComponent vessel, double now, string why)
        {
            HandOffReason = why;
            try { boost?.Release(); } catch (Exception) { }
            try { flip_hold.Release(); coast_hold.Release(); } catch (Exception) { }
            ZeroThrottle();
            try { if (vessel_id != null) OwnVesselStop.Apply(vessel_id, false); } catch (Exception) { }
            try { SASTool.setAutoPilot(AutopilotMode.Retrograde); } catch (Exception e) { logger.LogWarning("[Return] SAS retrograde failed: " + e.Message); }
            HandedOff = true;
            LogPrediction(vessel, now, "hand-off");
            EndRun();
            logger.LogInfo($"[Return] {HandOffText} Reason: {why}. Altitude {vessel.AltitudeFromTerrain:0} m, speed {current_vessel?.VesselVehicle?.SurfaceSpeed:0} m/s");
        }

        // ---------------------------------------------------------------- the gates

        /// <summary>The fire gate of this moment (what BoostBackBurn asks every frame).</summary>
        GateDecision FireGate()
        {
            bool flipping = state.Phase == ReturnPhase.Flip && flip_powered;
            if (!flipping && state.Phase != ReturnPhase.Boostback)
                return new GateDecision(false, "not in the boostback phase");
            double now = GeneralTools.Current_UT;
            double age = double.IsNaN(read_UT) ? double.NaN : now - read_UT;
            GateDecision d = flipping
                ? ReturnGate.Flip(gate_read, gate_result, age, gate_params)
                : ReturnGate.Fire(gate_read, gate_result, age, DirectionDrift(), gate_params, read_plume_error_deg);
            string key = d.Open ? "open" : "shut:" + d.Reason;
            if (key != last_gate_key)
            {
                last_gate_key = key;
                logger.LogInfo($"[Return] gate: {d}");
            }
            return d;
        }

        // Degrees between the thrust axis the read was made for and the one the burn has now; NaN when either is unknown.
        double DirectionDrift()
        {
            if (!read_direction.HasValue || boost == null || !boost.HasBurn)
                return double.NaN;
            try
            {
                Vec3 now_dir = ClearanceReads.ZupFromBodyFrame(boost.BurnVector, current_vessel.VesselComponent.mainBody);
                if (!now_dir.IsFinite || now_dir.Length <= 0)
                    return double.NaN;
                return Vec3.AngleDegrees(read_direction.Value, now_dir);
            }
            catch (Exception)
            {
                return double.NaN;
            }
        }

        double context_max_accel() => burn_dV.active_dv > 0 ? burn_dV.active_dv : burn_dV.full_dv;

        BoostBackContext MakeContext()
        {
            return new BoostBackContext
            {
                TargetLatitude = () => place.Latitude,
                TargetLongitude = () => place.Longitude,
                PoweredFlip = () => state.Phase == ReturnPhase.Flip && flip_powered,
                ThrottleCap = () => state.Phase == ReturnPhase.Flip ? FlipCap() : 1,
                MaxAccel = context_max_accel,
                MayFire = () => FireGate().Open,
                MayTurn = () => state.Phase == ReturnPhase.Flip || state.Phase == ReturnPhase.Boostback,
                ReserveMps = 0,                             // ReturnBudget judged the whole budget before the start
                LogTag = "[Return] boostback:",
                StatusTag = "Boostback:",
            };
        }
    }
}
