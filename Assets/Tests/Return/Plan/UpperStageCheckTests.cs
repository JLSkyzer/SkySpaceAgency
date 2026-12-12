using System;
using System.Collections.Generic;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;
using NUnit.Framework;

// R3.1: do the stages that stay pay for the rest of the ascent once the booster is cut?
public class UpperStageCheckTests
{
    static StageDv Stage(int stage, double dv) => new StageDv { Stage = stage, DeltaVVac = dv };

    static List<StageDv> Upper(params double[] dvs)
    {
        var list = new List<StageDv>();
        for (int i = 0; i < dvs.Length; i++) list.Add(Stage(dvs.Length - 1 - i, dvs[i]));
        return list;
    }

    // Kerbin, a stack at 30 km moving 1200 m/s inertial, 35 degrees above the horizon.
    static CutFlightState Cut() => new CutFlightState(3.5316e12, 600000, 630000, 1200, 35);

    [Test]
    public void AnUpperStackThatCoversTheGoalAndTheReserve_IsOk_WithItsSpare()
    {
        var r = UpperStageCheck.Check(Upper(2500, 600), 2800, 100);
        Assert.IsTrue(r.Computed);
        Assert.IsTrue(r.Ok, r.Text);
        Assert.AreEqual(3100.0, r.AvailableMps, 1e-9);
        Assert.AreEqual(2900.0, r.NeededMps, 1e-9);
        Assert.AreEqual(200.0, r.SpareMps, 1e-9);
        Assert.AreEqual(0.0, r.ShortfallMps, 0);
        Assert.IsNaN(r.ReachableApoapsisM);
        StringAssert.Contains("200 m/s spare", r.Text);
    }

    [Test]
    public void AnUpperStackThatFallsShort_IsNotOk_WithTheShortfall()
    {
        var r = UpperStageCheck.Check(Upper(2000), 2800, 100);
        Assert.IsTrue(r.Computed);
        Assert.IsFalse(r.Ok);
        Assert.AreEqual(900.0, r.ShortfallMps, 1e-9);
        Assert.AreEqual(0.0, r.SpareMps, 0);
        StringAssert.Contains("falls 900 m/s short", r.Text);
    }

    [Test]
    public void TheEdges_ExactlyEnoughIsOk_ZeroNeedIsOk_NoStagesFailsAnyNeed()
    {
        Assert.IsTrue(UpperStageCheck.Check(Upper(1000), 900, 100).Ok);
        Assert.IsFalse(UpperStageCheck.Check(Upper(1000), 900.5, 100).Ok);
        Assert.IsTrue(UpperStageCheck.Check(Upper(), 0, 0).Ok, "nothing to do, nothing needed");
        var none = UpperStageCheck.Check(Upper(), 100, 0);
        Assert.IsTrue(none.Computed);
        Assert.IsFalse(none.Ok);
        Assert.AreEqual(100.0, none.ShortfallMps, 1e-9);
    }

    [Test]
    public void ANegativeStageDv_CountsAsZero()
    {
        var r = UpperStageCheck.Check(Upper(-300, 1000), 900, 0);
        Assert.AreEqual(1000.0, r.AvailableMps, 1e-9);
        Assert.IsTrue(r.Ok);
    }

    [Test]
    public void BadNumbers_AreNotComputed_NotAnException()
    {
        Assert.IsFalse(UpperStageCheck.Check(null, 100, 0).Computed);
        Assert.IsFalse(UpperStageCheck.Check(Upper(1000), double.NaN, 0).Computed);
        Assert.IsFalse(UpperStageCheck.Check(Upper(1000), -1, 0).Computed);
        Assert.IsFalse(UpperStageCheck.Check(Upper(1000), double.PositiveInfinity, 0).Computed);
        Assert.IsFalse(UpperStageCheck.Check(Upper(1000), 100, double.NaN).Computed);
        Assert.IsFalse(UpperStageCheck.Check(Upper(1000), 100, -5).Computed);
        var nanStage = UpperStageCheck.Check(Upper(double.NaN, 1000), 100, 0);
        Assert.IsFalse(nanStage.Computed);
        Assert.IsFalse(nanStage.Ok);
        Assert.IsNotEmpty(nanStage.Text);
        Assert.IsNotEmpty(UpperStageCheck.Check(null, 100, 0).Text);
    }

    [Test]
    public void AShortStackWithACutState_GivesTheApoapsisItCouldReach()
    {
        var r = UpperStageCheck.Check(Upper(500), 2800, 100, Cut());
        Assert.IsFalse(r.Ok);
        Assert.AreEqual(UpperStageCheck.ApoapsisAfterDv(Cut(), 400), r.ReachableApoapsisM, 1e-6, "all but the reserve goes into the burn");
        Assert.Greater(r.ReachableApoapsisM, 0);
        StringAssert.Contains("apoapsis", r.Text);
        StringAssert.Contains("upper bound", r.Text);
    }

    [Test]
    public void ABadCutState_IsIgnored_ForTheEstimate()
    {
        var bad = new CutFlightState(3.5316e12, 600000, 590000, 1200, 35);   // below the surface
        var r = UpperStageCheck.Check(Upper(500), 2800, 100, bad);
        Assert.IsTrue(r.Computed);
        Assert.IsFalse(r.Ok);
        Assert.IsNaN(r.ReachableApoapsisM);
        StringAssert.DoesNotContain("apoapsis", r.Text);
    }

    [Test]
    public void ApoapsisAfterDv_MoreDvGivesAHigherApoapsis_AndMatchesAKnownCase()
    {
        double a0 = UpperStageCheck.ApoapsisAfterDv(Cut(), 0);
        double a1 = UpperStageCheck.ApoapsisAfterDv(Cut(), 500);
        double a2 = UpperStageCheck.ApoapsisAfterDv(Cut(), 1000);
        Assert.Less(a0, a1);
        Assert.Less(a1, a2);

        // A horizontal burn at the periapsis of a circular 100 km orbit, raised to an ellipse: vis-viva.
        var circular = new CutFlightState(3.5316e12, 600000, 700000, Math.Sqrt(3.5316e12 / 700000), 0);
        double v = Math.Sqrt(3.5316e12 / 700000);
        double dv = 200;
        double expected = 2.0 / (2.0 / 700000 - (v + dv) * (v + dv) / 3.5316e12) - 700000 - 600000;
        Assert.AreEqual(expected, UpperStageCheck.ApoapsisAfterDv(circular, dv), 1e-3);
        Assert.AreEqual(100000.0, UpperStageCheck.ApoapsisAfterDv(circular, 0), 1e-3, "no burn: the orbit stays circular");
    }

    [Test]
    public void ApoapsisAfterDv_EscapeIsInfinite_AndBadInputIsNaN()
    {
        var circular = new CutFlightState(3.5316e12, 600000, 700000, Math.Sqrt(3.5316e12 / 700000), 0);
        Assert.IsTrue(double.IsPositiveInfinity(UpperStageCheck.ApoapsisAfterDv(circular, 5000)));
        Assert.IsNaN(UpperStageCheck.ApoapsisAfterDv(Cut(), -1));
        Assert.IsNaN(UpperStageCheck.ApoapsisAfterDv(Cut(), double.NaN));
        Assert.IsNaN(UpperStageCheck.ApoapsisAfterDv(default(CutFlightState), 100));
        Assert.IsNaN(UpperStageCheck.ApoapsisAfterDv(new CutFlightState(3.5316e12, 600000, 630000, double.NaN, 35), 100));
        Assert.IsFalse(default(CutFlightState).IsValid);
        Assert.IsTrue(Cut().IsValid);
    }

    [Test]
    public void TheEscapingBurn_IsSaidInTheText()
    {
        var circular = new CutFlightState(3.5316e12, 600000, 700000, Math.Sqrt(3.5316e12 / 700000), 0);
        var r = UpperStageCheck.Check(Upper(6000), 9000, 0, circular);
        Assert.IsFalse(r.Ok);
        Assert.IsTrue(double.IsPositiveInfinity(r.ReachableApoapsisM));
        StringAssert.Contains("escape", r.Text);
    }
}
