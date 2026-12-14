using System;
using SkySpaceAgency.Landing;
using NUnit.Framework;

// R2.3: the context the Return pilot gives the boost-back (its own target, flip style, accel and gates), and the gate
// helper. The Land pilot's default context reads LandingPilot.Instance, which is absent in the editor, so only the shape of
// the pieces that need no pilot is tested here; the exact Land behaviour is covered by BoostBackTests (unchanged).
public class BoostBackContextTests
{
    [Test]
    public void NoGates_MeansAlwaysAllowed()
    {
        var c = new BoostBackContext();
        Assert.IsTrue(c.FireAllowed());
        Assert.IsTrue(c.TurnAllowed());
    }

    [Test]
    public void GatesAreAskedAtCallTime()
    {
        bool open = false;
        var c = new BoostBackContext { MayFire = () => open, MayTurn = () => open };
        Assert.IsFalse(c.FireAllowed());
        Assert.IsFalse(c.TurnAllowed());
        open = true;
        Assert.IsTrue(c.FireAllowed());
        Assert.IsTrue(c.TurnAllowed());
        open = false;
        Assert.IsFalse(c.FireAllowed(), "a gate that shuts again is obeyed");
    }

    [Test]
    public void AGateThatThrows_IsShut_NotOpen()
    {
        var c = new BoostBackContext
        {
            MayFire = () => throw new InvalidOperationException("no read"),
            MayTurn = () => throw new InvalidOperationException("no read"),
        };
        Assert.IsFalse(c.FireAllowed());
        Assert.IsFalse(c.TurnAllowed());
    }

    [Test]
    public void Gated_PassesTheThrottleOnlyWhenAllowed()
    {
        Assert.AreEqual(0.7, BoostBackBurn.Gated(0.7, true), 0);
        Assert.AreEqual(0.0, BoostBackBurn.Gated(0.7, false), 0);
        Assert.AreEqual(0.0, BoostBackBurn.Gated(0.0, true), 0);
        Assert.AreEqual(0.0, BoostBackBurn.Gated(1.0, false), 0);
        // never sends a throttle the game could misread
        Assert.AreEqual(0.0, BoostBackBurn.Gated(double.NaN, true), 0);
        Assert.AreEqual(1.0, BoostBackBurn.Gated(3.0, true), 0);
        Assert.AreEqual(0.0, BoostBackBurn.Gated(-1.0, true), 0);
    }

    [Test]
    public void Cap_IsOneWithoutADelegate_AndNeverMoreThanAsked()
    {
        Assert.AreEqual(1.0, new BoostBackContext().Cap(), 0);
        Assert.AreEqual(0.05, new BoostBackContext { ThrottleCap = () => 0.05 }.Cap(), 0);
        Assert.AreEqual(0.0, new BoostBackContext { ThrottleCap = () => double.NaN }.Cap(), 0);
        Assert.AreEqual(0.0, new BoostBackContext { ThrottleCap = () => throw new InvalidOperationException("no read") }.Cap(), 0);
    }

    [Test]
    public void DefaultTags_AreTheLandTexts()
    {
        var c = new BoostBackContext();
        Assert.AreEqual("[Boost-back]", c.LogTag);
        Assert.AreEqual("Boost-back:", c.StatusTag);
        Assert.AreEqual(BoostBackBurn.landing_reserve_mps, c.ReserveMps);
    }

    [Test]
    public void BudgetProblem_KeepsItsOldTextForLand_AndNamesNoLandingWithoutAReserve()
    {
        Assert.IsNull(BoostBackBurn.BudgetProblem(1000, 2000));
        Assert.IsNull(BoostBackBurn.BudgetProblem(1000, 0), "an unknown figure is not a refusal");
        string land = BoostBackBurn.BudgetProblem(1000, 1200);
        Assert.AreEqual(BoostBackBurn.BudgetProblem(1000, 1200, BoostBackBurn.landing_reserve_mps), land);
        StringAssert.Contains("landing", land);

        string none = BoostBackBurn.BudgetProblem(1300, 1200, 0);
        Assert.IsNotNull(none);
        StringAssert.DoesNotContain("landing", none);
        Assert.IsNull(BoostBackBurn.BudgetProblem(1000, 1200, 0));
    }
}
