using System;
using SkySpaceAgency.Landing;
using NUnit.Framework;

public class LandingSteeringLawTests
{
    // Two sideways axes of the landing burn, with the figures of the flight of 2026-12-14: 18 s of braking left from 1876 m,
    // 25.8 m/s² of upward thrust to tilt, 50 to 80 % of the tilt's acceleration actually given (the pilot asks for the rest).
    static (double miss, double speed) Fly(double dx, double dy, double vx, double vy, double efficiency = 0.75)
    {
        const double total = 18, dt = 0.05, vertical = 25.8;
        for (double t = 0; t < total; t += dt)
        {
            double f = 1 - t / total, height = 51 + 1825 * f * f, left = total - t;
            double ax = LandingSteeringLaw.Accel(dx, vx, left, height) / Math.Max(0.5, efficiency);
            double ay = LandingSteeringLaw.Accel(dy, vy, left, height) / Math.Max(0.5, efficiency);
            double wanted = Math.Sqrt(ax * ax + ay * ay);
            double limit = vertical * Math.Tan(LandingSteeringLaw.MaxTiltDeg(height, 0) * Math.PI / 180);
            if (wanted > limit) { ax *= limit / wanted; ay *= limit / wanted; }
            vx += ax * efficiency * dt;
            vy += ay * efficiency * dt;
            dx -= vx * dt;
            dy -= vy * dt;
        }
        return (Math.Sqrt(dx * dx + dy * dy), Math.Sqrt(vx * vx + vy * vy));
    }

    // The flight of 2026-12-14: 219 m ahead, 72 m to the side, 69 m/s over the ground. It landed about 200 m off.
    [TestCase(0.5)]
    [TestCase(0.65)]
    [TestCase(0.8)]
    public void TheMeasuredCase_EndsOnTheTargetAndSlow(double efficiency)
    {
        var (miss, speed) = Fly(219, -72, 69, 0, efficiency);
        Assert.Less(miss, 25);
        Assert.Less(speed, 12);
    }

    [Test]
    public void AFarTargetWithSpeed_EndsCloseAndSlow()
    {
        var (miss, speed) = Fly(500, 100, 40, 0);
        Assert.Less(miss, 40);
        Assert.Less(speed, 8);
    }

    [Test]
    public void OnTarget_AndStill_AsksForNothing()
    {
        Assert.AreEqual(0, LandingSteeringLaw.Accel(0, 0, 10, 800));
        Assert.AreEqual(0, LandingSteeringLaw.Accel(0, 0, 2, 60));
    }

    [Test]
    public void NearTheGround_TheSidewaysSpeedIsStopped_AndTheTargetOnlyGentlyPulls()
    {
        Assert.AreEqual(-5 + 1.5, LandingSteeringLaw.Accel(200, 10, 10, 60), 1e-9);
        Assert.AreEqual(-5 - 1.5, LandingSteeringLaw.Accel(-200, 10, 2, 800), 1e-9);
    }

    [Test]
    public void TiltIsLargeHigh_SmallLow_AndCappedWhenNotHeld()
    {
        Assert.AreEqual(30, LandingSteeringLaw.MaxTiltDeg(2000, 0), 1e-9);
        Assert.AreEqual(10, LandingSteeringLaw.MaxTiltDeg(50, 0), 1e-9);
        Assert.AreEqual(20, LandingSteeringLaw.MaxTiltDeg(350, 0), 1e-9);
        Assert.AreEqual(15, LandingSteeringLaw.MaxTiltDeg(2000, 12), 1e-9);
    }
}
