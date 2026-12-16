using System;
using SkySpaceAgency.Landing.Braking;
using KSP.Sim;
using NUnit.Framework;

public class FinalDescentTests
{
    const double MunG = 1.63; // spec value

    static double AngleDeg(Vector3d a, Vector3d b)
    {
        double c = Vector3d.Dot(a, b) / (a.magnitude * b.magnitude);
        return Math.Acos(Math.Max(-1, Math.Min(1, c))) * 180 / Math.PI;
    }

    static void AssertVector(Vector3d expected, Vector3d actual, double tolerance)
    {
        Assert.AreEqual(expected.x, actual.x, tolerance, "x");
        Assert.AreEqual(expected.y, actual.y, tolerance, "y");
        Assert.AreEqual(expected.z, actual.z, tolerance, "z");
    }

    // Spec test 1, first case.
    [Test]
    public void NoHorizontalSpeed_AimsStraightUp()
    {
        var up = new Vector3d(0, 0, 1);
        AssertVector(up, FinalDescent.AimDirection(up, new Vector3d(0, 0, 0), MunG), 1e-12);
        // Falling straight down: only the horizontal part counts, so still straight up.
        AssertVector(up, FinalDescent.AimDirection(up, new Vector3d(0, 0, -5), MunG), 1e-12);
    }

    // Spec test 1, second case: atan(1 / 1.63) = 31.5°, capped at 15°, against the drift.
    [Test]
    public void OneMeterPerSecondOnTheMun_IsCappedAt15Degrees()
    {
        Assert.AreEqual(31.5, Math.Atan(1 / MunG) * 180 / Math.PI, 0.05); // uncapped value of the spec
        Assert.AreEqual(15.0, FinalDescent.TiltDegrees(1, MunG), 1e-12);

        var up = new Vector3d(0, 0, 1);
        var drift = new Vector3d(1, 0, 0);
        Vector3d aim = FinalDescent.AimDirection(up, drift, MunG);

        Assert.AreEqual(1.0, aim.magnitude, 1e-12);
        Assert.AreEqual(15.0, AngleDeg(aim, up), 1e-9);
        Assert.Less(Vector3d.Dot(aim, drift), 0.0); // leans against the drift
        Assert.AreEqual(0.0, aim.y, 1e-12);          // in the plane of up and the drift
    }

    // Spec test 1, third case: atan(0.1 / 1.63) = 3.5°, not capped.
    [Test]
    public void TenthOfMeterPerSecond_TiltsByAtan()
    {
        double expected = Math.Atan(0.1 / MunG) * 180 / Math.PI;
        Assert.AreEqual(3.5, expected, 0.05);
        Assert.AreEqual(expected, FinalDescent.TiltDegrees(0.1, MunG), 1e-12);

        var up = new Vector3d(0, 0, 1);
        // 0.1 m/s along +y while falling at 3 m/s.
        Vector3d aim = FinalDescent.AimDirection(up, new Vector3d(0, 0.1, -3), MunG);
        Assert.AreEqual(expected, AngleDeg(aim, up), 1e-9);
        Assert.Less(aim.y, 0.0);
        Assert.AreEqual(0.0, aim.x, 1e-12);
    }

    [Test]
    public void Aim_WorksInAnyFrame_AndUpNeedNotBeUnit()
    {
        var up = new Vector3d(3, 4, 0);          // |up| = 5, unit (0.6, 0.8, 0)
        var velocity = new Vector3d(-1.8, -2.4, 2); // 3 m/s down plus 2 m/s along +z
        Vector3d aim = FinalDescent.AimDirection(up, velocity, MunG);

        double c = Math.Cos(15 * Math.PI / 180), s = Math.Sin(15 * Math.PI / 180);
        AssertVector(new Vector3d(0.6 * c, 0.8 * c, -s), aim, 1e-12);
    }

    [Test]
    public void Tilt_BadInputs()
    {
        Assert.AreEqual(0.0, FinalDescent.TiltDegrees(double.NaN, MunG));
        Assert.AreEqual(0.0, FinalDescent.TiltDegrees(1, double.NaN));
        Assert.AreEqual(0.0, FinalDescent.TiltDegrees(-1, MunG));
        Assert.AreEqual(15.0, FinalDescent.TiltDegrees(1, 0), 1e-12);                       // no gravity: cap
        Assert.AreEqual(15.0, FinalDescent.TiltDegrees(double.PositiveInfinity, MunG), 1e-12);
    }

    // Spec test 2, thrust factor.
    [Test]
    public void ThrustFactor_IsCosineOfTheError()
    {
        Assert.AreEqual(1.0, FinalDescent.ThrustFactor(0), 1e-12);
        Assert.AreEqual(Math.Cos(Math.PI / 6), FinalDescent.ThrustFactor(30), 1e-12);
        Assert.AreEqual(0.0, FinalDescent.ThrustFactor(90), 1e-12);
    }

    [Test]
    public void ThrustFactor_IsZeroBeyond90Degrees()
    {
        Assert.AreEqual(0.0, FinalDescent.ThrustFactor(120));
        Assert.AreEqual(0.0, FinalDescent.ThrustFactor(180));
        Assert.AreEqual(0.0, FinalDescent.ThrustFactor(double.NaN));
    }

    // Spec test 2, contact speed floor: max(v_td, 0.5).
    [Test]
    public void ContactSpeed_NeverBelowHalfMeterPerSecond()
    {
        Assert.AreEqual(0.5, FinalDescent.ContactSpeed(0), 1e-12);
        Assert.AreEqual(0.5, FinalDescent.ContactSpeed(0.3), 1e-12);
        Assert.AreEqual(2.5, FinalDescent.ContactSpeed(2.5), 1e-12);
        Assert.AreEqual(0.5, FinalDescent.ContactSpeed(double.NaN), 1e-12);
    }

    [Test]
    public void IsFinal_Below50Metres()
    {
        Assert.IsTrue(FinalDescent.IsFinal(49.9));
        Assert.IsFalse(FinalDescent.IsFinal(50));
        Assert.IsFalse(FinalDescent.IsFinal(double.NaN));
    }

    [Test]
    public void TheLeanFadesOutNearTheGround()
    {
        Assert.AreEqual(15, FinalDescent.TiltCap(50), 1e-12);
        Assert.AreEqual(15, FinalDescent.TiltCap(double.NaN), 1e-12);
        Assert.AreEqual(15, FinalDescent.TiltCap(30), 1e-12);
        Assert.AreEqual(8.5, FinalDescent.TiltCap(21), 1e-9);
        Assert.AreEqual(2, FinalDescent.TiltCap(12), 1e-12);
        Assert.AreEqual(2, FinalDescent.TiltCap(9.7), 1e-12);
    }

    [Test]
    public void ADriftNearTheGround_LeansLessThanHigherUp()
    {
        double high = FinalDescent.TiltDegrees(3.7, 9.81, 45);
        double low = FinalDescent.TiltDegrees(3.7, 9.81, 10);
        Assert.AreEqual(15, high, 1e-12);
        Assert.AreEqual(2, low, 1e-12);
        // A small drift is not made bigger by the cap.
        Assert.AreEqual(Math.Atan(0.1 / 9.81) * 180 / Math.PI, FinalDescent.TiltDegrees(0.1, 9.81, 10), 1e-12);
    }

    [Test]
    public void TheThrottleErrorKeepsBrakingFully_ButCatchesUpSlowlyWhenTooSlow()
    {
        Assert.AreEqual(3.0, FinalDescent.ThrottleError(3.0), 1e-12);
        Assert.AreEqual(0.0, FinalDescent.ThrottleError(0.0), 1e-12);
        Assert.AreEqual(-FinalDescent.MaxCatchUp, FinalDescent.ThrottleError(-2.0), 1e-12);
        Assert.AreEqual(-0.1, FinalDescent.ThrottleError(-0.1), 1e-12);
        Assert.AreEqual(0.0, FinalDescent.ThrottleError(double.NaN), 1e-12);
    }

    const double Contact = 9.7;

    [Test]
    public void TheProfileIsOneSteadyDeceleration_WithNoPlateau()
    {
        double end = FinalDescent.EndSpeedFor(2.5);
        Assert.AreEqual(1.0, end, 1e-12);
        double previous = double.MaxValue;
        for (double h = 60; h >= 0; h -= 0.25)
        {
            double v = FinalDescent.ProfileSpeed(h, Contact, end);
            Assert.LessOrEqual(v, previous + 1e-12, "the speed only goes down");
            previous = v;
        }
        double stop = FinalDescent.StopHeight(Contact);
        Assert.AreEqual(end, FinalDescent.ProfileSpeed(stop, Contact, end), 1e-9);
        Assert.AreEqual(end, FinalDescent.ProfileSpeed(Contact, Contact, end), 1e-9);
        // At 50 m: about 9.7 m/s, reached by braking at 1 m/s² over the 38 m above the stop height.
        Assert.AreEqual(1 + System.Math.Sqrt(2 * (50 - stop)), FinalDescent.ProfileSpeed(50, Contact, end), 1e-9);
    }

    [Test]
    public void AVesselFollowingTheProfileLandsSoftly()
    {
        // Point mass, thrust = hover + the profile's deceleration, from 50 m at the profile speed.
        double end = FinalDescent.EndSpeedFor(2.5), h = 50, v = FinalDescent.ProfileSpeed(50, Contact, end), g = 9.8, dt = 0.01;
        for (int i = 0; i < 4000 && h > Contact; i++)
        {
            double error = v - FinalDescent.ProfileSpeed(h, Contact, end);
            double a = g + FinalDescent.ThrottleError(error) + FinalDescent.ProfileDecel(h, Contact, error); // up
            v -= (a - g) * dt;
            h -= v * dt;
            Assert.Greater(v, 0.5, "never stops or climbs");
        }
        Assert.LessOrEqual(v, 1.6, "the contact is soft");
    }

    [Test]
    public void UnderTheProfile_TheDecelerationFadesOut_AndAtTheStopHeightItIsOff()
    {
        Assert.AreEqual(FinalDescent.DescentDecel, FinalDescent.ProfileDecel(30, Contact, 0.0), 1e-12);
        Assert.AreEqual(0, FinalDescent.ProfileDecel(30, Contact, -1.0), 1e-12);
        Assert.AreEqual(0.5 * FinalDescent.DescentDecel, FinalDescent.ProfileDecel(30, Contact, -0.5), 1e-12);
        Assert.AreEqual(0, FinalDescent.ProfileDecel(FinalDescent.StopHeight(Contact), Contact, 3.0), 1e-12);
        Assert.AreEqual(0, FinalDescent.ProfileDecel(double.NaN, Contact, 3.0), 1e-12);
    }
}
