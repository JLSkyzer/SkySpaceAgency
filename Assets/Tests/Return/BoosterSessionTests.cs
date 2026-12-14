using SkySpaceAgency.Bridge;
using SkySpaceAgency.Return.Session;
using NUnit.Framework;

public class BoosterSessionTests
{
    const string Upper = "d9d104e3-fcc4-4540-affa-1f2342fa15a4";
    const string Booster = "3de7a734-c281-43d7-991e-504ba80cfe16";

    static BridgeRecord Save(double ut = 1002, BridgeStatus status = BridgeStatus.Ready) =>
        new BridgeRecord { Id = "r1", VesselGuid = Booster, ParentVesselGuid = Upper, CapturedUT = ut, Status = status };

    static BoosterRead Read(BridgePhase phase, string active, double real = 0, double ut = 1003, bool ready = true,
        bool pending = false, params BridgeRecord[] records) => new BoosterRead
        {
            Bridge = new BridgeState { Available = true, Phase = phase, IsCapturePending = pending, Records = records, ActiveRecordId = "r1" },
            ActiveGuid = active, RealTime = real, UT = ut, VesselReady = ready
        };

    static BoosterSession Separated()
    {
        var s = new BoosterSession();
        s.Separated(Upper, 1000);
        return s;
    }

    [Test]
    public void ThePauseWaitsForTheSave()
    {
        var s = Separated();
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper, pending: true, records: Save())));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper)));
        Assert.AreEqual(BoosterAction.PauseAtSave, s.Step(Read(BridgePhase.Idle, Upper, records: Save())));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper, records: Save())), "once");
    }

    [Test]
    public void AnOldOrForeignSave_IsNotOurs_AndNoSaveEndsTheWait()
    {
        var s = Separated();
        var foreign = Save();
        foreign.ParentVesselGuid = Booster;
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper, records: new[] { Save(500), foreign })));
        Assert.AreEqual(BoosterAction.NoSave, s.Step(Read(BridgePhase.Idle, Upper, ut: 1000 + BoosterSession.RecordWaitS + 1)));
        Assert.IsFalse(s.Active);
    }

    [Test]
    public void OnTheBooster_PausesOnceAfterItsFiguresAreThere_ThenBackOnTheUpperStage()
    {
        var s = Separated();
        s.Step(Read(BridgePhase.Idle, Upper, records: Save()));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.LoadingStage, null, 10, records: Save())));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.FlyingStage, Booster, 11, records: Save())));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.FlyingStage, Booster, 14, ready: false, records: Save())));
        Assert.AreEqual(BoosterAction.PauseOnBooster, s.Step(Read(BridgePhase.FlyingStage, Booster, 14.5, records: Save())));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.FlyingStage, Booster, 30, records: Save())), "once per visit");
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.LoadingMission, null, 60, records: Save())));
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Booster, 61, records: Save())), "never on the booster");
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper.ToUpperInvariant(), 62, records: Save())), "settling");
        Assert.AreEqual(BoosterAction.BackOnUpper, s.Step(Read(BridgePhase.Idle, Upper.ToUpperInvariant(), 63.5, records: Save())));
        Assert.IsFalse(s.Active);
    }

    [Test]
    public void WithoutLeaving_NothingResumes()
    {
        var s = Separated();
        s.Step(Read(BridgePhase.Idle, Upper, records: Save()));
        for (int i = 0; i < 5; i++)
            Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper, i, records: Save())));
    }

    [Test]
    public void FlownBeforeTheSaveWasRead_StillWorks()
    {
        var s = Separated();
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.FlyingStage, Booster, 0, records: Save())));
        Assert.AreEqual(BoosterAction.PauseOnBooster, s.Step(Read(BridgePhase.FlyingStage, Booster, 3, records: Save())));
        s.Step(Read(BridgePhase.Idle, Upper, 9, records: Save()));
        Assert.AreEqual(BoosterAction.BackOnUpper, s.Step(Read(BridgePhase.Idle, Upper, 11, records: Save())));
    }

    [Test]
    public void NothingHappensWithoutASeparation_OrAfterAReset()
    {
        var s = new BoosterSession();
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper, records: Save())));
        s = Separated();
        s.Reset();
        Assert.AreEqual(BoosterAction.None, s.Step(Read(BridgePhase.Idle, Upper, records: Save())));
    }
}
