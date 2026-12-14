using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

public class FlipAssistTests
{
    [Test]
    public void TheStartingPush_FollowsTheEngineAndTheMass()
    {
        // 2550 kN without a minimum on 29 t: 9 m/s² is about a tenth of the throttle.
        Assert.AreEqual(9 * 29 / 2550.0, FlipAssist.BaseThrottle(0, 2550, 29), 1e-9);
        // A lighter booster needs less, a weak engine more (up to the cap).
        Assert.Less(FlipAssist.BaseThrottle(0, 2550, 15), FlipAssist.BaseThrottle(0, 2550, 29));
        Assert.AreEqual(FlipAssist.MaxThrottle, FlipAssist.BaseThrottle(0, 200, 29), 1e-9);
        // The command is between the engine's minimum and maximum thrust.
        Assert.AreEqual((9 * 29 - 100) / 2450.0, FlipAssist.BaseThrottle(100, 2550, 29), 1e-9);
        // A minimum already above the wanted push: the engine's minimum.
        Assert.AreEqual(FlipAssist.MinCommand, FlipAssist.BaseThrottle(600, 2550, 29), 1e-9);
    }

    [Test]
    public void NoPush_WhenTheEngineCannotBeGentle_OrTheFiguresAreBad()
    {
        Assert.AreEqual(0, FlipAssist.BaseThrottle(1500, 2550, 29));
        Assert.AreEqual(0, FlipAssist.BaseThrottle(0, 0, 29));
        Assert.AreEqual(0, FlipAssist.BaseThrottle(0, 2550, double.NaN));
        var a = new FlipAssist();
        a.Begin(0);
        Assert.AreEqual(0, a.Step(10, 180, true));
    }

    [Test]
    public void ASlowTurn_GetsMorePush_UpToTheCap()
    {
        var a = new FlipAssist();
        a.Begin(0.1);
        double error = 170, last = 0;
        for (double t = 0; t <= 60; t += 0.5)
        {
            last = a.Step(t, error, true);
            error -= 1; // 2°/s
        }
        Assert.Greater(last, 0.1);
        Assert.LessOrEqual(last, FlipAssist.MaxThrottle);
    }

    [Test]
    public void AFastTurn_OrAShutGate_LeavesThePushAlone()
    {
        var fast = new FlipAssist();
        fast.Begin(0.1);
        double error = 179;
        for (double t = 0; t <= 16; t += 0.5)
        {
            Assert.AreEqual(0.1, fast.Step(t, error, true), 1e-9);
            error -= 5; // 10°/s
        }
        var shut = new FlipAssist();
        shut.Begin(0.1);
        for (double t = 0; t <= 60; t += 0.5)
            Assert.AreEqual(0.1, shut.Step(t, 170, false), 1e-9);
    }

    [Test]
    public void TheLastDegrees_GetNoMorePush()
    {
        var a = new FlipAssist();
        a.Begin(0.1);
        for (double t = 0; t <= 60; t += 0.5)
            Assert.AreEqual(0.1, a.Step(t, 20, true), 1e-9);
    }
}
