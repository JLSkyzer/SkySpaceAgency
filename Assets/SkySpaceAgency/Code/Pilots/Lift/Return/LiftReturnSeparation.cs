using System;
using System.Globalization;
using SkySpaceAgency.Return.Plan;

namespace SkySpaceAgency.Lift
{
    // R3.3: the cut-and-separate sequence of the Lift's return plan. PURE: no game type, no clock read (the time comes in with each tick), nothing is
    // fired except through ISeparationWorld. The game glue (LiftReturnCut) reads the facts and executes the world calls; the tests drive it with fakes.
    //
    //   Armed          the SeparationTrigger watches the measured margin at a low rate (WantsPlan); nothing is touched.
    //   Cutting        the trigger said Cut. The throttle is held at 0 until the booster's engines give (almost) no thrust.
    //   Verifying      the booster's stage was fired (ONE activation, guarded); the throttle is still held at 0 until the split is seen.
    //   WaitingUpper   split seen, the throttle is handed back to Lift. After a short wait, is an engine of the upper stack lit?
    //   LightingUpper  none was: the next stage was fired ONCE (decision 7) and is being watched.
    //   Ended          Separated / GaveUp / Refused / Failed / Cancelled, with a reason. Never leaves this phase: one shot per run.
    //
    // Every phase has a timeout, a failed read decides nothing, nothing is retried, and the throttle hold (HoldsThrottle) is a pure function of
    // the phase, so ANY exit (end, failure, abort, exception) hands the throttle back. Update never throws.

    public enum SeparationPhase { Armed = 0, Cutting, Verifying, WaitingUpper, LightingUpper, Ended }

    public enum SeparationEnd
    {
        None = 0,
        /// <summary>The booster's stage was fired and the split was seen (the upper stack's ignition may still have a note, see <see cref="UpperIgnition"/>).</summary>
        Separated,
        /// <summary>The trigger gave up (the booster is not recoverable in this flight); nothing was touched.</summary>
        GaveUp,
        /// <summary>The cut was refused before anything was fired (a guard said no); the throttle was handed back at once.</summary>
        Refused,
        /// <summary>Something went wrong after the throttle was held or the stage fired (timeout, no split); the throttle was handed back.</summary>
        Failed,
        /// <summary>Stopped from outside (Lift stopped, the vessel changed, the booster left by other means).</summary>
        Cancelled,
    }

    public enum UpperIgnition { NotChecked = 0, LitByItself, FiredNextStage, NotLit, NotSafe }

    public readonly struct GateResult
    {
        public readonly bool Ok;
        public readonly string Why;
        public GateResult(bool ok, string why) { Ok = ok; Why = why ?? ""; }
        public static GateResult Pass => new GateResult(true, "");
        public static GateResult Refuse(string why) => new GateResult(false, why);
    }

    /// <summary>What the sequence needs from the game besides the facts of each tick. Implementations are called from Update only; the
    /// sequence catches whatever they throw.</summary>
    public interface ISeparationWorld
    {
        /// <summary>The guard just before the booster's stage is fired: the stage ActivateNextStage would fire is the booster's, and
        /// StageDrop + StagingGuard (the booster's own command part allowed) say it drops only the booster's parts.</summary>
        GateResult CheckBoosterGate();
        /// <summary>One activation of the booster's stage (ActivateNextStage). Ok = it was requested (the split is verified separately).</summary>
        GateResult FireBoosterStage();
        /// <summary>The guard for the one extra stage that lights the upper stack: it drops nothing, holds an engine, passes the guard.</summary>
        GateResult CheckNextStage();
        GateResult FireNextStage();
        /// <summary>Asks for the time warp to stop (an activation does nothing on rails).</summary>
        void StopWarp();
    }

    /// <summary>The thresholds of the sequence. Every one is a parameter; the defaults are assumptions to tune from the first real flight.</summary>
    public sealed class SeparationParams
    {
        /// <summary>The plan is re-run, and the trigger fed, at this interval while armed (s): 4 Hz.</summary>
        public double EvalIntervalS = 0.25;
        /// <summary>A watching line is logged at most this often (s).</summary>
        public double SummaryEveryS = 5.0;
        /// <summary>The booster's thrust counts as quiet at or below max(QuietAbsKn, QuietFraction x its full thrust).</summary>
        public double QuietFraction = 0.02;
        public double QuietAbsKn = 1.0;
        /// <summary>The thrust must stay quiet this long before the stage is fired (s).</summary>
        public double QuietSettleS = 0.2;
        /// <summary>The engines must be quiet within this long of the throttle hold (s, the time at 1x), else the cut fails.</summary>
        public double CutTimeoutS = 3.0;
        /// <summary>The warp must be at 1x within this long of the cut (s), else the cut fails.</summary>
        public double WarpExitTimeoutS = 10.0;
        /// <summary>The split must be seen within this long of the activation (s), else the sequence fails.</summary>
        public double VerifySplitS = 3.0;
        /// <summary>After the split, wait this long for the upper engines to light by themselves (s).</summary>
        public double UpperIgnitionWaitS = 1.5;
        /// <summary>After the one extra stage, wait this long for an upper engine (s).</summary>
        public double UpperLightTimeoutS = 2.0;
        /// <summary>Decision 7: fire the next stage once when no upper engine is lit. False: Lift only separates.</summary>
        public bool FireNextStageOnce = true;
        /// <summary>The whole sequence, from the cut to its end, never takes longer than this (s).</summary>
        public double MaxSequenceS = 25.0;
        /// <summary>After the ascent burn ends while armed, Lift's own next step waits at most this long for the separation decision (s).</summary>
        public double AscentEndHoldS = 3.0;
        /// <summary>This many ticks in a row with a clock that is not a number fail a running sequence.</summary>
        public int MaxBadClockTicks = 120;

        public bool IsValid =>
            Ok(EvalIntervalS) && Ok(SummaryEveryS) && Ok(QuietFraction) && Ok(QuietAbsKn) && Ok(QuietSettleS) && Ok(CutTimeoutS) && Ok(WarpExitTimeoutS)
            && Ok(VerifySplitS) && Ok(UpperIgnitionWaitS) && Ok(UpperLightTimeoutS) && Ok(MaxSequenceS) && CutTimeoutS > 0 && VerifySplitS > 0
            && MaxSequenceS > 0 && MaxBadClockTicks >= 1;

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }

    /// <summary>What the glue read from the vessel this tick (only meaningful when <see cref="SeparationInput.FactsOk"/>).</summary>
    public struct SeparationFacts
    {
        public bool Paused;
        /// <summary>Any time warp is on (rails or physics): not 1x.</summary>
        public bool Warping;
        /// <summary>A key of the active vessel (its id). It changes when the player switches vessel, or after a split.</summary>
        public string VesselKey;
        public int StageCount;
        public bool LastStageActive;
        /// <summary>How many of the booster's parts the active vessel still holds, and how many it held at the start.</summary>
        public int BoosterPartsAttached, BoosterPartsTotal;
        /// <summary>The active vessel holds every part that must stay (the upper stack).</summary>
        public bool KeptPartsAllPresent;
        /// <summary>The thrust the booster's engines give now and the full thrust of the booster (kN). NaN when unreadable.</summary>
        public double BoosterThrustKn, BoosterFullThrustKn;
        /// <summary>Lit engines of the active vessel that are not the booster's.</summary>
        public int UpperEnginesLit;
    }

    public struct SeparationInput
    {
        /// <summary>A clock that goes forward with the game (UT), seconds.</summary>
        public double TimeS;
        /// <summary>False when the facts could not be read this tick (an exception, a missing vessel): no decision and no action.</summary>
        public bool FactsOk;
        public SeparationFacts Facts;
        /// <summary>The plan was re-run this tick (only while armed; see <see cref="LiftReturnSeparation.WantsPlan"/>).</summary>
        public bool PlanEvaluated;
        /// <summary>The booster's plan from the current state with its measured propellant; null when it could not be computed.</summary>
        public ReturnPlanResult Plan;
        public double SecondsSinceLiftoff;
        public double AltitudeM;
        public double DynamicPressureKpa;
    }

    public sealed class LiftReturnSeparation
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly ISeparationWorld world;
        readonly Action<string> log;
        readonly SeparationTrigger trigger;
        readonly SeparationParams p;

        SeparationPhase phase = SeparationPhase.Armed;
        double lastEvalT = double.NaN, lastSummaryT = double.NaN, lastTime = double.NaN, clock = double.NaN;
        double sequenceStart = double.NaN, cutClockStart = double.NaN, quietSince = double.NaN, warpSince = double.NaN;
        double fireT = double.NaN, splitT = double.NaN, nextFireT = double.NaN;
        int badClockTicks;
        bool haveBaseline;
        string key;
        int baseStageCount;
        bool baseLastActive;
        SeparationFacts before;

        public LiftReturnSeparation(ISeparationWorld world, Action<string> log, SeparationTrigger trigger = null, SeparationParams parameters = null)
        {
            this.world = world;
            this.log = log;
            this.trigger = trigger ?? new SeparationTrigger();
            p = parameters ?? new SeparationParams();
            if (world == null) End(SeparationEnd.Refused, "no game world to act on");
            else if (!p.IsValid) End(SeparationEnd.Refused, "the sequence settings are not valid numbers: nothing will be done");
        }

        public SeparationPhase Phase => phase;
        public bool IsEnded => phase == SeparationPhase.Ended;
        public SeparationEnd EndKind { get; private set; }
        /// <summary>Why it ended (one line, with numbers), or "".</summary>
        public string EndReason { get; private set; } = "";
        public UpperIgnition Ignition { get; private set; }
        /// <summary>The trigger's decision that started the cut (Action Wait before).</summary>
        public TriggerDecision CutDecision { get; private set; }
        /// <summary>Times (the input clock) of the cut, the stage activation and the split seen; NaN until they happen.</summary>
        public double CutTimeS { get; private set; } = double.NaN;
        public double FireTimeS => fireT;
        public double SplitTimeS => splitT;
        public double EndTimeS { get; private set; } = double.NaN;
        public SeparationTrigger Trigger => trigger;

        /// <summary>The throttle is held at 0 by the pilot while true: from the cut until the split is seen. Derived from the phase only, so every
        /// way out of the sequence gives it back.</summary>
        public bool HoldsThrottle => phase == SeparationPhase.Cutting || phase == SeparationPhase.Verifying;

        /// <summary>The game's auto-staging stands down while true: from the cut until the upper stack is settled.</summary>
        public bool StandsDownAutoStaging => phase != SeparationPhase.Armed && phase != SeparationPhase.Ended;

        double ascentEndT = double.NaN;

        /// <summary>The ascent burn is over (told by <see cref="NoteAscentEnded"/>): the cut is now due.</summary>
        public bool AscentEnded => !double.IsNaN(ascentEndT);

        /// <summary>Called on every tick after the ascent burn, so no later burn starts before the separation is decided.</summary>
        public void NoteAscentEnded(double timeS)
        {
            if (IsBad(timeS) || phase != SeparationPhase.Armed) return;
            if (double.IsNaN(ascentEndT)) ascentEndT = timeS;
            clock = timeS;
        }

        /// <summary>Lift's subpilot waits while true: the sequence runs, or the ascent has just ended and the decision is due.</summary>
        public bool HoldsPilot => StandsDownAutoStaging
            || (phase == SeparationPhase.Armed && AscentEnded && clock - ascentEndT < p.AscentEndHoldS);

        /// <summary>A vessel change right now is the split of our own activation: the run goes on (the glue also checks the kept parts).</summary>
        public bool CanSurviveVesselChange => phase == SeparationPhase.Verifying || phase == SeparationPhase.WaitingUpper || phase == SeparationPhase.LightingUpper;

        /// <summary>While armed: is it time to re-run the plan? (false in every other phase). A clock that went back asks at once.</summary>
        public bool WantsPlan(double timeS)
        {
            if (phase != SeparationPhase.Armed || IsBad(timeS)) return false;
            return double.IsNaN(lastEvalT) || timeS < lastEvalT || timeS - lastEvalT >= p.EvalIntervalS;
        }

        /// <summary>Does the next Update need the vessel's facts? Armed: only when the plan is due. A sequence in progress: every tick.</summary>
        public bool NeedsFacts(double timeS) => phase == SeparationPhase.Armed ? WantsPlan(timeS) : phase != SeparationPhase.Ended;

        /// <summary>Lift stopped, the player switched vessel, or anything else that ends the run: the sequence ends, the throttle hold with it.</summary>
        public void Abort(string reason)
        {
            if (phase == SeparationPhase.Ended) return;
            End(SeparationEnd.Cancelled, string.IsNullOrEmpty(reason) ? "stopped from outside" : reason);
        }

        public void Update(SeparationInput input)
        {
            if (phase == SeparationPhase.Ended) return;
            try
            {
                Step(input);
            }
            catch (Exception e)
            {
                End(SeparationEnd.Failed, "an exception stopped the sequence (" + e.GetType().Name + ": " + e.Message + ")");
            }
        }

        // ------------------------------------------------------------------------------------------------------------------ armed

        void Step(SeparationInput input)
        {
            if (!IsBad(input.TimeS)) clock = input.TimeS;
            if (phase == SeparationPhase.Armed)
            {
                StepArmed(input);
                return;
            }

            double now = input.TimeS;
            if (IsBad(now))
            {
                if (++badClockTicks >= p.MaxBadClockTicks)
                    End(SeparationEnd.Failed, "the clock was not a number for " + badClockTicks + " ticks");
                return;
            }
            badClockTicks = 0;
            if (!double.IsNaN(lastTime) && now < lastTime)
            {
                End(SeparationEnd.Failed, string.Format(Inv, "the clock went back ({0:0.00} s to {1:0.00} s: a reload?)", lastTime, now));
                return;
            }
            lastTime = now;
            if (now - sequenceStart > p.MaxSequenceS)
            {
                End(SeparationEnd.Failed, string.Format(Inv, "the sequence took more than {0:0} s in phase {1}", p.MaxSequenceS, phase));
                return;
            }

            switch (phase)
            {
                case SeparationPhase.Cutting: StepCutting(input); break;
                case SeparationPhase.Verifying: StepVerifying(input); break;
                case SeparationPhase.WaitingUpper: StepWaitingUpper(input); break;
                case SeparationPhase.LightingUpper: StepLightingUpper(input); break;
            }
        }

        void StepArmed(SeparationInput input)
        {
            if (!input.PlanEvaluated || IsBad(input.TimeS)) return;
            lastEvalT = input.TimeS;
            SeparationFacts f = input.Facts;

            if (input.FactsOk)
            {
                if (!haveBaseline || input.SecondsSinceLiftoff <= 0)
                {
                    // On the pad the player may still stage (the launch stage): the baseline follows until the vessel has left the ground.
                    if (haveBaseline && f.VesselKey != key)
                    {
                        End(SeparationEnd.Cancelled, "the active vessel changed before liftoff");
                        return;
                    }
                    key = f.VesselKey; baseStageCount = f.StageCount; baseLastActive = f.LastStageActive; haveBaseline = true;
                }
                else
                {
                    if (f.VesselKey != key)
                    {
                        End(SeparationEnd.Cancelled, "the active vessel changed");
                        return;
                    }
                    if (f.StageCount != baseStageCount || f.LastStageActive != baseLastActive)
                    {
                        End(SeparationEnd.Cancelled, string.Format(Inv, "a stage was fired by someone else ({0} stage(s), last active {1} -> {2}, {3}): the plan stands down",
                            baseStageCount, baseLastActive, f.StageCount, f.LastStageActive));
                        return;
                    }
                }
                if (f.BoosterPartsTotal > 0 && f.BoosterPartsAttached < f.BoosterPartsTotal)
                {
                    End(SeparationEnd.Cancelled, string.Format(Inv, "booster parts left the vessel ({0} of {1} still attached) without our cut", f.BoosterPartsAttached, f.BoosterPartsTotal));
                    return;
                }
            }

            var tin = new TriggerInput
            {
                TimeS = input.TimeS,
                ReadOk = input.FactsOk && !f.Paused && input.Plan != null,
                Plan = input.Plan,
                SecondsSinceLiftoff = input.SecondsSinceLiftoff,
                AltitudeM = input.AltitudeM,
                DynamicPressureKpa = input.DynamicPressureKpa,
                SlackRateMpsPerS = double.NaN,
                AscentEnded = AscentEnded,
            };
            TriggerDecision d = trigger.Update(tin);

            switch (d.Action)
            {
                case TriggerAction.Wait:
                    if (double.IsNaN(lastSummaryT) || input.TimeS < lastSummaryT || input.TimeS - lastSummaryT >= p.SummaryEveryS)
                    {
                        lastSummaryT = input.TimeS;
                        Say("watching: " + d.Reason);
                    }
                    return;
                case TriggerAction.GiveUp:
                    End(SeparationEnd.GaveUp, d.Reason);
                    return;
                case TriggerAction.Cut:
                    break;
            }

            CutDecision = d;
            CutTimeS = input.TimeS;
            if (f.UpperEnginesLit > 0)
            {
                End(SeparationEnd.Refused, string.Format(Inv, "cut refused: {0} lit engine(s) belong to the upper stack (parallel or hot staging: the booster cannot be cut alone). {1}", f.UpperEnginesLit, d.Reason));
                return;
            }
            phase = SeparationPhase.Cutting;
            sequenceStart = input.TimeS;
            lastTime = input.TimeS;
            cutClockStart = input.TimeS;
            quietSince = double.NaN;
            Say(string.Format(Inv, "CUT: {0}{1}; throttle held at 0 until the booster's engines are quiet", d.Reason, d.Late ? " (late: the booster had stopped being recoverable)" : ""));
        }

        // ------------------------------------------------------------------------------------------------------------------ cutting

        void StepCutting(SeparationInput input)
        {
            double now = input.TimeS;
            if (!input.FactsOk || !IsFinite(input.Facts.BoosterThrustKn) || !IsFinite(input.Facts.BoosterFullThrustKn))
            {
                // No read, no decision: only the timeout moves.
                CheckCutTimeout(now, "the facts could not be read");
                return;
            }
            SeparationFacts f = input.Facts;
            if (f.VesselKey != key)
            {
                End(SeparationEnd.Cancelled, "the active vessel changed while the throttle was held");
                return;
            }
            if (f.Paused) return;
            if (f.Warping)
            {
                if (double.IsNaN(warpSince)) warpSince = now;
                cutClockStart = double.NaN;
                quietSince = double.NaN;
                if (now - warpSince > p.WarpExitTimeoutS)
                {
                    End(SeparationEnd.Failed, string.Format(Inv, "the time warp did not stop within {0:0} s", p.WarpExitTimeoutS));
                    return;
                }
                world.StopWarp();
                return;
            }
            warpSince = double.NaN;
            if (double.IsNaN(cutClockStart)) cutClockStart = now;

            double quiet = Math.Max(p.QuietAbsKn, p.QuietFraction * f.BoosterFullThrustKn);
            if (f.BoosterThrustKn > quiet)
            {
                quietSince = double.NaN;
                CheckCutTimeout(now, string.Format(Inv, "the booster still gives {0:0.0} kN (quiet is {1:0.0} kN or less)", f.BoosterThrustKn, quiet));
                return;
            }
            if (double.IsNaN(quietSince)) quietSince = now;
            if (now - quietSince < p.QuietSettleS) { CheckCutTimeout(now, "the thrust did not settle"); return; }

            // Quiet: the guard, then ONE activation.
            GateResult gate = world.CheckBoosterGate();
            if (!gate.Ok)
            {
                End(SeparationEnd.Refused, "the stage was not fired: " + gate.Why);
                return;
            }
            before = f;
            fireT = now;
            phase = SeparationPhase.Verifying; // set BEFORE the call: the game may send the vessel change from inside it
            Say(string.Format(Inv, "engines quiet ({0:0.0} kN) {1:0.0} s after the cut: firing the booster's stage ({2} stage(s), last active {3}, {4} booster part(s))",
                f.BoosterThrustKn, now - CutTimeS, f.StageCount, f.LastStageActive, f.BoosterPartsAttached));
            GateResult fired = world.FireBoosterStage();
            if (!fired.Ok)
                End(SeparationEnd.Failed, "the stage could not be fired: " + fired.Why);
        }

        void CheckCutTimeout(double now, string detail)
        {
            if (double.IsNaN(cutClockStart)) return;
            if (now - cutClockStart > p.CutTimeoutS)
                End(SeparationEnd.Failed, string.Format(Inv, "the booster's engines did not quiet within {0:0.0} s of the throttle hold: {1}; nothing was fired", p.CutTimeoutS, detail));
        }

        // ------------------------------------------------------------------------------------------------------------------ verifying

        void StepVerifying(SeparationInput input)
        {
            double now = input.TimeS;
            if (input.FactsOk && !input.Facts.Paused)
            {
                SeparationFacts f = input.Facts;
                bool staged = f.StageCount != before.StageCount || f.LastStageActive != before.LastStageActive;
                bool boosterGone = f.BoosterPartsAttached == 0;
                if (staged && boosterGone && f.KeptPartsAllPresent)
                {
                    if (f.VesselKey != key)
                    {
                        Say("the active vessel is now " + f.VesselKey + " (it holds every part that stays)");
                        key = f.VesselKey;
                    }
                    splitT = now;
                    Say(string.Format(Inv, "SEPARATED {0:0.00} s after the activation: {1} -> {2} stage(s), {3} booster part(s) left the vessel; throttle handed back",
                        now - fireT, before.StageCount, f.StageCount, before.BoosterPartsAttached));
                    if (!p.FireNextStageOnce)
                        End(SeparationEnd.Separated, "the booster is gone; the next stage is left to the player");
                    else
                        phase = SeparationPhase.WaitingUpper;
                    return;
                }
                if (now - fireT > p.VerifySplitS)
                {
                    End(SeparationEnd.Failed, string.Format(Inv,
                        "the split was not seen {0:0.0} s after the activation: staging {1}, {2} of {3} booster part(s) still attached, upper stack {4}",
                        p.VerifySplitS, staged ? "moved on" : "did not move", f.BoosterPartsAttached, f.BoosterPartsTotal,
                        f.KeptPartsAllPresent ? "complete" : "NOT complete on the active vessel"));
                }
                return;
            }
            if (now - fireT > p.VerifySplitS)
                End(SeparationEnd.Failed, string.Format(Inv, "the split could not be checked {0:0.0} s after the activation (the facts could not be read)", p.VerifySplitS));
        }

        // ------------------------------------------------------------------------------------------------------------------ upper stack

        void StepWaitingUpper(SeparationInput input)
        {
            if (!input.FactsOk || input.Facts.Paused) return;
            SeparationFacts f = input.Facts;
            if (f.Warping)
            {
                world.StopWarp();
                return;
            }
            if (input.TimeS - splitT < p.UpperIgnitionWaitS) return;
            if (f.UpperEnginesLit > 0)
            {
                Ignition = UpperIgnition.LitByItself;
                End(SeparationEnd.Separated, string.Format(Inv, "{0} engine(s) of the upper stack lit by themselves", f.UpperEnginesLit));
                return;
            }
            GateResult next = world.CheckNextStage();
            if (!next.Ok)
            {
                Ignition = UpperIgnition.NotSafe;
                End(SeparationEnd.Separated, "no upper engine is lit and the next stage was not fired: " + next.Why + " (light the upper stack yourself)");
                return;
            }
            phase = SeparationPhase.LightingUpper;
            nextFireT = input.TimeS;
            Say(string.Format(Inv, "no upper engine lit {0:0.0} s after the split: firing the next stage ONCE", input.TimeS - splitT));
            GateResult fired = world.FireNextStage();
            if (!fired.Ok)
            {
                Ignition = UpperIgnition.NotLit;
                End(SeparationEnd.Separated, "the next stage could not be fired: " + fired.Why + " (light the upper stack yourself)");
            }
        }

        void StepLightingUpper(SeparationInput input)
        {
            if (!input.FactsOk || input.Facts.Paused) return;
            if (input.Facts.UpperEnginesLit > 0)
            {
                Ignition = UpperIgnition.FiredNextStage;
                End(SeparationEnd.Separated, string.Format(Inv, "the next stage lit {0} engine(s) of the upper stack after {1:0.0} s", input.Facts.UpperEnginesLit, input.TimeS - nextFireT));
                return;
            }
            if (input.TimeS - nextFireT > p.UpperLightTimeoutS)
            {
                Ignition = UpperIgnition.NotLit;
                End(SeparationEnd.Separated, string.Format(Inv, "the next stage was fired but no upper engine is lit {0:0.0} s later (light the upper stack yourself)", p.UpperLightTimeoutS));
            }
        }

        // ------------------------------------------------------------------------------------------------------------------ end

        void End(SeparationEnd kind, string reason)
        {
            if (phase == SeparationPhase.Ended) return;
            phase = SeparationPhase.Ended;
            EndKind = kind;
            EndReason = reason ?? "";
            EndTimeS = clock;
            Say(kind.ToString().ToUpperInvariant() + ": " + EndReason);
        }

        void Say(string line)
        {
            try { log?.Invoke("return: " + line); }
            catch (Exception) { /* a log sink never stops the sequence */ }
        }

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);
        static bool IsFinite(double v) => !IsBad(v);
    }
}
