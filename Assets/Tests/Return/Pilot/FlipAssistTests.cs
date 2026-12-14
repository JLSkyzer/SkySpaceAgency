using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

public class FlipAssistTests
{
    [Test]
    public void TheStartingPush_FollowsTheEngineAndTheMass()
    {
        // 2550 kN without a minimum on 36 t: 4 m/s² is a few percent of the throttle.
        Assert.AreEqual(4 * 36 / 2550.0, FlipAssist.BaseThrottle(0, 2550, 36), 1e-9);
        // A lighter booster needs less, a weak engine more (up to the cap).
        Assert.Less(FlipAssist.BaseThrottle(0, 2550, 15), FlipAssist.BaseThrottle(0, 2550, 36));
        Assert.AreEqual(FlipAssist.MaxThrottle, FlipAssist.BaseThrottle(0, 200, 36), 1e-9);
        // The command is between the engine's minimum and maximum thrust.
        Assert.AreEqual((4 * 36 - 100) / 2450.0, FlipAssist.BaseThrottle(100, 2550, 36), 1e-9);
        // A minimum already above the wanted push: the engine's minimum.
        Assert.AreEqual(FlipAssist.MinCommand, FlipAssist.BaseThrottle(600, 2550, 36), 1e-9);
        Assert.AreEqual((600 + 0.01 * 1950) / 36, FlipAssist.Accel(FlipAssist.MinCommand, 600, 2550, 36), 1e-9);
    }

    [Test]
    public void NoPush_WhenTheEngineCannotBeGentle_OrTheFiguresAreBad()
    {
        Assert.AreEqual(0, FlipAssist.BaseThrottle(1500, 2550, 29));
        Assert.AreEqual(0, FlipAssist.BaseThrottle(0, 0, 29));
        Assert.AreEqual(0, FlipAssist.BaseThrottle(0, 2550, double.NaN));
        var a = new FlipAssist();
        a.Begin(0);
        Assert.AreEqual(0, a.Step(10, true));
    }

    [Test]
    public void ThePush_NeverGrows_AndStopsAtItsDv()
    {
        var a = new FlipAssist();
        a.Begin(0.06, 4);
        double last = 0;
        for (double t = 0; t <= 20; t += 0.25)
        {
            last = a.Step(t, true);
            Assert.LessOrEqual(last, 0.06 + 1e-9);
        }
        Assert.AreEqual(0.06, last, 1e-9);
        Assert.AreEqual(80, a.SpentMps, 1e-6);
        for (double t = 20.25; t <= 40; t += 0.25) last = a.Step(t, true);
        Assert.AreEqual(0, last);
        Assert.AreEqual(FlipAssist.MaxDvMps, a.SpentMps, 1.01);
    }

    [Test]
    public void AShutGate_OrAGapInTime_SpendsNothing()
    {
        var a = new FlipAssist();
        a.Begin(0.06, 4);
        for (double t = 0; t <= 60; t += 0.5) a.Step(t, false);
        Assert.AreEqual(0, a.SpentMps);
        a.Step(100, true);
        a.Step(200, true); // a jump of the clock counts as one short step
        Assert.AreEqual(4 * FlipAssist.MaxStepS, a.SpentMps, 1e-9);
    }
}
