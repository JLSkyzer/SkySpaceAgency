using System.Collections.Generic;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Pilot.Game;
using NUnit.Framework;

// R2.2 lot E: the pure part of the engine service (raw game flags -> EngineInfo, steady-thrust clock).
public class EngineReadMappingTests
{
    // ---- IsLit / IgnitionsLeft ----

    [TestCase(true, false, true)]
    [TestCase(true, true, false)]
    [TestCase(false, false, false)]
    [TestCase(false, true, false)]
    public void IsLit_NeedsIgnitedAndNotShutDown(bool ignited, bool shutdown, bool expected) =>
        Assert.AreEqual(expected, EngineReadMapping.IsLit(ignited, shutdown));

    [Test]
    public void IgnitionsLeft_RestartableIsUnlimited()
    {
        Assert.AreEqual(-1, EngineReadMapping.IgnitionsLeft(true, false, true));
        Assert.AreEqual(-1, EngineReadMapping.IgnitionsLeft(false, false, true));
    }

    [Test]
    public void IgnitionsLeft_NoRestartHasOneRun()
    {
        Assert.AreEqual(1, EngineReadMapping.IgnitionsLeft(false, false, false), "never lit: one run");
        Assert.AreEqual(0, EngineReadMapping.IgnitionsLeft(true, false, false), "lit: its run is the current one");
        Assert.AreEqual(0, EngineReadMapping.IgnitionsLeft(false, true, false), "cut for good");
    }

    // ---- MinThrustFraction ----

    [Test]
    public void MinThrustFraction_IsTheRatio()
    {
        Assert.AreEqual(0.4, EngineReadMapping.MinThrustFraction(80, 200), 1e-12);
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(0, 200));
        Assert.AreEqual(1.0, EngineReadMapping.MinThrustFraction(300, 200), "clamped to 1");
    }

    [Test]
    public void MinThrustFraction_BadInputGivesZero()
    {
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(10, 0));
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(10, -5));
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(double.NaN, 100));
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(10, double.NaN));
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(10, double.PositiveInfinity));
        Assert.AreEqual(0.0, EngineReadMapping.MinThrustFraction(-3, 100));
    }

    // ---- ToInfo ----

    [Test]
    public void ToInfo_LitRestartableEngine()
    {
        EngineInfo e = EngineReadMapping.ToInfo("p1", ignited: true, shutdownForGood: false, allowRestart: true, 80, 200, 190);
        Assert.AreEqual("p1", e.Id);
        Assert.IsTrue(e.IsLit);
        Assert.IsTrue(e.AllowRestart);
        Assert.AreEqual(-1, e.IgnitionsLeft);
        Assert.AreEqual(0.4, e.MinThrustFraction, 1e-12);
        Assert.AreEqual(190.0, e.MaxThrust);
        Assert.IsFalse(e.NeedsUllage);
        Assert.IsTrue(e.IsValid);
        Assert.IsTrue(e.CanRelightAfterCut);
    }

    [Test]
    public void ToInfo_SolidMotorNotYetLit_HasOneRunAndCannotRelight()
    {
        EngineInfo e = EngineReadMapping.ToInfo("srb", false, false, false, 0, 500, 500);
        Assert.IsFalse(e.IsLit);
        Assert.AreEqual(1, e.IgnitionsLeft);
        Assert.IsFalse(e.CanRelightAfterCut);
    }

    [Test]
    public void ToInfo_EngineCutForGood_IsUnlitWithNoIgnition()
    {
        EngineInfo e = EngineReadMapping.ToInfo("e", ignited: false, shutdownForGood: true, allowRestart: false, 0, 200, 200);
        Assert.IsFalse(e.IsLit);
        Assert.AreEqual(0, e.IgnitionsLeft);
    }

    [Test]
    public void ToInfo_IgnitedFlagAloneDoesNotMakeAShutDownEngineLit()
    {
        EngineInfo e = EngineReadMapping.ToInfo("e", ignited: true, shutdownForGood: true, allowRestart: false, 0, 200, 200);
        Assert.IsFalse(e.IsLit);
    }

    [Test]
    public void ToInfo_UnknownFullThrustFallsBackToTheModeMaximum()
    {
        Assert.AreEqual(200.0, EngineReadMapping.ToInfo("e", true, false, true, 0, 200, double.NaN).MaxThrust);
        Assert.AreEqual(200.0, EngineReadMapping.ToInfo("e", true, false, true, 0, 200, -1).MaxThrust);
        Assert.AreEqual(200.0, EngineReadMapping.ToInfo("e", true, false, true, 0, 200, double.PositiveInfinity).MaxThrust);
        Assert.AreEqual(0.0, EngineReadMapping.ToInfo("e", true, false, true, 0, double.NaN, double.NaN).MaxThrust);
    }

    [Test]
    public void ToInfo_ZeroFullThrustIsKept()
    {
        // an air-breathing engine in vacuum really has none
        Assert.AreEqual(0.0, EngineReadMapping.ToInfo("e", true, false, true, 0, 200, 0).MaxThrust);
    }

    [Test]
    public void ToInfo_NullIdBecomesEmpty()
    {
        Assert.AreEqual("", EngineReadMapping.ToInfo(null, false, false, true, 0, 10, 10).Id);
    }

    [Test]
    public void ToInfo_FeedsTheRulesUnchanged()
    {
        // two engines read from the game flags go through the planner: the centre one is lit, the side one is not
        var engines = new List<EngineInfo>
        {
            EngineReadMapping.ToInfo("centre", true, false, true, 100, 400, 400),
            EngineReadMapping.ToInfo("side", false, false, true, 100, 400, 400),
        };
        BurnPlan plan = EngineRules.PlanBurn(engines, new BurnNeed("entry", 700));
        Assert.IsTrue(plan.Feasible, plan.Reason);
        Assert.AreEqual(1, plan.IgnitionsNeeded);
        CollectionAssert.AreEquivalent(new[] { "side" }, plan.IgnitedIds);
    }

    // ---- ThrustSettleTracker ----

    [Test]
    public void Settle_NoThrust_IsZero()
    {
        var t = new ThrustSettleTracker();
        t.Update(10, 0);
        t.Update(11, 0);
        Assert.AreEqual(0.0, t.SettledSeconds);
        Assert.AreEqual(0.0, t.ThrustingSeconds);
    }

    [Test]
    public void Settle_SteadyThrust_CountsUp()
    {
        var t = new ThrustSettleTracker();
        t.Update(100, 200);
        t.Update(101, 205);
        t.Update(103, 198);
        Assert.AreEqual(3.0, t.SettledSeconds, 1e-9);
        Assert.AreEqual(3.0, t.ThrustingSeconds, 1e-9);
    }

    [Test]
    public void Settle_ALevelChangeRestartsTheSteadyClockButNotTheThrustingClock()
    {
        var t = new ThrustSettleTracker();
        t.Update(100, 100);
        t.Update(104, 100);
        Assert.AreEqual(4.0, t.SettledSeconds, 1e-9);
        t.Update(105, 300); // throttled up: outside the band
        Assert.AreEqual(0.0, t.SettledSeconds, 1e-9);
        Assert.AreEqual(5.0, t.ThrustingSeconds, 1e-9);
        t.Update(107, 300);
        Assert.AreEqual(2.0, t.SettledSeconds, 1e-9);
    }

    [Test]
    public void Settle_ThrustLostResetsBoth()
    {
        var t = new ThrustSettleTracker();
        t.Update(0, 100);
        t.Update(5, 100);
        t.Update(6, 0);
        Assert.AreEqual(0.0, t.SettledSeconds);
        Assert.AreEqual(0.0, t.ThrustingSeconds);
        t.Update(7, 100);
        t.Update(8, 100);
        Assert.AreEqual(1.0, t.SettledSeconds, 1e-9);
        Assert.AreEqual(1.0, t.ThrustingSeconds, 1e-9);
    }

    [Test]
    public void Settle_SlowDriftBeyondTheBandRestarts()
    {
        var t = new ThrustSettleTracker(0.10, 0.5);
        t.Update(0, 100);
        t.Update(1, 108);
        t.Update(2, 112); // 12 % from the anchor
        Assert.AreEqual(0.0, t.SettledSeconds, 1e-9);
    }

    [Test]
    public void Settle_BelowTheMinimumIsNoThrust()
    {
        var t = new ThrustSettleTracker(0.10, 5.0);
        t.Update(0, 4.9);
        t.Update(2, 4.9);
        Assert.AreEqual(0.0, t.ThrustingSeconds);
    }

    [Test]
    public void Settle_TimeGoingBackwardsResets()
    {
        var t = new ThrustSettleTracker();
        t.Update(100, 100);
        t.Update(110, 100);
        t.Update(50, 100); // quickload
        Assert.AreEqual(0.0, t.SettledSeconds);
        Assert.AreEqual(0.0, t.ThrustingSeconds);
    }

    [Test]
    public void Settle_BadNumbersAreIgnoredOrCountAsNoThrust()
    {
        var t = new ThrustSettleTracker();
        t.Update(0, 100);
        t.Update(double.NaN, 100); // bad time: ignored
        t.Update(2, 100);
        Assert.AreEqual(2.0, t.SettledSeconds, 1e-9);
        t.Update(3, double.NaN); // bad thrust: none
        Assert.AreEqual(0.0, t.SettledSeconds);
    }

    [Test]
    public void Settle_BadConstructorArgumentsFallBackToDefaults()
    {
        var t = new ThrustSettleTracker(-1, 0);
        Assert.AreEqual(0.10, t.BandFraction);
        Assert.AreEqual(0.5, t.MinThrustKn);
    }
}
