using System.Collections.Generic;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.1: the stage the booster is separated at: the proposal, the player's override, and the guards that never give way.
public class BoosterStagePickTests
{
    // A good candidate: drops parts and an engine, keeps the control owner, burns out at 40 km.
    static BoosterStageCandidate Good(int stage, double burnoutAltitude = 40000) => new BoosterStageCandidate
    {
        Stage = stage, DroppedPartCount = 12, DroppedEngineCount = 3, BurnoutAltitudeM = burnoutAltitude,
    };

    static List<BoosterStageCandidate> List(params BoosterStageCandidate[] c) => new List<BoosterStageCandidate>(c);

    [Test]
    public void TheFirstStageThatQualifiesIsProposed_NotConfirmed()
    {
        var pick = BoosterStagePick.Pick(List(Good(3), Good(1, 90000)), null);
        Assert.AreEqual(BoosterPickKind.Proposed, pick.Kind);
        Assert.AreEqual(3, pick.Stage);
        Assert.IsTrue(pick.HasStage);
        Assert.IsFalse(pick.Confirmed);
    }

    [Test]
    public void AStageThatDropsNothing_IsSkipped_WithItsReason()
    {
        var nothing = Good(4); nothing.DroppedPartCount = 0;
        var pick = BoosterStagePick.Pick(List(nothing, Good(2)), null);
        Assert.AreEqual(2, pick.Stage);
        StringAssert.Contains("drops nothing", pick.Reasons[0]);
    }

    [Test]
    public void TheGuards_RefuseTheControlOwner_DockingPort_AndAStageWithoutEngine()
    {
        var owner = Good(5); owner.DropsControlOwner = true;
        var port = Good(4); port.DropsDockingPort = true;
        var noEngine = Good(1); noEngine.DroppedEngineCount = 0;
        var pick = BoosterStagePick.Pick(List(owner, port, noEngine), null);
        Assert.AreEqual(BoosterPickKind.None, pick.Kind);
        Assert.AreEqual(-1, pick.Stage);
        Assert.IsFalse(pick.HasStage);
        Assert.AreEqual(4, pick.Reasons.Count, "one reason per stage and the summary");
        StringAssert.Contains("no stage qualifies", pick.Reasons[0]);
        StringAssert.Contains("control", pick.Reasons[1]);
        StringAssert.Contains("docking port", pick.Reasons[2]);
        StringAssert.Contains("no engine", pick.Reasons[3]);
    }

    [Test]
    public void ABoosterWithItsOwnLegsAndParachutes_IsProposedAndMayBeChosen()
    {
        var booster = Good(2); booster.DropsLandingLeg = true; booster.DropsParachute = true;
        Assert.IsNull(BoosterStagePick.HardRefusal(booster));
        Assert.AreEqual(BoosterPickKind.Proposed, BoosterStagePick.Pick(List(booster), null).Kind);
        Assert.AreEqual(BoosterPickKind.Chosen, BoosterStagePick.Pick(List(booster), 2).Kind);
    }

    [Test]
    public void ABoosterThatTakesItsOwnCommandPart_IsAllowed_WithANote()
    {
        var withCommand = Good(2); withCommand.DropsCommandPart = true;
        var pick = BoosterStagePick.Pick(List(withCommand), null);
        Assert.AreEqual(BoosterPickKind.Proposed, pick.Kind);
        Assert.IsNull(BoosterStagePick.HardRefusal(withCommand));
        StringAssert.Contains("command part", pick.Notes[0]);
    }

    [Test]
    public void AStageThatBurnsOutAboveTheAtmosphere_IsNotProposed_AndTheNextOneIs()
    {
        var pick = BoosterStagePick.Pick(List(Good(3, 95000), Good(2, 30000)), null);
        Assert.AreEqual(2, pick.Stage);
        StringAssert.Contains("above the atmosphere", pick.Reasons[0]);
        Assert.AreEqual(BoosterPickKind.None, BoosterStagePick.Pick(List(Good(3, 95000)), null).Kind);
    }

    [Test]
    public void TheBurnoutBorder_IsTheAtmosphereDepth_Inclusive()
    {
        Assert.AreEqual(BoosterPickKind.Proposed, BoosterStagePick.Pick(List(Good(1, 70000)), null).Kind);
        Assert.AreEqual(BoosterPickKind.None, BoosterStagePick.Pick(List(Good(1, 70000.5)), null).Kind);
    }

    [Test]
    public void AnUnknownBurnoutAltitude_IsAccepted_WithANote()
    {
        var pick = BoosterStagePick.Pick(List(Good(1, double.NaN)), null);
        Assert.AreEqual(BoosterPickKind.Proposed, pick.Kind);
        StringAssert.Contains("not known", pick.Notes[0]);
        Assert.AreEqual(BoosterPickKind.Proposed, BoosterStagePick.Pick(List(Good(1, double.PositiveInfinity)), null).Kind);
    }

    [Test]
    public void OnABodyWithoutAir_TheBurnoutHeuristicDoesNotApply()
    {
        var pick = BoosterStagePick.Pick(List(Good(1, 500000)), null, new BoosterPickParams { AtmosphereDepthM = 0 });
        Assert.AreEqual(BoosterPickKind.Proposed, pick.Kind);
    }

    [Test]
    public void ThePlayersStage_Wins_EvenOverTheHeuristic_AndIsConfirmed()
    {
        var pick = BoosterStagePick.Pick(List(Good(3), Good(1, 95000)), 1);
        Assert.AreEqual(BoosterPickKind.Chosen, pick.Kind);
        Assert.AreEqual(1, pick.Stage);
        Assert.IsTrue(pick.Confirmed);
        StringAssert.Contains("above the atmosphere", pick.Notes[0]);
    }

    [Test]
    public void ThePlayersStage_NeverGetsPastTheGuards()
    {
        var port = Good(2); port.DropsDockingPort = true;
        var pick = BoosterStagePick.Pick(List(Good(3), port), 2);
        Assert.AreEqual(BoosterPickKind.Refused, pick.Kind);
        Assert.AreEqual(-1, pick.Stage);
        Assert.IsFalse(pick.HasStage);
        StringAssert.Contains("docking port", pick.Reasons[0]);

        var nothing = Good(2); nothing.DroppedPartCount = 0;
        Assert.AreEqual(BoosterPickKind.Refused, BoosterStagePick.Pick(List(nothing), 2).Kind);
    }

    [Test]
    public void AStageThatIsNotInTheList_IsRefused()
    {
        var pick = BoosterStagePick.Pick(List(Good(3)), 9);
        Assert.AreEqual(BoosterPickKind.Refused, pick.Kind);
        StringAssert.Contains("not in the stage list", pick.Reasons[0]);
    }

    [Test]
    public void NoList_GivesNone_OrRefusedWhenThePlayerChose()
    {
        Assert.AreEqual(BoosterPickKind.None, BoosterStagePick.Pick(null, null).Kind);
        Assert.AreEqual(BoosterPickKind.None, BoosterStagePick.Pick(new List<BoosterStageCandidate>(), null).Kind);
        Assert.AreEqual(BoosterPickKind.Refused, BoosterStagePick.Pick(null, 2).Kind);
        Assert.IsNotEmpty(BoosterStagePick.Pick(null, null).Reasons[0]);
    }

    [Test]
    public void TheProposal_IsAboutFiringOrder_NotTheStageNumber()
    {
        // The list is in firing order: the first that qualifies wins, whatever its number.
        var pick = BoosterStagePick.Pick(List(Good(1), Good(5)), null);
        Assert.AreEqual(1, pick.Stage);
    }
}
