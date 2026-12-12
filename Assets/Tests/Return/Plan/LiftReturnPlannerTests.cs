using System;
using System.Collections.Generic;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;
using NUnit.Framework;

// R3.2: the orchestration of the Lift's return plan on the AscentPredictorHookTests rocket (30 -> 14 t booster, a decoupler, 12 -> 5 t upper
// stage) with a fake solver: the plan picks the stage, predicts the cut, checks the upper stack, and says "not checked" instead of guessing.
public class LiftReturnPlannerTests
{
    static AscentPredictor.Body Kerbin() => new AscentPredictor.Body
    {
        mu = 3.5316e12, radius = 600000, atmosphere_depth = 70000,
        pressure = h => 101.325 * Math.Exp(-h / 5600), density = h => 1.2 * Math.Exp(-h / 5600),
    };

    static List<AscentPredictor.StageReading> Rocket()
    {
        var list = new List<AscentPredictor.StageReading>();
        var first = new AscentPredictor.StageReading { stage = 2, start_mass = 30, end_mass = 14, burn_time_s = 16 / (650 / (310 * 9.80665)), thrust_asl = 600, thrust_vac = 650 };
        first.engines.Add(new AscentPredictor.EngineReading { thrust_asl = 600, thrust_vac = 650, isp_vac = 310 });
        list.Add(first);
        list.Add(new AscentPredictor.StageReading { stage = 1, start_mass = 14, end_mass = 12 });
        var upper = new AscentPredictor.StageReading { stage = 0, start_mass = 12, end_mass = 5, burn_time_s = 7 / (60 / (340 * 9.80665)), thrust_asl = 30, thrust_vac = 60 };
        upper.engines.Add(new AscentPredictor.EngineReading { thrust_asl = 30, thrust_vac = 60, isp_vac = 340 });
        list.Add(upper);
        return list;
    }

    static GravityTurnControl Control() => new GravityTurnControl
    {
        kick_speed_mps = 100, kick_deg = 7.5f, hold_time_s = 45, max_throttle = 1, min_throttle = 0.25f, max_twr = 2.5f, max_q_kpa = 40,
    };

    static AscentPredictor.Start Start() => new AscentPredictor.Start
    {
        radius = 601500, vertical_speed = 100, horizontal_speed = 0, rotation_speed = 174.5, mass = 29, full_thrust = 604, drag_area = 0,
    };

    static AscentPredictor Predictor(float targetKm = 80f) => new AscentPredictor(Kerbin(), Rocket(), Start(), Control(), targetKm, 0.08f);

    static readonly ReturnPlace Pad = new ReturnPlace(ReturnPlace.PadId, "Pad", PlaceKind.Pad, "Kerbin", 0, 0, true);

    class FakeSolver : IBoostbackSolver
    {
        public int Calls;
        public double Dv = 300;
        public BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings)
        {
            Calls++;
            return new BoostbackEstimate(BoostbackEstimateStatus.Ok, null, new ReturnCaseResult(ReturnCaseKind.Boostback, -20000, 0, false, "test"), Dv, 0, 0);
        }
    }

    static StageCase Case(bool parallel = false, int burnStage = 2, BoosterModel model = null)
    {
        var c = new StageCase
        {
            Candidate = new BoosterStageCandidate { Stage = 1, DroppedPartCount = 3, DroppedEngineCount = 1, DropsCommandPart = false, BurnoutAltitudeM = double.NaN },
            Model = model ?? BoosterModel.Create(2, 16, 600, 310, 1, new BoosterFlags(true, true, false, true, true)),
            BurnReadoutStage = burnStage,
            ParallelBurn = parallel,
            BurnStartMassT = 30,
            BurnDvVac = 310 * 9.80665 * Math.Log(30.0 / 14.0) / 1000.0 * 1000.0,
            MayStage = true,
        };
        return c;
    }

    static LiftReturnInput Input(FakeSolver solver, params StageCase[] cases)
    {
        var input = new LiftReturnInput
        {
            Place = Pad, Solver = solver, Predictor = Predictor(), Readings = Rocket(), KickDeg = 7.5f, HoldS = 45,
            PredictorForTarget = km => Predictor((float)km), TargetKm = 80, BodyName = "Kerbin", Mu = 3.5316e12, BodyRadiusM = 600000, AtmosphereDepthM = 70000,
            UT0 = 1000, Up0 = new Vec3(1, 0, 0), Downrange = new Vec3(0, 1, 0), SpinAxis = new Vec3(0, 0, 1), SpinRate = 2.9e-4,
            AllStages = new List<StageDv> { new StageDv { Stage = 2, DeltaVVac = 3700 }, new StageDv { Stage = 0, DeltaVVac = 3300 } },
            RecoveryPoints = FactState.Yes, SaveDelaySeconds = 2, AllowQuickLoad = FactState.Yes,
        };
        input.Stages = new List<StageCase>(cases);
        return input;
    }

    [Test]
    public void AGoodBooster_GetsAnExpectedSeparationTime_AndTheSolverIsCalledAFewTensOfTimes()
    {
        var solver = new FakeSolver();
        var result = LiftReturnPlanner.Plan(Input(solver, Case()));
        Assert.IsTrue(result.Pick.HasStage, string.Join("; ", result.Lines));
        Assert.AreEqual(1, result.Pick.Stage);
        Assert.AreEqual(0, result.PredictorIndex, "the booster burns in the predictor's first burning stage, whatever the game's stage number");
        Assert.IsNotNull(result.Prediction);
        Assert.IsTrue(result.Prediction.Found, result.Prediction.Reason);
        Assert.Greater(result.ExpectedSeparationS, 0);
        var burnout = new List<AscentPredictor.FlySample>();
        Predictor().Fly(7.5f, 45, 1, null, null, f => burnout.Add(f));
        LiftReturnMapping.Burnout(burnout, 0, out _, out double burnoutS);
        Assert.Less(result.ExpectedSeparationS, burnoutS + 1e-9, "the cut is before the booster's burn-out");
        Assert.LessOrEqual(solver.Calls, 40, "a few tens of solves at most");
        Assert.Greater(solver.Calls, 0);
        Assert.IsNotNull(result.Upper, "the upper stack is checked after the cut");
        Assert.IsTrue(result.Upper.Computed);
        Assert.IsFalse(double.IsNaN(result.DvAfterCutMps));
        Assert.IsNotNull(result.CrossCheck);
        Assert.IsNull(result.RefusalText, string.Join("; ", result.Lines));
        Assert.AreNotEqual(ReturnPlanVerdictKind.NotChecked, result.Verdict.Kind, result.Verdict.Text);
        StringAssert.Contains("return plan:", result.Lines[0]);
    }

    [Test]
    public void ABoosterThatBurnsWithTheUpperStage_IsNotChecked_NotRefused()
    {
        var solver = new FakeSolver();
        var result = LiftReturnPlanner.Plan(Input(solver, Case(parallel: true)));
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, result.Verdict.Kind);
        StringAssert.Contains("parallel", result.Verdict.Text);
        Assert.AreEqual(0, solver.Calls, "nothing was predicted");
        Assert.IsNull(result.RefusalText, "a plan that cannot be checked never refuses the start");
    }

    [Test]
    public void ABoosterWhoseBurnIsNotInTheAscent_IsNotChecked()
    {
        var result = LiftReturnPlanner.Plan(Input(new FakeSolver(), Case(burnStage: 7)));
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, result.Verdict.Kind);
    }

    [Test]
    public void AnInvalidBoosterModel_BlocksTheStart()
    {
        var result = LiftReturnPlanner.Plan(Input(new FakeSolver(), Case(model: BoosterModel.Create(0, 0, 0, 0, 0, default(BoosterFlags)))));
        Assert.IsTrue(result.Warnings.HasBlock);
        Assert.IsNotNull(result.RefusalText);
        StringAssert.StartsWith("Return plan:", result.RefusalText);
    }

    [Test]
    public void NoCandidateStage_BlocksTheStart_AndSaysSo()
    {
        var result = LiftReturnPlanner.Plan(Input(new FakeSolver()));
        Assert.IsFalse(result.Pick.HasStage);
        Assert.IsTrue(result.Warnings.HasBlock);
        Assert.IsNotNull(result.RefusalText);
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, result.Verdict.Kind);
    }

    [Test]
    public void ARecoveryThatCannotBeRetried_WarnsButNeverRefuses()
    {
        var input = Input(new FakeSolver(), Case());
        input.AllowQuickLoad = FactState.No;
        input.RecoveryPoints = FactState.No;
        var result = LiftReturnPlanner.Plan(input);
        Assert.IsNull(result.RefusalText, string.Join("; ", result.Lines));
        Assert.IsTrue(result.Warnings.HasWarn || result.Warnings.Count > 0);
    }

    [Test]
    public void AFailingSolver_IsCaught_AndGivesAVerdictNotAnException()
    {
        var solver = new FakeSolver();
        var input = Input(solver, Case());
        input.Solver = new ThrowingSolver();
        LiftReturnPlanResult result = null;
        result = LiftReturnPlanner.Plan(input);   // an exception would fail the test here
        Assert.IsNotNull(result.Verdict);
        Assert.IsNull(result.RefusalText, "an unreadable prediction never refuses a start");
    }

    class ThrowingSolver : IBoostbackSolver
    {
        public BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings) =>
            throw new InvalidOperationException("solver down");
    }

    [Test]
    public void ATargetTooLowForTheCut_OrAnEmptyInput_NeverThrows()
    {
        Assert.IsNotNull(LiftReturnPlanner.Plan(null));
        var r = LiftReturnPlanner.Plan(new LiftReturnInput());
        Assert.AreEqual(ReturnPlanVerdictKind.NotChecked, r.Verdict.Kind);
        Assert.IsNull(r.RefusalText);
    }

    [Test]
    public void ThePlan_NeverTouchesTheInputStages()
    {
        var c = Case();
        var input = Input(new FakeSolver(), c);
        LiftReturnPlanner.Plan(input);
        Assert.IsTrue(double.IsNaN(c.Candidate.BurnoutAltitudeM), "the plan works on copies of the candidates");
        Assert.AreEqual(1, input.Stages.Count);
    }
}
