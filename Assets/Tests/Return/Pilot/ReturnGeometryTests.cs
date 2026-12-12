using System;
using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

// R2.3: the along and cross offsets of the chosen place from the no-burn impact, from three positions on a sphere.
public class ReturnGeometryTests
{
    const double R = 600000;

    // On the equator (the x-y plane), longitude in degrees from the x axis, north towards +z.
    static Vec3 At(double latDeg, double lonDeg)
    {
        double la = latDeg * Math.PI / 180, lo = lonDeg * Math.PI / 180;
        return new Vec3(R * Math.Cos(la) * Math.Cos(lo), R * Math.Cos(la) * Math.Sin(lo), R * Math.Sin(la));
    }

    static double Arc(double deg) => R * deg * Math.PI / 180;

    [Test]
    public void PlaceDownrange_IsPositiveAlong_WithNoCross()
    {
        // Flying east along the equator: from lon 0 to an impact at lon 10, the place at lon 15.
        Assert.IsTrue(ReturnGeometry.AlongCross(At(0, 10), At(0, 15), At(0, 0), R, out double along, out double cross));
        Assert.AreEqual(Arc(5), along, 1.0);
        Assert.AreEqual(0, cross, 1.0);
    }

    [Test]
    public void PlaceUprange_IsNegativeAlong()
    {
        Assert.IsTrue(ReturnGeometry.AlongCross(At(0, 10), At(0, 4), At(0, 0), R, out double along, out double cross));
        Assert.AreEqual(-Arc(6), along, 1.0);
        Assert.AreEqual(0, cross, 1.0);
    }

    [Test]
    public void PlaceToTheSide_IsCross_AndMirroredSidesHaveOppositeSigns()
    {
        Assert.IsTrue(ReturnGeometry.AlongCross(At(0, 10), At(2, 10), At(0, 0), R, out double aN, out double cN));
        Assert.IsTrue(ReturnGeometry.AlongCross(At(0, 10), At(-2, 10), At(0, 0), R, out double aS, out double cS));
        Assert.AreEqual(0, aN, 1.0);
        Assert.AreEqual(0, aS, 1.0);
        Assert.AreEqual(Arc(2), Math.Abs(cN), 1.0);
        Assert.AreEqual(-cN, cS, 1e-6);
        Assert.AreNotEqual(Math.Sign(cN), Math.Sign(cS));
    }

    [Test]
    public void PlaceAtTheImpact_IsZero()
    {
        Assert.IsTrue(ReturnGeometry.AlongCross(At(1, 10), At(1, 10), At(0, 0), R, out double along, out double cross));
        Assert.AreEqual(0, along, 1e-6);
        Assert.AreEqual(0, cross, 1e-6);
    }

    [Test]
    public void TheDirectionOfFlight_ComesFromTheTravelStart_NotAFixedAxis()
    {
        // The same geometry flown northwards: the place 5 degrees further north is downrange.
        Assert.IsTrue(ReturnGeometry.AlongCross(At(10, 0), At(15, 0), At(0, 0), R, out double along, out double cross));
        Assert.AreEqual(Arc(5), along, 1.0);
        Assert.AreEqual(0, cross, 1.0);
    }

    [Test]
    public void LengthsOfTheInputsDoNotMatter_OnlyTheirDirections()
    {
        var b = At(0, 10) * 0.5;
        var c = At(0, 15) * 3;
        var a = At(0, 0) * 2;
        Assert.IsTrue(ReturnGeometry.AlongCross(b, c, a, R, out double along, out _));
        Assert.AreEqual(Arc(5), along, 1.0);
    }

    [Test]
    public void NoTrack_OrBadInput_IsRefused()
    {
        Assert.IsFalse(ReturnGeometry.AlongCross(At(0, 10), At(0, 15), At(0, 10), R, out double along, out double cross), "travel start = impact point");
        Assert.IsTrue(double.IsNaN(along) && double.IsNaN(cross));
        Assert.IsFalse(ReturnGeometry.AlongCross(At(0, 10), At(0, 15), At(0, 0), 0, out _, out _));
        Assert.IsFalse(ReturnGeometry.AlongCross(At(0, 10), At(0, 15), At(0, 0), double.NaN, out _, out _));
        Assert.IsFalse(ReturnGeometry.AlongCross(Vec3.Zero, At(0, 15), At(0, 0), R, out _, out _));
        Assert.IsFalse(ReturnGeometry.AlongCross(At(0, 10), new Vec3(double.NaN, 0, 0), At(0, 0), R, out _, out _));
    }

    [Test]
    public void PlaceOnTheOtherSideOfTheBody_IsHalfTheCircumference_Along()
    {
        Assert.IsTrue(ReturnGeometry.AlongCross(At(0, 10), At(0, 190), At(0, 0), R, out double along, out double cross));
        Assert.AreEqual(Math.PI * R, along, 1.0);
        Assert.AreEqual(0, cross, 1.0);
    }

    [Test]
    public void TheCaseDecision_FollowsTheSignOfAlong()
    {
        ReturnGeometry.AlongCross(At(0, 10), At(0, 4), At(0, 0), R, out double along, out double cross);
        Assert.AreEqual(ReturnCaseKind.Boostback, ReturnCase.Decide(along, cross).Kind);
        ReturnGeometry.AlongCross(At(0, 10), At(0, 10.01), At(0, 0), R, out along, out cross);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(along, cross).Kind);
        ReturnGeometry.AlongCross(At(0, 10), At(0, 20), At(0, 0), R, out along, out cross);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(along, cross).Kind);
    }
}
