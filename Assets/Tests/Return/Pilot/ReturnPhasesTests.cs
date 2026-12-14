using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SkySpaceAgency.Return.Pilot;

// R2.1 slice 4: the state machine of the Return pilot. Pure, no game.
public class ReturnPhasesTests
{
    // A nominal in-flight input: everything calm, nothing triggering.
    static ReturnInput Nominal(double t, ReturnCaseKind kind = ReturnCaseKind.Boostback) => new ReturnInput
    {
        Time = t,
        Case = kind,
        ClearancePassed = true,
        AttitudeErrorDeg = 0,
        BoostbackMiss = 100,
        BoostbackDone = false,
        Altitude = 90000,
        Speed = 800,
        VerticalSpeed = 100,
        HeatRatio = 0.1,
        HeatLimit = 0.7,
        EntryBurnWanted = false,
        EntryBurnAltitude = 45000,
        EntryBurnDone = false,
        InterfaceAltitude = 70000,
        LandingBurnAltitude = 2500,
        EngineLightPossible = true,
        Landed = false,
        AbortRequested = false,
        MarginExhausted = false,
        DivertPossible = false,
    };

    // Steps once and returns the new state; collects events.
    static ReturnState Do(ReturnState s, ReturnInput i, List<ReturnEvent> log = null, ReturnPhaseParams p = null)
    {
        ReturnStepResult r = ReturnPhases.Step(s, i, p);
        if (log != null) log.AddRange(r.Events);
        return r.State;
    }

    static ReturnState InPhase(ReturnPhase target, double t0 = 100)
    {
        // Walks the nominal happy path (case Boostback, entry burn wanted) up to the wanted phase, 10 s apart.
        ReturnState s = ReturnPhases.Begin(t0);
        double t = t0;
        if (target == ReturnPhase.Separation) return s;
        t += 1; s = Do(s, Nominal(t));                       // -> Clearance
        if (target == ReturnPhase.Clearance) return s;
        t += 1; s = Do(s, Nominal(t));                       // -> Flip
        if (target == ReturnPhase.Flip) return s;
        t += 1; s = Do(s, Nominal(t));                       // settle starts
        t += 2; s = Do(s, Nominal(t));                       // -> Boostback
        if (target == ReturnPhase.Boostback) return s;
        t += 1; var done = Nominal(t); done.BoostbackDone = true; s = Do(s, done); // -> Coast
        if (target == ReturnPhase.Coast) return s;
        t += 1; var e = Nominal(t); e.EntryBurnWanted = true; e.Altitude = 40000; e.VerticalSpeed = -300; s = Do(s, e); // -> EntryBurn
        if (target == ReturnPhase.EntryBurn) return s;
        t += 1; var ed = Nominal(t); ed.EntryBurnDone = true; ed.Altitude = 30000; ed.VerticalSpeed = -300; s = Do(s, ed); // -> Descent
        if (target == ReturnPhase.Descent) return s;
        t += 1; var l = Nominal(t); l.Altitude = 2000; l.VerticalSpeed = -100; s = Do(s, l); // -> LandingBurn
        if (target == ReturnPhase.LandingBurn) return s;
        t += 1; var ld = Nominal(t); ld.Altitude = 0; ld.Landed = true; s = Do(s, ld); // -> Landed
        return s;
    }

    // ---- happy paths ------------------------------------------------------------------------------------------------

    [Test]
    public void BeginStartsInSeparation_BadTimeStaysIdle()
    {
        Assert.AreEqual(ReturnPhase.Separation, ReturnPhases.Begin(5).Phase);
        Assert.AreEqual(ReturnPhase.Idle, ReturnPhases.Begin(double.NaN).Phase);
        Assert.AreEqual(ReturnPhase.Idle, new ReturnState().Phase);
    }

    [Test]
    public void IdleDoesNotMove()
    {
        var r = ReturnPhases.Step(new ReturnState(), Nominal(5));
        Assert.AreEqual(ReturnPhase.Idle, r.State.Phase);
        Assert.AreEqual(0, r.Events.Count);
    }

    [Test]
    public void HappyPath_Boostback_WithEntryBurn()
    {
        var log = new List<ReturnEvent>();
        ReturnState s = ReturnPhases.Begin(100);
        var phases = new List<ReturnPhase> { s.Phase };
        void Rec() { if (phases[phases.Count - 1] != s.Phase) phases.Add(s.Phase); }

        s = Do(s, Nominal(101), log); Rec();
        s = Do(s, Nominal(102), log); Rec();
        s = Do(s, Nominal(103), log); Rec();                       // settle starts
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
        s = Do(s, Nominal(104), log); Rec();
        var done = Nominal(120); done.BoostbackDone = true;
        s = Do(s, done, log); Rec();
        var e = Nominal(200); e.EntryBurnWanted = true; e.Altitude = 44000; e.VerticalSpeed = -250;
        s = Do(s, e, log); Rec();
        var ed = Nominal(230); ed.EntryBurnDone = true; ed.Altitude = 30000; ed.VerticalSpeed = -200;
        s = Do(s, ed, log); Rec();
        var lb = Nominal(260); lb.Altitude = 2400; lb.VerticalSpeed = -150;
        s = Do(s, lb, log); Rec();
        var td = Nominal(275); td.Altitude = 0; td.Landed = true;
        s = Do(s, td, log); Rec();

        CollectionAssert.AreEqual(new[]
        {
            ReturnPhase.Separation, ReturnPhase.Clearance, ReturnPhase.Flip, ReturnPhase.Boostback, ReturnPhase.Coast,
            ReturnPhase.EntryBurn, ReturnPhase.Descent, ReturnPhase.LandingBurn, ReturnPhase.Landed,
        }, phases);
        Assert.AreEqual(ReturnCaseKind.Boostback, s.Case);
        Assert.IsTrue(s.IsTerminal);
        Assert.AreEqual(8, log.Count(x => x.Kind == ReturnEventKind.PhaseChanged));
        StringAssert.Contains("phase Flip -> Boostback", log.First(x => x.To == ReturnPhase.Boostback).Text);
        StringAssert.StartsWith("[Return] ", log[0].ToLogLine());
    }

    [Test]
    public void HappyPath_None_SkipsBoostbackAndEntryBurn()
    {
        ReturnState s = ReturnPhases.Begin(0);
        s = Do(s, Nominal(1, ReturnCaseKind.None));
        s = Do(s, Nominal(2, ReturnCaseKind.None));
        s = Do(s, Nominal(3, ReturnCaseKind.None));
        s = Do(s, Nominal(4.5, ReturnCaseKind.None));
        Assert.AreEqual(ReturnPhase.Coast, s.Phase);
        Assert.AreEqual(ReturnCaseKind.None, s.Case);

        // No entry burn wanted: straight to Descent at the interface.
        var i = Nominal(100, ReturnCaseKind.None); i.Altitude = 69000; i.VerticalSpeed = -300;
        s = Do(s, i);
        Assert.AreEqual(ReturnPhase.Descent, s.Phase);
        var l = Nominal(150, ReturnCaseKind.None); l.Altitude = 2500; l.VerticalSpeed = -80;
        s = Do(s, l);
        Assert.AreEqual(ReturnPhase.LandingBurn, s.Phase);
        var td = Nominal(160, ReturnCaseKind.None); td.Landed = true;
        s = Do(s, td);
        Assert.AreEqual(ReturnPhase.Landed, s.Phase);
    }

    [Test]
    public void HappyPath_Forward_FliesTheBurnPhase()
    {
        ReturnState s = ReturnPhases.Begin(0);
        for (int t = 1; t <= 4; t++) s = Do(s, Nominal(t, ReturnCaseKind.Forward));
        Assert.AreEqual(ReturnPhase.Boostback, s.Phase);
        Assert.AreEqual(ReturnCaseKind.Forward, s.Case);
        StringAssert.Contains("Forward burn", ReturnPhases.StatusLine(s));
        var done = Nominal(30, ReturnCaseKind.Forward); done.BoostbackDone = true;
        Assert.AreEqual(ReturnPhase.Coast, Do(s, done).Phase);
    }

    // ---- clearance --------------------------------------------------------------------------------------------------

    [Test]
    public void SeparationWaitsInClearance_NeverMovesOnWithoutPassing()
    {
        ReturnState s = ReturnPhases.Begin(0);
        var bad = Nominal(1); bad.ClearancePassed = false;
        s = Do(s, bad);
        Assert.AreEqual(ReturnPhase.Clearance, s.Phase);
        for (int t = 2; t <= 59; t++) { bad.Time = t; s = Do(s, bad); }
        Assert.AreEqual(ReturnPhase.Clearance, s.Phase);
        bad.Time = 60; s = Do(s, bad);                 // 60 is not longer than 60
        Assert.AreEqual(ReturnPhase.Clearance, s.Phase);
    }

    [Test]
    public void ClearanceNeverPassing_FailsWithReason()
    {
        ReturnState s = ReturnPhases.Begin(0);
        var bad = Nominal(1); bad.ClearancePassed = false;
        s = Do(s, bad);
        bad.Time = 61;
        var log = new List<ReturnEvent>();
        s = Do(s, bad, log);
        Assert.AreEqual(ReturnPhase.Failed, s.Phase);
        Assert.AreEqual("no clearance", s.FailReason);
        Assert.AreEqual(ReturnPhase.Clearance, s.LastActivePhase);
        Assert.AreEqual(ReturnEventKind.Failed, log.Single().Kind);
        StringAssert.Contains("no clearance", log.Single().Text);
        StringAssert.Contains("no engine lit", log.Single().Text);
    }

    [Test]
    public void ClearanceTimeout_IsAParameter()
    {
        var p = new ReturnPhaseParams { ClearanceTimeout = 10 };
        ReturnState s = ReturnPhases.Begin(0);
        var bad = Nominal(1); bad.ClearancePassed = false;
        s = Do(s, bad, null, p);
        bad.Time = 11.5; s = Do(s, bad, null, p);
        Assert.AreEqual(ReturnPhase.Failed, s.Phase);
    }

    [Test]
    public void ClearancePassingLate_StillWins()
    {
        ReturnState s = ReturnPhases.Begin(0);
        var bad = Nominal(1); bad.ClearancePassed = false;
        s = Do(s, bad);
        var ok = Nominal(50);
        s = Do(s, ok);
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
    }

    // ---- flip -------------------------------------------------------------------------------------------------------

    [Test]
    public void Flip_NeedsTheSettleTime()
    {
        ReturnState s = InPhase(ReturnPhase.Flip, 0);
        var i = Nominal(10);
        s = Do(s, i);                                      // inside tolerance, starts settling
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
        i.Time = 10.5; s = Do(s, i);
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
        i.Time = 11; s = Do(s, i);                         // 1 s settled
        Assert.AreEqual(ReturnPhase.Boostback, s.Phase);
    }

    [Test]
    public void Flip_LeavingTheToleranceRestartsTheSettle()
    {
        ReturnState s = InPhase(ReturnPhase.Flip, 0);
        var i = Nominal(10);
        s = Do(s, i);
        i.Time = 10.8; i.AttitudeErrorDeg = 12; s = Do(s, i);   // out: restart
        i.Time = 11.2; i.AttitudeErrorDeg = 1; s = Do(s, i);    // back in, settle starts now
        i.Time = 11.9; s = Do(s, i);
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
        i.Time = 12.2; s = Do(s, i);
        Assert.AreEqual(ReturnPhase.Boostback, s.Phase);
    }

    [Test]
    public void Flip_ToleranceIsInclusiveAndAParameter()
    {
        var p = new ReturnPhaseParams { AttitudeToleranceDeg = 2, SettleTime = 0 };
        ReturnState s = InPhase(ReturnPhase.Flip, 0);
        var i = Nominal(10); i.AttitudeErrorDeg = 3;
        s = Do(s, i, null, p);
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
        i.Time = 11; i.AttitudeErrorDeg = 2; s = Do(s, i, null, p);
        Assert.AreEqual(ReturnPhase.Boostback, s.Phase);
    }

    [Test]
    public void Flip_NegativeErrorCountsByMagnitude()
    {
        ReturnState s = InPhase(ReturnPhase.Flip, 0);
        var i = Nominal(10); i.AttitudeErrorDeg = -30;
        s = Do(s, i);
        i.Time = 20; s = Do(s, i);
        Assert.AreEqual(ReturnPhase.Flip, s.Phase);
    }

    // ---- timeouts ---------------------------------------------------------------------------------------------------

    static void ExpectTimeout(ReturnPhase phase, double after, string reason, ReturnInput stuck)
    {
        ReturnState s = InPhase(phase, 0);
        double t0 = s.PhaseStartTime;
        stuck.Time = t0 + after - 0.5;
        s = Do(s, stuck);
        Assert.AreEqual(phase, s.Phase, "still inside the timeout");
        stuck.Time = t0 + after + 0.5;
        var log = new List<ReturnEvent>();
        s = Do(s, stuck, log);
        Assert.AreEqual(ReturnPhase.Failed, s.Phase, phase.ToString());
        Assert.AreEqual(reason, s.FailReason);
        Assert.AreEqual(phase, s.LastActivePhase);
        Assert.IsTrue(log.Any(x => x.Kind == ReturnEventKind.Failed));
    }

    [Test]
    public void Timeout_Flip()
    {
        var i = Nominal(0); i.AttitudeErrorDeg = 40;
        ExpectTimeout(ReturnPhase.Flip, 120, "flip timeout", i);
    }

    [Test]
    public void Timeout_Boostback()
    {
        ExpectTimeout(ReturnPhase.Boostback, 300, "boostback timeout", Nominal(0));
    }

    [Test]
    public void Timeout_Coast()
    {
        ExpectTimeout(ReturnPhase.Coast, 7200, "coast timeout", Nominal(0));
    }

    [Test]
    public void Timeout_EntryBurn()
    {
        ExpectTimeout(ReturnPhase.EntryBurn, 120, "entry burn timeout", Nominal(0));
    }

    [Test]
    public void Timeout_Descent()
    {
        var i = Nominal(0); i.Altitude = 20000; i.VerticalSpeed = -200;
        ExpectTimeout(ReturnPhase.Descent, 900, "descent timeout", i);
    }

    [Test]
    public void Timeout_LandingBurn()
    {
        var i = Nominal(0); i.Altitude = 500;
        ExpectTimeout(ReturnPhase.LandingBurn, 180, "landing burn timeout", i);
    }

    [Test]
    public void Timeout_ParametersAreRead_BadOnesFallBack()
    {
        var p = new ReturnPhaseParams { BoostbackTimeout = 20, FlipTimeout = double.NaN, CoastTimeout = -5 };
        Assert.AreEqual(20, p.TimeoutOf(ReturnPhase.Boostback));
        Assert.AreEqual(120, p.TimeoutOf(ReturnPhase.Flip));
        Assert.AreEqual(7200, p.TimeoutOf(ReturnPhase.Coast));
        Assert.IsTrue(double.IsPositiveInfinity(p.TimeoutOf(ReturnPhase.Landed)));
        ReturnState s = InPhase(ReturnPhase.Boostback, 0);
        var i = Nominal(s.PhaseStartTime + 21);
        s = Do(s, i, null, p);
        Assert.AreEqual(ReturnPhase.Failed, s.Phase);
    }

    // ---- abort ------------------------------------------------------------------------------------------------------

    [TestCase(ReturnPhase.Separation)]
    [TestCase(ReturnPhase.Clearance)]
    [TestCase(ReturnPhase.Flip)]
    [TestCase(ReturnPhase.Boostback)]
    [TestCase(ReturnPhase.Coast)]
    [TestCase(ReturnPhase.EntryBurn)]
    [TestCase(ReturnPhase.Descent)]
    [TestCase(ReturnPhase.LandingBurn)]
    public void Abort_FromEveryRunningPhase(ReturnPhase phase)
    {
        ReturnState s = InPhase(phase, 0);
        Assert.AreEqual(phase, s.Phase);
        var i = Nominal(s.PhaseStartTime + 1); i.AbortRequested = true;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.Aborted, s.Phase);
        Assert.AreEqual(phase, s.LastActivePhase);
        Assert.AreEqual(ReturnEventKind.Aborted, log.Single().Kind);
        Assert.IsTrue(s.IsTerminal);
        StringAssert.Contains("Aborted during " + phase, ReturnPhases.StatusLine(s));
    }

    [Test]
    public void Abort_WinsEvenWithBadNumbers()
    {
        ReturnState s = InPhase(ReturnPhase.Descent, 0);
        var i = Nominal(double.NaN); i.Altitude = double.NaN; i.AbortRequested = true;
        s = Do(s, i);
        Assert.AreEqual(ReturnPhase.Aborted, s.Phase);
    }

    [Test]
    public void Abort_AfterTheEnd_ChangesNothing()
    {
        ReturnState s = InPhase(ReturnPhase.Landed, 0);
        var i = Nominal(500); i.AbortRequested = true;
        var r = ReturnPhases.Step(s, i);
        Assert.AreEqual(ReturnPhase.Landed, r.State.Phase);
        Assert.AreEqual(0, r.Events.Count);
        Assert.AreEqual(ReturnPhase.Idle, ReturnPhases.Step(new ReturnState(), i).State.Phase);
    }

    [Test]
    public void TerminalStatesStayPut()
    {
        ReturnState s = InPhase(ReturnPhase.Boostback, 0);
        var ab = Nominal(200); ab.AbortRequested = true;
        s = Do(s, ab);
        for (int t = 201; t < 205; t++) s = Do(s, Nominal(t));
        Assert.AreEqual(ReturnPhase.Aborted, s.Phase);
    }

    // ---- divert -----------------------------------------------------------------------------------------------------

    [TestCase(ReturnPhase.Descent)]
    [TestCase(ReturnPhase.LandingBurn)]
    public void Divert_WhenPossible_EmitsOnceAndKeepsFlying(ReturnPhase phase)
    {
        ReturnState s = InPhase(phase, 0);
        var i = Nominal(s.PhaseStartTime + 1); i.Altitude = 3000; i.MarginExhausted = true; i.DivertPossible = true;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        Assert.IsTrue(s.Diverting);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Divert));
        i.Time += 1; s = Do(s, i, log);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Divert), "only once");
        Assert.IsTrue(s.IsRunning);
        StringAssert.Contains("diverting", ReturnPhases.StatusLine(s));
    }

    [TestCase(ReturnPhase.Descent)]
    [TestCase(ReturnPhase.LandingBurn)]
    public void Divert_WhenImpossible_WarnsOnceAndKeepsThePhase(ReturnPhase phase)
    {
        ReturnState s = InPhase(phase, 0);
        var i = Nominal(s.PhaseStartTime + 1); i.Altitude = 20000; i.MarginExhausted = true; i.DivertPossible = false;
        if (phase == ReturnPhase.LandingBurn) i.Altitude = 800;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        i.Time += 1; s = Do(s, i, log);
        Assert.AreEqual(phase, s.Phase);
        Assert.IsFalse(s.Diverting);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Warning));
        StringAssert.Contains("no divert", log.Single(x => x.Kind == ReturnEventKind.Warning).Text);
        Assert.AreEqual(0, log.Count(x => x.Kind == ReturnEventKind.Divert));
    }

    [Test]
    public void Divert_NotLookedForOutsideDescent()
    {
        ReturnState s = InPhase(ReturnPhase.Coast, 0);
        var i = Nominal(s.PhaseStartTime + 1); i.MarginExhausted = true; i.DivertPossible = true;
        var r = ReturnPhases.Step(s, i);
        Assert.IsFalse(r.State.Diverting);
        Assert.AreEqual(0, r.Events.Count);
    }

    [Test]
    public void Divert_StillLandsAfterwards()
    {
        ReturnState s = InPhase(ReturnPhase.LandingBurn, 0);
        var i = Nominal(s.PhaseStartTime + 1); i.Altitude = 300; i.MarginExhausted = true; i.DivertPossible = true;
        s = Do(s, i);
        i.Time += 5; i.Landed = true;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.Landed, s.Phase);
        StringAssert.Contains("after a divert", log.Last().Text);
    }

    // ---- engines and heat -------------------------------------------------------------------------------------------

    [Test]
    public void EntryBurn_NeedsTheWindow()
    {
        ReturnState s = InPhase(ReturnPhase.Coast, 0);
        double t = s.PhaseStartTime;
        var i = Nominal(t + 1); i.EntryBurnWanted = true; i.InterfaceAltitude = 30000; i.Altitude = 50000; i.VerticalSpeed = -300;   // above the planned altitude
        Assert.AreEqual(ReturnPhase.Coast, Do(s, i).Phase);
        i.Altitude = 44000; i.VerticalSpeed = 50;                                                         // going up
        Assert.AreEqual(ReturnPhase.Coast, Do(s, i).Phase);
        i.VerticalSpeed = -300; i.Speed = 100;                                                            // too slow
        Assert.AreEqual(ReturnPhase.Coast, Do(s, i).Phase);
        i.Speed = 900;
        Assert.AreEqual(ReturnPhase.EntryBurn, Do(s, i).Phase);
    }

    [Test]
    public void EntryBurn_EnginesCannotLight_WarnsOnceThenDescentAtTheInterface()
    {
        ReturnState s = InPhase(ReturnPhase.Coast, 0);
        double t = s.PhaseStartTime;
        var i = Nominal(t + 1); i.EntryBurnWanted = true; i.InterfaceAltitude = 30000; i.Altitude = 44000; i.VerticalSpeed = -300; i.EngineLightPossible = false;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        i.Time += 1; s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.Coast, s.Phase);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Warning));
        i.Time += 1; i.Altitude = 29000; s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.Descent, s.Phase);
    }

    [Test]
    public void LandingBurn_EnginesCannotLight_StaysInDescentAndWarnsOnce()
    {
        ReturnState s = InPhase(ReturnPhase.Descent, 0);
        var i = Nominal(s.PhaseStartTime + 1); i.Altitude = 2000; i.EngineLightPossible = false;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        i.Time += 1; s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.Descent, s.Phase);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Warning));
        i.Time += 1; i.EngineLightPossible = true; s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.LandingBurn, s.Phase);
    }

    [Test]
    public void Heat_OverTheLimitWarnsOncePerPhase_UnknownHeatIsSilent()
    {
        ReturnState s = InPhase(ReturnPhase.Descent, 0);
        var i = Nominal(s.PhaseStartTime + 1); i.Altitude = 20000; i.HeatRatio = 0.9; i.HeatLimit = 0.7;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        i.Time += 1; s = Do(s, i, log);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Warning));
        StringAssert.Contains("heat", log[0].Text);

        i.HeatRatio = double.NaN; i.Time += 1;
        var r = ReturnPhases.Step(s, i);
        Assert.IsFalse(r.InputRejected, "heat is optional");
        Assert.AreEqual(0, r.Events.Count);
    }

    [Test]
    public void BoostbackEndingWithABigMiss_Warns()
    {
        ReturnState s = InPhase(ReturnPhase.Boostback, 0);
        var i = Nominal(s.PhaseStartTime + 5); i.BoostbackDone = true; i.BoostbackMiss = 4000;
        var log = new List<ReturnEvent>();
        s = Do(s, i, log);
        Assert.AreEqual(ReturnPhase.Coast, s.Phase);
        Assert.AreEqual(1, log.Count(x => x.Kind == ReturnEventKind.Warning));
        StringAssert.Contains("4000", log.First(x => x.Kind == ReturnEventKind.Warning).Text);
    }

    // ---- bad input --------------------------------------------------------------------------------------------------

    [Test]
    public void NaNTime_NeverAdvancesOrThrows()
    {
        foreach (ReturnPhase ph in new[] { ReturnPhase.Separation, ReturnPhase.Clearance, ReturnPhase.Flip, ReturnPhase.Boostback,
                     ReturnPhase.Coast, ReturnPhase.EntryBurn, ReturnPhase.Descent, ReturnPhase.LandingBurn })
        {
            ReturnState s = InPhase(ph, 0);
            var bad = Nominal(double.NaN); bad.BoostbackDone = true; bad.EntryBurnDone = true; bad.Landed = true;
            var r = ReturnPhases.Step(s, bad);
            Assert.IsTrue(r.InputRejected, ph.ToString());
            Assert.AreEqual(ph, r.State.Phase);
            Assert.AreEqual(0, r.Events.Count);
            bad.Time = double.PositiveInfinity;
            Assert.AreEqual(ph, ReturnPhases.Step(s, bad).State.Phase);
        }
    }

    [Test]
    public void NaNInTheNumberAPhaseReads_IsRejected()
    {
        // Flip: attitude error
        ReturnState s = InPhase(ReturnPhase.Flip, 0);
        var i = Nominal(50); i.AttitudeErrorDeg = double.NaN;
        var r = ReturnPhases.Step(s, i);
        Assert.IsTrue(r.InputRejected);
        Assert.AreEqual(ReturnPhase.Flip, r.State.Phase);

        // Boostback: miss
        s = InPhase(ReturnPhase.Boostback, 0);
        i = Nominal(50); i.BoostbackDone = true; i.BoostbackMiss = double.NaN;
        r = ReturnPhases.Step(s, i);
        Assert.IsTrue(r.InputRejected);
        Assert.AreEqual(ReturnPhase.Boostback, r.State.Phase);

        // Coast: altitude, speed, vertical speed, interface; entry altitude only when wanted
        s = InPhase(ReturnPhase.Coast, 0);
        foreach (int which in new[] { 0, 1, 2, 3 })
        {
            i = Nominal(50); i.Altitude = 100;
            if (which == 0) i.Altitude = double.NaN;
            if (which == 1) i.Speed = double.NaN;
            if (which == 2) i.VerticalSpeed = double.NaN;
            if (which == 3) i.InterfaceAltitude = double.NegativeInfinity;
            r = ReturnPhases.Step(s, i);
            Assert.IsTrue(r.InputRejected, "coast field " + which);
            Assert.AreEqual(ReturnPhase.Coast, r.State.Phase);
        }
        i = Nominal(50); i.EntryBurnAltitude = double.NaN;
        Assert.IsFalse(ReturnPhases.Step(s, i).InputRejected, "entry altitude is not read when no entry burn is wanted");
        i.EntryBurnWanted = true;
        Assert.IsTrue(ReturnPhases.Step(s, i).InputRejected);

        // Descent: altitude, landing burn altitude
        s = InPhase(ReturnPhase.Descent, 0);
        i = Nominal(50); i.Altitude = double.NaN; i.Landed = true;
        r = ReturnPhases.Step(s, i);
        Assert.IsTrue(r.InputRejected);
        Assert.AreEqual(ReturnPhase.Descent, r.State.Phase);
        i = Nominal(50); i.LandingBurnAltitude = double.NaN;
        Assert.IsTrue(ReturnPhases.Step(s, i).InputRejected);
    }

    [Test]
    public void BadInputDoesNotResetTheTimeoutClockOrTheSettle()
    {
        ReturnState s = InPhase(ReturnPhase.Flip, 0);
        double t0 = s.PhaseStartTime;
        var i = Nominal(t0 + 1);
        s = Do(s, i);                                           // settle starts
        var bad = Nominal(t0 + 1.5); bad.AttitudeErrorDeg = double.NaN;
        s = Do(s, bad);
        i.Time = t0 + 2.1; s = Do(s, i);                        // 1.1 s since the settle started
        Assert.AreEqual(ReturnPhase.Boostback, s.Phase);
    }

    // ---- mapping and text -------------------------------------------------------------------------------------------

    [Test]
    public void UiSteps_AreTheTabsSevenSteps()
    {
        CollectionAssert.AreEqual(new[] { "Separation", "Clearance", "Flip", "Boostback", "Entry burn", "Landing burn", "Landed" },
            ReturnPhases.UiSteps);
    }

    [Test]
    public void UiStep_Mapping()
    {
        Assert.AreEqual(-1, ReturnPhases.UiStep(ReturnPhase.Idle));
        Assert.AreEqual(0, ReturnPhases.UiStep(ReturnPhase.Separation));
        Assert.AreEqual(1, ReturnPhases.UiStep(ReturnPhase.Clearance));
        Assert.AreEqual(2, ReturnPhases.UiStep(ReturnPhase.Flip));
        Assert.AreEqual(3, ReturnPhases.UiStep(ReturnPhase.Boostback));
        Assert.AreEqual(3, ReturnPhases.UiStep(ReturnPhase.Coast), "coast keeps the step before it");
        Assert.AreEqual(4, ReturnPhases.UiStep(ReturnPhase.EntryBurn));
        Assert.AreEqual(4, ReturnPhases.UiStep(ReturnPhase.Descent), "descent keeps the step before it");
        Assert.AreEqual(5, ReturnPhases.UiStep(ReturnPhase.LandingBurn));
        Assert.AreEqual(6, ReturnPhases.UiStep(ReturnPhase.Landed));
        foreach (ReturnPhase ph in System.Enum.GetValues(typeof(ReturnPhase)))
            Assert.LessOrEqual(ReturnPhases.UiStep(ph), ReturnPhases.UiSteps.Length - 1);
    }

    [Test]
    public void UiStep_AbortedAndFailedKeepTheLastStep()
    {
        ReturnState s = InPhase(ReturnPhase.Descent, 0);
        var ab = Nominal(s.PhaseStartTime + 1); ab.AbortRequested = true;
        ReturnState a = Do(s, ab);
        Assert.AreEqual(4, ReturnPhases.UiStep(a));
        Assert.AreEqual(-1, ReturnPhases.UiStep(a.Phase));

        ReturnState f = InPhase(ReturnPhase.Clearance, 0);
        var bad = Nominal(1000); bad.ClearancePassed = false;
        f = Do(f, bad);
        Assert.AreEqual(ReturnPhase.Failed, f.Phase);
        Assert.AreEqual(1, ReturnPhases.UiStep(f));
        Assert.AreEqual(2, ReturnPhases.UiStep(InPhase(ReturnPhase.Flip, 0)));
    }

    [Test]
    public void StatusLine_EveryPhaseHasAnEnglishLine()
    {
        foreach (ReturnPhase ph in System.Enum.GetValues(typeof(ReturnPhase)))
        {
            string line = ReturnPhases.StatusLine(ph);
            Assert.IsNotEmpty(line, ph.ToString());
            Assert.IsFalse(line.Contains("\n"));
        }
        StringAssert.Contains("no engine lights", ReturnPhases.StatusLine(ReturnPhase.Clearance));
    }

    [Test]
    public void StatusLine_FailedNamesTheReason()
    {
        ReturnState f = InPhase(ReturnPhase.Clearance, 0);
        var bad = Nominal(1000); bad.ClearancePassed = false;
        f = Do(f, bad);
        string line = ReturnPhases.StatusLine(f);
        StringAssert.Contains("no clearance", line);
        StringAssert.Contains("Clearance", line);
    }

    [Test]
    public void StateStaysOutOfReachOfCallers_StepReturnsACopy()
    {
        ReturnState s0 = ReturnPhases.Begin(0);
        ReturnPhases.Step(s0, Nominal(1));
        Assert.AreEqual(ReturnPhase.Separation, s0.Phase, "the input state is a value: a step does not change it");
    }
}
