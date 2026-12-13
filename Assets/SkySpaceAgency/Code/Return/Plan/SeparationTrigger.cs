using System;
using System.Globalization;

namespace SkySpaceAgency.Return.Plan
{
    public enum TriggerAction
    {
        /// <summary>Nothing to do this tick (the reason says why).</summary>
        Wait = 0,
        /// <summary>Cut the booster's engines and separate now. Said once; the trigger is dead afterwards.</summary>
        Cut,
        /// <summary>The plan cannot be carried out (the reason says why). Said once; the trigger is dead afterwards.</summary>
        GiveUp,
    }

    /// <summary>The thresholds of the trigger. Every one is a parameter; the defaults are the spec's (assumptions, to tune in game).</summary>
    public sealed class SeparationTriggerParams
    {
        /// <summary>The cut is decided this many seconds of margin loss before the margin reaches 0 (actuation latency).</summary>
        public double LeadSeconds = 3.0;
        /// <summary>The condition must hold this many consecutive ticks (unless it is already past by more than the lead).</summary>
        public int DebounceTicks = 3;
        /// <summary>Updates closer than this to the last counted tick are not ticks (the glue may call every frame).</summary>
        public double MinTickSeconds = 0.2;
        /// <summary>No cut within this time after liftoff.</summary>
        public double MinCutSeconds = 20.0;
        /// <summary>No cut below this altitude above the surface (m): Return's own Start asks for 1000 m.</summary>
        public double MinCutAltitudeM = 1000.0;
        /// <summary>No cut while the dynamic pressure is above this (kPa).</summary>
        public double CutMaxQKpa = 8.0;
        /// <summary>The lead term never exceeds this (m/s), so a noisy rate cannot cut far too early.</summary>
        public double MaxLeadMps = 400.0;
        /// <summary>Weight of the newest slope in the margin-rate estimate (0..1).</summary>
        public double RateSmoothing = 0.5;

        public bool IsValid =>
            Ok(LeadSeconds) && DebounceTicks >= 1 && Ok(MinTickSeconds) && Ok(MinCutSeconds) && Ok(MinCutAltitudeM) && Ok(CutMaxQKpa)
            && Ok(MaxLeadMps) && !double.IsNaN(RateSmoothing) && RateSmoothing > 0 && RateSmoothing <= 1;

        static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }

    /// <summary>What the glue reads each tick. A tick whose reads failed sets <see cref="ReadOk"/> false (or passes a plan that is not
    /// computed, or NaN numbers): the trigger then decides nothing.</summary>
    public struct TriggerInput
    {
        /// <summary>A clock that only goes forward while the game runs, in seconds (UT is fine). Used for rates and tick spacing.</summary>
        public double TimeS;
        /// <summary>False when anything the tick needs could not be read (vessel changed, paused, on rails, Redux read failed...).</summary>
        public bool ReadOk;
        /// <summary>The plan at the current state, with the booster's measured propellant.</summary>
        public ReturnPlanResult Plan;
        public double SecondsSinceLiftoff;
        public double AltitudeM;
        public double DynamicPressureKpa;
        /// <summary>The rate at which the slack changes (m/s per s, negative when it falls); NaN = the trigger estimates it from the ticks.</summary>
        public double SlackRateMpsPerS;
        /// <summary>The ascent burn is over with the booster still attached: any further burn would spend its return reserve, so the
        /// cut no longer waits for the margin to fall (the other gates still hold).</summary>
        public bool AscentEnded;
    }

    public readonly struct TriggerDecision
    {
        public readonly TriggerAction Action;
        public readonly string Reason;
        public readonly double Slack, LeadMps;
        /// <summary>For a Cut: the cut is a late best effort because the booster stopped being recoverable (the cut at the last moment
        /// it was recoverable could not be made earlier).</summary>
        public readonly bool Late;
        public readonly int HeldTicks;

        public TriggerDecision(TriggerAction action, string reason, double slack, double leadMps, bool late, int heldTicks)
        {
            Action = action; Reason = reason ?? ""; Slack = slack; LeadMps = leadMps; Late = late; HeldTicks = heldTicks;
        }

        public bool IsCut => Action == TriggerAction.Cut;
        public override string ToString() => Action + ": " + Reason;
    }

    /// <summary>The decision to cut the booster's engines and separate (R3.1): wait, cut once, or give up. A pure state machine: the
    /// time comes in with each tick (no clock is read), nothing is fired, and a failed read gives no decision.
    ///
    /// The rule: the slack is the booster's Δv now minus what its return needs now (<see cref="ReturnPlanResult.SlackDv"/>, the margin
    /// of the plan included). Cut when slack &lt;= lead, where lead is the slack the stack loses in <c>LeadSeconds</c> at the measured
    /// rate (never when the slack is still above it: no cutting "to be safe"). The condition must hold <c>DebounceTicks</c>
    /// consecutive ticks, except when the slack is already below minus the lead, which cuts at once. The cut is refused in the first
    /// <c>MinCutSeconds</c>, below <c>MinCutAltitudeM</c>, and while the dynamic pressure is above <c>CutMaxQKpa</c>; with the slack
    /// below 0 in that pressure the plan gives up ("unrecoverable in atmosphere"). When the booster stops being recoverable by geometry
    /// (no impact, no boostback solution) after having been recoverable and this holds for <c>DebounceTicks</c> ticks, the trigger cuts
    /// (the user's decision of 2026-12-12: cut at the last moment it was recoverable; that tick is gone, this is the closest left, and
    /// the decision is marked <see cref="TriggerDecision.Late"/>).</summary>
    public sealed class SeparationTrigger
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly SeparationTriggerParams p;
        bool dead;
        bool everRecoverable;
        double lastTickTime = double.NaN;
        double prevSlack = double.NaN;
        double prevTime = double.NaN;
        double smoothedRate = double.NaN;
        int held, lostHeld;
        TriggerDecision last = new TriggerDecision(TriggerAction.Wait, "no tick yet", double.NaN, double.NaN, false, 0);

        public SeparationTrigger(SeparationTriggerParams parameters = null) { p = parameters ?? new SeparationTriggerParams(); }

        /// <summary>True after a Cut or a GiveUp: the trigger never decides again in this run.</summary>
        public bool IsDead => dead;
        public bool EverRecoverable => everRecoverable;
        public TriggerDecision Last => last;

        public TriggerDecision Update(TriggerInput input)
        {
            if (dead) return Wait("one shot: the trigger already decided", double.NaN, double.NaN);
            if (!p.IsValid) return Wait("the trigger settings are not valid numbers: no decision", double.NaN, double.NaN);

            double now = input.TimeS;
            if (double.IsNaN(now) || double.IsInfinity(now) || (!double.IsNaN(lastTickTime) && now < lastTickTime))
            {
                // A clock that is not a number or goes back: the history means nothing any more.
                ResetHistory();
                lastTickTime = double.IsNaN(now) || double.IsInfinity(now) ? double.NaN : now;
                return Wait("the clock is not usable this tick: no decision", double.NaN, double.NaN);
            }
            if (!double.IsNaN(lastTickTime) && now - lastTickTime < p.MinTickSeconds)
                return new TriggerDecision(TriggerAction.Wait, "between ticks (" + last.Reason + ")", last.Slack, last.LeadMps, false, held);

            lastTickTime = now;
            ReturnPlanResult plan = input.Plan;
            if (!input.ReadOk || plan == null)
            {
                ResetHistory();
                return Wait("a read failed this tick: no decision", double.NaN, double.NaN);
            }
            if (plan.Status == PlanStatus.BadInput || plan.Status == PlanStatus.NotReady)
            {
                ResetHistory();
                return Wait("the plan could not be computed (" + (plan.Reason ?? plan.Status.ToString()) + "): no decision", double.NaN, double.NaN);
            }
            if (IsBad(input.SecondsSinceLiftoff) || IsBad(input.AltitudeM) || IsBad(input.DynamicPressureKpa))
            {
                ResetHistory();
                return Wait("time since liftoff, altitude or dynamic pressure is not a number: no decision", double.NaN, double.NaN);
            }

            // The gates that hold a cut back whatever the slack says.
            string gate = null;
            if (input.SecondsSinceLiftoff < p.MinCutSeconds)
                gate = string.Format(Inv, "{0:0} s after liftoff, not before {1:0} s", input.SecondsSinceLiftoff, p.MinCutSeconds);
            else if (input.AltitudeM < p.MinCutAltitudeM)
                gate = string.Format(Inv, "altitude {0:0} m, not below {1:0} m", input.AltitudeM, p.MinCutAltitudeM);
            bool highQ = input.DynamicPressureKpa > p.CutMaxQKpa;

            if (plan.IsGeometryLost)
            {
                prevSlack = double.NaN; smoothedRate = double.NaN; held = 0;
                if (!everRecoverable)
                    return Wait("not recoverable yet: " + (plan.Reason ?? plan.Status.ToString()), double.NaN, double.NaN);
                if (gate != null) return Wait("recoverability lost, but a cut is held back: " + gate, double.NaN, double.NaN);
                if (highQ)
                    return Die(TriggerAction.GiveUp, string.Format(Inv, "unrecoverable in atmosphere: the booster stopped being recoverable ({0}) while the dynamic pressure is {1:0.0} kPa, above {2:0.0} kPa",
                        plan.Reason ?? plan.Status.ToString(), input.DynamicPressureKpa, p.CutMaxQKpa), double.NaN, double.NaN, false);
                lostHeld++;
                if (lostHeld >= p.DebounceTicks)
                    return Die(TriggerAction.Cut, string.Format(Inv, "recoverability lost ({0}) for {1} ticks: cutting now, the closest left to the last moment it was recoverable",
                        plan.Reason ?? plan.Status.ToString(), lostHeld), double.NaN, double.NaN, true);
                return Wait(string.Format(Inv, "recoverability lost ({0}): confirming {1}/{2}", plan.Reason ?? plan.Status.ToString(), lostHeld, p.DebounceTicks),
                    double.NaN, double.NaN);
            }

            // Computed: the slack is a real number or the plan is bad.
            double slack = plan.SlackDv;
            if (IsBad(slack))
            {
                ResetHistory();
                return Wait("the slack is not a number: no decision", double.NaN, double.NaN);
            }
            lostHeld = 0;
            if (slack >= 0) everRecoverable = true;

            // The rate of the slack: given, or from the last two valid ticks, smoothed.
            double rate;
            if (!IsBad(input.SlackRateMpsPerS)) rate = input.SlackRateMpsPerS;
            else
            {
                if (!double.IsNaN(prevSlack) && now > prevTime)
                {
                    double slope = (slack - prevSlack) / (now - prevTime);
                    smoothedRate = double.IsNaN(smoothedRate) ? slope : smoothedRate + p.RateSmoothing * (slope - smoothedRate);
                }
                rate = smoothedRate;
            }
            prevSlack = slack;
            prevTime = now;
            double lead = IsBad(rate) ? 0 : Math.Min(p.MaxLeadMps, p.LeadSeconds * Math.Max(0, -rate));

            bool condition = input.AscentEnded || slack <= lead;
            if (!condition)
            {
                held = 0;
                return Wait(string.Format(Inv, "slack {0:0} m/s above the lead {1:0} m/s", slack, lead), slack, lead);
            }
            if (gate != null)
                return Wait(string.Format(Inv, "slack {0:0} m/s is at the lead {1:0} m/s, but a cut is held back: {2}", slack, lead, gate), slack, lead);
            if (highQ)
            {
                if (slack < 0)
                    return Die(TriggerAction.GiveUp, string.Format(Inv, "unrecoverable in atmosphere: slack {0:0} m/s while the dynamic pressure is {1:0.0} kPa, above {2:0.0} kPa",
                        slack, input.DynamicPressureKpa, p.CutMaxQKpa), slack, lead, false);
                return Wait(string.Format(Inv, "slack {0:0} m/s is at the lead {1:0} m/s, waiting for the dynamic pressure ({2:0.0} kPa) to fall under {3:0.0} kPa",
                    slack, lead, input.DynamicPressureKpa, p.CutMaxQKpa), slack, lead);
            }

            held++;
            bool alreadyPast = slack < -lead;
            if (input.AscentEnded && slack > lead)
            {
                if (held >= p.DebounceTicks)
                    return Die(TriggerAction.Cut, string.Format(Inv, "the ascent burn is over with {0:0} m/s to spare: separating before the next burn spends the booster's reserve", slack), slack, lead, false);
                return Wait(string.Format(Inv, "the ascent burn is over: confirming {0}/{1}", held, p.DebounceTicks), slack, lead);
            }
            if (alreadyPast || held >= p.DebounceTicks)
                return Die(TriggerAction.Cut, string.Format(Inv, "slack {0:0} m/s <= lead {1:0} m/s{2}", slack, lead,
                    alreadyPast ? " (already past it by more than the lead: no debounce)" : " for " + held + " ticks"), slack, lead, slack < 0);
            return Wait(string.Format(Inv, "slack {0:0} m/s <= lead {1:0} m/s: confirming {2}/{3}", slack, lead, held, p.DebounceTicks), slack, lead);
        }

        void ResetHistory()
        {
            held = 0; lostHeld = 0; prevSlack = double.NaN; smoothedRate = double.NaN; prevTime = double.NaN;
        }

        TriggerDecision Wait(string reason, double slack, double lead)
        {
            last = new TriggerDecision(TriggerAction.Wait, reason, slack, lead, false, held);
            return last;
        }

        TriggerDecision Die(TriggerAction action, string reason, double slack, double lead, bool late)
        {
            dead = true;
            last = new TriggerDecision(action, reason, slack, lead, late, held);
            return last;
        }

        static bool IsBad(double v) => double.IsNaN(v) || double.IsInfinity(v);
    }
}
