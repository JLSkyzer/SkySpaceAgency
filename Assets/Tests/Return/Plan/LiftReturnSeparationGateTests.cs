using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.3: the gate of the in-flight separation. With the option off, or without a plan, Lift gets no sequence at all: nothing is read, nothing
// is logged and a tick costs one null check. A sequence is armed only for a plan that says the booster returns, with a stage that may be fired.
public class LiftReturnSeparationGateTests
{
    static LiftReturnPlanResult Plan(ReturnPlanVerdictKind kind = ReturnPlanVerdictKind.Recoverable, bool mayStage = true, bool parallel = false,
        bool validModel = true, bool pickStage = true, int stage = 2)
    {
        var r = new LiftReturnPlanResult
        {
            Verdict = new ReturnPlanVerdict { Kind = kind, Reason = kind == ReturnPlanVerdictKind.NotRecoverable ? "too heavy" : "" },
        };
        if (pickStage)
        {
            r.Pick.Kind = BoosterPickKind.Proposed;
            r.Pick.Stage = stage;
        }
        r.Booster = new StageCase
        {
            Candidate = new BoosterStageCandidate { Stage = stage, DroppedPartCount = 5, DroppedEngineCount = 2 },
            Model = validModel ? BoosterModel.Create(10, 80, 1500, 300, 3, default(BoosterFlags)) : BoosterModel.Create(0, 0, 0, 0, 0, default(BoosterFlags)),
            MayStage = mayStage,
            MayStageReason = mayStage ? "" : "a parachute",
            ParallelBurn = parallel,
        };
        return r;
    }

    static readonly ConflictChoice Default = LiftReturnSeparationGate.DefaultConflictChoice;

    [Test]
    public void TheDefaultChoice_IsTheUsersDecision_RecoverAnywayAndWarn()
    {
        Assert.AreEqual(ConflictChoice.RecoverOriginalGoal, LiftReturnSeparationGate.DefaultConflictChoice);
    }

    [Test]
    public void OptionOff_NeverArms_AndSaysNothing()
    {
        var a = LiftReturnSeparationGate.Decide(false, Plan(), Default);
        Assert.IsFalse(a.Arm);
        Assert.IsNull(a.Message, "no line is logged with the option off");
    }

    [Test]
    public void NoPlan_NeverArms_AndSaysNothing()
    {
        var a = LiftReturnSeparationGate.Decide(true, null, Default);
        Assert.IsFalse(a.Arm);
        Assert.IsNull(a.Message);
        var b = LiftReturnSeparationGate.Decide(false, null, Default);
        Assert.IsFalse(b.Arm);
        Assert.IsNull(b.Message);
    }

    [Test]
    public void ARecoverableOrTightPlan_Arms()
    {
        foreach (var kind in new[] { ReturnPlanVerdictKind.Recoverable, ReturnPlanVerdictKind.RecoverableTight })
        {
            var a = LiftReturnSeparationGate.Decide(true, Plan(kind), Default);
            Assert.IsTrue(a.Arm, kind.ToString());
            StringAssert.Contains("armed for stage 2", a.Message);
        }
    }

    [Test]
    public void AConflict_ArmsForRecoverAnyway_ButNotWhenTheBoosterIsGivenUp()
    {
        Assert.IsTrue(LiftReturnSeparationGate.Decide(true, Plan(ReturnPlanVerdictKind.Conflict), ConflictChoice.RecoverOriginalGoal).Arm);
        Assert.IsTrue(LiftReturnSeparationGate.Decide(true, Plan(ReturnPlanVerdictKind.Conflict), ConflictChoice.RecoverLowerGoal).Arm);
        var expend = LiftReturnSeparationGate.Decide(true, Plan(ReturnPlanVerdictKind.Conflict), ConflictChoice.ExpendBooster);
        Assert.IsFalse(expend.Arm);
        StringAssert.Contains("expend", expend.Message);
    }

    [Test]
    public void ANotRecoverableOrNotCheckedPlan_NeverArms_AndSaysWhy()
    {
        var no = LiftReturnSeparationGate.Decide(true, Plan(ReturnPlanVerdictKind.NotRecoverable), Default);
        Assert.IsFalse(no.Arm);
        StringAssert.Contains("NotRecoverable", no.Message);
        var unknown = LiftReturnSeparationGate.Decide(true, Plan(ReturnPlanVerdictKind.NotChecked), Default);
        Assert.IsFalse(unknown.Arm);
        StringAssert.Contains("not armed", unknown.Message);
    }

    [Test]
    public void AStageThatMayNotBeFired_NeverArms_TheAscentGoesOn()
    {
        var a = LiftReturnSeparationGate.Decide(true, Plan(mayStage: false), Default);
        Assert.IsFalse(a.Arm);
        StringAssert.Contains("may not be fired", a.Message);
        StringAssert.Contains("a parachute", a.Message);
        StringAssert.Contains("without an early separation", a.Message);
    }

    [Test]
    public void AParallelBurnBooster_NeverArms()
    {
        var a = LiftReturnSeparationGate.Decide(true, Plan(parallel: true), Default);
        Assert.IsFalse(a.Arm);
        StringAssert.Contains("parallel", a.Message);
    }

    [Test]
    public void AnInvalidBoosterModel_OrNoPickedStage_NeverArms()
    {
        Assert.IsFalse(LiftReturnSeparationGate.Decide(true, Plan(validModel: false), Default).Arm);
        Assert.IsFalse(LiftReturnSeparationGate.Decide(true, Plan(pickStage: false), Default).Arm);
    }

    [Test]
    public void ABoosterReadThatDoesNotMatchThePick_NeverArms()
    {
        var r = Plan();
        r.Pick.Stage = 3; // the pick moved, the read is of stage 2
        Assert.IsFalse(LiftReturnSeparationGate.Decide(true, r, Default).Arm);
    }

    [Test]
    public void APlanWithoutAVerdict_NeverArms()
    {
        var r = Plan();
        r.Verdict = null;
        Assert.IsFalse(LiftReturnSeparationGate.Decide(true, r, Default).Arm);
    }
}
