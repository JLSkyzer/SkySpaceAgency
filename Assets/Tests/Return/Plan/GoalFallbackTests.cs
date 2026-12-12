using System;
using System.Collections.Generic;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.1: the lower goal on offer when the booster's budget and the original goal do not fit together.
public class GoalFallbackTests
{
    static GoalSpec Orbit(string id, double altKm, double needed, bool home = true, string body = "Kerbin", string parent = "Kerbol",
        double sma = 13599840256, double radius = 600000) => new GoalSpec
    {
        Id = id, Label = id, BodyName = body, ParentName = parent, BodySemiMajorAxisM = sma, BodyRadiusM = radius,
        OrbitAltitudeM = altKm * 1000, NeededDvMps = needed, IsHomeBody = home,
    };

    static GoalSpec Mun(string id, double altKm, double needed) => Orbit(id, altKm, needed, false, "Mun", "Kerbin", 12000000, 200000);
    static GoalSpec Duna(string id, double altKm, double needed) => Orbit(id, altKm, needed, false, "Duna", "Kerbol", 20726155264, 320000);

    static readonly GoalSpec Original = Orbit("orbit-250", 250, 3500);

    [Test]
    public void AnOriginalGoalThatFits_NeedsNoFallback()
    {
        var r = GoalFallback.Choose(Original, 3500, new[] { Orbit("orbit-100", 100, 3200) });
        Assert.AreEqual(FallbackKind.OriginalReachable, r.Kind);
        Assert.IsNull(r.Recommended);
        StringAssert.Contains("no lower goal is needed", r.Text);
        Assert.AreEqual(0, r.Considered.Count);
    }

    [Test]
    public void TheReserveCounts_InTheOriginalGoalToo()
    {
        var p = new GoalFallbackParams { ReserveMps = 100 };
        Assert.AreEqual(FallbackKind.Recommended, GoalFallback.Choose(Original, 3500, new[] { Orbit("orbit-100", 100, 3300) }, p).Kind);
        Assert.AreEqual(FallbackKind.OriginalReachable, GoalFallback.Choose(Original, 3600, null, p).Kind);
    }

    [Test]
    public void TheNearestReachableOrbit_IsRecommended()
    {
        var candidates = new List<GoalSpec>
        {
            Orbit("orbit-100", 100, 3000), Orbit("orbit-180", 180, 3300), Orbit("orbit-210", 210, 3600), Orbit("orbit-140", 140, 3100),
        };
        var r = GoalFallback.Choose(Original, 3350, candidates);
        Assert.AreEqual(FallbackKind.Recommended, r.Kind);
        Assert.AreEqual("orbit-180", r.Recommended.Id);
        Assert.AreSame(r.Recommended, r.BestHomeOrbit);
        Assert.IsNull(r.NearestOtherBody);
        Assert.AreEqual(4, r.Considered.Count);
        StringAssert.Contains("orbit-180", r.Text);
        foreach (var o in r.Considered)
            if (o.Goal.Id == "orbit-210") { Assert.IsFalse(o.Reachable); StringAssert.Contains("needs 3600", o.Note); }
            else Assert.IsTrue(o.Reachable);
    }

    [Test]
    public void TheListOrder_DoesNotChangeTheAnswer()
    {
        var list = new List<GoalSpec> { Orbit("a", 120, 3000), Orbit("b", 160, 3100), Orbit("c", 100, 2900) };
        var forward = GoalFallback.Choose(Original, 3200, list).Recommended.Id;
        list.Reverse();
        Assert.AreEqual(forward, GoalFallback.Choose(Original, 3200, list).Recommended.Id);
        Assert.AreEqual("b", forward);
    }

    [Test]
    public void AHomeOrbitInsideTheAtmosphere_IsNeverReachable_WhateverItsNeed()
    {
        var r = GoalFallback.Choose(Original, 3400, new[] { Orbit("low", 75, 2900), Orbit("ok", 80, 3000) });
        Assert.AreEqual("ok", r.Recommended.Id, "75 km is under 70 km + 10 km");
        Assert.IsFalse(r.Considered[0].Reachable);
        StringAssert.Contains("atmosphere", r.Considered[0].Note);
        var edge = GoalFallback.Choose(Original, 3400, new[] { Orbit("edge", 80, 3000) });
        Assert.AreEqual(FallbackKind.Recommended, edge.Kind, "exactly 80 km clears 70 km by 10 km");
    }

    [Test]
    public void OnABodyWithoutAir_AnyAltitudeIsAllowed()
    {
        var p = new GoalFallbackParams { HomeAtmosphereDepthM = 0 };
        Assert.AreEqual("low", GoalFallback.Choose(Original, 3400, new[] { Orbit("low", 20, 3000) }, p).Recommended.Id);
    }

    [Test]
    public void AnotherBody_CostsAPenalty_SoAHomeOrbitWinsUnlessItIsFarOff()
    {
        var candidates = new List<GoalSpec> { Mun("mun-50", 50, 3100), Orbit("orbit-120", 120, 3100) };
        var r = GoalFallback.Choose(Original, 3300, candidates);
        Assert.AreEqual("orbit-120", r.Recommended.Id);
        Assert.AreEqual("mun-50", r.NearestOtherBody.Id);
        Assert.AreSame(r.Recommended, r.BestHomeOrbit);
    }

    [Test]
    public void WhenNoHomeOrbitFits_AnotherBodyCanBeTheRecommendation()
    {
        var r = GoalFallback.Choose(Original, 3300, new[] { Orbit("orbit-90", 90, 3400), Mun("mun-50", 50, 3100) });
        Assert.AreEqual(FallbackKind.Recommended, r.Kind);
        Assert.AreEqual("mun-50", r.Recommended.Id);
        Assert.IsNull(r.BestHomeOrbit);
    }

    [Test]
    public void AnotherBodyOfTheSameParent_IsNearerThanOneOfUnknownParent()
    {
        var odd = Mun("odd", 50, 3100); odd.ParentName = "";
        var r = GoalFallback.Choose(Original, 3300, new[] { odd, Duna("duna-100", 100, 3200) });
        Assert.AreEqual("duna-100", r.Recommended.Id, "Duna shares Kerbol with Kerbin; the other cannot be compared");
        double toDuna = GoalFallback.Distance(Original, Duna("d", 100, 0));
        double toUnknown = GoalFallback.Distance(Original, odd);
        Assert.Less(toDuna, toUnknown);
    }

    [Test]
    public void Distance_IsZeroForTheSameOrbit_AndGrowsWithTheDifference()
    {
        Assert.AreEqual(0.0, GoalFallback.Distance(Original, Orbit("same", 250, 1)), 0);
        double near = GoalFallback.Distance(Original, Orbit("near", 200, 1));
        double far = GoalFallback.Distance(Original, Orbit("far", 100, 1));
        Assert.Greater(near, 0);
        Assert.Less(near, far);
        Assert.AreEqual(Math.Log(850000.0 / 700000.0), GoalFallback.Distance(Original, Orbit("x", 100, 1)), 1e-12);
        // Symmetric around the same body: above or below by the same ratio counts the same.
        Assert.AreEqual(GoalFallback.Distance(Orbit("o", 100, 1), Orbit("p", 250, 1)), GoalFallback.Distance(Orbit("p", 250, 1), Orbit("o", 100, 1)), 1e-12);
    }

    [Test]
    public void Distance_ToAnotherBody_IsThePenaltyPlusTheOrbitRatio()
    {
        var p = new GoalFallbackParams();
        double expected = p.OtherBodyPenalty + Math.Abs(Math.Log(20726155264.0 / 13599840256.0));
        Assert.AreEqual(expected, GoalFallback.Distance(Original, Duna("d", 100, 1), p), 1e-12);
        var noAxis = Duna("e", 100, 1); noAxis.BodySemiMajorAxisM = double.NaN;
        Assert.AreEqual(p.OtherBodyPenalty + p.UnknownBodyDistance, GoalFallback.Distance(Original, noAxis, p), 1e-12);
        Assert.IsNaN(GoalFallback.Distance(null, Original));
        Assert.IsNaN(GoalFallback.Distance(Original, null));
        var broken = Orbit("b", 100, 1, radius: double.NaN);
        Assert.IsNaN(GoalFallback.Distance(Original, broken));
    }

    [Test]
    public void ATie_GoesToTheHomeBody_ThenTheHigherOrbit_ThenTheId()
    {
        // Two orbits at the same distance from the original, one above it and one below (radius ratio equal).
        double r0 = 600000 + 250000;
        double lowerAlt = r0 * r0 / (600000 + 400000) - 600000;     // r0 / r1 == r2 / r0 with r2 = 1000 km radius
        var above = Orbit("above", 400, 3000);
        var below = Orbit("below", lowerAlt / 1000.0, 3000);
        var r = GoalFallback.Choose(Original, 3100, new[] { below, above });
        Assert.AreEqual("above", r.Recommended.Id, "higher orbit wins the tie");

        var a = Orbit("b-id", 300, 3000); var b = Orbit("a-id", 300, 3000);
        Assert.AreEqual("a-id", GoalFallback.Choose(Original, 3100, new[] { a, b }).Recommended.Id, "then the id");

        // Same distance, home against another body: not a real tie (the penalty), but a home orbit at distance 0 beats everything.
        var sameAsOriginal = Orbit("same", 250, 3000);
        Assert.AreEqual("same", GoalFallback.Choose(Original, 3100, new[] { Mun("mun", 50, 2500), sameAsOriginal }).Recommended.Id);
    }

    [Test]
    public void NothingReachable_SaysSo()
    {
        var r = GoalFallback.Choose(Original, 1000, new[] { Orbit("a", 100, 3000), Mun("m", 50, 2000) });
        Assert.AreEqual(FallbackKind.NothingReachable, r.Kind);
        Assert.IsNull(r.Recommended);
        StringAssert.Contains("expending the booster", r.Text);
        Assert.AreEqual(2, r.Considered.Count);
        Assert.IsFalse(r.Considered[0].Reachable);
        var empty = GoalFallback.Choose(Original, 1000, new List<GoalSpec>());
        Assert.AreEqual(FallbackKind.NothingReachable, empty.Kind);
        Assert.AreEqual(FallbackKind.NothingReachable, GoalFallback.Choose(Original, 1000, null).Kind);
    }

    [Test]
    public void TheReserve_IsKeptBackFromEveryCandidate()
    {
        var p = new GoalFallbackParams { ReserveMps = 200 };
        var r = GoalFallback.Choose(Original, 3300, new[] { Orbit("a", 100, 3150), Orbit("b", 120, 3100) }, p);
        Assert.AreEqual("b", r.Recommended.Id, "3150 + 200 does not fit in 3300, 3100 + 200 does");
    }

    [Test]
    public void BadInput_GivesBadInput_NeverAnException()
    {
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(null, 3000, null).Kind);
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(Orbit("n", 100, double.NaN), 3000, null).Kind);
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(Orbit("n", 100, -1), 3000, null).Kind);
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(Original, double.NaN, null).Kind);
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(Original, -5, null).Kind);
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(Original, double.PositiveInfinity, null).Kind);
        Assert.AreEqual(FallbackKind.BadInput, GoalFallback.Choose(Original, 1000, null, new GoalFallbackParams { ReserveMps = double.NaN }).Kind);
        Assert.IsNotEmpty(GoalFallback.Choose(null, 3000, null).Text);
    }

    [Test]
    public void BadCandidates_AreSkipped_WithANote_NotFatal()
    {
        var list = new List<GoalSpec> { null, Orbit("nan", 100, double.NaN), Orbit("neg", 100, -3), Orbit("good", 120, 3000) };
        var r = GoalFallback.Choose(Original, 3300, list);
        Assert.AreEqual(FallbackKind.Recommended, r.Kind);
        Assert.AreEqual("good", r.Recommended.Id);
        Assert.AreEqual(4, r.Considered.Count);
        Assert.IsFalse(r.Considered[0].Reachable);
        Assert.IsFalse(r.Considered[1].Reachable);
        Assert.IsFalse(r.Considered[2].Reachable);
        Assert.IsNotEmpty(r.Considered[1].Note);
        var incomparable = Orbit("inc", 100, 3000, radius: double.NaN);
        var only = GoalFallback.Choose(Original, 3300, new[] { incomparable });
        Assert.AreEqual(FallbackKind.NothingReachable, only.Kind);
        StringAssert.Contains("cannot be compared", only.Considered[0].Note);
    }

    [Test]
    public void TheSameNameInAnotherCase_IsTheSameBody()
    {
        var shout = Orbit("KERBIN", 200, 3000, body: "KERBIN");
        Assert.AreEqual(Math.Log(800000.0 / 850000.0) * -1, GoalFallback.Distance(Original, shout), 1e-12);
    }

    [Test]
    public void LadderAltitudes_StepsDownFromTheOriginal_ToTheMinimum()
    {
        var ladder = GoalFallback.LadderAltitudes(250000, 80000, 4);
        Assert.AreEqual(4, ladder.Count);
        Assert.AreEqual(207500.0, ladder[0], 1e-9);
        Assert.AreEqual(165000.0, ladder[1], 1e-9);
        Assert.AreEqual(122500.0, ladder[2], 1e-9);
        Assert.AreEqual(80000.0, ladder[3], 1e-9, "the last step is the minimum itself");
        for (int i = 1; i < ladder.Count; i++) Assert.Less(ladder[i], ladder[i - 1]);
    }

    [Test]
    public void LadderAltitudes_IsEmptyForBadOrEmptyRanges()
    {
        Assert.AreEqual(0, GoalFallback.LadderAltitudes(80000, 80000, 4).Count);
        Assert.AreEqual(0, GoalFallback.LadderAltitudes(70000, 80000, 4).Count);
        Assert.AreEqual(0, GoalFallback.LadderAltitudes(250000, 80000, 0).Count);
        Assert.AreEqual(0, GoalFallback.LadderAltitudes(double.NaN, 80000, 4).Count);
        Assert.AreEqual(0, GoalFallback.LadderAltitudes(250000, double.PositiveInfinity, 4).Count);
        Assert.AreEqual(1, GoalFallback.LadderAltitudes(250000, 80000, 1).Count);
    }

    [Test]
    public void ALadderFeedsTheChoice()
    {
        var candidates = new List<GoalSpec>();
        int i = 0;
        foreach (double alt in GoalFallback.LadderAltitudes(250000, 80000, 6))
        {
            // Lower orbits need less Δv: 3500 at 250 km falling by 600 m/s over the ladder.
            candidates.Add(Orbit("step" + i++, alt / 1000.0, 3500 - 600 * (250000 - alt) / 170000.0));
        }
        var r = GoalFallback.Choose(Original, 3300, candidates);
        Assert.AreEqual(FallbackKind.Recommended, r.Kind);
        Assert.LessOrEqual(r.Recommended.NeededDvMps, 3300);
        // It is the highest of the ones that fit.
        foreach (var o in r.Considered)
            if (o.Reachable) Assert.LessOrEqual(o.Goal.OrbitAltitudeM, r.Recommended.OrbitAltitudeM);
    }
}
