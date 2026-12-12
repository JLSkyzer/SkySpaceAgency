using System.Collections.Generic;
using SkySpaceAgency.Return.Pilot.Game;
using NUnit.Framework;

// R2.2: the choice of the upper stage among the game's vessels (pure; ClearanceReads fills the candidates).
public class UpperStagePickTests
{
    static StageCandidate C(string id, double d, bool debris = false, bool landed = false) =>
        new StageCandidate { Id = id, Name = "v" + id, DistanceM = d, IsDebris = debris, Landed = landed };

    [Test]
    public void NoCandidates_NothingNearby()
    {
        var p = UpperStagePick.Choose(null, null, 5000);
        Assert.AreEqual(StagePickStatus.NothingNearby, p.Status);
        Assert.AreEqual(-1, p.Index);
        Assert.IsNotNull(p.Reason);
        Assert.AreEqual(StagePickStatus.NothingNearby, UpperStagePick.Choose(new List<StageCandidate>(), null, 5000).Status);
    }

    [Test]
    public void NearestVessel_IsChosen()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("a", 900), C("b", 120), C("c", 3000) }, null, 5000);
        Assert.AreEqual(StagePickStatus.Found, p.Status);
        Assert.AreEqual(1, p.Index);
        Assert.AreEqual(UpperStagePick.SourceNearest, p.Source);
        Assert.AreEqual(2, p.OthersNearby);
    }

    [Test]
    public void BeyondTheRadius_IsNotChosen()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("a", 6000) }, null, 5000);
        Assert.AreEqual(StagePickStatus.NothingNearby, p.Status);
        StringAssert.Contains("5000 m", p.Reason);
    }

    [Test]
    public void Debris_IsNeverTheUpperStage_ButIsCounted()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("d1", 20, debris: true), C("d2", 50, debris: true), C("a", 800) }, null, 5000);
        Assert.AreEqual(StagePickStatus.Found, p.Status);
        Assert.AreEqual(2, p.Index);
        Assert.AreEqual(2, p.DebrisNearby);
        Assert.AreEqual(20, p.NearestDebrisM, 1e-9);
    }

    [Test]
    public void OnlyDebris_NothingNearby_ButCounted()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("d1", 30, debris: true) }, null, 5000);
        Assert.AreEqual(StagePickStatus.NothingNearby, p.Status);
        Assert.AreEqual(1, p.DebrisNearby);
        Assert.AreEqual(30, p.NearestDebrisM, 1e-9);
        Assert.AreEqual(0, p.NearestDebrisIndex); // the pilot checks the nearest debris when nothing else qualifies
    }

    [Test]
    public void UnmeasuredVessel_IsCounted_SoTheClearanceCannotBeJudged()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("x", double.NaN) }, null, 5000);
        Assert.AreEqual(StagePickStatus.NothingNearby, p.Status);
        Assert.AreEqual(1, p.Unmeasured);
        var landed = UpperStagePick.Choose(new List<StageCandidate> { C("y", double.NaN, landed: true) }, null, 5000);
        Assert.AreEqual(0, landed.Unmeasured);
    }

    [Test]
    public void LandedVessels_AreSkippedForAnAirborneBooster()
    {
        var list = new List<StageCandidate> { C("pad", 100, landed: true), C("up", 400) };
        Assert.AreEqual(1, UpperStagePick.Choose(list, null, 5000).Index);
        Assert.AreEqual(0, UpperStagePick.Choose(list, null, 5000, boosterLanded: true).Index);
    }

    [Test]
    public void Hint_WinsOverANearerVessel_EvenFarAway()
    {
        var list = new List<StageCandidate> { C("near", 100), C("{AAAA-bbbb}", 9000) };
        var p = UpperStagePick.Choose(list, "aaaabbbb", 5000);
        Assert.AreEqual(StagePickStatus.Found, p.Status);
        Assert.AreEqual(1, p.Index);
        Assert.AreEqual(UpperStagePick.SourceRecordParent, p.Source);
        Assert.AreEqual(1, p.OthersNearby);
    }

    [Test]
    public void HintNotInTheUniverse_FallsBackToNearest_WithANote()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("near", 100) }, "gone", 5000);
        Assert.AreEqual(0, p.Index);
        Assert.AreEqual(UpperStagePick.SourceNearest, p.Source);
        StringAssert.Contains("not in the universe", p.Reason);
    }

    [Test]
    public void HintThatCannotBeMeasured_FallsBack()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("p", double.NaN), C("n", 500) }, "p", 5000);
        Assert.AreEqual(1, p.Index);
        StringAssert.Contains("could not be measured", p.Reason);
    }

    [Test]
    public void NaNDistances_AreIgnored_BadRadiusUsesTheDefault()
    {
        var p = UpperStagePick.Choose(new List<StageCandidate> { C("x", double.NaN), C("y", 4900) }, null, double.NaN);
        Assert.AreEqual(1, p.Index);
        Assert.AreEqual(StagePickStatus.NothingNearby, UpperStagePick.Choose(new List<StageCandidate> { null, C("z", 5100) }, null, -1).Status);
    }

    [Test]
    public void Normalize_IgnoresCaseBracesAndDashes()
    {
        Assert.AreEqual("0a1b2c", UpperStagePick.Normalize("{0A1B-2c}"));
        Assert.IsNull(UpperStagePick.Normalize(""));
        Assert.IsNull(UpperStagePick.Normalize(null));
        Assert.IsNull(UpperStagePick.Normalize("{-}"));
    }
}
