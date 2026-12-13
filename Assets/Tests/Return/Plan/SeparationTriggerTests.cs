using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.1: the decision to cut the booster and separate: the lead, the debounce, the gates, the one shot, the lost geometry, bad reads.
public class SeparationTriggerTests
{
    static ReturnPlanResult Plan(double slack) =>
        new ReturnPlanResult { Status = PlanStatus.Computed, SlackDv = slack, NeededDv = 1000, AvailableDv = 1000 + slack };

    static ReturnPlanResult Lost(PlanStatus status = PlanStatus.NoImpact) =>
        new ReturnPlanResult { Status = status, Reason = "lost: " + status };

    // Drives a trigger with a clock that advances by `dt` per call, in the middle of a good ascent unless told otherwise.
    class Run
    {
        public readonly SeparationTrigger Trigger;
        public double Time = 100, Dt = 0.25;
        public double SinceLiftoff = 60, Altitude = 20000, Q = 3;
        public bool ReadOk = true, AscentEnded;

        public Run(SeparationTriggerParams p = null) { Trigger = new SeparationTrigger(p); }

        public TriggerDecision Tick(ReturnPlanResult plan, double rate = double.NaN)
        {
            Time += Dt;
            SinceLiftoff += Dt;
            return Trigger.Update(new TriggerInput
            {
                TimeS = Time, ReadOk = ReadOk, Plan = plan, SecondsSinceLiftoff = SinceLiftoff, AltitudeM = Altitude,
                DynamicPressureKpa = Q, SlackRateMpsPerS = rate, AscentEnded = AscentEnded,
            });
        }
    }

    // A high thrust-to-weight rocket reaches the target apoapsis long before the margin runs out (seen in game, 2026-12-13).
    [Test]
    public void WhenTheAscentBurnIsOver_ItCutsAfterTheDebounce_WithPlentyOfSlack()
    {
        var run = new Run();
        run.AscentEnded = true;
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(744)).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(744)).Action);
        var d = run.Tick(Plan(744));
        Assert.AreEqual(TriggerAction.Cut, d.Action, d.Reason);
        Assert.IsFalse(d.Late);
        StringAssert.Contains("the ascent burn is over", d.Reason);
    }

    [Test]
    public void WhenTheAscentBurnIsOver_TheGatesStillHold()
    {
        var run = new Run { Altitude = 500 };
        run.AscentEnded = true;
        for (int i = 0; i < 10; i++) Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(744)).Action);
        run.Altitude = 20000;
        run.Q = 20;
        for (int i = 0; i < 10; i++) Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(744)).Action);
        run.Q = 3;
        TriggerDecision d = default;
        for (int i = 0; i < 4 && d.Action != TriggerAction.Cut; i++) d = run.Tick(Plan(744));
        Assert.AreEqual(TriggerAction.Cut, d.Action, d.Reason);
    }

    [Test]
    public void ASlackWellAboveTheLead_WaitsForever()
    {
        var run = new Run();
        for (int i = 0; i < 40; i++)
        {
            var d = run.Tick(Plan(900), -10);
            Assert.AreEqual(TriggerAction.Wait, d.Action);
            Assert.AreEqual(900.0, d.Slack, 0);
            Assert.AreEqual(30.0, d.LeadMps, 1e-9, "3 s at 10 m/s per s");
        }
        Assert.IsFalse(run.Trigger.IsDead);
        Assert.IsTrue(run.Trigger.EverRecoverable);
    }

    [Test]
    public void TheCutWaitsForTheLead_NotForZero()
    {
        // Slack 25 with the margin falling 10 m/s per second: three seconds from zero. The lead is 30, so it cuts there.
        var run = new Run();
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(25), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(24), -10).Action);
        var cut = run.Tick(Plan(23), -10);
        Assert.AreEqual(TriggerAction.Cut, cut.Action);
        Assert.IsTrue(cut.IsCut);
        Assert.IsFalse(cut.Late, "still above 0: not late");
        Assert.AreEqual(3, cut.HeldTicks);
        Assert.AreEqual(23.0, cut.Slack, 0);
        StringAssert.Contains("<= lead", cut.Reason);
    }

    [Test]
    public void ASlackThatCrossesTheLead_ButLeavesItAgain_ResetsTheDebounce()
    {
        var run = new Run();
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(25), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(25), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(80), -10).Action, "above the lead again");
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(25), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(25), -10).Action);
        Assert.AreEqual(TriggerAction.Cut, run.Tick(Plan(25), -10).Action, "three fresh ticks");
    }

    [Test]
    public void ASlackAlreadyPastTheLeadByMoreThanIt_CutsAtOnce_AndIsLate()
    {
        var run = new Run();
        var cut = run.Tick(Plan(-50), -10);   // lead 30: -50 < -30
        Assert.AreEqual(TriggerAction.Cut, cut.Action);
        Assert.IsTrue(cut.Late, "below 0: a late best effort");
        StringAssert.Contains("no debounce", cut.Reason);
    }

    [Test]
    public void WithoutAKnownRate_TheLeadIsZero_AndANegativeSlackCutsAtOnce()
    {
        var run = new Run();
        var first = run.Tick(Plan(40));      // no rate yet
        Assert.AreEqual(TriggerAction.Wait, first.Action);
        Assert.AreEqual(0.0, first.LeadMps, 0);

        var fresh = new Run();
        var cut = fresh.Tick(Plan(-1));      // first tick, no slope: lead 0, so already past it
        Assert.AreEqual(TriggerAction.Cut, cut.Action);
        Assert.IsTrue(cut.Late);
    }

    [Test]
    public void TheEstimatedRate_GivesALeadFromTheSecondTick_SoASuddenDropIsDebounced()
    {
        var run = new Run();
        run.Tick(Plan(40));
        var d = run.Tick(Plan(-1));          // slope -164 m/s per s: the lead is the cap, 400
        Assert.AreEqual(400.0, d.LeadMps, 0);
        Assert.AreEqual(TriggerAction.Wait, d.Action, "-1 is not below minus the lead: the debounce applies");
    }

    [Test]
    public void ARisingSlack_HasNoLead()
    {
        var run = new Run();
        var d = run.Tick(Plan(100), +50);
        Assert.AreEqual(0.0, d.LeadMps, 0);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
    }

    [Test]
    public void TheLeadIsCapped_SoANoisyRateCannotCutFarTooEarly()
    {
        var run = new Run();
        var d = run.Tick(Plan(1000), -5000);
        Assert.AreEqual(400.0, d.LeadMps, 0);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
    }

    [Test]
    public void TheRate_CanBeEstimatedFromTheTicks()
    {
        var run = new Run { Dt = 1.0 };
        var d = run.Tick(Plan(400));
        Assert.AreEqual(0.0, d.LeadMps, 0, "one tick: no slope yet");
        d = run.Tick(Plan(340));
        Assert.AreEqual(180.0, d.LeadMps, 1e-9, "-60 m/s per s over 3 s");
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        TriggerDecision cut = default(TriggerDecision);
        double slack = 340;
        for (int i = 0; i < 12 && !run.Trigger.IsDead; i++)
        {
            slack -= 60;
            cut = run.Tick(Plan(slack));
        }
        Assert.AreEqual(TriggerAction.Cut, cut.Action);
        Assert.Greater(cut.Slack, 0, "it cut with the lead, before the slack reached 0");
        Assert.Greater(cut.LeadMps, 100);
        Assert.IsFalse(cut.Late);
    }

    [Test]
    public void ARateGivenByTheCaller_WinsOverTheEstimate()
    {
        var run = new Run { Dt = 1.0 };
        run.Tick(Plan(400));
        var d = run.Tick(Plan(340), -10);
        Assert.AreEqual(30.0, d.LeadMps, 1e-9);
    }

    [Test]
    public void NoCut_InTheFirstSeconds_BelowTheAltitude_OrInHighQ_WhateverTheSlack()
    {
        var early = new Run { SinceLiftoff = 5 };
        var d = early.Tick(Plan(20), -10);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        StringAssert.Contains("after liftoff", d.Reason);

        var low = new Run { Altitude = 400 };
        d = low.Tick(Plan(20), -10);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        StringAssert.Contains("altitude", d.Reason);

        var highQ = new Run { Q = 15 };
        d = highQ.Tick(Plan(20), -10);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        StringAssert.Contains("dynamic pressure", d.Reason);
        for (int i = 0; i < 10; i++) Assert.AreEqual(TriggerAction.Wait, highQ.Tick(Plan(20), -10).Action);
        Assert.IsFalse(highQ.Trigger.IsDead);
    }

    [Test]
    public void TheGatesAreInclusiveAtTheirLimits()
    {
        var p = new SeparationTriggerParams();
        var atLimit = new Run { SinceLiftoff = p.MinCutSeconds - 0.25, Altitude = p.MinCutAltitudeM, Q = p.CutMaxQKpa };
        // since liftoff reaches exactly 20 s on the first tick; altitude 1000 m; q exactly 8 kPa: none of them holds a cut back.
        atLimit.Tick(Plan(10), -10); atLimit.Tick(Plan(10), -10);
        Assert.AreEqual(TriggerAction.Cut, atLimit.Tick(Plan(10), -10).Action);
    }

    [Test]
    public void ACutHeldByAGate_StartsItsDebounceOnlyWhenTheGateLifts()
    {
        var run = new Run { Q = 15 };
        for (int i = 0; i < 5; i++) Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        run.Q = 3;
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        Assert.AreEqual(TriggerAction.Cut, run.Tick(Plan(20), -10).Action);
    }

    [Test]
    public void ANegativeSlackInHighQ_GivesUp_Once()
    {
        var run = new Run { Q = 15 };
        var d = run.Tick(Plan(-100), -10);
        Assert.AreEqual(TriggerAction.GiveUp, d.Action);
        StringAssert.Contains("unrecoverable in atmosphere", d.Reason);
        Assert.IsTrue(run.Trigger.IsDead);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(-100), -10).Action);
    }

    [Test]
    public void TheTriggerIsOneShot_AfterACut()
    {
        var run = new Run();
        run.Tick(Plan(-50), -10);
        Assert.IsTrue(run.Trigger.IsDead);
        var again = run.Tick(Plan(-50), -10);
        Assert.AreEqual(TriggerAction.Wait, again.Action);
        StringAssert.Contains("one shot", again.Reason);
        for (int i = 0; i < 20; i++) Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(-500), -10).Action);
    }

    [Test]
    public void AFailedRead_GivesNoDecision_AndResetsTheDebounce()
    {
        var run = new Run();
        run.Tick(Plan(20), -10);
        run.Tick(Plan(20), -10);
        run.ReadOk = false;
        var d = run.Tick(Plan(20), -10);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        StringAssert.Contains("read failed", d.Reason);
        run.ReadOk = true;
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        Assert.AreEqual(TriggerAction.Cut, run.Tick(Plan(20), -10).Action, "three ticks since the read came back");
    }

    [Test]
    public void ANullPlan_ABadPlan_OrANotReadyPlan_GiveNoDecision()
    {
        var run = new Run();
        Assert.AreEqual(TriggerAction.Wait, run.Tick(null).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(new ReturnPlanResult()).Action, "default status is BadInput");
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Lost(PlanStatus.NotReady)).Action);
        Assert.IsFalse(run.Trigger.IsDead);
        Assert.IsFalse(run.Trigger.EverRecoverable);
    }

    [Test]
    public void NaNOrInfiniteNumbers_GiveNoDecision()
    {
        var run = new Run();
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(double.NaN), -10).Action, "NaN slack");
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(double.NegativeInfinity), -10).Action, "infinite slack");
        run.SinceLiftoff = double.NaN;
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(-50), -10).Action);
        run.SinceLiftoff = 60; run.Altitude = double.NaN;
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(-50), -10).Action);
        run.Altitude = 20000; run.Q = double.PositiveInfinity;
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(-50), -10).Action);
        run.Q = 3;
        Assert.IsFalse(run.Trigger.IsDead);
        // A rate that is NaN is "unknown", not a failure; infinite is ignored in the same way.
        Assert.AreEqual(0.0, run.Tick(Plan(100), double.NaN).LeadMps, 0);
        Assert.AreEqual(0.0, run.Tick(Plan(100), double.PositiveInfinity).LeadMps, 0);
    }

    [Test]
    public void TicksCloserThanTheMinimum_DoNotCountAsTicks()
    {
        var run = new Run { Dt = 0.05 };
        for (int i = 0; i < 12; i++)
        {
            var d = run.Tick(Plan(20), -10);
            Assert.AreEqual(TriggerAction.Wait, d.Action, "twelve calls in 0.6 s are at most three ticks");
            if (i >= 4) break;
        }
        // Three real ticks, 0.25 s apart, do cut.
        var slow = new Run { Dt = 0.25 };
        slow.Tick(Plan(20), -10); slow.Tick(Plan(20), -10);
        Assert.AreEqual(TriggerAction.Cut, slow.Tick(Plan(20), -10).Action);
    }

    [Test]
    public void ACallBetweenTicks_RepeatsTheLastReason_AndNeverCuts()
    {
        var run = new Run { Dt = 0.25 };
        run.Tick(Plan(20), -10); run.Tick(Plan(20), -10);
        run.Dt = 0.01;
        var d = run.Tick(Plan(-500), -10);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        StringAssert.Contains("between ticks", d.Reason);
    }

    [Test]
    public void AClockThatGoesBackOrIsNotANumber_ResetsAndDecidesNothing()
    {
        var run = new Run();
        run.Tick(Plan(20), -10); run.Tick(Plan(20), -10);
        run.Time -= 50;
        var d = run.Tick(Plan(20), -10);
        Assert.AreEqual(TriggerAction.Wait, d.Action);
        StringAssert.Contains("clock", d.Reason);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(20), -10).Action);
        Assert.AreEqual(TriggerAction.Cut, run.Tick(Plan(20), -10).Action);

        var nan = new Run();
        nan.Time = double.NaN;
        Assert.AreEqual(TriggerAction.Wait, nan.Tick(Plan(-50), -10).Action);
        Assert.IsFalse(nan.Trigger.IsDead);
    }

    [Test]
    public void InvalidSettings_DecideNothing_NotEvenWithAnObviousCut()
    {
        var run = new Run(new SeparationTriggerParams { DebounceTicks = 0 });
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(-500), -10).Action);
        var nan = new Run(new SeparationTriggerParams { LeadSeconds = double.NaN });
        Assert.AreEqual(TriggerAction.Wait, nan.Tick(Plan(-500), -10).Action);
        Assert.IsFalse(new SeparationTriggerParams { RateSmoothing = 0 }.IsValid);
        Assert.IsFalse(new SeparationTriggerParams { RateSmoothing = 1.5 }.IsValid);
        Assert.IsTrue(new SeparationTriggerParams().IsValid);
    }

    [Test]
    public void TheDefaultSettings_AreTheSpecsPlaceholders()
    {
        var p = new SeparationTriggerParams();
        Assert.AreEqual(3.0, p.LeadSeconds, 0);
        Assert.AreEqual(3, p.DebounceTicks);
        Assert.AreEqual(20.0, p.MinCutSeconds, 0);
        Assert.AreEqual(8.0, p.CutMaxQKpa, 0);
    }

    [Test]
    public void ADebounceOfOne_CutsOnTheFirstTick()
    {
        var run = new Run(new SeparationTriggerParams { DebounceTicks = 1 });
        Assert.AreEqual(TriggerAction.Cut, run.Tick(Plan(10), -10).Action);
    }

    // ---- the booster stops being recoverable ----

    [Test]
    public void NeverRecoverable_IsNotACutReason_JustAWait()
    {
        var run = new Run();
        for (int i = 0; i < 10; i++)
        {
            var d = run.Tick(Lost(), -10);
            Assert.AreEqual(TriggerAction.Wait, d.Action);
            StringAssert.Contains("not recoverable yet", d.Reason);
        }
        Assert.IsFalse(run.Trigger.IsDead);
    }

    [Test]
    public void RecoverabilityLostAfterBeingRecoverable_CutsAfterTheDebounce_AsALateCut()
    {
        var run = new Run();
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Plan(500), -10).Action);
        Assert.IsTrue(run.Trigger.EverRecoverable);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Lost(PlanStatus.NoSolution)).Action);
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Lost(PlanStatus.NoSolution)).Action);
        var cut = run.Tick(Lost(PlanStatus.NoSolution));
        Assert.AreEqual(TriggerAction.Cut, cut.Action);
        Assert.IsTrue(cut.Late);
        StringAssert.Contains("recoverability lost", cut.Reason);
    }

    [Test]
    public void ALostGeometryThatComesBack_ResetsTheLostCount()
    {
        var run = new Run();
        run.Tick(Plan(500), -10);
        run.Tick(Lost()); run.Tick(Lost());
        run.Tick(Plan(500), -10);
        run.Tick(Lost());
        Assert.AreEqual(TriggerAction.Wait, run.Tick(Lost()).Action);
        Assert.AreEqual(TriggerAction.Cut, run.Tick(Lost()).Action);
    }

    [Test]
    public void RecoverabilityLostInHighQ_GivesUp_AndBelowTheAltitude_Waits()
    {
        var run = new Run();
        run.Tick(Plan(500), -10);
        run.Q = 20;
        var d = run.Tick(Lost());
        Assert.AreEqual(TriggerAction.GiveUp, d.Action);
        StringAssert.Contains("unrecoverable in atmosphere", d.Reason);

        var low = new Run();
        low.Tick(Plan(500), -10);
        low.Altitude = 500;
        for (int i = 0; i < 6; i++) Assert.AreEqual(TriggerAction.Wait, low.Tick(Lost()).Action);
        Assert.IsFalse(low.Trigger.IsDead);
        low.Altitude = 20000;
        low.Tick(Lost()); low.Tick(Lost());
        Assert.AreEqual(TriggerAction.Cut, low.Tick(Lost()).Action);
    }

    [Test]
    public void ASlackThatIsNegativeFromTheStart_IsACutNow_NotAWait()
    {
        // Documented behaviour: the verdict (R3.1 ReturnPlanVerdict) keeps the player from getting here; if they do, the trigger cuts.
        var run = new Run();
        var d = run.Tick(Plan(-300), -10);
        Assert.AreEqual(TriggerAction.Cut, d.Action);
        Assert.IsTrue(d.Late);
        Assert.IsFalse(run.Trigger.EverRecoverable);
    }

    [Test]
    public void LastIsTheLastDecision()
    {
        var run = new Run();
        Assert.AreEqual(TriggerAction.Wait, run.Trigger.Last.Action);
        StringAssert.Contains("no tick", run.Trigger.Last.Reason);
        var d = run.Tick(Plan(900), -10);
        Assert.AreEqual(d.Reason, run.Trigger.Last.Reason);
    }
}
