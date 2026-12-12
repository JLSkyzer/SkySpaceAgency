using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KSP.Modules;
using KSP.Sim.DeltaV;
using KSP.Sim.impl;
using ILogger = SpaceWarp2.API.Logging.ILogger;

namespace SkySpaceAgency.Return.Pilot.Game
{
    /// <summary>One engine's answer to <see cref="EngineService.Cut"/> / <see cref="EngineService.Ignite"/>.</summary>
    public readonly struct EngineActionResult
    {
        public readonly string Id;
        /// <summary>True when the request was handed to the game (the effect shows over the next frames, read it with <see cref="EngineService.Tick"/>).</summary>
        public readonly bool Requested;
        /// <summary>One English line: what was done, or why nothing was.</summary>
        public readonly string Note;

        public EngineActionResult(string id, bool requested, string note)
        {
            Id = id ?? "";
            Requested = requested;
            Note = note ?? "";
        }

        public override string ToString() => Id + ": " + (Requested ? "requested" : "refused") + " (" + Note + ")";
    }

    /// <summary>What the engines of the vessel are doing right now (one <see cref="EngineService.Tick"/>).</summary>
    public readonly struct EngineStatus
    {
        public readonly int Total, Lit, Starting, Stopping, Flameout;
        /// <summary>Sum of the engines' current thrust (kN, Data_Engine.FinalThrustValue).</summary>
        public readonly double ThrustKn;
        /// <summary>Seconds the total thrust has been steady (see <see cref="ThrustSettleTracker"/>); 0 without thrust.</summary>
        public readonly double SettledSeconds;
        /// <summary>Seconds the total thrust has been above the minimum without a break.</summary>
        public readonly double ThrustingSeconds;
        /// <summary>False when there is no vessel or no engine to read.</summary>
        public readonly bool Readable;

        public EngineStatus(int total, int lit, int starting, int stopping, int flameout, double thrustKn,
            double settledSeconds, double thrustingSeconds, bool readable)
        {
            Total = total; Lit = lit; Starting = starting; Stopping = stopping; Flameout = flameout;
            ThrustKn = thrustKn; SettledSeconds = settledSeconds; ThrustingSeconds = thrustingSeconds; Readable = readable;
        }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture,
            "{0}/{1} lit ({2} starting, {3} stopping, {4} flamed out), thrust {5:0.#} kN, steady {6:0.#} s, thrusting {7:0.#} s",
            Lit, Total, Starting, Stopping, Flameout, ThrustKn, SettledSeconds, ThrustingSeconds);
    }

    /// <summary>
    /// The real engines of the active vessel for any pilot: read them as the rules' <see cref="EngineInfo"/>, shut some down
    /// or light some, and follow the thrust. Log lines start with <c>[Return] engines:</c>.
    ///
    /// CALL ONLY FROM UPDATE-TIME CODE (a pilot's Update / LateUpdate, like the other pilots; never FixedUpdate and never a
    /// worker thread): the game side starts coroutines on the engine modules and reads sim state.
    ///
    /// How the game does it (decompiled Ksp2Redux.dll 26w47a, the game's own UI path):
    ///  - shut down: <c>Module_Engine.DeactivateEngine()</c> (the PAM button / action group). It starts a coroutine that sets the
    ///    state to Stopping, waits for the spool to idle for engines with a response time (so cut the throttle first, the
    ///    engine does not wind down under thrust), waits DeactivateEngineWaitTime, then calls
    ///    <c>PartComponentModule_Engine.Shutdown()</c> (EngineIgnited = false; EngineShutdown = true only without allowRestart).
    ///    Nothing happens for an engine whose mode has <c>allowShutdown == false</c> (a solid motor).
    ///    <c>immediate: true</c> skips the coroutine and calls the simulation-side <c>Shutdown()</c> directly;
    ///  - light: <c>Module_Engine.ActivateEngine()</c> only (no simulation-side path). Refused by the game when the engine is
    ///    already lit, is cut for good (no allowRestart), is shielded from the airstream or already starting. It lights
    ///    after ActivateEngineWaitTime; the thrust then follows the vessel's main throttle, so set it afterwards;
    ///  - the loaded part behaviour (<c>VesselBehavior.parts</c>) is needed to light an engine; an unloaded vessel can only be read.
    ///
    /// Not exposed by the game, so assumed (each logged once): the number of ignitions left (restartable = unlimited, a motor
    /// without restart has one run) and the ullage need (none). See <see cref="EngineReadMapping"/>.
    /// </summary>
    public sealed class EngineService
    {
        public enum ThrustBasis
        {
            /// <summary>Full-throttle thrust under the pressure, temperature and density at the part now (as BurndV does).</summary>
            Current,
            /// <summary>Full-throttle thrust in vacuum.</summary>
            Vacuum,
        }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly ILogger logger;
        readonly ThrustSettleTracker settle = new ThrustSettleTracker();
        readonly HashSet<string> logged_once = new HashSet<string>();

        object last_vessel;
        string last_state_key;

        /// <summary>Which full-throttle thrust <see cref="ReadEngines"/> reports (default: the current conditions).</summary>
        public ThrustBasis Basis { get; set; } = ThrustBasis.Current;

        public EngineService(ILogger logger = null)
        {
            this.logger = logger ?? ModIdentity.Logger("EngineService");
        }

        // -------------------------------------------------------------------------------------------- reading

        /// <summary>
        /// Every engine of the vessel as the rules see it (one per part; a multi-mode engine is reported in its current mode).
        /// An engine that cannot be read (destroyed this frame...) is skipped and logged once. Empty when there is no vessel.
        /// </summary>
        public List<EngineInfo> ReadEngines(VesselComponent vessel)
        {
            var result = new List<EngineInfo>();
            PartOwnerComponent owner = Owner(vessel);
            if (owner == null)
                return result;
            NoteVesselChange(vessel);
            LogDefaultsOnce();

            foreach (PartComponent part in owner.Parts)
            {
                try
                {
                    if (part == null || !part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine data) || data == null)
                        continue;
                    Data_Engine.EngineMode mode = data.currentEngineModeData;
                    if (mode == null)
                    {
                        LogOnce("mode:" + part.Guid, $"[Return] engines: {part.PartName} has no current engine mode: skipped");
                        continue;
                    }
                    result.Add(EngineReadMapping.ToInfo(part.Guid, data.EngineIgnited, data.EngineShutdown, mode.allowRestart,
                        mode.minThrust, mode.maxThrust, FullThrust(part, data)));
                }
                catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException)
                {
                    LogOnce("read:" + result.Count + ":" + e.GetType().Name,
                        $"[Return] engines: an engine of {vessel.Name} could not be read ({e.GetType().Name}, destroyed?): skipped");
                }
            }
            return result;
        }

        /// <summary>One English line per engine with the game's raw flags (to check the mapping in the log).</summary>
        public List<string> Describe(VesselComponent vessel)
        {
            var lines = new List<string>();
            PartOwnerComponent owner = Owner(vessel);
            if (owner == null)
            {
                lines.Add("no vessel");
                return lines;
            }
            foreach (PartComponent part in owner.Parts)
            {
                try
                {
                    if (part == null || !part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine data) || data == null)
                        continue;
                    Data_Engine.EngineMode mode = data.currentEngineModeData;
                    lines.Add(string.Format(Inv,
                        "{0} [{1}]: ignited={2} shutdown={3} flameout={4} starved={5} state={6} allowRestart={7} allowShutdown={8} " +
                        "minThrust={9:0.##} maxThrust={10:0.##} full={11:0.##} kN thrust={12:0.##} kN limiter={13:0.#}%",
                        part.PartName, part.Guid, data.EngineIgnited, data.EngineShutdown, data.Flameout, data.IsPropellantStarved, data.State,
                        mode?.allowRestart, mode?.allowShutdown, mode?.minThrust, mode?.maxThrust, FullThrust(part, data),
                        data.FinalThrustValue, data.thrustPercentage.GetValue()));
                }
                catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException)
                {
                    lines.Add("an engine could not be read (" + e.GetType().Name + ")");
                }
            }
            if (lines.Count == 0)
                lines.Add("no engine");
            return lines;
        }

        // -------------------------------------------------------------------------------------------- acting

        /// <summary>
        /// Shuts the engines with these ids down (ids as in <see cref="EngineInfo.Id"/>). See the class comment for the path.
        /// <paramref name="immediate"/>: call the simulation-side Shutdown() at once instead of the UI coroutine (no spool wait,
        /// no animation, the module's alternator / gimbal are left as they were).
        /// </summary>
        public List<EngineActionResult> Cut(VesselComponent vessel, IEnumerable<string> ids, bool immediate = false)
        {
            var results = new List<EngineActionResult>();
            if (ids == null)
                return results;
            PartOwnerComponent owner = Owner(vessel);
            Dictionary<string, PartBehavior> behaviours = Behaviours(vessel);
            foreach (string id in ids)
            {
                EngineActionResult r = CutOne(owner, behaviours, id, immediate);
                results.Add(r);
                logger.LogInfo($"[Return] engines: cut {r}");
            }
            return results;
        }

        /// <summary>
        /// Lights the engines with these ids (see the class comment). The engine lights after the game's own start delay; its
        /// thrust then follows the main throttle, which this service does not touch.
        /// </summary>
        public List<EngineActionResult> Ignite(VesselComponent vessel, IEnumerable<string> ids)
        {
            var results = new List<EngineActionResult>();
            if (ids == null)
                return results;
            PartOwnerComponent owner = Owner(vessel);
            Dictionary<string, PartBehavior> behaviours = Behaviours(vessel);
            foreach (string id in ids)
            {
                EngineActionResult r = IgniteOne(owner, behaviours, id);
                results.Add(r);
                logger.LogInfo($"[Return] engines: ignite {r}");
            }
            return results;
        }

        EngineActionResult CutOne(PartOwnerComponent owner, Dictionary<string, PartBehavior> behaviours, string id, bool immediate)
        {
            try
            {
                if (!TryFind(owner, id, out PartComponent part, out PartComponentModule_Engine module, out Data_Engine data))
                    return new EngineActionResult(id, false, "no such engine on the vessel");
                Data_Engine.EngineMode mode = data.currentEngineModeData;
                if (!data.EngineIgnited)
                    return new EngineActionResult(id, true, "already off");
                if (data.State == EngineState.Stopping)
                    return new EngineActionResult(id, true, "already stopping");
                if (mode != null && !mode.allowShutdown)
                    return new EngineActionResult(id, false, "the engine cannot be shut down (allowShutdown is false, a solid motor?)");

                Module_Engine behaviour = immediate ? null : BehaviourEngine(behaviours, id);
                if (behaviour != null)
                {
                    behaviour.DeactivateEngine();
                    return new EngineActionResult(id, true, "Module_Engine.DeactivateEngine (the game's own path); done after the spool-down and its stop delay");
                }
                module.Shutdown();
                return new EngineActionResult(id, true, immediate
                    ? "PartComponentModule_Engine.Shutdown (immediate)"
                    : "no loaded part behaviour: PartComponentModule_Engine.Shutdown (simulation side)");
            }
            catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException)
            {
                return new EngineActionResult(id, false, "the engine could not be reached (" + e.GetType().Name + ")");
            }
        }

        EngineActionResult IgniteOne(PartOwnerComponent owner, Dictionary<string, PartBehavior> behaviours, string id)
        {
            try
            {
                if (!TryFind(owner, id, out PartComponent part, out PartComponentModule_Engine module, out Data_Engine data))
                    return new EngineActionResult(id, false, "no such engine on the vessel");
                Data_Engine.EngineMode mode = data.currentEngineModeData;
                if (data.EngineIgnited && !data.EngineShutdown)
                    return new EngineActionResult(id, true, "already lit");
                if (data.State == EngineState.Starting)
                    return new EngineActionResult(id, true, "already starting");
                if (mode != null && !mode.allowRestart && data.EngineShutdown)
                    return new EngineActionResult(id, false, "cut for good (allowRestart is false)");
                if (mode != null && !mode.allowShutdown)
                    return new EngineActionResult(id, false, "not lit: it cannot be shut down (allowShutdown is false, a solid motor?) so the safety gate could not cut it");
                Module_Engine behaviour = BehaviourEngine(behaviours, id);
                if (behaviour == null)
                    return new EngineActionResult(id, false, "no loaded part behaviour: the game only lights an engine through Module_Engine.ActivateEngine");
                behaviour.ActivateEngine();
                return new EngineActionResult(id, true, "Module_Engine.ActivateEngine (the game's own path); lights after its start delay, unless the game refuses (shielded engine)");
            }
            catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException)
            {
                return new EngineActionResult(id, false, "the engine could not be reached (" + e.GetType().Name + ")");
            }
        }

        // -------------------------------------------------------------------------------------------- status

        /// <summary>
        /// Reads the engines now, feeds the steady-thrust clock and logs a line when the lit / starting / stopping counts change
        /// (one line per change, never per frame). Call it every Update while a pilot uses the engines, with the universal time.
        /// </summary>
        public EngineStatus Tick(VesselComponent vessel, double universalTime)
        {
            PartOwnerComponent owner = Owner(vessel);
            if (owner == null)
            {
                settle.Reset();
                return new EngineStatus(0, 0, 0, 0, 0, 0, 0, 0, false);
            }
            NoteVesselChange(vessel);

            int total = 0, lit = 0, starting = 0, stopping = 0, flameout = 0;
            double thrust = 0;
            foreach (PartComponent part in owner.Parts)
            {
                try
                {
                    if (part == null || !part.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out Data_Engine data) || data == null)
                        continue;
                    total++;
                    if (EngineReadMapping.IsLit(data.EngineIgnited, data.EngineShutdown)) lit++;
                    if (data.State == EngineState.Starting) starting++;
                    else if (data.State == EngineState.Stopping) stopping++;
                    if (data.Flameout) flameout++;
                    double t = data.FinalThrustValue;
                    if (!double.IsNaN(t) && !double.IsInfinity(t) && t > 0) thrust += t;
                }
                catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException)
                {
                    LogOnce("tick:" + e.GetType().Name, $"[Return] engines: an engine of {vessel.Name} could not be read while following the thrust: skipped");
                }
            }
            settle.Update(universalTime, thrust);
            var status = new EngineStatus(total, lit, starting, stopping, flameout, thrust, settle.SettledSeconds, settle.ThrustingSeconds, total > 0);

            string key = lit + "/" + total + "/" + starting + "/" + stopping + "/" + flameout;
            if (key != last_state_key)
            {
                last_state_key = key;
                logger.LogInfo("[Return] engines: " + status);
            }
            return status;
        }

        // -------------------------------------------------------------------------------------------- helpers

        static PartOwnerComponent Owner(VesselComponent vessel)
        {
            try { return vessel?.SimulationObject?.PartOwner; }
            catch (NullReferenceException) { return null; }
        }

        /// <summary>The loaded part behaviours by part id (empty when the vessel has none loaded).</summary>
        static Dictionary<string, PartBehavior> Behaviours(VesselComponent vessel)
        {
            var map = new Dictionary<string, PartBehavior>();
            VesselBehavior behavior = vessel?.SimulationObject?.objVesselBehavior;
            if (behavior == null || behavior.parts == null)
                return map;
            foreach (PartBehavior b in behavior.parts)
            {
                if (b == null)
                    continue;
                try { map[b.Guid.ToString()] = b; }
                catch (NullReferenceException) { /* a destroyed part: its model is gone (documented by the game) */ }
            }
            return map;
        }

        static Module_Engine BehaviourEngine(Dictionary<string, PartBehavior> behaviours, string id)
        {
            return id != null && behaviours.TryGetValue(id, out PartBehavior b) && b != null ? b.GetModule<Module_Engine>() : null;
        }

        static bool TryFind(PartOwnerComponent owner, string id, out PartComponent part, out PartComponentModule_Engine module, out Data_Engine data)
        {
            part = null; module = null; data = null;
            if (owner == null || id == null)
                return false;
            foreach (PartComponent p in owner.Parts)
            {
                if (p == null || p.Guid != id)
                    continue;
                if (!p.TryGetModule<PartComponentModule_Engine>(out module) || module == null
                    || !p.TryGetModuleData<PartComponentModule_Engine, Data_Engine>(out data) || data == null)
                    return false;
                part = p;
                return true;
            }
            return false;
        }

        /// <summary>Full-throttle thrust, kN. Same formula as BurndV.compute_full_thrust for <see cref="ThrustBasis.Current"/>.</summary>
        double FullThrust(PartComponent part, Data_Engine data)
        {
            if (Basis == ThrustBasis.Vacuum)
                return data.MaxThrustOutputVac(true);
            float pressure = part.StaticPressureAtm;
            if (pressure > 0f)
                return data.MaxThrustOutputAtm(false, true, pressure, part.AtmosphericTemperature, part.AtmDensity);
            bool requiresAir = data.CurrentPropellantState?.resourceDef != null && data.CurrentPropellantState.resourceDef.UsesAir;
            return requiresAir ? 0.0 : data.MaxThrustOutputVac(true);
        }

        void NoteVesselChange(VesselComponent vessel)
        {
            if (ReferenceEquals(vessel, last_vessel))
                return;
            last_vessel = vessel;
            last_state_key = null;
            settle.Reset();
            logger.LogInfo($"[Return] engines: now following {vessel?.Name}");
            foreach (string line in Describe(vessel))
                logger.LogInfo("[Return] engines: " + line);
        }

        void LogDefaultsOnce()
        {
            LogOnce("defaults",
                "[Return] engines: the game exposes no ignition counter and no ullage requirement: restartable engines count as unlimited " +
                "ignitions, an engine without restart has one run, and no engine needs ullage");
        }

        void LogOnce(string key, string line)
        {
            if (logged_once.Add(key))
                logger.LogInfo(line);
        }
    }
}
