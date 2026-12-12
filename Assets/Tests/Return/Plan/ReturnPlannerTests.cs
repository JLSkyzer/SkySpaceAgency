using System;
using System.Collections.Generic;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using KSP.Sim;
using NUnit.Framework;

// R3.1: the booster's return budget from an explicit separation state: the R2 case, the boostback, the budget, the verdicts of a
// failed read, the expected separation along a predicted ascent, and the parity with the Return pilot's own budget recipe.
public class ReturnPlannerTests
{
    const double Mu = 3.5316e12;       // Kerbin
    const double R = 600000;
    const double KerbinSpin = 2 * Math.PI / 21549.425;
    const double Gravity = Mu / (R * R);

    static readonly BoosterFlags Flown = new BoosterFlags(true, true, false, true, true);

    static BoosterModel Booster(double dry = 2, double prop = 6, double thrust = 200, double isp = 300, BoosterFlags? flags = null) =>
        BoosterModel.Create(dry, prop, thrust, isp, 1, flags ?? Flown);

    static readonly ReturnPlace Pad = new ReturnPlace(ReturnPlace.PadId, "Pad", PlaceKind.Pad, "Kerbin", 0, 0, true);

    static ReturnPlanParams Params(double margin = 0.15) => new ReturnPlanParams { MarginFraction = margin, SurfaceGravity = Gravity };

    static SeparationState State(double ut = 0) => new SeparationState(ut, new Vec3(R + 36000, 0, 0), new Vec3(520, 640, 0));

    // A solver whose answer is a function of the state, counting its calls.
    class FakeSolver : IBoostbackSolver
    {
        public Func<SeparationState, BoostbackEstimate> Answer;
        public int Calls;
        public BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings)
        {
            Calls++;
            return Answer(state);
        }
    }

    static BoostbackEstimate Solved(ReturnCaseKind kind, double dv) =>
        new BoostbackEstimate(BoostbackEstimateStatus.Ok, null, new ReturnCaseResult(kind, kind == ReturnCaseKind.Boostback ? -20000 : 100, 0, false, "test"), dv, 0, 0);

    static FakeSolver Always(ReturnCaseKind kind, double dv) => new FakeSolver { Answer = s => Solved(kind, dv) };

    // ---- the budget of one state ----

    [Test]
    public void ABoostback_IsBudgetedLikeTheReturnPilot_BoostbackPlusLandingPlusTheMargin()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        Assert.AreEqual(PlanStatus.Computed, plan.Status);
        Assert.AreEqual(700.0, plan.BoostbackDv, 0);
        Assert.AreEqual(0.0, plan.EntryDv, 0, "the entry counts 0, as in the Return pilot");
        Assert.AreEqual(BoostBackBurn.landing_reserve_mps, plan.LandingDv, 0, "the landing is Land's boost-back reserve");
        Assert.AreEqual((700 + BoostBackBurn.landing_reserve_mps) * 1.15, plan.NeededDv, 1e-9);
        Assert.AreEqual(Booster().AloneDv(), plan.AvailableDv, 1e-9);
        Assert.AreEqual(plan.AvailableDv - plan.NeededDv, plan.SlackDv, 1e-9);
        Assert.IsTrue(plan.Feasible, string.Join("; ", plan.Budget.Reasons()));
        Assert.IsTrue(plan.IsComputed);
        Assert.IsFalse(plan.IsGeometryLost);
    }

    [Test]
    public void TheDefaultMargin_IsFifteenPercent_AndTheLandingIsTheLandReserve()
    {
        var p = new ReturnPlanParams();
        Assert.AreEqual(0.15, p.MarginFraction, 0);
        Assert.AreEqual(600.0, p.LandingDv, 0);
        Assert.AreEqual(0.0, p.EntryBurnDv, 0);
        Assert.AreEqual(1.2, p.MinLandingTwr, 0);
        Assert.IsFalse(p.IsValid, "the surface gravity has to be given");
    }

    [Test]
    public void ACaseWithoutABurn_BudgetsTheLandingOnly_WhateverTheEstimateSaysOfTheBoostback()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.None, 999), Params());
        Assert.AreEqual(0.0, plan.BoostbackDv, 0);
        Assert.AreEqual(600 * 1.15, plan.NeededDv, 1e-9);
        Assert.AreEqual(ReturnCaseKind.None, plan.Case.Kind);
    }

    [Test]
    public void AForwardBurn_IsBudgeted()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Forward, 150), Params());
        Assert.AreEqual(150.0, plan.BoostbackDv, 0);
        Assert.AreEqual((150 + 600) * 1.15, plan.NeededDv, 1e-9);
    }

    [Test]
    public void TheEntryBurnAndTheMarginAreParameters()
    {
        var p = Params(0.10);
        p.EntryBurnDv = 80;
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, 500), p);
        Assert.AreEqual(80.0, plan.EntryDv, 0);
        Assert.AreEqual((500 + 80 + 600) * 1.10, plan.NeededDv, 1e-9);
    }

    [Test]
    public void ABoosterThatHoldsTooLittle_IsShort_WithANegativeSlack()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(prop: 0.4), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        Assert.AreEqual(PlanStatus.Computed, plan.Status);
        Assert.IsFalse(plan.Feasible);
        Assert.IsTrue(plan.Budget.Has(ReturnRefusalKind.DeltaV));
        Assert.Less(plan.SlackDv, 0);
    }

    [Test]
    public void NoControlSource_IsARefusalOfTheBudget()
    {
        var booster = Booster(flags: new BoosterFlags(false, false, false, true, true));
        var plan = ReturnPlanner.Needed(State(), booster, Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        Assert.IsTrue(plan.Budget.Has(ReturnRefusalKind.NoControlSource));
        Assert.IsFalse(plan.Feasible);
    }

    [Test]
    public void ALandingTwrUnderTheMinimum_IsARefusal()
    {
        // 2 t dry with 20 kN: 20 / ((2 + reserve) * 9.81) is far under 1.2.
        var plan = ReturnPlanner.Needed(State(), Booster(thrust: 20), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        Assert.IsTrue(plan.Budget.Has(ReturnRefusalKind.Twr));
        Assert.AreEqual(20 / ((2 + Booster().PropellantForDv(600)) * Gravity), plan.LandingTwr, 1e-9);
    }

    [Test]
    public void ABoosterWithAThrustToWeightAboveTheMinimumAtLanding_Passes()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(thrust: 200), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        Assert.GreaterOrEqual(plan.LandingTwr, 1.2);
        Assert.IsFalse(plan.Budget.Has(ReturnRefusalKind.Twr));
    }

    // ---- bad input never throws and never decides ----

    [Test]
    public void BadInputs_GiveABadInputStatus_WithAReason()
    {
        var solver = Always(ReturnCaseKind.Boostback, 700);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), null, Pad, solver, Params()).Status);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), BoosterModel.Create(0, 1, 1, 1, 1, Flown), Pad, solver, Params()).Status);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), null, solver, Params()).Status);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), Pad, null, Params()).Status);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), Pad, solver, new ReturnPlanParams()).Status, "no surface gravity");
        var nanState = new SeparationState(0, new Vec3(double.NaN, 0, 0), new Vec3(0, 0, 0));
        var plan = ReturnPlanner.Needed(nanState, Booster(), Pad, solver, Params());
        Assert.AreEqual(PlanStatus.BadInput, plan.Status);
        Assert.IsNotEmpty(plan.Reason);
        Assert.IsNaN(plan.NeededDv);
        Assert.IsNaN(plan.SlackDv);
        Assert.IsNull(plan.Budget);
        Assert.AreEqual(0, solver.Calls, "no solve on bad input");
        var badPlace = new ReturnPlace("x", "x", PlaceKind.Typed, "Kerbin", double.NaN, 0);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), badPlace, solver, Params()).Status);
        var far = new ReturnPlace("y", "y", PlaceKind.Typed, "Kerbin", 120, 0);
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), far, solver, Params()).Status, "latitude beyond the pole");
        var badParams = Params(); badParams.MarginFraction = double.NaN;
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), Pad, solver, badParams).Status);
        var negative = Params(); negative.LandingDv = -1;
        Assert.AreEqual(PlanStatus.BadInput, ReturnPlanner.Needed(State(), Booster(), Pad, solver, negative).Status);
    }

    [Test]
    public void NullParameters_UseTheDefaults_AndRefuseForTheMissingGravity()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, 700), null);
        Assert.AreEqual(PlanStatus.BadInput, plan.Status);
        StringAssert.Contains("gravity", plan.Reason);
    }

    [Test]
    public void TheSolversVerdicts_MapToTheStatuses()
    {
        BoostbackEstimate Fail(BoostbackEstimateStatus s) => BoostbackEstimate.Failed(s, "why " + s);
        var impact = ReturnPlanner.Needed(State(), Booster(), Pad, new FakeSolver { Answer = s => Fail(BoostbackEstimateStatus.NoImpact) }, Params());
        Assert.AreEqual(PlanStatus.NoImpact, impact.Status);
        Assert.IsTrue(impact.IsGeometryLost);
        Assert.IsFalse(impact.IsComputed);
        StringAssert.Contains("why NoImpact", impact.Reason);
        Assert.IsNaN(impact.SlackDv);

        var none = ReturnPlanner.Needed(State(), Booster(), Pad, new FakeSolver { Answer = s => Fail(BoostbackEstimateStatus.NoSolution) }, Params());
        Assert.AreEqual(PlanStatus.NoSolution, none.Status);
        Assert.IsTrue(none.IsGeometryLost);

        var notReady = ReturnPlanner.Needed(State(), Booster(), Pad, new FakeSolver { Answer = s => Fail(BoostbackEstimateStatus.NotReady) }, Params());
        Assert.AreEqual(PlanStatus.NotReady, notReady.Status);
        Assert.IsFalse(notReady.IsGeometryLost, "a failed read is not a lost booster");
    }

    [Test]
    public void ASolverThatThrows_IsANotReady_NotAnException()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, new FakeSolver { Answer = s => throw new InvalidOperationException("boom") }, Params());
        Assert.AreEqual(PlanStatus.NotReady, plan.Status);
        StringAssert.Contains("InvalidOperationException", plan.Reason);
    }

    [Test]
    public void ASolverThatAnswersNonsense_IsNotReady()
    {
        // An Ok status with an invalid case, a NaN boostback, a negative boostback.
        var invalidCase = new FakeSolver { Answer = s => new BoostbackEstimate(BoostbackEstimateStatus.Ok, null, default(ReturnCaseResult), 5, 0, 0) };
        Assert.AreEqual(PlanStatus.NotReady, ReturnPlanner.Needed(State(), Booster(), Pad, invalidCase, Params()).Status);
        Assert.AreEqual(PlanStatus.NotReady, ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, double.NaN), Params()).Status);
        Assert.AreEqual(PlanStatus.NotReady, ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, -5), Params()).Status);
        Assert.AreEqual(PlanStatus.NotReady, ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, double.PositiveInfinity), Params()).Status);
    }

    [Test]
    public void ABoostbackOfNaN_IsHarmlessWhenTheCaseNeedsNoBurn()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.None, double.NaN), Params());
        Assert.AreEqual(PlanStatus.Computed, plan.Status);
        Assert.AreEqual(0.0, plan.BoostbackDv, 0);
    }

    [Test]
    public void Describe_NamesTheNumbers_AndTheWhyOfAFailure()
    {
        var plan = ReturnPlanner.Needed(State(), Booster(), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        string text = ReturnPlanner.Describe(plan);
        StringAssert.Contains("boostback 700 m/s", text);
        StringAssert.Contains("landing 600 m/s", text);
        StringAssert.Contains("feasible", text);
        var bad = ReturnPlanner.Needed(State(), null, Pad, Always(ReturnCaseKind.None, 0), Params());
        StringAssert.Contains("not computed", ReturnPlanner.Describe(bad));
        StringAssert.Contains("no plan", ReturnPlanner.Describe(null));
    }

    // ---- the expected separation along a predicted ascent ----

    // A synthetic ascent: the booster burns at full throttle, the boostback it needs grows with time (the stack is faster and
    // farther away), so the available Δv falls and the needed one rises.
    static List<AscentSample> Ascent(BoosterModel booster, double seconds, double step, out FakeSolver solver, double boostbackAt0 = 100, double growth = 8)
    {
        var samples = new List<AscentSample>();
        for (double t = 0; t <= seconds + 1e-9; t += step)
            samples.Add(new AscentSample(t, new SeparationState(1000 + t, new Vec3(R + 100 * t, 0, 0), new Vec3(t * 10, 0, 0)), booster.PropellantAfter(t)));
        solver = new FakeSolver { Answer = s => Solved(ReturnCaseKind.Boostback, boostbackAt0 + growth * (s.UT - 1000)) };
        return samples;
    }

    [Test]
    public void TheExpectedSeparation_IsWhereTheSlackReachesZero_MinusTheLead()
    {
        var booster = Booster(dry: 2, prop: 6, thrust: 200, isp: 300);
        var samples = Ascent(booster, 80, 2, out FakeSolver solver);
        var prediction = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params(), 3.0);
        Assert.IsTrue(prediction.Found, prediction.Reason);
        Assert.AreEqual(PredictionOutcome.Found, prediction.Outcome);
        Assert.AreEqual(prediction.CrossingTimeS - 3.0, prediction.CutTimeS, 1e-9);

        // The same crossing found independently on the exact functions.
        Func<double, double> slack = t =>
        {
            double needed = (100 + 8 * t + 600) * 1.15;
            return booster.WithPropellant(booster.PropellantAfter(t)).AloneDv() - needed;
        };
        double? exact = ReturnBudget.FirstTimeAvailableEquals(slack, 0, 0, 80);
        Assert.IsTrue(exact.HasValue);
        Assert.AreEqual(exact.Value, prediction.CrossingTimeS, 0.35, "the crossing of the interpolated slack matches the exact one");
        Assert.AreEqual(prediction.CutTimeS, prediction.State.UT - 1000, 1e-6, "the state is at the cut time");
        Assert.IsTrue(prediction.AtCut.IsComputed);
        Assert.Greater(prediction.AtCut.SlackDv, 0, "three seconds before the crossing the booster still holds enough");
        Assert.Less(prediction.AtCut.SlackDv, 400);
        Assert.AreEqual(booster.PropellantAfter(prediction.CutTimeS), prediction.BoosterPropellantT, 0.01);
    }

    [Test]
    public void TheLeadMovesTheCutEarlier_NeverBeforeTheFirstSample()
    {
        var booster = Booster();
        var samples = Ascent(booster, 80, 2, out FakeSolver solver);
        var noLead = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params(), 0);
        var lead = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params(), 5);
        Assert.AreEqual(noLead.CrossingTimeS, noLead.CutTimeS, 1e-9);
        Assert.AreEqual(noLead.CutTimeS - 5, lead.CutTimeS, 1e-9);
        var huge = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params(), 1e6);
        Assert.AreEqual(0.0, huge.CutTimeS, 0, "clamped to the first sample");
        Assert.IsTrue(huge.Found);
    }

    [Test]
    public void AHeavierBoostback_CutsEarlier()
    {
        var booster = Booster();
        var a = Ascent(booster, 80, 2, out FakeSolver light, 100, 4);
        var b = Ascent(booster, 80, 2, out FakeSolver heavy, 100, 12);
        double tLight = ReturnPlanner.PredictSeparation(a, booster, Pad, light, Params()).CutTimeS;
        double tHeavy = ReturnPlanner.PredictSeparation(b, booster, Pad, heavy, Params()).CutTimeS;
        Assert.Less(tHeavy, tLight);
    }

    [Test]
    public void ABoosterThatNeverHoldsEnough_IsNeverEnough()
    {
        var booster = Booster(prop: 0.3);
        var samples = Ascent(booster, 40, 2, out FakeSolver solver);
        var prediction = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params());
        Assert.IsFalse(prediction.Found);
        Assert.AreEqual(PredictionOutcome.NeverEnough, prediction.Outcome);
        StringAssert.Contains("never holds enough", prediction.Reason);
        Assert.IsNull(prediction.AtCut);
    }

    [Test]
    public void ABoosterThatKeepsSpareAllAlong_NeedsNoCut()
    {
        var booster = Booster(dry: 2, prop: 60, thrust: 200, isp: 300);   // a long burn: the window ends long before it runs dry
        var samples = Ascent(booster, 20, 2, out FakeSolver solver, 100, 1);
        var prediction = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params());
        Assert.IsFalse(prediction.Found);
        Assert.AreEqual(PredictionOutcome.KeepsSpare, prediction.Outcome);
    }

    [Test]
    public void SamplesWhereThePlanIsNotComputed_AreSkipped_AndNoCrossingIsClaimedAcrossThem()
    {
        var booster = Booster();
        var samples = Ascent(booster, 80, 2, out FakeSolver solver);
        // The samples around the crossing cannot be computed.
        double crossing = ReturnPlanner.PredictSeparation(samples, booster, Pad, solver, Params(), 0).CrossingTimeS;
        var holey = new FakeSolver
        {
            Answer = s => Math.Abs((s.UT - 1000) - crossing) < 3.5 ? BoostbackEstimate.Failed(BoostbackEstimateStatus.NotReady, "gap") : solver.Answer(s)
        };
        var prediction = ReturnPlanner.PredictSeparation(samples, booster, Pad, holey, Params(), 0);
        Assert.IsFalse(prediction.Found);
        Assert.AreEqual(PredictionOutcome.Unclear, prediction.Outcome);
        Assert.Greater(prediction.SamplesSkipped, 0);
        Assert.Greater(prediction.SamplesUsed, 0);
    }

    [Test]
    public void NoSampleComputed_IsNoData()
    {
        var booster = Booster();
        var samples = Ascent(booster, 20, 2, out FakeSolver ignored);
        var nothing = new FakeSolver { Answer = s => BoostbackEstimate.Failed(BoostbackEstimateStatus.NoImpact, "no impact") };
        var prediction = ReturnPlanner.PredictSeparation(samples, booster, Pad, nothing, Params());
        Assert.AreEqual(PredictionOutcome.NoData, prediction.Outcome);
        Assert.AreEqual(samples.Count, prediction.SamplesSkipped);
    }

    [Test]
    public void BadSamples_GiveNoData_NotAnException()
    {
        var booster = Booster();
        var solver = Always(ReturnCaseKind.Boostback, 700);
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(null, booster, Pad, solver, Params()).Outcome);
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(new List<AscentSample>(), booster, Pad, solver, Params()).Outcome);
        var one = new List<AscentSample> { new AscentSample(0, State(), 5) };
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(one, booster, Pad, solver, Params()).Outcome);
        var backwards = new List<AscentSample> { new AscentSample(5, State(), 5), new AscentSample(3, State(), 4) };
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(backwards, booster, Pad, solver, Params()).Outcome);
        var nanTime = new List<AscentSample> { new AscentSample(0, State(), 5), new AscentSample(double.NaN, State(), 4) };
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(nanTime, booster, Pad, solver, Params()).Outcome);
        var ok = new List<AscentSample> { new AscentSample(0, State(), 5), new AscentSample(5, State(), 4) };
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(ok, null, Pad, solver, Params()).Outcome);
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(ok, BoosterModel.Create(0, 1, 1, 1, 1, Flown), Pad, solver, Params()).Outcome);
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(ok, booster, Pad, solver, Params(), double.NaN).Outcome);
        Assert.AreEqual(PredictionOutcome.NoData, ReturnPlanner.PredictSeparation(ok, booster, Pad, solver, Params(), -1).Outcome);
        Assert.AreEqual(0, solver.Calls, "no solve on bad samples");
    }

    [Test]
    public void TheSamples_CarryThePropellantOfTheBooster_IntoTheBudget()
    {
        // The same state with less propellant has a lower available Δv and the same need.
        var booster = Booster();
        var rich = ReturnPlanner.Needed(State(), booster.WithPropellant(6), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        var poor = ReturnPlanner.Needed(State(), booster.WithPropellant(1), Pad, Always(ReturnCaseKind.Boostback, 700), Params());
        Assert.Greater(rich.AvailableDv, poor.AvailableDv);
        Assert.AreEqual(rich.NeededDv, poor.NeededDv, 0);
    }

    [Test]
    public void FromPlanar_PutsThePredictorsPlaneIntoThreeDimensions()
    {
        var up0 = new Vec3(0, 0, 1);
        var down = new Vec3(1, 0, 0);
        var s = SeparationState.FromPlanar(50, 600500, 1200, 30, 700, up0, down);
        Assert.AreEqual(50.0, s.UT, 0);
        Assert.AreEqual(1200.0, s.Position.X, 1e-9);
        Assert.AreEqual(600500.0, s.Position.Z, 1e-9);
        Assert.AreEqual(700.0, s.Velocity.X, 1e-9);
        Assert.AreEqual(30.0, s.Velocity.Z, 1e-9);
        Assert.IsTrue(s.IsFinite);
        Assert.IsFalse(new SeparationState(double.NaN, Vec3.Zero, Vec3.Zero).IsFinite);
        Assert.IsFalse(new SeparationState(0, Vec3.Zero, new Vec3(0, double.PositiveInfinity, 0)).IsFinite);
    }

    // ---- the real solver on a fake body, and the parity with the Return pilot's recipe ----

    // A spherical body turning about `pole` (the BoostBackTests double).
    class FakeBody : IImpactBody
    {
        readonly Vector3d pole, meridian, east;
        readonly double spinRate;

        public FakeBody(Vector3d pole, Vector3d meridian, double spinRate)
        {
            this.pole = pole.normalized;
            this.meridian = meridian.normalized;
            east = Vector3d.Cross(this.pole, this.meridian);
            this.spinRate = spinRate;
        }

        public double Mu => ReturnPlannerTests.Mu;
        public double Radius => R;
        public double AtmosphereDepth => 70000;
        public Vector3d Spin => pole * spinRate;

        public void LatLon(Vector3d bodyFixed, out double latitude, out double longitude)
        {
            Vector3d d = bodyFixed.normalized;
            latitude = Math.Asin(Vector3d.Dot(d, pole)) * 180 / Math.PI;
            longitude = Math.Atan2(Vector3d.Dot(d, east), Vector3d.Dot(d, meridian)) * 180 / Math.PI;
        }

        public Vector3d SurfaceUp(double latitude, double longitude)
        {
            double la = latitude * Math.PI / 180, lo = longitude * Math.PI / 180;
            return (meridian * Math.Cos(lo) + east * Math.Sin(lo)) * Math.Cos(la) + pole * Math.Sin(la);
        }

        public Vector3d East(double longitude)
        {
            double lo = longitude * Math.PI / 180;
            return -meridian * Math.Sin(lo) + east * Math.Cos(lo);
        }

        public double TerrainRadius(double latitude, double longitude) => R;
    }

    static FakeBody Kerbin() => new FakeBody(new Vector3d(0, 0, 1), new Vector3d(1, 0, 0), KerbinSpin);

    // A booster just after separation, east of the pad, heading east: 36 km up, 640 m/s downrange, 520 m/s up.
    static SeparationState Separation(FakeBody body, double lon = 4, double up = 520, double east = 640)
    {
        Vector3d upv = body.SurfaceUp(0, lon);
        Vector3d r = upv * (R + 36000);
        Vector3d v = body.East(lon) * east + upv * up + Vector3d.Cross(body.Spin, r);
        return new SeparationState(0, new Vec3(r.x, r.y, r.z), new Vec3(v.x, v.y, v.z));
    }

    [Test]
    public void TheImpactSolver_FindsABoostback_ForAPlaceBehindTheImpactPoint()
    {
        var body = Kerbin();
        var solver = new ImpactBoostbackSolver(body);
        BoostbackEstimate e = solver.Estimate(Separation(body), Pad, default(ReturnCaseResult), new ReturnCaseSettings());
        Assert.AreEqual(BoostbackEstimateStatus.Ok, e.Status, e.Problem);
        Assert.AreEqual(ReturnCaseKind.Boostback, e.Case.Kind, e.Case.Reason);
        Assert.Greater(e.BoostbackDvMps, 200, "a booster heading away from the pad needs a real burn");
        Assert.Less(e.BoostbackDvMps, 2500);
        Assert.IsFalse(double.IsNaN(e.ImpactLatitude));
    }

    [Test]
    public void TheImpactSolver_NeedsNoBurn_WhenThePlaceIsWithinTheNearBandOfTheImpact()
    {
        var body = Kerbin();
        var solver = new ImpactBoostbackSolver(body);
        BoostbackEstimate e = solver.Estimate(Separation(body), Pad, default(ReturnCaseResult), new ReturnCaseSettings());
        // A place put right at the no-burn impact point: the case is None and the boostback is 0.
        var here = new ReturnPlace("here", "At impact", PlaceKind.Typed, "Kerbin", e.ImpactLatitude, e.ImpactLongitude);
        BoostbackEstimate near = solver.Estimate(Separation(body), here, default(ReturnCaseResult), new ReturnCaseSettings());
        Assert.AreEqual(BoostbackEstimateStatus.Ok, near.Status, near.Problem);
        Assert.AreEqual(ReturnCaseKind.None, near.Case.Kind, near.Case.Reason);
        Assert.AreEqual(0.0, near.BoostbackDvMps, 0);
    }

    [Test]
    public void TheImpactSolver_ReportsNoImpact_ForAnOrbit()
    {
        var body = Kerbin();
        Vector3d up = body.SurfaceUp(0, 0);
        double speed = Math.Sqrt(Mu / (R + 100000));
        Vector3d r = up * (R + 100000);
        Vector3d v = body.East(0) * speed + Vector3d.Cross(body.Spin, r);
        var orbit = new SeparationState(0, new Vec3(r.x, r.y, r.z), new Vec3(v.x, v.y, v.z));
        BoostbackEstimate e = new ImpactBoostbackSolver(body).Estimate(orbit, Pad, default(ReturnCaseResult), new ReturnCaseSettings());
        Assert.AreEqual(BoostbackEstimateStatus.NoImpact, e.Status);
        StringAssert.Contains("suborbital", e.Problem);
        var plan = ReturnPlanner.Needed(orbit, Booster(), Pad, new ImpactBoostbackSolver(body), Params());
        Assert.AreEqual(PlanStatus.NoImpact, plan.Status);
        Assert.IsTrue(plan.IsGeometryLost);
    }

    [Test]
    public void TheImpactSolver_Refuses_ABadStateOrAMissingBody_WithoutThrowing()
    {
        var body = Kerbin();
        Assert.AreEqual(BoostbackEstimateStatus.NotReady, new ImpactBoostbackSolver(null).Estimate(Separation(body), Pad, default(ReturnCaseResult), null).Status);
        Assert.AreEqual(BoostbackEstimateStatus.NotReady, new ImpactBoostbackSolver(body).Estimate(Separation(body), null, default(ReturnCaseResult), null).Status);
        var nan = new SeparationState(0, new Vec3(double.NaN, 0, 0), Vec3.Zero);
        Assert.AreEqual(BoostbackEstimateStatus.NotReady, new ImpactBoostbackSolver(body).Estimate(nan, Pad, default(ReturnCaseResult), null).Status);
        var atCentre = new SeparationState(0, Vec3.Zero, new Vec3(1, 0, 0));
        Assert.AreEqual(BoostbackEstimateStatus.NotReady, new ImpactBoostbackSolver(body).Estimate(atCentre, Pad, default(ReturnCaseResult), null).Status);
    }

    // The steps ReturnPilot.Prepare / ComputeCase take (ReturnPilot is bound to the game and cannot run here), spelled out with the
    // same public pieces and the same inputs: the airless impact, the offset along and across the ground track, ReturnCase, the
    // boostback of BoostBackBurn.SolveByDirection, and a ReturnBudgetInput with the default margin (10 %), entry 0, the Land reserve.
    static ReturnBudgetResult ReturnPilotsBudget(FakeBody body, SeparationState s, ReturnPlace place, double availableDv, double twr)
    {
        double now = s.UT;
        var model = new ImpactModel(body, now);
        var r = new Vector3d(s.Position.X, s.Position.Y, s.Position.Z);
        var v = new Vector3d(s.Velocity.X, s.Velocity.Y, s.Velocity.Z);
        double terrainRadius = model.TerrainRadius(place.Latitude, place.Longitude);
        Assert.IsTrue(model.Impact(r, v, now, terrainRadius, out double impactUT, out Vector3d p), "the coast comes down");
        Vector3d impactFixed = model.BodyFixed(p, impactUT);
        Vector3d vesselFixed = model.BodyFixed(r, now);
        Vector3d placeFixed = model.SurfaceUp(place.Latitude, place.Longitude) * terrainRadius;
        Assert.IsTrue(ReturnGeometry.AlongCross(new Vec3(impactFixed.x, impactFixed.y, impactFixed.z), new Vec3(placeFixed.x, placeFixed.y, placeFixed.z),
            new Vec3(vesselFixed.x, vesselFixed.y, vesselFixed.z), body.Radius, out double along, out double cross));
        ReturnCaseResult result = ReturnCase.Decide(along, cross, default(ReturnCaseResult), new ReturnCaseSettings());
        double boostback = 0;
        if (result.HasBoostPhase)
        {
            var site = new LandingTargeting.TargetSite(model, place.Latitude, place.Longitude, 0);
            Assert.IsTrue(BoostBackBurn.GroundTrackBack(r, v, out Vector3d back));
            double startSize = (v - r.normalized * Vector3d.Dot(v, r.normalized)).magnitude;
            Assert.IsTrue(BoostBackBurn.SolveByDirection(model, site, r, v, now, back, double.NaN, startSize, out Vector3d dv, out _));
            boostback = dv.magnitude;
        }
        return ReturnBudget.Evaluate(new ReturnBudgetInput
        {
            BoostbackDv = boostback,
            EntryBurnDv = 0,
            LandingDv = BoostBackBurn.landing_reserve_mps,
            AvailableDv = availableDv,
            ThrustToWeightAtLanding = twr,
            HasControlSource = true,
            Heat = ReturnHeatVerdict.NotJudged,
        });
    }

    [Test]
    public void Parity_ThePlannerGivesTheSameNeededDv_AsTheReturnPilotsBudgetRecipe()
    {
        var body = Kerbin();
        var booster = Booster();
        foreach (double lon in new[] { 4.0, 2.5, 6.0 })
        {
            SeparationState s = Separation(body, lon);
            var plan = ReturnPlanner.Needed(s, booster, Pad, new ImpactBoostbackSolver(body), Params(0.10));
            Assert.AreEqual(PlanStatus.Computed, plan.Status, plan.Reason);
            ReturnBudgetResult pilot = ReturnPilotsBudget(body, s, Pad, booster.AloneDv(), plan.LandingTwr);
            Assert.AreEqual(pilot.NeededDv, plan.NeededDv, 1e-9, "same budget at lon " + lon);
            Assert.AreEqual(pilot.SumDv, plan.Budget.SumDv, 1e-9);
            Assert.AreEqual(pilot.MarginDv, plan.Budget.MarginDv, 1e-9);
            Assert.AreEqual(pilot.AvailableDv, plan.AvailableDv, 1e-9);
            Assert.AreEqual(pilot.Feasible, plan.Feasible);
        }
    }

    [Test]
    public void Parity_ACaseWithoutABurn_AlsoAgrees()
    {
        var body = Kerbin();
        var booster = Booster();
        SeparationState s = Separation(body);
        BoostbackEstimate e = new ImpactBoostbackSolver(body).Estimate(s, Pad, default(ReturnCaseResult), new ReturnCaseSettings());
        var here = new ReturnPlace("here", "At impact", PlaceKind.Typed, "Kerbin", e.ImpactLatitude, e.ImpactLongitude);
        var plan = ReturnPlanner.Needed(s, booster, here, new ImpactBoostbackSolver(body), Params(0.10));
        ReturnBudgetResult pilot = ReturnPilotsBudget(body, s, here, booster.AloneDv(), plan.LandingTwr);
        Assert.AreEqual(ReturnCaseKind.None, plan.Case.Kind);
        Assert.AreEqual(pilot.NeededDv, plan.NeededDv, 1e-9);
        Assert.AreEqual(600 * 1.10, plan.NeededDv, 1e-9);
    }

    [Test]
    public void TheBoostback_GrowsAsTheStackRunsFasterAwayFromThePad()
    {
        var body = Kerbin();
        var solver = new ImpactBoostbackSolver(body);
        var slow = ReturnPlanner.Needed(Separation(body, 2, 400, 400), Booster(), Pad, solver, Params());
        var fast = ReturnPlanner.Needed(Separation(body, 6, 600, 1200), Booster(), Pad, solver, Params());
        Assert.AreEqual(PlanStatus.Computed, slow.Status, slow.Reason);
        Assert.AreEqual(PlanStatus.Computed, fast.Status, fast.Reason);
        Assert.Greater(fast.BoostbackDv, slow.BoostbackDv);
    }
}
