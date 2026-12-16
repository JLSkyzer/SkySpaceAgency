using SkySpaceAgency.Landing;
using NUnit.Framework;

public class AtmoLandingFlareTests
{
    const double Stop = 5, Hover = 0.16, Accel = 60;

    [Test]
    public void FarAboveTheStopSpeed_TheBrakingIsAsPlanned()
        => Assert.AreEqual(0.4, AtmoLandingBurn.Flare(0.4, 20, Stop, Hover, Accel), 1e-12);

    [Test]
    public void ApproachingTheStopSpeed_TheExtraBrakingFadesToAHover()
    {
        double previous = 0.4;
        for (double speed = 11; speed >= 5; speed -= 0.5)
        {
            double tau = AtmoLandingBurn.Flare(0.4, speed, Stop, Hover, Accel);
            Assert.LessOrEqual(tau, previous + 1e-12, "never more as it gets slower");
            Assert.GreaterOrEqual(tau, Hover - 1e-12);
            previous = tau;
        }
        Assert.AreEqual(Hover, AtmoLandingBurn.Flare(0.4, Stop, Stop, Hover, Accel), 1e-12);
    }

    [Test]
    public void SlightlySlowerThanTheStopSpeed_HoldsTheHoverExactly_SoTheSpeedIsNotPickedUp()
    {
        Assert.AreEqual(Hover, AtmoLandingBurn.Flare(0.0, Stop - 0.5, Stop, Hover, Accel), 1e-12);
        Assert.AreEqual(Hover, AtmoLandingBurn.Flare(0.4, Stop - AtmoLandingBurn.hold_band_mps, Stop, Hover, Accel), 1e-12);
    }

    [Test]
    public void MuchSlowerThanTheStopSpeed_GoesJustUnderAHover_NeverCutsOrClimbs()
    {
        double tau = AtmoLandingBurn.Flare(0.0, 3, Stop, Hover, Accel);
        Assert.Less(tau, Hover);
        Assert.Greater(tau, Hover - 0.1);
        // Even a plan of nothing does not cut the engines, and a climb is answered by a thrust below the hover.
        Assert.Greater(AtmoLandingBurn.Flare(0.0, 5.5, Stop, Hover, Accel), 0);
        Assert.Less(AtmoLandingBurn.Flare(0.0, -2, Stop, Hover, Accel), Hover);
    }

    [Test]
    public void ASpeedSettlingOnTheStopSpeed_DoesNotRunThroughIt()
    {
        // Point mass: gravity 9.8, the thrust follows the throttle at once; from 14 m/s falling.
        double v = 14, h = 100;
        for (double t = 0; t < 6; t += 0.01)
        {
            double tau = AtmoLandingBurn.Flare(0.5, v, Stop, Hover, Accel);
            double a = tau * Accel - 9.8; // up
            v -= a * 0.01;
            h -= v * 0.01;
            Assert.GreaterOrEqual(v, Stop - AtmoLandingBurn.hold_band_mps - 0.5, "no climb, no stall");
        }
        Assert.AreEqual(Stop, v, 0.5);
    }
}
