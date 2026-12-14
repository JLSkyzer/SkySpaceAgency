using System;
using System.Collections.Generic;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.2: the gate of the Lift's start check. With the option off nothing is read and nothing is logged, so Lift starts as it always did;
// with it on, every failure is caught and only a Block warning or a booster that cannot come back refuses the start.
public class LiftReturnStartTests
{
    static readonly ReturnPlace Pad = new ReturnPlace(ReturnPlace.PadId, "Pad", PlaceKind.Pad, "Kerbin", 0, 0, true);

    static LiftReturnPlanResult PlanWith(string refusal)
    {
        var r = new LiftReturnPlanResult { RefusalText = refusal };
        r.Lines.Add("return plan: line one");
        r.Lines.Add("return plan: line two");
        return r;
    }

    [Test]
    public void OptionOff_ReadsNothing_LogsNothing_RefusesNothing()
    {
        int placeCalls = 0, planCalls = 0;
        var log = new List<string>();
        var outcome = LiftReturnStart.Run(false, () => { placeCalls++; return Pad; }, p => { planCalls++; return PlanWith("never"); }, log.Add);
        Assert.AreEqual(0, placeCalls, "not even the return place is read");
        Assert.AreEqual(0, planCalls, "the plan, hence every game read, is not called");
        Assert.AreEqual(0, log.Count, "nothing is logged");
        Assert.IsFalse(outcome.Planned);
        Assert.IsNull(outcome.Plan);
        Assert.IsNull(outcome.Refusal);
    }

    [Test]
    public void OptionOn_ButNoPlace_PlansNothing_AndDoesNotRefuse()
    {
        int planCalls = 0;
        var log = new List<string>();
        var outcome = LiftReturnStart.Run(true, () => null, p => { planCalls++; return PlanWith("x"); }, log.Add);
        Assert.AreEqual(0, planCalls);
        Assert.IsTrue(outcome.Planned);
        Assert.IsNull(outcome.Refusal, "no place: Lift starts as usual");
        Assert.AreEqual(1, log.Count);
        StringAssert.Contains("no return place", log[0]);
    }

    [Test]
    public void OptionOn_WithAPlace_LogsThePlanLines_AndPassesThePlace()
    {
        ReturnPlace seen = null;
        var log = new List<string>();
        var outcome = LiftReturnStart.Run(true, () => Pad, p => { seen = p; return PlanWith(null); }, log.Add);
        Assert.AreSame(Pad, seen);
        Assert.IsNotNull(outcome.Plan);
        Assert.IsNull(outcome.Refusal);
        CollectionAssert.AreEqual(new[] { "return plan: line one", "return plan: line two" }, log);
    }

    [Test]
    public void ARefusalOfThePlan_RefusesTheStart_AndIsLogged()
    {
        var log = new List<string>();
        var outcome = LiftReturnStart.Run(true, () => Pad, p => PlanWith("Return plan: no booster stage"), log.Add);
        Assert.AreEqual("Return plan: no booster stage", outcome.Refusal);
        Assert.IsTrue(log[log.Count - 1].Contains("the start is refused"));
    }

    [Test]
    public void AFailingPlanOrPlaceRead_IsCaught_AndLiftStartsAsUsual()
    {
        var log = new List<string>();
        var a = LiftReturnStart.Run(true, () => Pad, p => throw new InvalidOperationException("boom"), log.Add);
        Assert.IsNull(a.Refusal);
        Assert.IsNull(a.Plan);
        StringAssert.Contains("boom", log[log.Count - 1]);

        log.Clear();
        var b = LiftReturnStart.Run(true, () => throw new InvalidOperationException("no file"), p => PlanWith("never"), log.Add);
        Assert.IsNull(b.Refusal);
        StringAssert.Contains("no file", log[0]);
    }

    [Test]
    public void ABrokenLogSink_NeverStopsTheLaunch()
    {
        var outcome = LiftReturnStart.Run(true, () => Pad, p => PlanWith("Return plan: no booster stage"), line => throw new InvalidOperationException("sink"));
        Assert.AreEqual("Return plan: no booster stage", outcome.Refusal);
    }

    [Test]
    public void AlreadyFlying_ThePlanNeverRefusesTheStart()
    {
        var log = new System.Collections.Generic.List<string>();
        var outcome = LiftReturnStart.Run(true, () => Pad, p => PlanWith("Return plan: no booster stage"), log.Add, airborne: true);
        Assert.IsNull(outcome.Refusal);
        Assert.IsNotNull(outcome.Plan);
        Assert.IsTrue(log.Exists(l => l.Contains("already flying")));
    }
}
