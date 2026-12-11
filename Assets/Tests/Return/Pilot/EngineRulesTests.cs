using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using SkySpaceAgency.Return.Pilot;

// R2.1 lot C, the engine rules: cutting and relighting engines for a rocket that needs several burns.
public class EngineRulesTests
{
    static EngineInfo E(string id, bool lit = false, bool restart = true, int ign = -1, double minFrac = 0.4,
        double max = 800, bool ullage = false)
        => new EngineInfo(id, lit, restart, ign, minFrac, max, ullage);

    static List<EngineInfo> Three(bool lit = false, int ign = -1)
        => new List<EngineInfo> { E("e1", lit, true, ign, 0.4, 800), E("e2", lit, true, ign, 0.4, 800), E("e3", lit, true, ign, 0.4, 800) };

    static BurnNeed Burn(string name, double thrust, double limit = double.PositiveInfinity) => new BurnNeed(name, thrust, limit);

    // ---- one burn: which engines, how much thrust ----

    [Test]
    public void PlanBurn_UsesTheFewestEnginesThatReachTheThrust()
    {
        BurnPlan p = EngineRules.PlanBurn(Three(), Burn("boostback", 700));
        Assert.IsTrue(p.Feasible);
        Assert.AreEqual(1, p.LitIds.Count);
        Assert.AreEqual(1, p.IgnitionsNeeded);
        Assert.AreEqual(800, p.MaxThrustKn, 1e-9);
        Assert.AreEqual(320, p.MinThrustKn, 1e-9);

        p = EngineRules.PlanBurn(Three(), Burn("entry", 1700));
        Assert.IsTrue(p.Feasible);
        Assert.AreEqual(3, p.LitIds.Count);
        Assert.AreEqual(3, p.IgnitionsNeeded);
        Assert.AreEqual(960, p.MinThrustKn, 1e-9);
    }

    [Test]
    public void PlanBurn_ThrustShort_SaysTheNumbers()
    {
        BurnPlan p = EngineRules.PlanBurn(Three(), Burn("big", 5000));
        Assert.IsFalse(p.Feasible);
        Assert.AreEqual(PlanRefusal.ThrustShort, p.Refusal);
        StringAssert.Contains("thrust short", p.Reason);
        StringAssert.Contains("2400.0", p.Reason);
        StringAssert.Contains("5000.0", p.Reason);
    }

    [Test]
    public void PlanBurn_AnEngineAlreadyLitCostsNoIgnition()
    {
        var engines = new List<EngineInfo> { E("lit", true, true, 0, 0.4, 800), E("e2"), E("e3") };
        BurnPlan p = EngineRules.PlanBurn(engines, Burn("b", 700));
        Assert.IsTrue(p.Feasible);
        Assert.AreEqual(0, p.IgnitionsNeeded);
        CollectionAssert.AreEqual(new[] { "lit" }, p.LitIds.ToArray());
    }

    [Test]
    public void PlanBurn_LitEnginesAreKeptAndTheirMinimumCounts()
    {
        var engines = new List<EngineInfo> { E("a", true, true, -1, 0.4, 800), E("b", true, true, -1, 0.4, 800) };
        BurnPlan p = EngineRules.PlanBurn(engines, Burn("b", 700, 500));
        Assert.IsFalse(p.Feasible);
        Assert.IsTrue(p.CannotHover);
        Assert.AreEqual(640, p.MinThrustKn, 1e-9);
    }

    [Test]
    public void PlanBurn_Hoverslam_FlagsMinimumThrustTooHigh_WithTheNumbers()
    {
        double weight = EngineRules.HoverLimitKn(30000, 9.81); // 294.3 kN
        Assert.AreEqual(294.3, weight, 1e-6);

        BurnPlan p = EngineRules.PlanBurn(Three(), Burn("landing", 700, weight));
        Assert.IsFalse(p.Feasible);
        Assert.IsTrue(p.CannotHover);
        Assert.AreEqual(PlanRefusal.CannotHover, p.Refusal);
        StringAssert.Contains("cannot hover: minimum thrust too high", p.Reason);
        StringAssert.Contains("320.0", p.Reason);
        StringAssert.Contains("294.3", p.Reason);

        // a bit more weight and one engine hovers
        p = EngineRules.PlanBurn(Three(), Burn("landing", 700, 400));
        Assert.IsTrue(p.Feasible);
        Assert.IsFalse(p.CannotHover);
        Assert.AreEqual(1, p.LitIds.Count);
    }

    [Test]
    public void PlanBurn_Hoverslam_NeedingMoreEnginesRaisesTheFloor()
    {
        BurnPlan p = EngineRules.PlanBurn(Three(), Burn("landing", 900, 400)); // two engines: floor 640 kN
        Assert.IsTrue(p.CannotHover);
        Assert.AreEqual(640, p.MinThrustKn, 1e-9);
    }

    [Test]
    public void PlanBurn_PrefersTheEngineWithTheLowestMinimumThrottle()
    {
        var engines = new List<EngineInfo> { E("deep", false, true, -1, 0.8, 800), E("shallow", false, true, -1, 0.2, 800) };
        BurnPlan p = EngineRules.PlanBurn(engines, Burn("landing", 700, 300));
        Assert.IsTrue(p.Feasible);
        CollectionAssert.AreEqual(new[] { "shallow" }, p.LitIds.ToArray());
    }

    [Test]
    public void PlanBurn_KeepsScarceEnginesForLaterWhenItCan()
    {
        var engines = new List<EngineInfo> { E("oneShot", false, false, 1, 0.4, 800), E("again", false, true, -1, 0.4, 800) };
        BurnPlan p = EngineRules.PlanBurn(engines, Burn("b", 700));
        CollectionAssert.AreEqual(new[] { "again" }, p.LitIds.ToArray());
    }

    [Test]
    public void PlanBurn_UsesTheScarceEngineWhenOnlyItMeetsTheHoverLimit()
    {
        var engines = new List<EngineInfo> { E("oneShot", false, false, 1, 0.1, 800), E("again", false, true, -1, 0.6, 800) };
        BurnPlan p = EngineRules.PlanBurn(engines, Burn("landing", 700, 100));
        Assert.IsTrue(p.Feasible);
        CollectionAssert.AreEqual(new[] { "oneShot" }, p.LitIds.ToArray());
    }

    [Test]
    public void PlanBurn_UnlimitedIgnitions_NeverRunOut()
    {
        var burns = new List<BurnNeed> { Burn("a", 700), Burn("b", 700), Burn("c", 700), Burn("d", 700) };
        EnginePlan p = EngineRules.PlanBurns(new List<EngineInfo> { E("only") }, burns);
        Assert.IsTrue(p.Feasible);
        Assert.AreEqual(4, p.IgnitionsNeeded);
        Assert.AreEqual(int.MaxValue, p.IgnitionsAvailable);
        Assert.AreEqual(4, p.Burns.Count);
    }

    [Test]
    public void PlanBurns_CountsIgnitionsAgainstWhatIsLeft()
    {
        var burns = new List<BurnNeed> { Burn("boostback", 700), Burn("entry", 700) };

        EnginePlan p = EngineRules.PlanBurns(new List<EngineInfo> { E("only", false, true, 2) }, burns);
        Assert.IsTrue(p.Feasible);
        Assert.AreEqual(2, p.IgnitionsNeeded);
        Assert.AreEqual(2, p.IgnitionsAvailable);

        p = EngineRules.PlanBurns(new List<EngineInfo> { E("only", false, true, 1) }, burns);
        Assert.IsFalse(p.Feasible);
        Assert.AreEqual(PlanRefusal.IgnitionsShort, p.Refusal);
        Assert.AreEqual(1, p.FailedBurnIndex);
        Assert.AreEqual(1, p.IgnitionsNeeded); // what was planned before the failure
        StringAssert.Contains("burn 'entry'", p.Reason);
        StringAssert.Contains("ignitions short", p.Reason);
        Assert.AreEqual(2, p.Burns.Count);
        Assert.IsTrue(p.Burns[0].Feasible);
    }

    [Test]
    public void ZeroIgnitions_TheEngineCannotBeLit()
    {
        BurnPlan p = EngineRules.PlanBurn(new List<EngineInfo> { E("dead", false, true, 0) }, Burn("b", 700));
        Assert.IsFalse(p.Feasible);
        Assert.AreEqual(PlanRefusal.IgnitionsShort, p.Refusal);
        StringAssert.Contains("'dead'", p.Reason);
    }

    [Test]
    public void ZeroIgnitions_ButAnotherEngineIsEnough()
    {
        var engines = new List<EngineInfo> { E("dead", false, true, 0), E("ok") };
        BurnPlan p = EngineRules.PlanBurn(engines, Burn("b", 700));
        Assert.IsTrue(p.Feasible);
        CollectionAssert.AreEqual(new[] { "ok" }, p.LitIds.ToArray());
    }

    [Test]
    public void AnEngineThatCannotRestartIsGoneAfterItsBurn()
    {
        var burns = new List<BurnNeed> { Burn("a", 700), Burn("b", 700) };
        EnginePlan p = EngineRules.PlanBurns(new List<EngineInfo> { E("oneShot", false, false, 1) }, burns);
        Assert.IsFalse(p.Feasible);
        Assert.AreEqual(1, p.FailedBurnIndex);
        Assert.AreEqual(PlanRefusal.IgnitionsShort, p.Refusal);

        // a spare engine saves the second burn
        p = EngineRules.PlanBurns(new List<EngineInfo> { E("oneShot", false, false, 1), E("spare") }, burns);
        Assert.IsTrue(p.Feasible);
    }

    [Test]
    public void ALitEngineThatIsNeverCutBurnsEveryBurnForFree()
    {
        var burns = new List<BurnNeed> { Burn("a", 700), Burn("b", 700) };
        EnginePlan p = EngineRules.PlanBurns(new List<EngineInfo> { E("lit", true, false, 0) }, burns);
        Assert.IsTrue(p.Feasible);
        Assert.AreEqual(0, p.IgnitionsNeeded);
    }

    // ---- bad input ----

    [Test]
    public void EmptyAndNullLists_GiveVerdictsNotExceptions()
    {
        BurnPlan p = EngineRules.PlanBurn(new List<EngineInfo>(), Burn("b", 100));
        Assert.IsFalse(p.Feasible);
        Assert.AreEqual(PlanRefusal.NoEngines, p.Refusal);
        p = EngineRules.PlanBurn(null, Burn("b", 100));
        Assert.AreEqual(PlanRefusal.NoEngines, p.Refusal);

        EnginePlan plan = EngineRules.PlanBurns(null, null);
        Assert.IsTrue(plan.Feasible);
        Assert.AreEqual(0, plan.IgnitionsNeeded);

        CutDecision cut = EngineRules.DecideCuts(null, null);
        Assert.AreEqual(0, cut.Items.Count);
        Assert.IsTrue(cut.Feasible);

        RelightWait w = EngineRules.Relight((IReadOnlyList<EngineInfo>)null, 0);
        Assert.IsTrue(w.CanIgniteNow);
        w = EngineRules.Relight(new List<EngineInfo>(), 0);
        Assert.IsTrue(w.CanIgniteNow);
        Assert.AreEqual(0, EngineRules.LowestThrustKn(null), 0);
    }

    [TestCase(0.0)]
    [TestCase(-5.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void ABurnNeedingNoSensibleThrust_IsBadInput(double thrust)
    {
        BurnPlan p = EngineRules.PlanBurn(Three(), Burn("b", thrust));
        Assert.IsFalse(p.Feasible);
        Assert.AreEqual(PlanRefusal.BadInput, p.Refusal);
    }

    [Test]
    public void ABadHoverLimit_IsBadInput()
    {
        Assert.AreEqual(PlanRefusal.BadInput, EngineRules.PlanBurn(Three(), Burn("b", 100, double.NaN)).Refusal);
        Assert.AreEqual(PlanRefusal.BadInput, EngineRules.PlanBurn(Three(), Burn("b", 100, -1)).Refusal);
        Assert.IsTrue(EngineRules.PlanBurn(Three(), Burn("b", 100, double.PositiveInfinity)).Feasible);
    }

    [Test]
    public void EnginesWithNonsenseNumbers_AreIgnoredAndNamed()
    {
        var engines = new List<EngineInfo>
        {
            E("nan", max: double.NaN), E("neg", max: -5), E("frac", minFrac: 1.5), E("fracNeg", minFrac: -0.1), E("ign", ign: -2),
            E("good"),
        };
        EnginePlan p = EngineRules.PlanBurns(engines, new List<BurnNeed> { Burn("b", 700) });
        Assert.IsTrue(p.Feasible);
        CollectionAssert.AreEqual(new[] { "good" }, p.Burns[0].LitIds.ToArray());
        Assert.AreEqual(5, p.Issues.Count);
        StringAssert.Contains("'nan'", p.Issues[0]);

        BurnPlan only = EngineRules.PlanBurn(new List<EngineInfo> { E("nan", max: double.NaN) }, Burn("b", 100));
        Assert.AreEqual(PlanRefusal.NoEngines, only.Refusal);
    }

    [Test]
    public void AZeroThrustEngineContributesNothing()
    {
        BurnPlan p = EngineRules.PlanBurn(new List<EngineInfo> { E("none", max: 0), E("real") }, Burn("b", 700));
        CollectionAssert.AreEqual(new[] { "real" }, p.LitIds.ToArray());
    }

    // ---- cutting ----

    [Test]
    public void DecideCuts_EveryEngineThatCanBeRelitCanBeCut()
    {
        CutDecision d = EngineRules.DecideCuts(Three(true), new List<BurnNeed> { Burn("entry", 700) });
        Assert.IsTrue(d.Feasible);
        Assert.AreEqual(3, d.CutIds.Count);
        Assert.AreEqual(0, d.StayLitIds.Count);
        Assert.IsTrue(d.Items.All(i => i.Kind == CutKind.CutAndRelight));
        Assert.IsTrue(d.EnginesAfter.All(e => !e.IsLit));
    }

    [Test]
    public void DecideCuts_ANonRestartableEngineThatALaterBurnNeedsMustStayLit()
    {
        var engines = new List<EngineInfo> { E("main", true, false, 0, 0.4, 800), E("small", true, true, -1, 0.4, 100) };
        CutDecision d = EngineRules.DecideCuts(engines, new List<BurnNeed> { Burn("landing", 700) });
        Assert.IsTrue(d.Feasible);
        CollectionAssert.AreEqual(new[] { "main" }, d.StayLitIds.ToArray());
        CollectionAssert.AreEqual(new[] { "small" }, d.CutIds.ToArray());
        CutItem main = d.Items.First(i => i.Id == "main");
        Assert.AreEqual(CutKind.MustStayLit, main.Kind);
        StringAssert.Contains("must stay lit", main.Reason);
        Assert.IsTrue(d.EnginesAfter[0].IsLit);
        Assert.IsFalse(d.EnginesAfter[1].IsLit);
    }

    [Test]
    public void DecideCuts_ANonRestartableEngineNoBurnNeedsCanBeCutForGood()
    {
        var engines = new List<EngineInfo> { E("small", true, false, 0, 0.4, 100), E("big", true, true, -1, 0.4, 800) };
        CutDecision d = EngineRules.DecideCuts(engines, new List<BurnNeed> { Burn("landing", 700) });
        Assert.IsTrue(d.Feasible);
        Assert.AreEqual(CutKind.CutAndRelight, d.Items.First(i => i.Id == "big").Kind);
        CutItem small = d.Items.First(i => i.Id == "small");
        Assert.AreEqual(CutKind.CutForGood, small.Kind);
        StringAssert.Contains("cannot be lit again", small.Reason);
        Assert.AreEqual(0, d.EnginesAfter[0].IgnitionsLeft);
        Assert.IsFalse(d.EnginesAfter[0].IsLit);
    }

    [Test]
    public void DecideCuts_ARestartableEngineWithNoIgnitionLeftIsTreatedAsLostOnceCut()
    {
        var engines = new List<EngineInfo> { E("last", true, true, 0, 0.4, 800) };
        CutDecision d = EngineRules.DecideCuts(engines, new List<BurnNeed> { Burn("landing", 700) });
        Assert.AreEqual(CutKind.MustStayLit, d.Items[0].Kind);
        Assert.IsTrue(d.Feasible);
    }

    [Test]
    public void DecideCuts_CuttingMustNotExhaustTheIgnitionsALaterPlanNeeds()
    {
        // lit, one relight left, two later burns: cut and relit once, the second burn has nothing left
        var engines = new List<EngineInfo> { E("only", true, true, 1, 0.4, 800) };
        var burns = new List<BurnNeed> { Burn("entry", 700), Burn("landing", 700) };
        CutDecision d = EngineRules.DecideCuts(engines, burns);
        Assert.AreEqual(CutKind.MustStayLit, d.Items[0].Kind);
        StringAssert.Contains("ignitions short", d.Items[0].Reason);

        // with two relights it can be cut
        engines = new List<EngineInfo> { E("only", true, true, 2, 0.4, 800) };
        d = EngineRules.DecideCuts(engines, burns);
        Assert.AreEqual(CutKind.CutAndRelight, d.Items[0].Kind);
    }

    [Test]
    public void DecideCuts_NoUpcomingBurn_EverythingCanGo()
    {
        var engines = new List<EngineInfo> { E("a", true, true, 3), E("b", true, false, 0), E("c", false) };
        CutDecision d = EngineRules.DecideCuts(engines, new List<BurnNeed>());
        Assert.AreEqual(2, d.CutIds.Count);
        Assert.AreEqual(CutKind.CutAndRelight, d.Items.First(i => i.Id == "a").Kind);
        Assert.AreEqual(CutKind.CutForGood, d.Items.First(i => i.Id == "b").Kind);
        Assert.AreEqual(2, d.Items.Count); // the unlit one is not a candidate
    }

    [Test]
    public void DecideCuts_ThreeLitEnginesAndAHoverBurn_AllCanBeCutSoOneCanHoverLater()
    {
        // kept lit, the three engines would floor the thrust at 960 kN; relit one by one the landing hovers
        var burns = new List<BurnNeed> { Burn("landing", 700, EngineRules.HoverLimitKn(40000, 9.81)) }; // 392.4 kN
        CutDecision d = EngineRules.DecideCuts(Three(true), burns);
        Assert.IsTrue(d.Feasible);
        Assert.AreEqual(3, d.CutIds.Count);
    }

    [Test]
    public void DecideCuts_UnusableBurnList_CutsNothingAndSaysWhy()
    {
        CutDecision d = EngineRules.DecideCuts(Three(true), new List<BurnNeed> { Burn("bad", double.NaN) });
        Assert.IsFalse(d.Feasible);
        Assert.AreEqual(0, d.CutIds.Count);
        Assert.AreEqual(3, d.StayLitIds.Count);
        StringAssert.Contains("required thrust", d.Reason);
    }

    [Test]
    public void DecideCuts_InvalidEnginesAreLeftOutAndNamed()
    {
        var engines = new List<EngineInfo> { E("bad", true, max: double.NaN), E("good", true) };
        CutDecision d = EngineRules.DecideCuts(engines, new List<BurnNeed> { Burn("b", 700) });
        Assert.AreEqual(1, d.Items.Count);
        Assert.AreEqual("good", d.Items[0].Id);
        Assert.AreEqual(1, d.Issues.Count);
        Assert.IsTrue(d.EnginesAfter[0].IsLit); // untouched
    }

    [Test]
    public void DecideCuts_TheStateAfterTheCutsIsPlannedFeasible()
    {
        var engines = new List<EngineInfo> { E("main", true, false, 0, 0.4, 800), E("small", true, true, -1, 0.4, 100) };
        var burns = new List<BurnNeed> { Burn("entry", 700), Burn("landing", 700, 500) };
        CutDecision d = EngineRules.DecideCuts(engines, burns);
        EnginePlan after = EngineRules.PlanBurns(d.EnginesAfter, burns);
        Assert.AreEqual(d.Feasible, after.Feasible);
    }

    // ---- relight timing ----

    [Test]
    public void Relight_AnUllageEngineWaitsForTheSettleTime()
    {
        var engines = new List<EngineInfo> { E("e1", ullage: true) };
        RelightWait w = EngineRules.Relight(engines, 0.5);
        Assert.IsFalse(w.CanIgniteNow);
        Assert.AreEqual(1.5, w.WaitSeconds, 1e-9);
        CollectionAssert.AreEqual(new[] { "e1" }, w.WaitingIds.ToArray());
        StringAssert.Contains("wait 1.5 s", w.Reason);

        w = EngineRules.Relight(engines, 2.0);
        Assert.IsTrue(w.CanIgniteNow);
        Assert.AreEqual(0, w.WaitSeconds, 1e-9);

        w = EngineRules.Relight(engines, 5.0);
        Assert.IsTrue(w.CanIgniteNow);
    }

    [Test]
    public void Relight_TheLongestWaitCounts_AndEnginesWithoutUllageDoNotWait()
    {
        var engines = new List<EngineInfo> { E("plain"), E("ull", ullage: true) };
        RelightWait w = EngineRules.Relight(engines, 0);
        Assert.AreEqual(2.0, w.WaitSeconds, 1e-9);
        CollectionAssert.AreEqual(new[] { "ull" }, w.WaitingIds.ToArray());

        w = EngineRules.Relight(new List<EngineInfo> { E("plain") }, 0);
        Assert.IsTrue(w.CanIgniteNow);
    }

    [Test]
    public void Relight_ALitEngineNeedsNothing()
    {
        RelightWait w = EngineRules.Relight(new List<EngineInfo> { E("lit", true, ullage: true) }, 0);
        Assert.IsTrue(w.CanIgniteNow);
    }

    [Test]
    public void Relight_AnEngineWithoutIgnitionsBlocks()
    {
        RelightWait w = EngineRules.Relight(new List<EngineInfo> { E("dead", false, true, 0) }, 10);
        Assert.IsFalse(w.CanIgniteNow);
        CollectionAssert.AreEqual(new[] { "dead" }, w.BlockedIds.ToArray());
        StringAssert.Contains("no ignition left", w.Reason);
    }

    [Test]
    public void Relight_CustomSettleTime_AndBadValues()
    {
        var engines = new List<EngineInfo> { E("u", ullage: true) };
        Assert.AreEqual(3.5, EngineRules.Relight(engines, 0.5, 4.0).WaitSeconds, 1e-9);
        Assert.AreEqual(2.0, EngineRules.Relight(engines, double.NaN).WaitSeconds, 1e-9);   // unknown counts as unsettled
        Assert.AreEqual(2.0, EngineRules.Relight(engines, -3).WaitSeconds, 1e-9);
        Assert.AreEqual(2.0, EngineRules.Relight(engines, 0, double.NaN).WaitSeconds, 1e-9); // bad settle time: default
        Assert.AreEqual(2.0, EngineRules.Relight(engines, 0, -1).WaitSeconds, 1e-9);
        Assert.IsTrue(EngineRules.Relight(engines, 0, 0).CanIgniteNow);                       // a zero settle time is allowed
    }

    [Test]
    public void Relight_FromAPlan_LooksUpTheIgnitedEngines()
    {
        var engines = new List<EngineInfo> { E("skip", true), E("go", ullage: true), E("other") };
        BurnPlan plan = EngineRules.PlanBurn(engines, Burn("b", 1500));
        Assert.IsTrue(plan.Feasible);
        CollectionAssert.AreEqual(new[] { "go" }, plan.IgnitedIds.ToArray()); // "skip" is lit already, one more engine is enough
        RelightWait w = EngineRules.Relight(plan, engines, 1.0);
        Assert.AreEqual(1.0, w.WaitSeconds, 1e-9);
        CollectionAssert.AreEqual(new[] { "go" }, w.WaitingIds.ToArray());
        Assert.IsTrue(EngineRules.Relight((BurnPlan)null, engines, 0).CanIgniteNow);
    }

    // ---- helpers ----

    [Test]
    public void HoverLimit_IsTheWeightInKilonewtons_NaNOnBadInput()
    {
        Assert.AreEqual(98.1, EngineRules.HoverLimitKn(10000, 9.81), 1e-9);
        Assert.IsTrue(double.IsNaN(EngineRules.HoverLimitKn(0, 9.81)));
        Assert.IsTrue(double.IsNaN(EngineRules.HoverLimitKn(-1, 9.81)));
        Assert.IsTrue(double.IsNaN(EngineRules.HoverLimitKn(1000, double.NaN)));
        Assert.IsTrue(double.IsNaN(EngineRules.HoverLimitKn(double.PositiveInfinity, 9.81)));
    }

    [Test]
    public void LowestThrust_SumsTheLitEnginesMinimums()
    {
        var engines = new List<EngineInfo> { E("a", true), E("b", true, minFrac: 0.5), E("c"), E("bad", true, max: double.NaN) };
        Assert.AreEqual(320 + 400, EngineRules.LowestThrustKn(engines), 1e-9);
    }

    [Test]
    public void Texts_UseTheInvariantCulture()
    {
        CultureInfo old = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            BurnPlan p = EngineRules.PlanBurn(Three(), Burn("landing", 700, 294.3));
            StringAssert.Contains("294.3", p.Reason);
            StringAssert.DoesNotContain("294,3", p.Reason);
            RelightWait w = EngineRules.Relight(new List<EngineInfo> { E("u", ullage: true) }, 0.5);
            StringAssert.Contains("1.5", w.Reason);
        }
        finally { Thread.CurrentThread.CurrentCulture = old; }
    }
}
