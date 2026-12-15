using System;
using SkySpaceAgency.Landing;
using NUnit.Framework;
using UnityEngine;

public class SlewProfileTests
{
    static readonly Vector3d Start = new Vector3d(0, 1, 0);

    static Vector3d At(double degrees) => new Vector3d(Math.Sin(degrees * Math.PI / 180), Math.Cos(degrees * Math.PI / 180), 0);

    [Test]
    public void AFlip_SpeedsUpBrakesAndStopsOnTheGoal()
    {
        var profile = new SlewProfile();
        Vector3d nose = Start, goal = At(150);
        double t = 0, fastest = 0, previous = 0;
        for (; t < 60 && Vector3d.Angle(nose, goal) > 0.5; t += 0.02)
        {
            // A vessel that follows exactly.
            nose = profile.Next(nose, goal, t);
            fastest = Math.Max(fastest, profile.rate_dps);
            Assert.LessOrEqual(profile.rate_dps - previous, SlewProfile.accel_dps2 * 0.02 + 1e-6, "speeds up gently");
            previous = profile.rate_dps;
        }
        Assert.LessOrEqual(fastest, SlewProfile.max_rate_dps + 1e-9);
        Assert.Less(t, 25, "a flip is quick");
        Assert.Less(profile.rate_dps, 3, "arrives slowly");
    }

    [Test]
    public void AVesselThatDoesNotMove_IsNotLeftBehind()
    {
        var profile = new SlewProfile();
        Vector3d goal = At(150), aim = Start;
        for (double t = 0; t < 30; t += 0.02)
            aim = profile.Next(Start, goal, t);
        Assert.AreEqual(SlewProfile.max_lead_deg, Vector3d.Angle(Start, aim), 0.1);
    }

    [Test]
    public void StraightBehind_StillTurns()
    {
        Assert.AreEqual(10, Vector3d.Angle(Start, SlewProfile.Toward(Start, new Vector3d(0, -1, 0), 10)), 1e-3);
    }
}
