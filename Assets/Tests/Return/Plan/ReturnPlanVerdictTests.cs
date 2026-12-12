using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.1: the pre-flight verdict: recoverable, tight, conflict, not recoverable, not checked.
public class ReturnPlanVerdictTests
{
    const double Gravity = 9.81;

    class Solver : IBoostbackSolver
    {
        public BoostbackEstimate Answer;
        public BoostbackEstimate Estimate(SeparationState s, ReturnPlace p, ReturnCaseResult prev, ReturnCaseSettings settings) => Answer;
    }

    static readonly ReturnPlace Pad = new ReturnPlace(ReturnPlace.PadId, "Pad", PlaceKind.Pad, "Kerbin", 0, 0, true);

    static BoosterModel Booster(bool command = true, double thrust = 200, double prop = 6) =>
        BoosterModel.Create(2, prop, thrust, 300, 1, new BoosterFlags(command, command, false, true, true));

    // A real plan result at a state: the booster of the test with a 700 m/s boostback.
    static ReturnPlanResult Plan(BoosterModel booster = null, BoostbackEstimate? estimate = null)
    {
        var solver = new Solver
        {
            Answer = estimate ?? new BoostbackEstimate(BoostbackEstimateStatus.Ok, null,
                new ReturnCaseResult(ReturnCaseKind.Boostback, -20000, 0, false, "x"), 700, 0, 0)
        };
        return ReturnPlanner.Needed(new SeparationState(0, new Vec3(636000, 0, 0), new Vec3(0, 600, 0)), booster ?? Booster(), Pad, solver,
            new ReturnPlanParams { SurfaceGravity = Gravity });
    }

    static SeparationPrediction Found(double cutTime, ReturnPlanResult atCut) => new SeparationPrediction
    {
        Found = true, Outcome = PredictionOutcome.Found, CutTimeS = cutTime, CrossingTimeS = cutTime + 3, AtCut = atCut,
    };

    static UpperStageResult Upper(bool ok, double spare = 400, double shortfall = 0) => new UpperStageResult
    {
        Computed = true, Ok = ok, AvailableMps = 3000, NeededMps = ok ? 3000 - spare : 3000 + shortfall, SpareMps = ok ? spare : 0,
        ShortfallMps = ok ? 0 : shortfall, Text = ok ? "the upper stack has enough" : "the upper stack falls " + shortfall + " m/s short",
    };

    [Test]
    public void ARecoverableBooster_WithRoomOnBothSides_IsRecoverable()
    {
        var v = ReturnPlanVerdict.Decide(Found(60, Plan()), Upper(true, 400));
        Assert.AreEqual(ReturnPlanVerdictKind.Recoverable, v.Kind, v.Text);
        Assert.IsTrue(v.BoosterCanReturn);
        Assert.AreEqual("", v.Reason);
        StringAssert.Contains("cut about 60 s after liftoff", v.Text);
        Assert.AreEqual(0.0, v.ShortfallMps, 0);
        Assert.IsTrue(v.PlansReturn(ConflictChoice.RecoverOriginalGoal));
        Assert.IsTrue(v.PlansReturn(ConflictChoice.ExpendBooster), "no conflict: the choice does not matter");
    }

    [Test]
    public void ACutCloseToTheEarliestAllowedMoment_IsTight()
    {
        var v = ReturnPlanVerdict.Decide(Found(30, Plan()), Upper(true, 400));
        Assert.AreEqual(ReturnPlanVerdictKind.RecoverableTight, v.Kind);
        StringAssert.Contains("earliest allowed moment", v.Text);
        Assert.IsTrue(v.BoosterCanReturn);
        Assert.IsTrue(v.PlansReturn(ConflictChoice.ExpendBooster));
    }

    [Test]
    public void TheTightCutBorder_IsMinPlusWindow()
    {
        Assert.AreEqual(ReturnPlanVerdictKind.RecoverableTight, ReturnPlanVerdict.Decide(Found(39.9, Plan()), Upper(true, 400)).Kind);
        Assert.AreEqual(ReturnPlanVerdictKind.Recoverable, ReturnPlanVerdict.Decide(Found(40, Plan()), Upper(true, 400)).Kind);
        var wide = new VerdictParams { TightCutWindowSeconds = 50 };
        Assert.AreEqual(ReturnPlanVerdictKind.RecoverableTight, ReturnPlanVerdict.Decide(Found(60, Plan()), Upper(true, 400), wide).Kind);
    }

    [Test]
    public void LittleSpareOnTheUpperStack_IsTight()
    {
        var v = ReturnPlanVerdict.Decide(Found(80, Plan()), Upper(true, 20));
        Assert.AreEqual(ReturnPlanVerdictKind.RecoverableTight, v.Kind);
        StringAssert.Contains("little spare", v.Text);
        Assert.AreEqual(ReturnPlanVerdictKind.Recoverable, ReturnPlanVerdict.Decide(Found(80, Plan()), Upper(true, 50)).Kind, "50 m/s is enough room");
        var both = ReturnPlanVerdict.Decide(Found(25, Plan()), Upper(true, 10));
        StringAssert.Contains("an early cut and little spare", both.Text);
    }

    [Test]
    public void AnUpperStackThatFallsShort_IsAConflict_WithTheShortfall()
    {
        var v = ReturnPlanVerdict.Decide(Found(60, Plan()), Upper(false, shortfall: 450));
        Assert.AreEqual(ReturnPlanVerdictKind.Conflict, v.Kind);
        Assert.AreEqual(450.0, v.ShortfallMps, 0);
        Assert.IsTrue(v.BoosterCanReturn);
        StringAssert.Contains("450 m/s short", v.Text);
    }

    [Test]
    public void AConflict_PlansTheReturn_UnlessTheBoosterIsExpended()
    {
        var v = ReturnPlanVerdict.Decide(Found(60, Plan()), Upper(false, shortfall: 450));
        Assert.IsTrue(v.PlansReturn(ConflictChoice.RecoverOriginalGoal), "recover anyway (the user's decision)");
        Assert.IsTrue(v.PlansReturn(ConflictChoice.RecoverLowerGoal));
        Assert.IsFalse(v.PlansReturn(ConflictChoice.ExpendBooster));
    }

    [Test]
    public void ABoosterThatNeverHoldsEnough_IsNotRecoverable_AndNeverPlansAReturn()
    {
        var p = new SeparationPrediction { Outcome = PredictionOutcome.NeverEnough, Reason = "the booster never holds enough Δv for its return in the predicted ascent" };
        var v = ReturnPlanVerdict.Decide(p, Upper(true));
        Assert.AreEqual(ReturnPlanVerdictKind.NotRecoverable, v.Kind);
        Assert.IsFalse(v.BoosterCanReturn);
        StringAssert.Contains("never holds enough", v.Reason);
        foreach (ConflictChoice c in new[] { ConflictChoice.RecoverOriginalGoal, ConflictChoice.RecoverLowerGoal, ConflictChoice.ExpendBooster })
            Assert.IsFalse(v.PlansReturn(c));
    }

    [Test]
    public void LostGeometryAtTheCut_IsNotRecoverable()
    {
        var lost = Plan(estimate: BoostbackEstimate.Failed(BoostbackEstimateStatus.NoImpact, "no impact point"));
        var v = ReturnPlanVerdict.Decide(Found(60, lost), Upper(true));
        Assert.AreEqual(ReturnPlanVerdictKind.NotRecoverable, v.Kind);
        StringAssert.Contains("no impact point", v.Reason);
    }

    [Test]
    public void ARefusalOtherThanDeltaV_AtTheCut_IsNotRecoverable()
    {
        // No command part: no control source.
        var v = ReturnPlanVerdict.Decide(Found(60, Plan(Booster(command: false))), Upper(true));
        Assert.AreEqual(ReturnPlanVerdictKind.NotRecoverable, v.Kind);
        Assert.IsNotEmpty(v.Reason);
        // Too little thrust to land.
        var weak = ReturnPlanVerdict.Decide(Found(60, Plan(Booster(thrust: 20))), Upper(true));
        Assert.AreEqual(ReturnPlanVerdictKind.NotRecoverable, weak.Kind);
    }

    [Test]
    public void ADeltaVRefusalAtTheCut_IsNotWhatMakesItNotRecoverable()
    {
        // At the cut the booster is a few m/s short (the lead): the prediction already says when to cut, so this is not a refusal.
        var shortPlan = Plan(Booster(prop: 0.8));
        Assert.IsTrue(shortPlan.Budget.Has(ReturnRefusalKind.DeltaV));
        var v = ReturnPlanVerdict.Decide(Found(60, shortPlan), Upper(true));
        Assert.AreNotEqual(ReturnPlanVerdictKind.NotRecoverable, v.Kind);
    }

    [Test]
    public void NoDataOrUnclear_IsNotChecked_NeverAClaim()
    {
        var none = ReturnPlanVerdict.Decide(new SeparationPrediction { Outcome = PredictionOutcome.NoData, Reason = "no samples" }, Upper(true));
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, none.Kind);
        Assert.AreEqual("no samples", none.Reason);
        Assert.IsFalse(none.BoosterCanReturn);
        Assert.IsFalse(none.PlansReturn(ConflictChoice.RecoverOriginalGoal));
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, ReturnPlanVerdict.Decide(new SeparationPrediction { Outcome = PredictionOutcome.Unclear }, Upper(true)).Kind);
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, ReturnPlanVerdict.Decide(null, Upper(true)).Kind);
    }

    [Test]
    public void AFoundCutWhosePlanIsNotComputed_IsNotChecked()
    {
        var v = ReturnPlanVerdict.Decide(Found(60, null), Upper(true));
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, v.Kind);
        var notReady = new ReturnPlanResult { Status = PlanStatus.NotReady, Reason = "x" };
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, ReturnPlanVerdict.Decide(Found(60, notReady), Upper(true)).Kind);
    }

    [Test]
    public void AnUpperStackThatWasNotChecked_LeavesARecoverableBooster_WithANote()
    {
        var v = ReturnPlanVerdict.Decide(Found(60, Plan()), null);
        Assert.AreEqual(ReturnPlanVerdictKind.Recoverable, v.Kind);
        StringAssert.Contains("not checked", v.Text);
        var notComputed = ReturnPlanVerdict.Decide(Found(60, Plan()), new UpperStageResult { Computed = false, Text = "no upper stage list" });
        Assert.AreEqual(ReturnPlanVerdictKind.Recoverable, notComputed.Kind);
        StringAssert.Contains("no upper stage list", notComputed.Text);
    }

    [Test]
    public void ABoosterThatKeepsSpareAllAlong_IsRecoverable_WithoutACutTime()
    {
        var p = new SeparationPrediction { Outcome = PredictionOutcome.KeepsSpare, Reason = "spare" };
        var v = ReturnPlanVerdict.Decide(p, Upper(true, 400));
        Assert.AreEqual(ReturnPlanVerdictKind.Recoverable, v.Kind);
        StringAssert.Contains("keeps spare", v.Text);
    }

    [Test]
    public void NotChecked_CarriesItsReason()
    {
        var v = ReturnPlanVerdict.NotChecked("the option is off");
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, v.Kind);
        Assert.AreEqual("the option is off", v.Reason);
        StringAssert.Contains("the option is off", v.Text);
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, ReturnPlanVerdict.NotChecked(null).Kind);
        Assert.AreEqual("", ReturnPlanVerdict.NotChecked(null).Reason);
    }

    [Test]
    public void TheVerdictKeepsWhatItWasBuiltFrom()
    {
        var prediction = Found(60, Plan());
        var upper = Upper(true);
        var v = ReturnPlanVerdict.Decide(prediction, upper);
        Assert.AreSame(prediction, v.Prediction);
        Assert.AreSame(upper, v.Upper);
    }
}
