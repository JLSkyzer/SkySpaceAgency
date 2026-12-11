using System;
using System.Collections.Generic;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Pilot.Game;
using NUnit.Framework;

// R2.2 lot F: the ray fan geometry and the "[Return] surface:" line of the probe's game glue (no game type).
public class SurfaceProbeGeometryTests
{
    // ---- ring offsets ----

    [Test]
    public void Ring_DefaultNine_IsCentreAndEightOnTheRing()
    {
        var o = SurfaceProbeGeometry.RingOffsets(SurfaceProbeGeometry.DefaultRayCount, 4.0);
        Assert.AreEqual(9, o.Length);
        Assert.IsTrue(o[0].IsCentre);
        for (int i = 1; i < o.Length; i++)
            Assert.AreEqual(4.0, Math.Sqrt(o[i].X * o[i].X + o[i].Z * o[i].Z), 1e-9);
        Assert.AreEqual(4.0, o[1].X, 1e-9);
        Assert.AreEqual(0.0, o[1].Z, 1e-9);
    }

    [Test]
    public void Ring_IsEvenlySpaced()
    {
        var o = SurfaceProbeGeometry.RingOffsets(5, 2.0); // four on the ring: 0, 90, 180, 270 degrees
        Assert.AreEqual(5, o.Length);
        Assert.AreEqual(0.0, o[2].X, 1e-9);
        Assert.AreEqual(2.0, o[2].Z, 1e-9);
        Assert.AreEqual(-2.0, o[3].X, 1e-9);
        Assert.AreEqual(-2.0, o[4].Z, 1e-9);
    }

    [TestCase(1, 4.0)]
    [TestCase(0, 4.0)]
    [TestCase(-3, 4.0)]
    [TestCase(9, 0.0)]
    [TestCase(9, -1.0)]
    [TestCase(9, double.NaN)]
    [TestCase(9, double.PositiveInfinity)]
    public void Ring_Degenerate_IsTheCentreAlone(int count, double radius)
    {
        var o = SurfaceProbeGeometry.RingOffsets(count, radius);
        Assert.AreEqual(1, o.Length);
        Assert.IsTrue(o[0].IsCentre);
    }

    [Test]
    public void Ring_TwoRays_IsCentreAndOne()
    {
        var o = SurfaceProbeGeometry.RingOffsets(2, 3.0);
        Assert.AreEqual(2, o.Length);
        Assert.AreEqual(3.0, o[1].X, 1e-9);
    }

    // ---- lateral basis ----

    [TestCase(0, -1, 0)]
    [TestCase(1, 0, 0)]
    [TestCase(0, 0, 1)]
    [TestCase(0.3, -0.8, 0.52)]
    [TestCase(-5e5, 2e5, -6e5)]
    public void Basis_IsOrthonormalAndPerpendicularToDown(double x, double y, double z)
    {
        var down = new Vec3(x, y, z);
        Assert.IsTrue(SurfaceProbeGeometry.LateralBasis(down, out Vec3 right, out Vec3 forward));
        var d = down.Normalized;
        Assert.AreEqual(1.0, right.Length, 1e-9);
        Assert.AreEqual(1.0, forward.Length, 1e-9);
        Assert.AreEqual(0.0, Vec3.Dot(right, forward), 1e-9);
        Assert.AreEqual(0.0, Vec3.Dot(right, d), 1e-9);
        Assert.AreEqual(0.0, Vec3.Dot(forward, d), 1e-9);
    }

    [Test]
    public void Basis_NoDirection_Fails()
    {
        Assert.IsFalse(SurfaceProbeGeometry.LateralBasis(Vec3.Zero, out _, out _));
        Assert.IsFalse(SurfaceProbeGeometry.LateralBasis(new Vec3(double.NaN, 0, 1), out _, out _));
    }

    [Test]
    public void Origin_StaysInThePlanePerpendicularToDown()
    {
        var down = new Vec3(0.2, -0.9, 0.4);
        SurfaceProbeGeometry.LateralBasis(down, out Vec3 right, out Vec3 forward);
        var reference = new Vec3(10, 20, 30);
        foreach (RayOffset off in SurfaceProbeGeometry.RingOffsets(9, 4.0))
        {
            Vec3 o = SurfaceProbeGeometry.Origin(reference, right, forward, off);
            Vec3 shift = o - reference;
            Assert.AreEqual(0.0, Vec3.Dot(shift, down.Normalized), 1e-9);
            Assert.AreEqual(Math.Sqrt(off.X * off.X + off.Z * off.Z), shift.Length, 1e-9);
        }
    }

    // ---- hit distance to height ----

    [Test]
    public void HitHeight_StraightDown_IsTheDistance() => Assert.AreEqual(12.5, SurfaceProbeGeometry.HitHeight(12.5));

    [Test]
    public void HitHeight_TiltedRay_IsTheVerticalComponent()
    {
        Assert.AreEqual(50.0, SurfaceProbeGeometry.HitHeight(100.0, 60.0), 1e-9);
        Assert.AreEqual(100.0 / Math.Sqrt(2), SurfaceProbeGeometry.HitHeight(100.0, 45.0), 1e-9);
        Assert.AreEqual(50.0, SurfaceProbeGeometry.HitHeight(100.0, -60.0), 1e-9);
    }

    [TestCase(-1.0, 0.0)]
    [TestCase(double.NaN, 0.0)]
    [TestCase(double.PositiveInfinity, 0.0)]
    [TestCase(10.0, 90.0)]
    [TestCase(10.0, 120.0)]
    [TestCase(10.0, double.NaN)]
    public void HitHeight_BadInput_IsNaN(double distance, double tilt) =>
        Assert.IsTrue(double.IsNaN(SurfaceProbeGeometry.HitHeight(distance, tilt)));

    [Test]
    public void HitHeight_ZeroDistance_IsZero() => Assert.AreEqual(0.0, SurfaceProbeGeometry.HitHeight(0.0));

    // ---- log throttle ----

    [Test]
    public void Throttle_FirstCallIsDue_ThenOncePerInterval()
    {
        var t = new LogThrottle(2.0);
        Assert.IsTrue(t.Due(100.0));
        Assert.IsFalse(t.Due(100.5));
        Assert.IsFalse(t.Due(101.99));
        Assert.IsTrue(t.Due(102.0));
        Assert.IsFalse(t.Due(103.0));
    }

    [Test]
    public void Throttle_ClockGoingBackwards_IsDue()
    {
        var t = new LogThrottle(2.0);
        Assert.IsTrue(t.Due(500.0));
        Assert.IsTrue(t.Due(3.0));
    }

    [Test]
    public void Throttle_ResetMakesTheNextCallDue()
    {
        var t = new LogThrottle(2.0);
        t.Due(10.0);
        t.Reset();
        Assert.IsTrue(t.Due(10.1));
    }

    [Test]
    public void Throttle_NaNClock_IsNeverDue()
    {
        var t = new LogThrottle(2.0);
        Assert.IsFalse(t.Due(double.NaN));
        Assert.IsTrue(t.Due(1.0));
    }

    [Test]
    public void Throttle_ZeroOrBadInterval_AlwaysDue()
    {
        var zero = new LogThrottle(0.0);
        Assert.IsTrue(zero.Due(1.0));
        Assert.IsTrue(zero.Due(1.0));
        var bad = new LogThrottle(double.NaN);
        Assert.IsTrue(bad.Due(1.0));
        Assert.IsTrue(bad.Due(1.1));
    }

    // ---- the log line ----

    static List<RaySample> Deck() => new List<RaySample>
    {
        RaySample.Hit(0, 0, 24.1, "Deck@L9"),
        RaySample.Hit(4, 0, 24.2, "Deck@L9"),
        RaySample.Own(0, 4, 3.2, "Leg@L0"),
        RaySample.Miss(-4, 0),
        RaySample.Hit(0, -4, 31.0, "Sea@L28"),
    };

    [Test]
    public void Line_ShowsRaysAndGameReadingsSideBySide()
    {
        var rays = Deck();
        var game = new SurfaceReadings(scenery: 31.0, surface: 31.0, ground: 31.0);
        var result = SurfaceProbe.Evaluate(rays, game);
        string line = SurfaceProbeLine.Format("Return", rays, game, 31.5, 120.0, result);

        StringAssert.StartsWith("[Return] surface: Return: rays [", line);
        StringAssert.Contains("c 24.1 'Deck@L9'", line);
        StringAssert.Contains("(4,0) 24.2 'Deck@L9'", line);
        StringAssert.Contains("(0,4) own 3.2 'Leg@L0'", line);
        StringAssert.Contains("(-4,0) --", line);
        StringAssert.Contains("] game [scenery 31.0, surface 31.0, ground 31.0, terrain 31.5, sea 120.0]", line);
        StringAssert.Contains(" -> 24.1 m from rays, confidence ", line);
        StringAssert.Contains(result.Reason, line);
    }

    [Test]
    public void Line_UnreadableValues_ArePrintedAsNotAvailable()
    {
        var rays = new List<RaySample> { RaySample.Miss(0, 0) };
        var result = SurfaceProbe.Evaluate(rays, SurfaceReadings.None);
        string line = SurfaceProbeLine.Format(null, rays, SurfaceReadings.None, double.NaN, double.NaN, result);

        StringAssert.StartsWith("[Return] surface: rays [c --] ", line);
        StringAssert.Contains("game [scenery n/a, surface n/a, ground n/a, terrain n/a, sea n/a]", line);
        StringAssert.Contains(" -> n/a m from none, confidence none", line);
    }

    [Test]
    public void Line_NullInputs_DoNotThrow()
    {
        string line = null;
        Assert.DoesNotThrow(() => line = SurfaceProbeLine.Format("", null, null, double.NaN, double.NaN, null));
        StringAssert.Contains("rays []", line);
        StringAssert.Contains("scenery n/a", line);
    }

    [Test]
    public void Line_LabelOfAMissIsNotPrinted()
    {
        Assert.AreEqual("(1,2) --", SurfaceProbeLine.Ray(RaySample.Miss(1, 2)));
        Assert.AreEqual("c own --", SurfaceProbeLine.Ray(new RaySample(0, 0, double.NaN, true, "x")));
    }
}
