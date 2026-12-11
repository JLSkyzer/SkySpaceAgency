using System;
using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

// R2.1 slice 1: the separation clearance checks. Booster frame; the plume goes along -Y (engines at the bottom),
// so an upper stage straight above (+Y) is as far from the plume as it gets.
public class ClearanceTests
{
    static readonly Vec3 Plume = new Vec3(0, -1, 0);
    static readonly Vec3 Still = Vec3.Zero;

    static ClearanceParams P() => new ClearanceParams();

    static ClearanceResult Run(Vec3 pos, Vec3 vel, ClearanceParams p = null, Vec3? acc = null) =>
        ClearanceCheck.Evaluate(pos, vel, Plume, p ?? P(), acc);

    // ---- defaults ----

    [Test]
    public void Defaults_AreTheRoadmapValues()
    {
        var p = P();
        Assert.AreEqual(60.0, p.MinDistance);
        Assert.AreEqual(20.0, p.PlumeHalfAngleDeg);
        Assert.AreEqual(80.0, p.PlumeRange);
        Assert.AreEqual(40.0, p.KeepOutRadius);
        Assert.AreEqual(12.0, p.Horizon);
        Assert.AreEqual(0.25, p.Step);
        Assert.AreEqual(0.0, p.IgnitionDelay);
        Assert.IsNull(p.Problem());
    }

    [Test]
    public void NullParameters_UseTheDefaults()
    {
        var r = ClearanceCheck.Evaluate(new Vec3(0, 100, 0), Still, Plume);
        Assert.IsTrue(r.AllPass, r.Reason);
        Assert.AreEqual(60.0, r.MinDistance);
        Assert.AreEqual(100.0, r.Distance, 1e-9);
    }

    // ---- check 1: distance ----

    [Test]
    public void Distance_FarEnoughPasses()
    {
        var r = Run(new Vec3(0, 100, 0), Still);
        Assert.IsTrue(r.DistanceOk);
        Assert.IsTrue(r.AllPass, r.Reason);
        Assert.IsNull(r.Reason);
        Assert.IsFalse(r.BadInput);
    }

    [Test]
    public void Distance_TooCloseFailsWithNumbers()
    {
        var r = Run(new Vec3(0, 50, 0), Still);
        Assert.IsFalse(r.DistanceOk);
        Assert.IsFalse(r.AllPass);
        Assert.AreEqual(50.0, r.Distance, 1e-9);
        StringAssert.Contains("too close", r.Reason);
        StringAssert.Contains("50", r.Reason);
        StringAssert.Contains("60", r.Reason);
    }

    [Test]
    public void Distance_ExactlyTheMinimumPasses_JustUnderFails()
    {
        Assert.IsTrue(Run(new Vec3(0, 60, 0), Still).DistanceOk);
        Assert.IsFalse(Run(new Vec3(0, 59.999, 0), Still).DistanceOk);
    }

    [Test]
    public void Distance_MinDistanceIsAParameter()
    {
        var p = P(); p.MinDistance = 150;
        Assert.IsFalse(Run(new Vec3(0, 100, 0), Still, p).DistanceOk);
        p.MinDistance = 90;
        Assert.IsTrue(Run(new Vec3(0, 100, 0), Still, p).DistanceOk);
    }

    // ---- check 2: plume cone ----

    [Test]
    public void Cone_StraightBehindTheBoosterInRangeFails()
    {
        // 70 m down the plume axis: far enough (check 1), inside the cone and the range.
        var r = Run(new Vec3(0, -70, 0), Still);
        Assert.IsTrue(r.DistanceOk);
        Assert.IsFalse(r.ConeOk);
        Assert.IsFalse(r.ConeOkNow);
        Assert.AreEqual(0.0, r.ConeAngleNowDeg, 1e-9);
        Assert.IsFalse(r.AllPass);
        StringAssert.Contains("plume cone", r.Reason);
        StringAssert.Contains("now", r.Reason);
    }

    [Test]
    public void Cone_BeyondThePlumeRangePasses()
    {
        var r = Run(new Vec3(0, -81, 0), Still);
        Assert.IsTrue(r.ConeOk, "81 m down the axis is beyond the 80 m range");
        Assert.IsTrue(r.AllPass, r.Reason);
    }

    [Test]
    public void Cone_RangeBoundaryIsInside()
    {
        Assert.IsFalse(Run(new Vec3(0, -80, 0), Still).ConeOk, "exactly at the range still counts as inside");
        Assert.IsTrue(Run(new Vec3(0, -80.001, 0), Still).ConeOk);
    }

    [Test]
    public void Cone_OutsideTheAngleButInRangePasses()
    {
        // 70 m away at 45 deg off the axis.
        double a = 45 * Math.PI / 180;
        var pos = new Vec3(70 * Math.Sin(a), -70 * Math.Cos(a), 0);
        var r = Run(pos, Still);
        Assert.IsTrue(r.ConeOk, r.Reason);
        Assert.AreEqual(45.0, r.ConeAngleNowDeg, 1e-6);
        Assert.IsTrue(r.AllPass, r.Reason);
    }

    [Test]
    public void Cone_AngleBoundary()
    {
        // 70 m away at exactly the half angle (inside, conservative) and just beyond it.
        double half = 20 * Math.PI / 180;
        var on = new Vec3(70 * Math.Sin(half), -70 * Math.Cos(half), 0);
        Assert.IsFalse(Run(on, Still).ConeOk, "exactly the half angle counts as inside the cone");
        double wider = 20.01 * Math.PI / 180;
        var off = new Vec3(70 * Math.Sin(wider), -70 * Math.Cos(wider), 0);
        Assert.IsTrue(Run(off, Still).ConeOk);
    }

    [Test]
    public void Cone_HalfAngleIsAParameter()
    {
        double a = 30 * Math.PI / 180;
        var pos = new Vec3(70 * Math.Sin(a), -70 * Math.Cos(a), 0);
        Assert.IsTrue(Run(pos, Still).ConeOk);
        var p = P(); p.PlumeHalfAngleDeg = 35;
        Assert.IsFalse(Run(pos, Still, p).ConeOk);
    }

    [Test]
    public void Cone_PlumeDirectionNeedNotBeUnit()
    {
        var r = ClearanceCheck.Evaluate(new Vec3(0, -70, 0), Still, new Vec3(0, -5, 0), P());
        Assert.IsFalse(r.ConeOk);
        Assert.AreEqual(0.0, r.ConeAngleNowDeg, 1e-9);
    }

    [Test]
    public void Cone_AtIgnitionTimeFailsWhenTheStageDriftsIntoTheCone()
    {
        // Now 100 m to the side (outside the cone), moving towards the axis at 10 m/s, 70 m down.
        // At ignition in 9 s it is at x = 10, y = -70: angle about 8 deg, inside.
        var pos = new Vec3(100, -70, 0);
        var vel = new Vec3(-10, 0, 0);
        var now = Run(pos, vel);
        Assert.IsTrue(now.ConeOkNow);
        var p = P(); p.IgnitionDelay = 9; p.KeepOutRadius = 0; // isolate check 2
        var r = Run(pos, vel, p);
        Assert.IsTrue(r.ConeOkNow);
        Assert.IsFalse(r.ConeOkAtIgnition);
        Assert.IsFalse(r.ConeOk);
        Assert.IsFalse(r.AllPass);
        Assert.Less(r.ConeAngleAtIgnitionDeg, 20.0);
        Assert.AreEqual(Math.Sqrt(10 * 10 + 70 * 70), r.DistanceAtIgnition, 1e-9);
        StringAssert.Contains("at ignition", r.Reason);
    }

    [Test]
    public void Cone_AtIgnitionTimeUsesTheAcceleration()
    {
        // Still now, 3 m/s^2 towards the axis: after 4 s it has moved 24 m from x = 40, 70 m down: x = 16, still outside?
        // angle = atan(16/70) = 12.9 deg, inside.
        var pos = new Vec3(40, -70, 0);
        var acc = new Vec3(-3, 0, 0);
        var p = P(); p.IgnitionDelay = 4; p.KeepOutRadius = 0; p.MinDistance = 0;
        var r = Run(pos, Still, p, acc);
        Assert.IsTrue(r.ConeOkNow);
        Assert.IsFalse(r.ConeOkAtIgnition);
        // The same without the acceleration stays outside.
        Assert.IsTrue(Run(pos, Still, p).ConeOkAtIgnition);
    }

    [Test]
    public void Cone_IgnitionPositionBeyondRangePasses()
    {
        // In the cone and in range now, drifting away along the axis; at ignition it is beyond the range.
        var pos = new Vec3(0, -70, 0);
        var vel = new Vec3(0, -5, 0);
        var p = P(); p.IgnitionDelay = 4; p.KeepOutRadius = 0;
        var r = Run(pos, vel, p);
        Assert.IsFalse(r.ConeOkNow, "still in the cone now");
        Assert.IsTrue(r.ConeOkAtIgnition, "90 m at ignition is beyond the 80 m range");
    }

    [Test]
    public void Cone_OnTopOfTheBoosterFails()
    {
        var r = Run(Vec3.Zero, Still);
        Assert.IsFalse(r.DistanceOk);
        Assert.IsFalse(r.ConeOk);
        Assert.IsFalse(r.AllPass);
        Assert.IsFalse(r.BadInput);
        Assert.IsTrue(double.IsNaN(r.ConeAngleNowDeg));
    }

    // ---- check 3: predicted path ----

    [Test]
    public void Path_DriftingApartPasses()
    {
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, 5, 0));
        Assert.IsTrue(r.PathOk);
        Assert.AreEqual(100.0, r.ClosestApproach, 1e-9);
        Assert.AreEqual(0.0, r.ClosestApproachTime, 1e-9);
        Assert.IsTrue(r.AllPass, r.Reason);
    }

    [Test]
    public void Path_ApproachingStageFailsWithClosestApproachAndTime()
    {
        // 100 m above, closing at 10 m/s along Y: reaches 0 m (collision) at t = 10 s, inside the 12 s horizon.
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -10, 0));
        Assert.IsTrue(r.DistanceOk);
        Assert.IsTrue(r.ConeOk);
        Assert.IsFalse(r.PathOk);
        Assert.AreEqual(0.0, r.ClosestApproach, 1e-3);
        Assert.AreEqual(10.0, r.ClosestApproachTime, 1e-3);
        Assert.IsFalse(r.AllPass);
        StringAssert.Contains("predicted path", r.Reason);
        StringAssert.Contains("10", r.Reason);
    }

    [Test]
    public void Path_ClosestApproachIsBetweenSamples()
    {
        // Passes the booster at 30 m abeam at t = 5.1 s (not a multiple of the 0.25 s step).
        var pos = new Vec3(30, 51, 0);
        var vel = new Vec3(0, -10, 0);
        var r = Run(pos, vel);
        Assert.AreEqual(30.0, r.ClosestApproach, 1e-6);
        Assert.AreEqual(5.1, r.ClosestApproachTime, 1e-5);
        Assert.IsFalse(r.PathOk);
    }

    [Test]
    public void Path_FlybyJustOutsideTheKeepOutRadiusPasses()
    {
        var r = Run(new Vec3(41, 100, 0), new Vec3(0, -10, 0));
        Assert.AreEqual(41.0, r.ClosestApproach, 1e-6);
        Assert.IsTrue(r.PathOk);
    }

    [Test]
    public void Path_KeepOutBoundary()
    {
        // Abeam distance exactly 40 passes (>=), 39.9 fails.
        Assert.IsTrue(Run(new Vec3(40, 100, 0), new Vec3(0, -10, 0)).PathOk);
        Assert.IsFalse(Run(new Vec3(39.9, 100, 0), new Vec3(0, -10, 0)).PathOk);
    }

    [Test]
    public void Path_ApproachBeyondTheHorizonIsNotSeen()
    {
        // Collision course, but only at t = 30 s; the 12 s horizon ends at 100 - 12 * 3 = 64 m.
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -3.33333333, 0));
        Assert.IsTrue(r.PathOk);
        Assert.AreEqual(12.0, r.ClosestApproachTime, 1e-6);
        Assert.AreEqual(100 - 12 * 3.33333333, r.ClosestApproach, 1e-6);
    }

    [Test]
    public void Path_HorizonIsAParameter()
    {
        var p = P(); p.Horizon = 5;
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -10, 0), p);
        Assert.IsTrue(r.PathOk, "at 5 s it is still 50 m away");
        Assert.AreEqual(5.0, r.ClosestApproachTime, 1e-9);
    }

    [Test]
    public void Path_HorizonNotAMultipleOfTheStepIsStillCovered()
    {
        var p = P(); p.Horizon = 10.1; p.Step = 0.25;
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -10, 0), p);
        Assert.AreEqual(0.0, r.ClosestApproach, 1e-3);
        Assert.AreEqual(10.0, r.ClosestApproachTime, 1e-3);
    }

    [Test]
    public void Path_ZeroHorizonOnlyLooksAtNow()
    {
        var p = P(); p.Horizon = 0;
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -50, 0), p);
        Assert.AreEqual(100.0, r.ClosestApproach, 1e-9);
        Assert.AreEqual(0.0, r.ClosestApproachTime);
        Assert.IsTrue(r.PathOk);
    }

    [Test]
    public void Path_ConstantAccelerationCanCauseTheApproach()
    {
        // Still now and 100 m above, but pulled in at 2 m/s^2: 0.5*2*t^2 = 100 at t = 10 s.
        var r = Run(new Vec3(0, 100, 0), Still, null, new Vec3(0, -2, 0));
        Assert.IsFalse(r.PathOk);
        Assert.AreEqual(10.0, r.ClosestApproachTime, 1e-3);
        // Without it the stage just sits there.
        Assert.IsTrue(Run(new Vec3(0, 100, 0), Still).PathOk);
    }

    [Test]
    public void Path_AccelerationThatTurnsAroundGivesAnInteriorMinimum()
    {
        // Closing at 10 m/s while braking at 5 m/s^2: it stops at t = 2 s, 10 m closer (90 m), then goes back.
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -10, 0), null, new Vec3(0, 5, 0));
        Assert.AreEqual(90.0, r.ClosestApproach, 1e-6);
        Assert.AreEqual(2.0, r.ClosestApproachTime, 1e-4);
        Assert.IsTrue(r.PathOk);
    }

    // ---- result as a whole ----

    [Test]
    public void FirstFailingCheckGivesTheReason()
    {
        // Too close AND in the cone AND approaching: the reason names the distance first.
        var r = Run(new Vec3(0, -30, 0), new Vec3(0, 5, 0));
        Assert.IsFalse(r.DistanceOk);
        Assert.IsFalse(r.ConeOk);
        Assert.IsFalse(r.PathOk);
        StringAssert.Contains("too close", r.Reason);

        // Far enough but in the cone and approaching: the cone comes before the path.
        var r2 = Run(new Vec3(0, -75, 0), new Vec3(0, 5, 0));
        Assert.IsTrue(r2.DistanceOk);
        Assert.IsFalse(r2.ConeOk);
        Assert.IsFalse(r2.PathOk);
        StringAssert.Contains("plume cone", r2.Reason);
    }

    [Test]
    public void Describe_IsOneLineWithTheNumbers()
    {
        var r = Run(new Vec3(0, 100, 0), new Vec3(0, -10, 0));
        string s = r.Describe();
        Assert.IsFalse(s.Contains("\n"));
        StringAssert.Contains("NOT CLEAR", s);
        StringAssert.Contains("distance 100", s);
        StringAssert.Contains("closest", s);
        Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(s, @"\d,\d"), "no decimal comma: invariant culture");
    }

    [Test]
    public void Describe_ClearCase()
    {
        string s = Run(new Vec3(0, 100, 0), Still).Describe();
        StringAssert.StartsWith("CLEAR", s);
    }

    // ---- bad input ----

    static void AssertBad(ClearanceResult r, string reasonPart)
    {
        Assert.IsTrue(r.BadInput);
        Assert.IsFalse(r.AllPass);
        Assert.IsFalse(r.DistanceOk);
        Assert.IsFalse(r.ConeOk);
        Assert.IsFalse(r.PathOk);
        Assert.IsNotNull(r.Reason);
        StringAssert.Contains(reasonPart, r.Reason);
        Assert.DoesNotThrow(() => r.Describe());
    }

    [Test]
    public void BadInput_NaNPosition()
    {
        AssertBad(Run(new Vec3(double.NaN, 100, 0), Still), "position");
    }

    [Test]
    public void BadInput_InfiniteVelocity()
    {
        AssertBad(Run(new Vec3(0, 100, 0), new Vec3(0, double.PositiveInfinity, 0)), "velocity");
    }

    [Test]
    public void BadInput_NaNAcceleration()
    {
        AssertBad(Run(new Vec3(0, 100, 0), Still, null, new Vec3(0, double.NaN, 0)), "acceleration");
    }

    [Test]
    public void BadInput_ZeroLengthPlumeDirection()
    {
        AssertBad(ClearanceCheck.Evaluate(new Vec3(0, 100, 0), Still, Vec3.Zero, P()), "plume direction");
    }

    [Test]
    public void BadInput_NonFinitePlumeDirection()
    {
        AssertBad(ClearanceCheck.Evaluate(new Vec3(0, 100, 0), Still, new Vec3(double.NaN, 0, 0), P()), "plume direction");
    }

    [Test]
    public void BadInput_BadParameters()
    {
        var p = P(); p.Step = 0;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "Step");
        p = P(); p.MinDistance = double.NaN;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "MinDistance");
        p = P(); p.PlumeHalfAngleDeg = 200;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "PlumeHalfAngleDeg");
        p = P(); p.Horizon = -1;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "Horizon");
        p = P(); p.IgnitionDelay = -2;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "IgnitionDelay");
        p = P(); p.KeepOutRadius = double.PositiveInfinity;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "KeepOutRadius");
        p = P(); p.PlumeRange = double.NaN;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "PlumeRange");
        p = P(); p.Horizon = 1e9;
        AssertBad(Run(new Vec3(0, 100, 0), Still, p), "too large");
    }

    [Test]
    public void BadInput_OverflowIsReportedNotThrown()
    {
        // -1e308 * 12 and +1e308 * 72 cancel to NaN inside the prediction.
        ClearanceResult r = null;
        Assert.DoesNotThrow(() => r = Run(new Vec3(0, 100, 0), new Vec3(0, -1e308, 0), null, new Vec3(0, 1e308, 0)));
        AssertBad(r, "overflow");
    }

    // ---- helper: would waiting help? ----

    [Test]
    public void TimeUntilClear_AlreadyClearIsZero()
    {
        double? t = ClearanceCheck.TimeUntilClear(new Vec3(0, 100, 0), Still, Plume, P());
        Assert.AreEqual(0.0, t.Value, 1e-9);
    }

    [Test]
    public void TimeUntilClear_DriftingApartFromTooClose()
    {
        // 30 m above and rising at 10 m/s: reaches 60 m at t = 3 s (sampled every 0.25 s: exactly on a sample).
        double? t = ClearanceCheck.TimeUntilClear(new Vec3(0, 30, 0), new Vec3(0, 10, 0), Plume, P());
        Assert.IsNotNull(t);
        Assert.AreEqual(3.0, t.Value, 0.25);
        // And at that time the checks do pass, from that state.
        var res = ClearanceCheck.Evaluate(new Vec3(0, 30 + 10 * t.Value, 0), new Vec3(0, 10, 0), Plume, P());
        Assert.IsTrue(res.AllPass, res.Reason);
        // Just before it, they do not.
        var before = ClearanceCheck.Evaluate(new Vec3(0, 30 + 10 * (t.Value - 0.25), 0), new Vec3(0, 10, 0), Plume, P());
        Assert.IsFalse(before.AllPass);
    }

    [Test]
    public void TimeUntilClear_ClearsTheConeByDriftingSideways()
    {
        // 70 m down the axis (inside the cone), sliding sideways at 10 m/s: leaves the 20 deg cone when x > 25.5 m.
        double? t = ClearanceCheck.TimeUntilClear(new Vec3(0, -70, 0), new Vec3(10, 0, 0), Plume, P());
        Assert.IsNotNull(t);
        Assert.AreEqual(2.6, t.Value, 0.25);
    }

    [Test]
    public void TimeUntilClear_ApproachingStageNeverClears()
    {
        double? t = ClearanceCheck.TimeUntilClear(new Vec3(0, 100, 0), new Vec3(0, -20, 0), Plume, P());
        Assert.IsNull(t, "it only gets closer inside the search window");
    }

    [Test]
    public void TimeUntilClear_PassingThroughTheKeepOutZoneIsNotWaitingItOut()
    {
        // 100 m above, closing at 20 m/s: at t = 9.25 s it is 85 m below (beyond the range, "clear" on paper) but it
        // went through the booster on the way.
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 100, 0), new Vec3(0, -20, 0), Plume, P(), null, 12.0));
    }

    [Test]
    public void TimeUntilClear_AlreadyInsideKeepOutAndClosingNeverClears()
    {
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 30, 0), new Vec3(0, -1, 0), Plume, P()));
    }

    [Test]
    public void TimeUntilClear_SearchHorizonLimitsTheSearch()
    {
        // Needs 3 s to reach 60 m: a 2 s search finds nothing, a 5 s search finds it.
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 30, 0), new Vec3(0, 10, 0), Plume, P(), null, 2.0));
        Assert.IsNotNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 30, 0), new Vec3(0, 10, 0), Plume, P(), null, 5.0));
    }

    [Test]
    public void TimeUntilClear_UsesTheAccelerationToo()
    {
        // 30 m above, at rest, pushed away at 2 m/s^2: 30 + t^2 >= 60 at t = 5.48 s.
        var acc = new Vec3(0, 2, 0);
        var p = P(); p.Horizon = 12;
        double? t = ClearanceCheck.TimeUntilClear(new Vec3(0, 30, 0), Still, Plume, p, acc);
        Assert.IsNotNull(t);
        Assert.AreEqual(5.48, t.Value, 0.25);
    }

    [Test]
    public void TimeUntilClear_BadInputGivesNull()
    {
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(double.NaN, 0, 0), Still, Plume, P()));
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 100, 0), Still, Vec3.Zero, P()));
        var p = P(); p.Step = -1;
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 100, 0), Still, Plume, p));
        Assert.IsNull(ClearanceCheck.TimeUntilClear(new Vec3(0, 100, 0), Still, Plume, P(), null, double.PositiveInfinity));
    }
}
