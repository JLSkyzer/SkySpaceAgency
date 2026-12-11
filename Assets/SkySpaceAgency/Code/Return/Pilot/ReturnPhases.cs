using System;
using System.Collections.Generic;
using System.Globalization;

namespace SkySpaceAgency.Return.Pilot
{
    // ReturnCaseKind (ReturnCase.cs) is the case the phases follow; an unset (Invalid) case is treated as a boostback.

    /// <summary>Phases of the Return pilot. Aborted and Failed are terminal, like Landed.</summary>
    public enum ReturnPhase
    {
        Idle,
        Separation,
        Clearance,
        Flip,
        Boostback,
        Coast,
        EntryBurn,
        Descent,
        LandingBurn,
        Landed,
        Aborted,
        Failed,
    }

    public enum ReturnEventKind { PhaseChanged, Divert, Warning, Aborted, Failed }

    /// <summary>Something the pilot should log or show: a phase change, a divert, a warning, the end.</summary>
    public readonly struct ReturnEvent
    {
        public readonly ReturnEventKind Kind;
        public readonly ReturnPhase From;
        public readonly ReturnPhase To;
        /// <summary>Game time of the input that produced it.</summary>
        public readonly double Time;
        public readonly string Text;

        public ReturnEvent(ReturnEventKind kind, ReturnPhase from, ReturnPhase to, double time, string text)
        {
            Kind = kind; From = from; To = to; Time = time; Text = text ?? "";
        }

        public string ToLogLine() => "[Return] " + Text;

        public override string ToString() => ToLogLine();
    }

    /// <summary>Thresholds of the state machine, all with defaults; a bad value (NaN, infinite, negative, or zero for a
    /// timeout) falls back to the default.</summary>
    public sealed class ReturnPhaseParams
    {
        /// <summary>Longest wait for the clearance checks, from the separation, in seconds.</summary>
        public double ClearanceTimeout = 60;
        /// <summary>The flip is done when the attitude error stays at or under this, in degrees.</summary>
        public double AttitudeToleranceDeg = 5;
        /// <summary>How long the attitude error must stay under the tolerance, in seconds (0 = at once).</summary>
        public double SettleTime = 1;
        public double FlipTimeout = 60;
        public double BoostbackTimeout = 300;
        public double CoastTimeout = 7200;
        public double EntryBurnTimeout = 120;
        public double DescentTimeout = 900;
        public double LandingBurnTimeout = 180;
        /// <summary>The entry burn only opens above this speed (m/s): below it the burn is not worth its fuel.</summary>
        public double MinEntryBurnSpeed = 300;
        /// <summary>A boostback that ends with a miss above this (m) logs a warning.</summary>
        public double BoostbackMissWarning = 1000;

        public static ReturnPhaseParams Default => new ReturnPhaseParams();

        internal double ClearanceTimeoutOk => Pos(ClearanceTimeout, 60);
        internal double ToleranceOk => NonNeg(AttitudeToleranceDeg, 5);
        internal double SettleOk => NonNeg(SettleTime, 1);
        internal double MinEntrySpeedOk => NonNeg(MinEntryBurnSpeed, 300);
        internal double MissWarningOk => Pos(BoostbackMissWarning, 1000);

        /// <summary>The timeout of a phase in seconds, or +infinity for a phase that has none.</summary>
        public double TimeoutOf(ReturnPhase phase)
        {
            switch (phase)
            {
                case ReturnPhase.Clearance: return ClearanceTimeoutOk;
                case ReturnPhase.Flip: return Pos(FlipTimeout, 60);
                case ReturnPhase.Boostback: return Pos(BoostbackTimeout, 300);
                case ReturnPhase.Coast: return Pos(CoastTimeout, 7200);
                case ReturnPhase.EntryBurn: return Pos(EntryBurnTimeout, 120);
                case ReturnPhase.Descent: return Pos(DescentTimeout, 900);
                case ReturnPhase.LandingBurn: return Pos(LandingBurnTimeout, 180);
                default: return double.PositiveInfinity;
            }
        }

        static double Pos(double v, double def) => ReturnPhases.IsFinite(v) && v > 0 ? v : def;
        static double NonNeg(double v, double def) => ReturnPhases.IsFinite(v) && v >= 0 ? v : def;
    }

    /// <summary>A plain snapshot of what the pilot knows at one moment. Fields are public so a caller (or a test) can fill
    /// what it has with an object initializer. A step reads only the numbers its phase needs: a NaN or infinite value in one
    /// of those rejects the step (the state does not change). Heat is optional: NaN means "no heat information" and gives no
    /// warning.</summary>
    public struct ReturnInput
    {
        /// <summary>Game time, seconds.</summary>
        public double Time;
        public ReturnCaseKind Case;
        /// <summary>All the clearance checks pass (distance, plume cone, closest approach).</summary>
        public bool ClearancePassed;
        /// <summary>Angle between the nose and the wanted attitude, degrees (Flip).</summary>
        public double AttitudeErrorDeg;
        /// <summary>Predicted miss of the place if the burn ended now, metres (Boostback).</summary>
        public double BoostbackMiss;
        /// <summary>The boostback (or forward) burn has finished.</summary>
        public bool BoostbackDone;
        /// <summary>Height above the surface really under the vessel, metres (Coast, Descent).</summary>
        public double Altitude;
        /// <summary>Speed, m/s (Coast).</summary>
        public double Speed;
        /// <summary>Vertical speed, m/s, negative when falling (Coast).</summary>
        public double VerticalSpeed;
        /// <summary>Heat state over its limit's scale: the pilot compares HeatRatio with HeatLimit (both 0..1 of the max
        /// temperature). NaN = unknown.</summary>
        public double HeatRatio;
        public double HeatLimit;
        public bool EntryBurnWanted;
        /// <summary>Planned altitude at which the entry burn lights (read in Coast when the burn is wanted).</summary>
        public double EntryBurnAltitude;
        public bool EntryBurnDone;
        /// <summary>Altitude at which the descent starts: the top of the atmosphere (for an airless body, the altitude at
        /// which the aerodynamic-free descent is counted from). Read in Coast.</summary>
        public double InterfaceAltitude;
        /// <summary>Planned altitude at which the landing burn lights (read in Descent).</summary>
        public double LandingBurnAltitude;
        /// <summary>An engine can light now (ignitions left, ullage settled, propellant).</summary>
        public bool EngineLightPossible;
        public bool Landed;
        public bool AbortRequested;
        /// <summary>The guidance margin to the place has run out (Descent, LandingBurn).</summary>
        public bool MarginExhausted;
        /// <summary>A divert (a nearer place or a safe spot) is available.</summary>
        public bool DivertPossible;
    }

    /// <summary>The state of the machine between two steps. Immutable from outside: only a step builds a new one.</summary>
    public struct ReturnState
    {
        public ReturnPhase Phase { get; internal set; }
        /// <summary>Game time of the separation (Begin).</summary>
        public double StartTime { get; internal set; }
        public double PhaseStartTime { get; internal set; }
        /// <summary>The flip attitude has been inside the tolerance since SettleSince.</summary>
        public bool Settling { get; internal set; }
        public double SettleSince { get; internal set; }
        /// <summary>The case read when the flip ended (Boostback or Forward fly the burn, None skips it).</summary>
        public ReturnCaseKind Case { get; internal set; }
        /// <summary>A divert has been ordered and the flight goes on towards the divert place.</summary>
        public bool Diverting { get; internal set; }
        /// <summary>Why the pilot failed (null unless Failed).</summary>
        public string FailReason { get; internal set; }
        /// <summary>The phase that was running when the pilot aborted or failed (Idle otherwise).</summary>
        public ReturnPhase LastActivePhase { get; internal set; }
        internal int Warned { get; set; }

        public bool IsTerminal => Phase == ReturnPhase.Landed || Phase == ReturnPhase.Aborted || Phase == ReturnPhase.Failed;
        public bool IsRunning => Phase != ReturnPhase.Idle && !IsTerminal;
    }

    /// <summary>What a step returns: the new state, the events to log, and whether the input was refused.</summary>
    public readonly struct ReturnStepResult
    {
        public readonly ReturnState State;
        public readonly IReadOnlyList<ReturnEvent> Events;
        /// <summary>True when the input had a NaN or infinite number the phase needs: nothing changed.</summary>
        public readonly bool InputRejected;

        public ReturnStepResult(ReturnState state, IReadOnlyList<ReturnEvent> events, bool rejected)
        {
            State = state; Events = events ?? ReturnPhases.NoEvents; InputRejected = rejected;
        }
    }

    /// <summary>The pure state machine of the Return pilot (spec R2.1, slice 4). No Unity or game type, no function throws.</summary>
    public static class ReturnPhases
    {
        internal static readonly ReturnEvent[] NoEvents = new ReturnEvent[0];

        const int WarnNoDivert = 1;
        const int WarnCannotLight = 2;
        const int WarnHeat = 4;

        /// <summary>The 7 steps of the Return tab's timeline (a copy of ReturnTab.Phases).</summary>
        public static readonly string[] UiSteps =
            { "Separation", "Clearance", "Flip", "Boostback", "Entry burn", "Landing burn", "Landed" };

        internal static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        static string F1(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        /// <summary>The state at the separation: Separation, run clock started. A non-finite time gives Idle.</summary>
        public static ReturnState Begin(double time)
        {
            var s = new ReturnState();
            if (!IsFinite(time)) return s;
            s.Phase = ReturnPhase.Separation;
            s.StartTime = time;
            s.PhaseStartTime = time;
            return s;
        }

        /// <summary>One step. Order of the rules: terminal or idle states do not move; an abort request wins over everything
        /// (even with bad numbers); a bad number the phase reads rejects the step; then warnings and divert; then at most
        /// one phase change (success first, timeout after).</summary>
        public static ReturnStepResult Step(ReturnState state, ReturnInput input, ReturnPhaseParams parameters = null)
        {
            ReturnPhaseParams p = parameters ?? ReturnPhaseParams.Default;
            ReturnPhase ph = state.Phase;
            if (ph == ReturnPhase.Idle || state.IsTerminal) return new ReturnStepResult(state, NoEvents, false);

            ReturnState s = state;
            List<ReturnEvent> ev = null;

            if (input.AbortRequested)
            {
                double at = IsFinite(input.Time) ? input.Time : state.PhaseStartTime;
                s.LastActivePhase = ph;
                s.Phase = ReturnPhase.Aborted;
                s.PhaseStartTime = at;
                s.Settling = false;
                s.Warned = 0;
                Add(ref ev, new ReturnEvent(ReturnEventKind.Aborted, ph, ReturnPhase.Aborted, at,
                    "aborted during " + ph + " (abort requested)"));
                return new ReturnStepResult(s, ev, false);
            }

            if (!IsFinite(input.Time) || !NeededNumbersOk(ph, input))
                return new ReturnStepResult(state, NoEvents, true);

            double t = input.Time;
            double inPhase = Math.Max(0, t - s.PhaseStartTime);

            switch (ph)
            {
                case ReturnPhase.Separation:
                    // The separation itself has happened: the wait starts.
                    Enter(ref s, ReturnPhase.Clearance, t, ref ev, "separation done, waiting for clearance");
                    break;

                case ReturnPhase.Clearance:
                    if (input.ClearancePassed)
                        Enter(ref s, ReturnPhase.Flip, t, ref ev, "clearance passed, flipping");
                    else if (t - s.StartTime > p.ClearanceTimeoutOk)
                        Fail(ref s, ph, t, ref ev, "no clearance",
                            "failed: no clearance (waited " + F1(t - s.StartTime) + " s, no engine lit)");
                    break;

                case ReturnPhase.Flip:
                    StepFlip(ref s, input, p, inPhase, ref ev);
                    break;

                case ReturnPhase.Boostback:
                    if (input.BoostbackDone)
                    {
                        if (input.BoostbackMiss > p.MissWarningOk)
                            Add(ref ev, new ReturnEvent(ReturnEventKind.Warning, ph, ph, t,
                                "boostback ended with a predicted miss of " + F1(input.BoostbackMiss) + " m"));
                        Enter(ref s, ReturnPhase.Coast, t, ref ev, "burn done, coasting");
                    }
                    else if (inPhase > p.TimeoutOf(ph))
                        Fail(ref s, ph, t, ref ev, "boostback timeout", "failed: boostback timeout after " + F1(inPhase) + " s");
                    break;

                case ReturnPhase.Coast:
                    HeatWatch(ref s, input, t, ref ev);
                    StepCoast(ref s, input, p, t, inPhase, ref ev);
                    break;

                case ReturnPhase.EntryBurn:
                    HeatWatch(ref s, input, t, ref ev);
                    if (input.EntryBurnDone)
                        Enter(ref s, ReturnPhase.Descent, t, ref ev, "entry burn done, descending");
                    else if (inPhase > p.TimeoutOf(ph))
                        Fail(ref s, ph, t, ref ev, "entry burn timeout", "failed: entry burn timeout after " + F1(inPhase) + " s");
                    break;

                case ReturnPhase.Descent:
                    HeatWatch(ref s, input, t, ref ev);
                    DivertWatch(ref s, input, t, ref ev);
                    if (input.Landed)
                        Enter(ref s, ReturnPhase.Landed, t, ref ev, LandedText(s));
                    else if (input.Altitude <= input.LandingBurnAltitude)
                    {
                        if (input.EngineLightPossible)
                            Enter(ref s, ReturnPhase.LandingBurn, t, ref ev, "landing burn lit at " + F1(input.Altitude) + " m");
                        else
                            WarnOnce(ref s, WarnCannotLight, ph, t, ref ev, "landing burn altitude reached but no engine can light");
                    }
                    if (s.Phase == ph && inPhase > p.TimeoutOf(ph))
                        Fail(ref s, ph, t, ref ev, "descent timeout", "failed: descent timeout after " + F1(inPhase) + " s");
                    break;

                case ReturnPhase.LandingBurn:
                    HeatWatch(ref s, input, t, ref ev);
                    DivertWatch(ref s, input, t, ref ev);
                    if (input.Landed)
                        Enter(ref s, ReturnPhase.Landed, t, ref ev, LandedText(s));
                    else if (inPhase > p.TimeoutOf(ph))
                        Fail(ref s, ph, t, ref ev, "landing burn timeout", "failed: landing burn timeout after " + F1(inPhase) + " s");
                    break;
            }

            return new ReturnStepResult(s, ev, false);
        }

        static string LandedText(ReturnState s) => s.Diverting ? "landed (after a divert)" : "landed";

        static void StepFlip(ref ReturnState s, ReturnInput input, ReturnPhaseParams p, double inPhase, ref List<ReturnEvent> ev)
        {
            double t = input.Time;
            if (Math.Abs(input.AttitudeErrorDeg) <= p.ToleranceOk)
            {
                if (!s.Settling) { s.Settling = true; s.SettleSince = t; }
                if (t - s.SettleSince >= p.SettleOk)
                {
                    s.Case = input.Case;
                    if (input.Case == ReturnCaseKind.None)
                        Enter(ref s, ReturnPhase.Coast, t, ref ev, "flip done, no burn needed, coasting");
                    else
                        Enter(ref s, ReturnPhase.Boostback, t, ref ev,
                            input.Case == ReturnCaseKind.Forward ? "flip done, forward burn" : "flip done, boostback burn");
                    return;
                }
            }
            else
            {
                s.Settling = false;
            }
            if (inPhase > p.TimeoutOf(ReturnPhase.Flip))
                Fail(ref s, ReturnPhase.Flip, t, ref ev, "flip timeout", "failed: flip timeout after " + F1(inPhase) + " s");
        }

        static void StepCoast(ref ReturnState s, ReturnInput input, ReturnPhaseParams p, double t, double inPhase, ref List<ReturnEvent> ev)
        {
            bool falling = input.VerticalSpeed < 0;
            bool window = input.EntryBurnWanted && falling
                && input.Altitude <= input.EntryBurnAltitude && input.Speed >= p.MinEntrySpeedOk;
            if (window && input.EngineLightPossible)
            {
                Enter(ref s, ReturnPhase.EntryBurn, t, ref ev, "entry burn lit at " + F1(input.Altitude) + " m");
                return;
            }
            if (window)
                WarnOnce(ref s, WarnCannotLight, ReturnPhase.Coast, t, ref ev, "entry burn window open but no engine can light");
            if (falling && input.Altitude <= input.InterfaceAltitude)
            {
                Enter(ref s, ReturnPhase.Descent, t, ref ev, "interface reached, descending");
                return;
            }
            if (inPhase > p.TimeoutOf(ReturnPhase.Coast))
                Fail(ref s, ReturnPhase.Coast, t, ref ev, "coast timeout", "failed: coast timeout after " + F1(inPhase) + " s");
        }

        static void HeatWatch(ref ReturnState s, ReturnInput input, double t, ref List<ReturnEvent> ev)
        {
            if (IsFinite(input.HeatRatio) && IsFinite(input.HeatLimit) && input.HeatRatio > input.HeatLimit)
                WarnOnce(ref s, WarnHeat, s.Phase, t, ref ev,
                    "heat " + input.HeatRatio.ToString("0.00", CultureInfo.InvariantCulture) + " over its limit "
                    + input.HeatLimit.ToString("0.00", CultureInfo.InvariantCulture));
        }

        static void DivertWatch(ref ReturnState s, ReturnInput input, double t, ref List<ReturnEvent> ev)
        {
            if (!input.MarginExhausted) return;
            if (input.DivertPossible)
            {
                if (s.Diverting) return;
                s.Diverting = true;
                Add(ref ev, new ReturnEvent(ReturnEventKind.Divert, s.Phase, s.Phase, t,
                    "divert: the margin to the place ran out in " + s.Phase));
            }
            else
            {
                WarnOnce(ref s, WarnNoDivert, s.Phase, t, ref ev,
                    "the margin ran out in " + s.Phase + " and no divert is possible, keeping the course");
            }
        }

        // The numbers a phase reads must be finite. Heat is optional; abort and the booleans need nothing.
        static bool NeededNumbersOk(ReturnPhase ph, ReturnInput i)
        {
            switch (ph)
            {
                case ReturnPhase.Flip: return IsFinite(i.AttitudeErrorDeg);
                case ReturnPhase.Boostback: return IsFinite(i.BoostbackMiss);
                case ReturnPhase.Coast:
                    return IsFinite(i.Altitude) && IsFinite(i.Speed) && IsFinite(i.VerticalSpeed)
                        && IsFinite(i.InterfaceAltitude) && (!i.EntryBurnWanted || IsFinite(i.EntryBurnAltitude));
                case ReturnPhase.Descent: return IsFinite(i.Altitude) && IsFinite(i.LandingBurnAltitude);
                default: return true;
            }
        }

        static void Add(ref List<ReturnEvent> ev, ReturnEvent e)
        {
            if (ev == null) ev = new List<ReturnEvent>(2);
            ev.Add(e);
        }

        static void Enter(ref ReturnState s, ReturnPhase to, double t, ref List<ReturnEvent> ev, string text)
        {
            ReturnPhase from = s.Phase;
            s.Phase = to;
            s.PhaseStartTime = t;
            s.Settling = false;
            s.Warned = 0;
            Add(ref ev, new ReturnEvent(ReturnEventKind.PhaseChanged, from, to, t,
                "phase " + from + " -> " + to + ": " + text));
        }

        static void Fail(ref ReturnState s, ReturnPhase from, double t, ref List<ReturnEvent> ev, string reason, string text)
        {
            s.LastActivePhase = from;
            s.Phase = ReturnPhase.Failed;
            s.FailReason = reason;
            s.PhaseStartTime = t;
            s.Settling = false;
            s.Warned = 0;
            Add(ref ev, new ReturnEvent(ReturnEventKind.Failed, from, ReturnPhase.Failed, t, text));
        }

        static void WarnOnce(ref ReturnState s, int flag, ReturnPhase ph, double t, ref List<ReturnEvent> ev, string text)
        {
            if ((s.Warned & flag) != 0) return;
            s.Warned |= flag;
            Add(ref ev, new ReturnEvent(ReturnEventKind.Warning, ph, ph, t, "warning: " + text));
        }

        // --- UI mapping ---------------------------------------------------------------------------------------------

        /// <summary>Index (0..6) into <see cref="UiSteps"/> for a phase. Coast maps to Boostback and Descent to Entry burn
        /// (the step that precedes them); Idle is -1 (nothing highlighted). Aborted and Failed alone give -1: use the
        /// state overload to keep the last step.</summary>
        public static int UiStep(ReturnPhase phase)
        {
            switch (phase)
            {
                case ReturnPhase.Separation: return 0;
                case ReturnPhase.Clearance: return 1;
                case ReturnPhase.Flip: return 2;
                case ReturnPhase.Boostback: return 3;
                case ReturnPhase.Coast: return 3;
                case ReturnPhase.EntryBurn: return 4;
                case ReturnPhase.Descent: return 4;
                case ReturnPhase.LandingBurn: return 5;
                case ReturnPhase.Landed: return 6;
                default: return -1;
            }
        }

        /// <summary>Same, for a state: Aborted and Failed keep the step of the phase that was running.</summary>
        public static int UiStep(ReturnState state)
        {
            if (state.Phase == ReturnPhase.Aborted || state.Phase == ReturnPhase.Failed)
                return UiStep(state.LastActivePhase);
            return UiStep(state.Phase);
        }

        // --- Text ---------------------------------------------------------------------------------------------------

        /// <summary>The status line of a phase (no state needed).</summary>
        public static string StatusLine(ReturnPhase phase)
        {
            switch (phase)
            {
                case ReturnPhase.Idle: return "Idle: no return in progress";
                case ReturnPhase.Separation: return "Separation: the stage is released";
                case ReturnPhase.Clearance: return "Clearance: waiting, no engine lights until every check passes";
                case ReturnPhase.Flip: return "Flip: turning to the burn attitude (rotation only)";
                case ReturnPhase.Boostback: return "Boostback: burning towards the place";
                case ReturnPhase.Coast: return "Coast: falling towards the atmosphere";
                case ReturnPhase.EntryBurn: return "Entry burn: slowing down before the atmosphere";
                case ReturnPhase.Descent: return "Descent: steering to the place";
                case ReturnPhase.LandingBurn: return "Landing burn: stopping on the surface";
                case ReturnPhase.Landed: return "Landed";
                case ReturnPhase.Aborted: return "Aborted";
                case ReturnPhase.Failed: return "Failed";
                default: return "";
            }
        }

        /// <summary>The status line of a state: the phase line, with the burn named for a forward case, "(diverting)" after
        /// a divert, and the reason after a failure.</summary>
        public static string StatusLine(ReturnState state)
        {
            string line = StatusLine(state.Phase);
            switch (state.Phase)
            {
                case ReturnPhase.Boostback:
                    if (state.Case == ReturnCaseKind.Forward) line = "Forward burn: pushing the stage on towards the place";
                    break;
                case ReturnPhase.Aborted:
                    line = "Aborted during " + state.LastActivePhase;
                    break;
                case ReturnPhase.Failed:
                    line = "Failed during " + state.LastActivePhase + ": " + (state.FailReason ?? "unknown reason");
                    break;
            }
            if (state.Diverting && state.IsRunning) line += " (diverting)";
            return line;
        }
    }
}
