using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

// R2.3: the safety gate of the Return pilot. The throttle may only be above 0 when the read of this cycle says the upper
// stage is out of the way of the planned burn (every check passes) or that nothing is near.
public class ReturnGateTests
{
    static readonly Vec3 Plume = new Vec3(0, 0, 1);

    static ClearanceResult Evaluate(Vec3 relPosition, Vec3 relVelocity) =>
        ClearanceCheck.Evaluate(relPosition, relVelocity, Plume, ReturnGate.FireParams(new ClearanceParams(), new GateParams()));

    static ClearanceResult AllPass() => Evaluate(new Vec3(0, 0, 300), Vec3.Zero);

    [Test]
    public void TheHelpers_BuildWhatTheTestsNeed()
    {
        Assert.IsTrue(AllPass().AllPass);
        Assert.IsFalse(Evaluate(new Vec3(0, 0, 70), Vec3.Zero).AllPass, "70 m straight in the plume");
        Assert.IsFalse(Evaluate(new Vec3(50, 0, 0), Vec3.Zero).AllPass, "50 m is under the minimum distance");
    }

    [Test]
    public void FlipPush_OnlyWithTheStageFarAndNotOnACollisionPath()
    {
        // Straight in the plume of the planned burn: the flip push does not judge a cone, only the distance.
        Assert.IsTrue(ReturnGate.Flip(GateRead.Found, Evaluate(new Vec3(0, 0, 300), Vec3.Zero), 0.1).Open);
        Assert.IsTrue(ReturnGate.Flip(GateRead.Found, Evaluate(new Vec3(300, 0, 0), Vec3.Zero), 0.1).Open);
        Assert.IsFalse(ReturnGate.Flip(GateRead.Found, Evaluate(new Vec3(120, 0, 0), Vec3.Zero), 0.1).Open, "under the standoff");
        var closing = Evaluate(new Vec3(200, 0, 0), new Vec3(-30, 0, 0));
        Assert.IsFalse(ReturnGate.Flip(GateRead.Found, closing, 0.1).Open, "on a collision path");
        Assert.IsTrue(ReturnGate.Flip(GateRead.NothingNearby, null, 0.1).Open);
    }

    [Test]
    public void FlipPush_NeverOnAFailedStaleOrUnevaluatedRead()
    {
        Assert.IsFalse(ReturnGate.Flip(GateRead.Failed, AllPass(), 0).Open);
        Assert.IsFalse(ReturnGate.Flip(GateRead.Found, AllPass(), 0.6).Open);
        Assert.IsFalse(ReturnGate.Flip(GateRead.Found, AllPass(), double.NaN).Open);
        Assert.IsFalse(ReturnGate.Flip(GateRead.NothingNearby, null, 2.0).Open);
        Assert.IsFalse(ReturnGate.Flip(GateRead.Found, null, 0.1).Open);
    }

    [Test]
    public void FailedRead_NeverFires()
    {
        Assert.IsFalse(ReturnGate.Fire(GateRead.Failed, AllPass(), 0, 0).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Failed, null, 0, 0).Open);
    }

    [Test]
    public void FoundAllPass_FreshAndSteady_Fires()
    {
        var d = ReturnGate.Fire(GateRead.Found, AllPass(), 0.1, 1.0);
        Assert.IsTrue(d.Open, d.Reason);
    }

    [Test]
    public void FoundWithACheckFailing_NeverFires_AndSaysWhy()
    {
        var r = Evaluate(new Vec3(0, 0, 70), Vec3.Zero);
        var d = ReturnGate.Fire(GateRead.Found, r, 0.1, 0);
        Assert.IsFalse(d.Open);
        Assert.IsNotEmpty(d.Reason);
    }

    [Test]
    public void StaleRead_NeverFires_EvenWhenEverythingPasses()
    {
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), 0.6, 0).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.NothingNearby, null, 2.0, 0).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), double.NaN, 0).Open, "unknown age");
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), -0.1, 0).Open, "a read from the future is not trusted");
    }

    [Test]
    public void ReadAgeBorder_IsHalfASecond()
    {
        Assert.IsTrue(ReturnGate.Fire(GateRead.Found, AllPass(), 0.5, 0).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), 0.51, 0).Open);
    }

    [Test]
    public void BurnDirectionThatMovedSinceTheRead_ShutsTheGate()
    {
        Assert.IsTrue(ReturnGate.Fire(GateRead.Found, AllPass(), 0.1, 5.0).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), 0.1, 5.5).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), 0.1, double.NaN).Open, "unknown drift is stale");
    }

    [Test]
    public void NothingNearby_Fires_WhenFresh_AndDirectionDoesNotMatter()
    {
        Assert.IsTrue(ReturnGate.Fire(GateRead.NothingNearby, null, 0.1, double.NaN).Open);
    }

    [Test]
    public void BadInputResult_NeverFires()
    {
        var bad = ClearanceCheck.Evaluate(new Vec3(double.NaN, 0, 0), Vec3.Zero, Plume);
        Assert.IsTrue(bad.BadInput);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, bad, 0.1, 0).Open);
    }

    [Test]
    public void FoundWithoutAResult_NeverFires()
    {
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, null, 0.1, 0).Open);
    }

    [Test]
    public void InvalidGateParams_FallBackToTheDefaults()
    {
        var broken = new GateParams { MaxReadAgeSeconds = double.NaN };
        Assert.IsFalse(broken.IsValid);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, AllPass(), 0.6, 0, broken).Open);
        Assert.IsTrue(ReturnGate.Fire(GateRead.Found, AllPass(), 0.1, 0, broken).Open);
    }

    [Test]
    public void PlumeError_ShutsTheGate_WhenTheEnginesPointAwayFromThePlan()
    {
        var ok = new ClearanceResult { DistanceOk = true, ConeOk = true, PathOk = true };
        Assert.IsTrue(ReturnGate.Fire(GateRead.NothingNearby, null, 0.1, 0, null, 10).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.NothingNearby, null, 0.1, 0, null, 25).Open);
        Assert.IsFalse(ReturnGate.Fire(GateRead.Found, ok, 0.1, 0, null, 25).Open);
        // unknown (NaN) is ignored: the burn controller checks the attitude itself
        Assert.IsTrue(ReturnGate.Fire(GateRead.NothingNearby, null, 0.1, 0, null, double.NaN).Open);
        StringAssert.Contains("attitude", ReturnGate.Fire(GateRead.NothingNearby, null, 0.1, 0, null, 25).Reason);
    }

    [Test]
    public void FireParams_WidenTheCone_ByTheAttitudeMargin_AndCapIt()
    {
        var p = ReturnGate.FireParams(new ClearanceParams(), new GateParams());
        Assert.AreEqual(40.0, p.PlumeHalfAngleDeg, 1e-9); // 20 + 15 (attitude) + 5 (direction drift)
        Assert.AreEqual(60.0, p.MinDistance, 1e-9);
        var wide = ReturnGate.FireParams(new ClearanceParams { PlumeHalfAngleDeg = 170 }, new GateParams());
        Assert.AreEqual(179.0, wide.PlumeHalfAngleDeg, 1e-9);
        Assert.IsNull(wide.Problem());
    }

    [Test]
    public void WidenedCone_CatchesAStageThatTheNormalConeMisses()
    {
        // 30 degrees off the plume axis at 70 m: outside the normal 20 degree cone, inside the widened 35 degree one.
        double a = 30 * System.Math.PI / 180;
        var rel = new Vec3(70 * System.Math.Sin(a), 0, 70 * System.Math.Cos(a));
        Assert.IsTrue(ClearanceCheck.Evaluate(rel, Vec3.Zero, Plume, new ClearanceParams()).ConeOk);
        Assert.IsFalse(Evaluate(rel, Vec3.Zero).ConeOk);
    }

    [Test]
    public void Rotate_WithABurnAhead_IsTheFireRule()
    {
        var r = Evaluate(new Vec3(0, 0, 70), Vec3.Zero);
        Assert.IsFalse(ReturnGate.Rotate(true, GateRead.Found, r, 0.1, 0).Open);
        Assert.IsTrue(ReturnGate.Rotate(true, GateRead.Found, AllPass(), 0.1, 0).Open);
        Assert.IsFalse(ReturnGate.Rotate(true, GateRead.Found, AllPass(), 0.1, 30).Open);
    }

    [Test]
    public void Rotate_WithoutABurn_IgnoresTheCone_ButNotDistanceOrPathOrFreshness()
    {
        var inCone = Evaluate(new Vec3(0, 0, 70), Vec3.Zero);
        Assert.IsFalse(inCone.ConeOk);
        Assert.IsTrue(inCone.DistanceOk && inCone.PathOk);
        Assert.IsTrue(ReturnGate.Rotate(false, GateRead.Found, inCone, 0.1, double.NaN).Open);

        var close = Evaluate(new Vec3(50, 0, 0), Vec3.Zero);
        Assert.IsFalse(ReturnGate.Rotate(false, GateRead.Found, close, 0.1, 0).Open);
        Assert.IsFalse(ReturnGate.Rotate(false, GateRead.Failed, null, 0.1, 0).Open);
        Assert.IsFalse(ReturnGate.Rotate(false, GateRead.Found, AllPass(), 1.0, 0).Open);
        Assert.IsTrue(ReturnGate.Rotate(false, GateRead.NothingNearby, null, 0.1, 0).Open);
    }

    [Test]
    public void Rotate_WithoutABurn_ClosesOnACollisionPath()
    {
        // 300 m away, closing at 60 m/s straight at the booster: the path check fails inside the 12 s horizon.
        var r = Evaluate(new Vec3(0, 0, 300), new Vec3(0, 0, -60));
        Assert.IsFalse(r.PathOk);
        Assert.IsFalse(ReturnGate.Rotate(false, GateRead.Found, r, 0.1, 0).Open);
    }
}
