using System.Collections.Generic;
using NUnit.Framework;
using SkySpaceAgency.AppUI;
using SkySpaceAgency.Bridge;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Pilot.Game;

// R2.5, the Return tab live: the text rules of the live boxes, the marker's progress and the choice of the booster's recovery
// record. Pure: no UI element, no game.
public class ReturnLiveModelTests
{
    const string Guid1 = "11111111-1111-1111-1111-111111111111";
    const string Guid2 = "22222222-2222-2222-2222-222222222222";

    static BoosterFacts Facts(string name = "Explorer II", int engines = 3, int stages = 2,
        RecoveryLookup rec = RecoveryLookup.NotRead, double met = double.NaN, string status = null) =>
        new BoosterFacts(name, engines, stages, rec, met, status);

    // ---- the Booster box ----

    [Test]
    public void StageBox_ShowsOnlyWhatWasRead()
    {
        Assert.AreEqual("Explorer II", ReturnLiveModel.StageTitle(Facts()));
        Assert.AreEqual("3 engines · 2 stages", ReturnLiveModel.StageDetail(Facts()));
        Assert.AreEqual("1 engine · 1 stage", ReturnLiveModel.StageDetail(Facts(engines: 1, stages: 1)));
        Assert.AreEqual("0 engines", ReturnLiveModel.StageDetail(Facts(engines: 0, stages: -1)));
        Assert.AreEqual("2 stages", ReturnLiveModel.StageDetail(Facts(engines: -1, stages: 2)));
        // A vessel with a name and no counts: the detail says so instead of inventing numbers.
        Assert.AreEqual(ReturnLiveModel.NoCountsDetail, ReturnLiveModel.StageDetail(Facts(engines: -1, stages: -1)));
    }

    [Test]
    public void StageBox_NothingReadYet_SaysStartReadsTheVessel()
    {
        BoosterFacts none = BoosterFacts.None;
        Assert.IsFalse(none.HasVessel);
        Assert.AreEqual(ReturnLiveModel.IdleStageTitle, ReturnLiveModel.StageTitle(none));
        Assert.AreEqual(ReturnLiveModel.IdleStageDetail, ReturnLiveModel.StageDetail(none));
        Assert.AreEqual(ReturnLiveModel.IdleStageTitle, ReturnLiveModel.StageTitle(Facts(name: "  ")));
    }

    // ---- the recovery line ----

    [Test]
    public void RecoveryLine_IsHonestInEveryCase()
    {
        string text = ReturnLiveModel.RecoveryLine(BoosterFacts.None, out bool found);
        Assert.AreEqual(ReturnLiveModel.RecoveryNotUsed, text);
        StringAssert.Contains("Return flies the booster itself", text);
        Assert.IsFalse(found);

        text = ReturnLiveModel.RecoveryLine(Facts(rec: RecoveryLookup.NoRecord), out found);
        StringAssert.Contains("no recovery point", text);
        Assert.IsFalse(found);

        text = ReturnLiveModel.RecoveryLine(Facts(rec: RecoveryLookup.Unavailable), out found);
        StringAssert.Contains("not readable", text);
        Assert.IsFalse(found);

        text = ReturnLiveModel.RecoveryLine(Facts(rec: RecoveryLookup.Found, met: 144, status: "Ready"), out found);
        Assert.IsTrue(found);
        StringAssert.Contains("T+2:24", text);
        StringAssert.Contains("Ready", text);
        StringAssert.Contains("Return flies the booster itself", text);

        // A record without a stored mission time: found, but no T+ claimed.
        text = ReturnLiveModel.RecoveryLine(Facts(rec: RecoveryLookup.Found), out found);
        Assert.IsTrue(found);
        StringAssert.DoesNotContain("T+", text);
    }

    // ---- the tiles ----

    [Test]
    public void SeparateAt_IsTheRecoveryPointsMet_ElseADash()
    {
        Assert.AreEqual("2:24", ReturnLiveModel.SeparateAt(Facts(rec: RecoveryLookup.Found, met: 144)));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.SeparateAt(Facts(rec: RecoveryLookup.Found)));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.SeparateAt(Facts(rec: RecoveryLookup.NoRecord, met: 144)));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.SeparateAt(BoosterFacts.None));
    }

    [Test]
    public void Met_FormatsAndRefusesBadNumbers()
    {
        Assert.AreEqual("0:00", ReturnLiveModel.Met(0));
        Assert.AreEqual("0:59", ReturnLiveModel.Met(59.4));
        Assert.AreEqual("1:00", ReturnLiveModel.Met(59.6));
        Assert.AreEqual("2:24", ReturnLiveModel.Met(144));
        Assert.AreEqual("1:00:05", ReturnLiveModel.Met(3605));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.Met(double.NaN));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.Met(-1));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.Met(double.PositiveInfinity));
    }

    [Test]
    public void Dv_IsWholeMetresPerSecondOrADash()
    {
        Assert.AreEqual("640", ReturnLiveModel.Dv(639.6));
        Assert.AreEqual("0", ReturnLiveModel.Dv(0));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.Dv(double.NaN));
        Assert.AreEqual(ReturnLiveModel.Dash, ReturnLiveModel.Dv(double.NegativeInfinity));
    }

    [Test]
    public void BudgetNote_CallsTheLandingFigureAPlaceholder()
    {
        string note = ReturnLiveModel.BudgetNote(600);
        StringAssert.Contains("placeholder", note);
        StringAssert.Contains("600 m/s", note);
        StringAssert.Contains("no entry burn", note);
        StringAssert.StartsWith("*", note);
        Assert.AreEqual("m/s*", ReturnLiveModel.LandingUnit);
        StringAssert.Contains("placeholder", ReturnLiveModel.BudgetNote(double.NaN));
    }

    // ---- the marker ----

    [Test]
    public void Marker_HiddenWithoutARun_KeptAtTheEnd()
    {
        Assert.IsNaN(ReturnLiveModel.MarkerProgress(ReturnPhase.Idle, 0.5));
        Assert.AreEqual(0.0, ReturnLiveModel.MarkerProgress(ReturnPhase.Separation, 0), 1e-12);
        // An ended run keeps its last place: Landed, Aborted, Failed.
        Assert.AreEqual(1.0, ReturnLiveModel.MarkerProgress(ReturnPhase.Landed, 1), 1e-12);
        Assert.AreEqual(0.4, ReturnLiveModel.MarkerProgress(ReturnPhase.Aborted, 0.4), 1e-12);
        Assert.AreEqual(0.7, ReturnLiveModel.MarkerProgress(ReturnPhase.Failed, 0.7), 1e-12);
    }

    [Test]
    public void Marker_BadProgressHidesAndOutOfRangeClamps()
    {
        Assert.IsNaN(ReturnLiveModel.MarkerProgress(ReturnPhase.Coast, double.NaN));
        Assert.IsNaN(ReturnLiveModel.MarkerProgress(ReturnPhase.Coast, double.PositiveInfinity));
        Assert.AreEqual(0.0, ReturnLiveModel.MarkerProgress(ReturnPhase.Coast, -3), 1e-12);
        Assert.AreEqual(1.0, ReturnLiveModel.MarkerProgress(ReturnPhase.Coast, 9), 1e-12);
    }

    [Test]
    public void Marker_FollowsTheStateMachinesProgress()
    {
        // From the separation to the pad, the progress the pilot reports never goes backwards phase to phase.
        double last = -1;
        foreach (ReturnPhase ph in new[] { ReturnPhase.Separation, ReturnPhase.Clearance, ReturnPhase.Flip, ReturnPhase.Boostback,
            ReturnPhase.Coast, ReturnPhase.Descent, ReturnPhase.EntryBurn, ReturnPhase.LandingBurn, ReturnPhase.Landed })
        {
            double p = ReturnLiveModel.MarkerProgress(ph, ReturnProgress.At(ph, 0));
            Assert.GreaterOrEqual(p, last - 1e-12, ph.ToString());
            last = p;
        }
    }

    // ---- the planned texts ----

    [Test]
    public void PlannedTexts_SayWhatIsLiveAndWhatIsNot()
    {
        StringAssert.Contains("Start flies the return", ReturnLiveModel.PlannedPillText);
        StringAssert.Contains("Planned", ReturnLiveModel.PlannedPillText);
        StringAssert.Contains("auto-start", ReturnLiveModel.PlannedPillText);
        StringAssert.Contains("recording", ReturnLiveModel.PlannedPillText);
        Assert.AreEqual(ReturnLiveModel.PlannedPillText, ReturnTab.PlannedMessage);
        StringAssert.Contains("Planned", ReturnLiveModel.PlannedSwitchTip);
        StringAssert.Contains("Start button", ReturnLiveModel.PlannedSwitchesNote);
    }

    // ---- the booster's recovery record ----

    static BridgeRecord Rec(string vessel, string parent, double ut, double? met = null, BridgeStatus status = BridgeStatus.Ready) =>
        new BridgeRecord { VesselGuid = vessel, ParentVesselGuid = parent, CapturedUT = ut, CapturedMET = met, Status = status };

    [Test]
    public void RecordPick_NewestOfTheBooster_AnyParent()
    {
        var list = new List<BridgeRecord> { Rec(Guid1, "p1", 100, 10), Rec(Guid2, "p2", 900, 90), Rec(Guid1, null, 300, 30) };
        BridgeRecord r = BoosterRecordPick.Newest(list, Guid1);
        Assert.AreEqual(30.0, r.CapturedMET.Value, 1e-12);
        Assert.IsNull(BoosterRecordPick.Newest(list, "33333333-3333-3333-3333-333333333333"));
        Assert.IsNull(BoosterRecordPick.Newest(null, Guid1));
        Assert.IsNull(BoosterRecordPick.Newest(list, null));
        Assert.IsNull(BoosterRecordPick.Newest(list, ""));
    }

    [Test]
    public void RecordPick_ParentHintKeepsItsOldRule()
    {
        // The newest record WITH a parent: the newer one without a parent does not hide it.
        var list = new List<BridgeRecord> { Rec(Guid1, "old", 100), Rec(Guid1, "new", 300), Rec(Guid1, null, 500), Rec(Guid2, "other", 900) };
        Assert.AreEqual("new", BoosterRecordPick.NewestParent(list, Guid1));
        Assert.IsNull(BoosterRecordPick.NewestParent(list, "33333333-3333-3333-3333-333333333333"));
        Assert.IsNull(BoosterRecordPick.NewestParent(new List<BridgeRecord> { Rec(Guid1, null, 1) }, Guid1));
        // A tie on the capture time takes the later one in the list, as ParentHint always did.
        Assert.AreEqual("b", BoosterRecordPick.NewestParent(new List<BridgeRecord> { Rec(Guid1, "a", 5), Rec(Guid1, "b", 5) }, Guid1));
    }

    [Test]
    public void RecordPick_DescribeTurnsARecordIntoFacts()
    {
        Assert.AreEqual(RecoveryLookup.Unavailable, BoosterRecordPick.Describe(false, null, out double met, out string status));
        Assert.IsNaN(met);
        Assert.IsNull(status);
        Assert.AreEqual(RecoveryLookup.NoRecord, BoosterRecordPick.Describe(true, null, out met, out status));
        Assert.AreEqual(RecoveryLookup.Found, BoosterRecordPick.Describe(true, Rec(Guid1, "p", 1, 144, BridgeStatus.Landed), out met, out status));
        Assert.AreEqual(144, met, 1e-12);
        Assert.AreEqual("Landed", status);
        Assert.AreEqual(RecoveryLookup.Found, BoosterRecordPick.Describe(true, Rec(Guid1, "p", 1, null, BridgeStatus.Unknown), out met, out status));
        Assert.IsNaN(met);
        Assert.IsNull(status);
    }

    [Test]
    public void BoosterFacts_RefuseBadNumbers()
    {
        var f = new BoosterFacts("x", -5, -2, RecoveryLookup.Found, -1, " ");
        Assert.AreEqual(-1, f.EngineCount);
        Assert.AreEqual(-1, f.StageCount);
        Assert.IsNaN(f.RecoveryMet);
        Assert.IsNull(f.RecoveryStatus);
        Assert.IsFalse(f.HasRecoveryMet);
        var g = BoosterFacts.None.WithRecovery(RecoveryLookup.Found, 12, "Ready");
        Assert.IsTrue(g.HasRecoveryMet);
        Assert.IsFalse(g.HasVessel);
    }
}
