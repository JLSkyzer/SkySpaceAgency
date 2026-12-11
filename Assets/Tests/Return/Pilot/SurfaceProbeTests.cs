using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using SkySpaceAgency.Return.Pilot;

// R2.1 lot C, the surface probe (user's demand, 2026-12-11): flare to the surface really below, never to a coordinate.
public class SurfaceProbeTests
{
    // Eight rays on a ring of radius 3 m around the axis, all hitting `height`.
    static List<RaySample> Ring(double height, string label = "ground", double radius = 3)
    {
        var list = new List<RaySample>();
        for (int i = 0; i < 8; i++)
        {
            double a = i * System.Math.PI / 4;
            list.Add(RaySample.Hit(radius * System.Math.Cos(a), radius * System.Math.Sin(a), height, label));
        }
        return list;
    }

    static SurfaceResult Eval(List<RaySample> rays, SurfaceReadings readings = null, SurfaceProbeParams? p = null)
        => SurfaceProbe.Evaluate(rays, readings ?? SurfaceReadings.None, p ?? SurfaceProbeParams.Default);

    [Test]
    public void FlatGround_AllRaysAgree_HighConfidence()
    {
        SurfaceResult r = Eval(Ring(20), new SurfaceReadings(scenery: 20.5));
        Assert.IsTrue(r.HasSurface);
        Assert.AreEqual(SurfaceSource.Rays, r.Source);
        Assert.AreEqual(20, r.Height, 1e-9);
        Assert.AreEqual(SurfaceConfidence.High, r.Confidence);
        Assert.IsFalse(r.Disagrees);
        Assert.IsFalse(r.DeckLike);
        Assert.AreEqual(8, r.ValidRays);
        Assert.AreEqual("ground", r.TopLabel);
    }

    [Test]
    public void BargeDeckBesideOpenSea_TheDeckWins()
    {
        var rays = new List<RaySample>();
        for (int i = 0; i < 4; i++) rays.Add(RaySample.Hit(-3 + i * 0.5, 0, 12, "barge deck"));
        for (int i = 0; i < 4; i++) rays.Add(RaySample.Hit(1 + i * 0.5, 0, 25, "sea"));
        SurfaceResult r = Eval(rays);
        Assert.AreEqual(12, r.Height, 1e-9);
        Assert.AreEqual("barge deck", r.TopLabel);
        Assert.IsTrue(r.DeckLike);
        Assert.AreEqual(13, r.Spread, 1e-9);
        Assert.AreEqual(SurfaceConfidence.Medium, r.Confidence);
        StringAssert.Contains("deck-like", r.Reason);
    }

    [Test]
    public void ASingleRayOnTheDeckIsEnoughToWinOverTheSea()
    {
        var rays = Ring(25, "sea");
        rays[3] = RaySample.Hit(rays[3].OffsetX, rays[3].OffsetZ, 11, "barge deck");
        SurfaceResult r = Eval(rays);
        Assert.AreEqual(11, r.Height, 1e-9);
        Assert.IsTrue(r.DeckLike);
    }

    [Test]
    public void SmallRelief_UnderTheDeckStep_IsNotDeckLike()
    {
        var rays = Ring(20);
        rays[0] = RaySample.Hit(rays[0].OffsetX, rays[0].OffsetZ, 20.8, "ground");
        SurfaceResult r = Eval(rays);
        Assert.IsFalse(r.DeckLike);
        Assert.AreEqual(SurfaceConfidence.High, r.Confidence);
        Assert.AreEqual(20, r.Height, 1e-9);
    }

    [Test]
    public void OwnHitsAreIgnored()
    {
        var rays = Ring(30);
        rays.Add(RaySample.Own(0.5, 0, 2, "our leg"));
        rays.Add(RaySample.Own(-0.5, 0, 3, "our engine"));
        SurfaceResult r = Eval(rays);
        Assert.AreEqual(30, r.Height, 1e-9);
        Assert.AreEqual(2, r.OwnRays);
        Assert.AreEqual(8, r.ValidRays);
        Assert.IsFalse(r.DeckLike);
    }

    [Test]
    public void OnlyOwnHits_FallsBackToTheGameReading()
    {
        var rays = new List<RaySample>
        {
            RaySample.Own(0, 0, 1), RaySample.Own(1, 0, 1), RaySample.Own(-1, 0, 1), RaySample.Own(0, 1, 1),
        };
        SurfaceResult r = Eval(rays, new SurfaceReadings(scenery: 40));
        Assert.AreEqual(SurfaceSource.Scenery, r.Source);
        Assert.AreEqual(40, r.Height, 1e-9);
        Assert.AreEqual(4, r.OwnRays);
        Assert.IsFalse(r.FromRays);
        StringAssert.Contains("too few valid rays", r.Reason);
    }

    [Test]
    public void NoHits_CountedAsMissesAndIgnored()
    {
        var rays = Ring(15);
        rays.Add(RaySample.Miss(1, 1));
        rays.Add(new RaySample(-1, 1, double.PositiveInfinity));
        SurfaceResult r = Eval(rays);
        Assert.AreEqual(2, r.MissedRays);
        Assert.AreEqual(8, r.ValidRays);
        Assert.AreEqual(15, r.Height, 1e-9);
    }

    [Test]
    public void RaysOutsideTheFootprintAreIgnored()
    {
        var rays = Ring(20, radius: 3);
        rays.Add(RaySample.Hit(30, 0, 2, "a tower far away"));
        SurfaceResult r = Eval(rays, null, new SurfaceProbeParams(footprintRadius: 4));
        Assert.AreEqual(20, r.Height, 1e-9);
        Assert.AreEqual(1, r.IgnoredRays);
    }

    [Test]
    public void FootprintEdge_IsInclusive()
    {
        var rays = new List<RaySample>
        {
            RaySample.Hit(4, 0, 9), RaySample.Hit(-4, 0, 9), RaySample.Hit(0, 4, 9),
        };
        SurfaceResult r = Eval(rays, null, new SurfaceProbeParams(footprintRadius: 4));
        Assert.AreEqual(3, r.ValidRays);
        Assert.AreEqual(SurfaceSource.Rays, r.Source);
    }

    [Test]
    public void TooFewValidRays_FallbackOrder_SceneryThenSurfaceThenGround()
    {
        var rays = new List<RaySample> { RaySample.Hit(0, 0, 50), RaySample.Miss(1, 0) };

        SurfaceResult r = Eval(rays, new SurfaceReadings(10, 20, 30));
        Assert.AreEqual(SurfaceSource.Scenery, r.Source);
        Assert.AreEqual(10, r.Height, 1e-9);

        r = Eval(rays, new SurfaceReadings(double.NaN, 20, 30));
        Assert.AreEqual(SurfaceSource.Surface, r.Source);
        Assert.AreEqual(20, r.Height, 1e-9);

        r = Eval(rays, new SurfaceReadings(double.NaN, double.NaN, 30));
        Assert.AreEqual(SurfaceSource.Ground, r.Source);
        Assert.AreEqual(30, r.Height, 1e-9);
    }

    [Test]
    public void Fallback_ConfidenceByReading()
    {
        var none = new List<RaySample>();
        Assert.AreEqual(SurfaceConfidence.Medium, Eval(none, new SurfaceReadings(scenery: 10)).Confidence);
        Assert.AreEqual(SurfaceConfidence.Medium, Eval(none, new SurfaceReadings(surface: 10)).Confidence);
        Assert.AreEqual(SurfaceConfidence.Low, Eval(none, new SurfaceReadings(ground: 10)).Confidence);
    }

    [Test]
    public void SparseRaysDisagreeingWithTheGameReading_IsFlaggedAndLow()
    {
        var rays = new List<RaySample> { RaySample.Hit(0, 0, 12, "barge deck") };
        SurfaceResult r = Eval(rays, new SurfaceReadings(scenery: 60));
        Assert.AreEqual(SurfaceSource.Scenery, r.Source);
        Assert.IsTrue(r.Disagrees);
        Assert.AreEqual(SurfaceConfidence.Low, r.Confidence);
        Assert.AreEqual(12, r.RayTopHeight, 1e-9); // still reported so the caller can see it
        Assert.AreEqual(48, r.Disagreement, 1e-9);
    }

    [Test]
    public void SparseRays_NoGameReading_AreUsedAtLowConfidence()
    {
        var rays = new List<RaySample> { RaySample.Hit(0, 0, 18, "ground"), RaySample.Hit(1, 0, 19) };
        SurfaceResult r = Eval(rays);
        Assert.AreEqual(SurfaceSource.Rays, r.Source);
        Assert.AreEqual(18, r.Height, 1e-9);
        Assert.AreEqual(SurfaceConfidence.Low, r.Confidence);
    }

    [Test]
    public void NothingAtAll_NoSurface()
    {
        SurfaceResult r = Eval(new List<RaySample>());
        Assert.IsFalse(r.HasSurface);
        Assert.IsTrue(double.IsNaN(r.Height));
        Assert.AreEqual(SurfaceSource.None, r.Source);
        Assert.AreEqual(SurfaceConfidence.None, r.Confidence);
        Assert.IsNotEmpty(r.Reason);
    }

    [Test]
    public void NullInputs_DoNotThrow()
    {
        SurfaceResult r = SurfaceProbe.Evaluate(null, null, default);
        Assert.IsFalse(r.HasSurface);
        Assert.AreEqual(SurfaceConfidence.None, r.Confidence);
        r = SurfaceProbe.Evaluate(null, new SurfaceReadings(scenery: 5));
        Assert.AreEqual(5, r.Height, 1e-9);
    }

    [Test]
    public void Disagreement_BeyondTheToleranceIsFlagged_AndLowersTheConfidence()
    {
        SurfaceResult r = Eval(Ring(20), new SurfaceReadings(scenery: 40));
        Assert.AreEqual(SurfaceSource.Rays, r.Source);
        Assert.AreEqual(20, r.Height, 1e-9);
        Assert.IsTrue(r.Disagrees);
        Assert.AreEqual(20, r.Disagreement, 1e-9);
        Assert.AreEqual(SurfaceConfidence.Medium, r.Confidence);
        StringAssert.Contains("scenery", r.Reason);
    }

    [Test]
    public void Disagreement_ExactlyTheToleranceIsNotFlagged()
    {
        SurfaceResult r = Eval(Ring(20), new SurfaceReadings(scenery: 25));
        Assert.IsFalse(r.Disagrees);
        Assert.AreEqual(SurfaceConfidence.High, r.Confidence);
        r = Eval(Ring(20), new SurfaceReadings(scenery: 25.01));
        Assert.IsTrue(r.Disagrees);
    }

    [Test]
    public void Disagreement_ComparesWithSurfaceWhenSceneryIsMissing_NeverWithGround()
    {
        SurfaceResult r = Eval(Ring(20), new SurfaceReadings(double.NaN, 50, double.NaN));
        Assert.IsTrue(r.Disagrees);
        r = Eval(Ring(20), new SurfaceReadings(double.NaN, double.NaN, 90));
        Assert.IsFalse(r.Disagrees);
        Assert.IsTrue(double.IsNaN(r.Disagreement));
    }

    [Test]
    public void DeckAndDisagreement_TogetherGiveLow()
    {
        var rays = Ring(25, "sea");
        rays[0] = RaySample.Hit(rays[0].OffsetX, rays[0].OffsetZ, 12, "barge deck");
        SurfaceResult r = Eval(rays, new SurfaceReadings(scenery: 25));
        Assert.AreEqual(12, r.Height, 1e-9);
        Assert.IsTrue(r.DeckLike);
        Assert.IsTrue(r.Disagrees);
        Assert.AreEqual(SurfaceConfidence.Low, r.Confidence);
    }

    [Test]
    public void CustomTolerance_AndMinimumRays_AreHonoured()
    {
        var p = new SurfaceProbeParams(disagreementTolerance: 30, minValidRays: 9);
        SurfaceResult r = Eval(Ring(20), new SurfaceReadings(scenery: 40), p);
        // only 8 rays: below the minimum of 9, so the game reading stands in
        Assert.AreEqual(SurfaceSource.Scenery, r.Source);
        Assert.IsFalse(r.Disagrees); // 20 m apart, tolerance 30
        p = new SurfaceProbeParams(disagreementTolerance: 30, minValidRays: 8);
        r = Eval(Ring(20), new SurfaceReadings(scenery: 40), p);
        Assert.AreEqual(SurfaceSource.Rays, r.Source);
        Assert.IsFalse(r.Disagrees);
    }

    [Test]
    public void BadNumbers_AreIgnored()
    {
        var rays = Ring(20);
        rays.Add(RaySample.Hit(double.NaN, 0, 1));            // bad offset
        rays.Add(RaySample.Hit(0, double.PositiveInfinity, 1)); // bad offset
        rays.Add(RaySample.Hit(0, 0, -5));                      // a hit above the reference: nonsense
        rays.Add(RaySample.Hit(0, 0, double.NaN));
        SurfaceResult r = Eval(rays, new SurfaceReadings(double.NaN, double.PositiveInfinity, double.NegativeInfinity));
        Assert.AreEqual(20, r.Height, 1e-9);
        Assert.AreEqual(8, r.ValidRays);
        Assert.AreEqual(3, r.IgnoredRays);
        Assert.IsFalse(r.Disagrees);
    }

    [Test]
    public void BadReadingsOnly_GiveNoSurface()
    {
        SurfaceResult r = Eval(new List<RaySample>(), new SurfaceReadings(double.NaN, double.PositiveInfinity, double.NegativeInfinity));
        Assert.IsFalse(r.HasSurface);
    }

    [Test]
    public void ZeroOrBadSettings_FallBackToTheDefaults()
    {
        var bad = new SurfaceProbeParams(double.NaN, 0, double.NaN, -1);
        SurfaceResult r = Eval(Ring(20), null, bad);
        Assert.AreEqual(SurfaceSource.Rays, r.Source);
        Assert.AreEqual(8, r.ValidRays);
        r = Eval(Ring(20), null, default);
        Assert.AreEqual(8, r.ValidRays);
    }

    [Test]
    public void TheResultDoesNotDependOnTheOrderOfTheRays()
    {
        var rays = Ring(25, "sea");
        rays[5] = RaySample.Hit(rays[5].OffsetX, rays[5].OffsetZ, 12, "deck");
        SurfaceResult a = Eval(rays);
        rays.Reverse();
        SurfaceResult b = Eval(rays);
        Assert.AreEqual(a.Height, b.Height, 1e-12);
        Assert.AreEqual(a.Confidence, b.Confidence);
        Assert.AreEqual(a.TopLabel, b.TopLabel);
    }

    [Test]
    public void ReasonUsesTheInvariantCulture()
    {
        CultureInfo old = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            SurfaceResult r = Eval(Ring(12.5));
            StringAssert.Contains("12.5", r.Reason);
            StringAssert.DoesNotContain("12,5", r.Reason);
        }
        finally { Thread.CurrentThread.CurrentCulture = old; }
    }

    [Test]
    public void FlatCase_WithNoGameReading_StillHighConfidence()
    {
        SurfaceResult r = Eval(Ring(7));
        Assert.AreEqual(SurfaceConfidence.High, r.Confidence);
        Assert.IsTrue(double.IsNaN(r.Disagreement));
    }
}
