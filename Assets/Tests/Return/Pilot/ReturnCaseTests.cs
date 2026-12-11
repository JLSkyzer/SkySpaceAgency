using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

// R2.1 lot B: the case choice (boostback / none / forward), its borders, the hysteresis, bad input.
public class ReturnCaseTests
{
    [Test]
    public void PlaceBehindTheImpact_IsABoostback()
    {
        var r = ReturnCase.Decide(-40000, 1000);
        Assert.AreEqual(ReturnCaseKind.Boostback, r.Kind);
        Assert.IsTrue(r.HasBoostPhase);
        Assert.AreEqual(-40000, r.AlongTrackMetres);
        Assert.AreEqual(1000, r.CrossTrackMetres);
        Assert.IsFalse(r.NeedsLateralCorrection);
        StringAssert.Contains("40.0 km behind", r.Reason);
    }

    [Test]
    public void PlaceBeyondTheBand_IsAForwardBurn()
    {
        var r = ReturnCase.Decide(25000, 0);
        Assert.AreEqual(ReturnCaseKind.Forward, r.Kind);
        Assert.IsTrue(r.HasBoostPhase);
        StringAssert.Contains("25.0 km beyond", r.Reason);
    }

    [TestCase(0.0)]
    [TestCase(2000.0)]
    [TestCase(-2000.0)]
    [TestCase(5000.0)]
    [TestCase(-5000.0)]
    public void PlaceInsideTheBand_NeedsNoBoostback(double along)
    {
        var r = ReturnCase.Decide(along, 0);
        Assert.AreEqual(ReturnCaseKind.None, r.Kind);
        Assert.IsFalse(r.HasBoostPhase);
        StringAssert.Contains("no boostback", r.Reason);
    }

    [TestCase(5000.5, ReturnCaseKind.Forward)]
    [TestCase(-5000.5, ReturnCaseKind.Boostback)]
    [TestCase(4999.5, ReturnCaseKind.None)]
    [TestCase(-4999.5, ReturnCaseKind.None)]
    public void TheBandBorderIsAtFiveKilometresByDefault(double along, ReturnCaseKind expected)
    {
        Assert.AreEqual(expected, ReturnCase.Decide(along, 0).Kind);
    }

    [Test]
    public void ACustomBandMovesTheBorder()
    {
        var s = new ReturnCaseSettings { NearBandMetres = 20000 };
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(15000, 0, default(ReturnCaseResult), s).Kind);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(21000, 0, default(ReturnCaseResult), s).Kind);
    }

    [Test]
    public void AZeroBandMakesEveryOffsetAForwardOrBoostback()
    {
        var s = new ReturnCaseSettings { NearBandMetres = 0, HysteresisMetres = 0 };
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(1, 0, default(ReturnCaseResult), s).Kind);
        Assert.AreEqual(ReturnCaseKind.Boostback, ReturnCase.Decide(-1, 0, default(ReturnCaseResult), s).Kind);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(0, 0, default(ReturnCaseResult), s).Kind);
    }

    // Hysteresis: from None the band is 5 km + 0.5 km, from the others 5 km - 0.5 km.

    [Test]
    public void FromNone_JustPastTheBorder_StaysNone()
    {
        var none = ReturnCase.Decide(0, 0);
        var r = ReturnCase.Decide(5300, 0, none, null);
        Assert.AreEqual(ReturnCaseKind.None, r.Kind);
        r = ReturnCase.Decide(-5300, 0, none, null);
        Assert.AreEqual(ReturnCaseKind.None, r.Kind);
    }

    [Test]
    public void FromNone_ClearlyPastTheBorder_Leaves()
    {
        var none = ReturnCase.Decide(0, 0);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(5600, 0, none, null).Kind);
        Assert.AreEqual(ReturnCaseKind.Boostback, ReturnCase.Decide(-5600, 0, none, null).Kind);
    }

    [Test]
    public void FromBoostback_JustInsideTheBorder_StaysBoostback()
    {
        var back = ReturnCase.Decide(-20000, 0);
        Assert.AreEqual(ReturnCaseKind.Boostback, ReturnCase.Decide(-4800, 0, back, null).Kind);
        Assert.AreEqual(ReturnCaseKind.Boostback, ReturnCase.Decide(-4500.5, 0, back, null).Kind);
    }

    [Test]
    public void FromBoostback_ClearlyInsideTheBand_BecomesNone()
    {
        var back = ReturnCase.Decide(-20000, 0);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(-4400, 0, back, null).Kind);
    }

    [Test]
    public void FromForward_JustInsideTheBorder_StaysForward()
    {
        var fwd = ReturnCase.Decide(20000, 0);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(4800, 0, fwd, null).Kind);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(4400, 0, fwd, null).Kind);
    }

    [Test]
    public void ABorderValueDoesNotFlipFlopBetweenCalls()
    {
        // The offset jitters around 5 km: once None, it stays None; once Forward, it stays Forward.
        double[] jitter = { 4980, 5030, 4990, 5040, 4970, 5020 };
        var state = ReturnCase.Decide(jitter[0], 0);
        var first = state.Kind;
        foreach (double a in jitter)
        {
            state = ReturnCase.Decide(a, 0, state, null);
            Assert.AreEqual(first, state.Kind, "flip-flop at " + a);
        }
        // Started from the far side: same stability.
        state = ReturnCase.Decide(30000, 0);
        foreach (double a in jitter)
        {
            state = ReturnCase.Decide(a, 0, state, null);
            Assert.AreEqual(ReturnCaseKind.Forward, state.Kind, "flip-flop at " + a);
        }
    }

    [Test]
    public void ZeroHysteresis_FollowsTheBorderExactly()
    {
        var s = new ReturnCaseSettings { HysteresisMetres = 0 };
        var none = ReturnCase.Decide(0, 0, default(ReturnCaseResult), s);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(5001, 0, none, s).Kind);
        var fwd = ReturnCase.Decide(9000, 0, none, s);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(4999, 0, fwd, s).Kind);
    }

    [Test]
    public void AHugeHysteresis_NeverGoesBelowZero()
    {
        var s = new ReturnCaseSettings { HysteresisMetres = 100000 };
        var fwd = ReturnCase.Decide(30000, 0, default(ReturnCaseResult), s);
        Assert.AreEqual(ReturnCaseKind.Forward, fwd.Kind);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(0, 0, fwd, s).Kind);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(1, 0, fwd, s).Kind);
    }

    // Cross-track.

    [Test]
    public void CrossTrackUnderTheLimit_NeedsNoLateralCorrection()
    {
        Assert.IsFalse(ReturnCase.Decide(-20000, 9000).NeedsLateralCorrection);
        Assert.IsFalse(ReturnCase.Decide(-20000, -9000).NeedsLateralCorrection);
    }

    [Test]
    public void CrossTrackOverTheLimit_NeedsALateralCorrection_WhateverTheCase()
    {
        foreach (double along in new[] { -40000.0, 0.0, 30000.0 })
        {
            var r = ReturnCase.Decide(along, 14200);
            Assert.IsTrue(r.NeedsLateralCorrection, "along " + along);
            StringAssert.Contains("14.2 km right", r.Reason);
            Assert.IsTrue(ReturnCase.Decide(along, -14200).Reason.Contains("14.2 km left"));
        }
    }

    [Test]
    public void LateralFlag_HasItsOwnHysteresis()
    {
        var off = ReturnCase.Decide(-20000, 9000);
        Assert.IsFalse(ReturnCase.Decide(-20000, 10300, off, null).NeedsLateralCorrection);
        Assert.IsTrue(ReturnCase.Decide(-20000, 10600, off, null).NeedsLateralCorrection);
        var on = ReturnCase.Decide(-20000, 12000);
        Assert.IsTrue(on.NeedsLateralCorrection);
        Assert.IsTrue(ReturnCase.Decide(-20000, 9700, on, null).NeedsLateralCorrection);
        Assert.IsFalse(ReturnCase.Decide(-20000, 9400, on, null).NeedsLateralCorrection);
    }

    [Test]
    public void ACustomCrossLimitIsUsed()
    {
        var s = new ReturnCaseSettings { CrossTrackLimitMetres = 2000 };
        Assert.IsTrue(ReturnCase.Decide(0, 3000, default(ReturnCaseResult), s).NeedsLateralCorrection);
    }

    // Bad input.

    [Test]
    public void BadNumbers_GiveInvalidAndNeverThrow()
    {
        double[] bad = { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
        foreach (double b in bad)
        {
            Assert.DoesNotThrow(() => ReturnCase.Decide(b, 0));
            Assert.AreEqual(ReturnCaseKind.Invalid, ReturnCase.Decide(b, 0).Kind);
            Assert.AreEqual(ReturnCaseKind.Invalid, ReturnCase.Decide(0, b).Kind);
            Assert.IsFalse(ReturnCase.Decide(0, b).IsValid);
            Assert.IsFalse(ReturnCase.Decide(0, b).HasBoostPhase);
            Assert.IsNotEmpty(ReturnCase.Decide(b, b).Reason);
        }
    }

    [Test]
    public void BadSettings_GiveInvalid()
    {
        var neg = new ReturnCaseSettings { NearBandMetres = -1 };
        var nan = new ReturnCaseSettings { HysteresisMetres = double.NaN };
        var inf = new ReturnCaseSettings { CrossTrackLimitMetres = double.PositiveInfinity };
        Assert.AreEqual(ReturnCaseKind.Invalid, ReturnCase.Decide(0, 0, default(ReturnCaseResult), neg).Kind);
        Assert.AreEqual(ReturnCaseKind.Invalid, ReturnCase.Decide(0, 0, default(ReturnCaseResult), nan).Kind);
        Assert.AreEqual(ReturnCaseKind.Invalid, ReturnCase.Decide(0, 0, default(ReturnCaseResult), inf).Kind);
    }

    [Test]
    public void AnInvalidPreviousIsTreatedAsNoPrevious()
    {
        var bad = ReturnCase.Decide(double.NaN, 0);
        Assert.AreEqual(ReturnCaseKind.Forward, ReturnCase.Decide(5300, 0, bad, null).Kind);
        Assert.AreEqual(ReturnCaseKind.None, ReturnCase.Decide(4900, 0, bad, null).Kind);
    }

    // Split.

    [Test]
    public void Split_AlongTheFlightDirection_AndRightIsPositive()
    {
        var up = new Vec3(0, 1, 0);
        var forward = new Vec3(1, 0, 0);
        // forward x up = +z is "right" in a right-handed frame.
        Assert.IsTrue(ReturnCase.Split(new Vec3(3000, 50, 0), forward, up, out double along, out double cross));
        Assert.AreEqual(3000, along, 1e-9);
        Assert.AreEqual(0, cross, 1e-9);
        Assert.IsTrue(ReturnCase.Split(new Vec3(-1000, 0, 400), forward, up, out along, out cross));
        Assert.AreEqual(-1000, along, 1e-9);
        Assert.AreEqual(400, cross, 1e-9);
    }

    [Test]
    public void Split_IgnoresTheVerticalPartOfTheFlightDirection()
    {
        var up = new Vec3(0, 1, 0);
        var climbing = new Vec3(300, 500, 0);
        Assert.IsTrue(ReturnCase.Split(new Vec3(1000, 0, 0), climbing, up, out double along, out double cross));
        Assert.AreEqual(1000, along, 1e-9);
        Assert.AreEqual(0, cross, 1e-9);
    }

    [Test]
    public void Split_BadInputReturnsFalse()
    {
        var up = new Vec3(0, 1, 0);
        Assert.IsFalse(ReturnCase.Split(new Vec3(double.NaN, 0, 0), new Vec3(1, 0, 0), up, out double a, out double c));
        Assert.IsTrue(double.IsNaN(a) && double.IsNaN(c));
        Assert.IsFalse(ReturnCase.Split(new Vec3(1, 0, 0), Vec3.Zero, up, out a, out c));
        Assert.IsFalse(ReturnCase.Split(new Vec3(1, 0, 0), new Vec3(0, 5, 0), up, out a, out c), "straight up has no horizontal direction");
        Assert.IsFalse(ReturnCase.Split(new Vec3(1, 0, 0), new Vec3(1, 0, 0), Vec3.Zero, out a, out c));
    }

    [Test]
    public void SplitThenDecide_EndToEnd()
    {
        var up = new Vec3(0, 1, 0);
        // Impact 60 km downrange of the launch site, place 5 km from the launch site: the place is 55 km behind the impact.
        Assert.IsTrue(ReturnCase.Split(new Vec3(-55000, 0, 1200), new Vec3(1, 0, 0), up, out double along, out double cross));
        var r = ReturnCase.Decide(along, cross);
        Assert.AreEqual(ReturnCaseKind.Boostback, r.Kind);
        Assert.IsFalse(r.NeedsLateralCorrection);
    }
}
