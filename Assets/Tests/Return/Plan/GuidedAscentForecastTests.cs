using System;
using System.Collections.Generic;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;
using NUnit.Framework;
using UnityEngine;

// The Guided ascent in the forecast: the rules the pilot and the predictor share (pinned against the pilot's code as it was before they
// were extracted), the predictor flying them, and the separation at the end of the ascent burn.
public class GuidedAscentForecastTests
{
    // ---- the shared rules are the pilot's, unchanged ----

    // LiftAscentPath.compute_elevation as it was.
    static float OldElevation(float altitude_km, int start, float mid, float end)
    {
        float elevation;
        if (altitude_km < start) elevation = 90;
        else if (altitude_km < mid) elevation = Mathf.Lerp(90, 45, Mathf.InverseLerp(start, mid, altitude_km));
        else elevation = Mathf.Lerp(45, 1, Mathf.InverseLerp(mid, end, (float)altitude_km));
        return elevation;
    }

    [Test]
    public void ThePitch_IsThePilotsOldPitch_Exactly()
    {
        foreach (int start in new[] { 0, 1, 2, 5 })
            foreach (float midRatio in new[] { 0f, 0.2f, 0.7f, 1f })
                foreach (float endRatio in new[] { 0f, 0.5f, 1f })
                    foreach (int target in new[] { 75, 100, 250 })
                    {
                        float mid = Mathf.Lerp(start, target, midRatio), end = Mathf.Lerp(start, target, endRatio);
                        var profile = GuidedProfile.For(start, midRatio, endRatio, target, 1);
                        Assert.AreEqual(mid, profile.mid_km);
                        Assert.AreEqual(end, profile.end_km);
                        for (float alt = 0; alt < 130; alt += 0.73f)
                            Assert.AreEqual(OldElevation(alt, start, mid, end), GuidedAscentRules.Elevation(alt, start, mid, end));
                    }
    }

    [Test]
    public void TheThrottle_IsThePilotsOldThrottle_Exactly()
    {
        foreach (float max in new[] { 0.05f, 0.6f, 1f })
            foreach (float rate in new[] { -3f, 0f, 0.001f, 0.4f, 2f, 40f })
                foreach (float remaining in new[] { -1f, 0f, 0.05f, 0.5f, 3f, 80f })
                {
                    float wanted;
                    if (rate <= 0) wanted = max;
                    else
                    {
                        wanted = remaining / rate;
                        if (wanted > max) wanted = max;
                    }
                    Assert.AreEqual(wanted, GuidedAscentRules.Throttle(remaining, rate, max));
                }
        Assert.IsTrue(GuidedAscentRules.AscentDone(0.1f, 0.1f));
        Assert.IsFalse(GuidedAscentRules.AscentDone(0.11f, 0.1f));
    }

    [Test]
    public void TheApoapsisRate_IsThePilotsOldEstimate_Exactly()
    {
        foreach (float previous in new[] { 0f, 0.3f, 5f })
            foreach (float delta in new[] { -0.2f, 0f, 0.01f, 0.8f })
                foreach (float seconds in new[] { 0f, 0.0166f, 0.05f })
                    foreach (float throttle in new[] { 0f, 0.1f, 0.11f, 0.5f, 1f })
                    {
                        float old = previous;
                        if (throttle > 0.1f && seconds != 0)
                        {
                            float measured = delta / (seconds * throttle);
                            old = Mathf.Lerp(old, measured, 0.1f);
                        }
                        else old = 0;
                        Assert.AreEqual(old, GuidedAscentRules.ApRate(previous, delta, seconds, throttle, GuidedAscentRules.PilotRateBlend));
                    }
    }

    // ---- the predictor ----

    static AscentPredictor.Body Kerbin() => new AscentPredictor.Body
    {
        mu = 3.5316e12, radius = 600000, atmosphere_depth = 70000,
        pressure = h => 101.325 * Math.Exp(-h / 5600), density = h => 1.2 * Math.Exp(-h / 5600),
    };

    // A booster of the given thrust (30 -> boosterEnd t), a decoupler, an upper stage 12 -> 5 t.
    static List<AscentPredictor.StageReading> Rocket(double thrustKn, double boosterEnd = 8)
    {
        var list = new List<AscentPredictor.StageReading>();
        var first = new AscentPredictor.StageReading
        {
            stage = 2, start_mass = 30, end_mass = boosterEnd, burn_time_s = (30 - boosterEnd) / (thrustKn / (310 * 9.80665)),
            thrust_asl = thrustKn, thrust_vac = thrustKn,
        };
        first.engines.Add(new AscentPredictor.EngineReading { thrust_asl = thrustKn, thrust_vac = thrustKn, isp_vac = 310 });
        list.Add(first);
        list.Add(new AscentPredictor.StageReading { stage = 1, start_mass = boosterEnd, end_mass = 7 });
        var upper = new AscentPredictor.StageReading { stage = 0, start_mass = 7, end_mass = 3, burn_time_s = 4 / (60 / (340 * 9.80665)), thrust_asl = 30, thrust_vac = 60 };
        upper.engines.Add(new AscentPredictor.EngineReading { thrust_asl = 30, thrust_vac = 60, isp_vac = 340 });
        list.Add(upper);
        return list;
    }

    static GravityTurnControl Control() => new GravityTurnControl
    {
        kick_speed_mps = 100, kick_deg = 7.5f, hold_time_s = 45, max_throttle = 1, min_throttle = 0.25f, max_twr = 2.5f, max_q_kpa = 40,
    };

    static AscentPredictor Guided(double thrustKn, float targetKm = 80, float maxThrottle = 1) => new AscentPredictor(Kerbin(), Rocket(thrustKn),
        new AscentPredictor.Start { radius = 600100, rotation_speed = 174.5, mass = 30, full_thrust = thrustKn },
        Control(), targetKm, targetKm * 0.001f, GuidedProfile.For(2, 0.2f, 0.5f, targetKm, maxThrottle));

    [Test]
    public void TheGuidedForecast_ClimbsVertically_ThenPitchesOver_AndEndsAtTheTarget()
    {
        var samples = new List<AscentPredictor.FlySample>();
        var r = Guided(1500).Fly(0, 0, 1, null, null, s => samples.Add(s));
        Assert.IsTrue(r.ok);
        foreach (var s in samples)
        {
            if (s.altitude >= 1900) break;
            // Relative to the air, which turns with the body: no horizontal speed while the climb is vertical.
            double radius = Math.Sqrt(s.x * s.x + s.y * s.y), omega = 174.5 / 600100;
            double horizontal = (-(s.vx + omega * s.y) * s.y + (s.vy - omega * s.x) * s.x) / radius;
            Assert.Less(Math.Abs(horizontal), 3.0, "vertical up to the start altitude, at " + s.altitude);
        }
        Assert.Greater(r.ascent_end_s, 0);
        Assert.AreEqual(r.end.t, r.ascent_end_s);
        Assert.Greater(r.end.t, samples[samples.Count - 1].t);
        Assert.Greater(r.circularize_dv, 0);
        double vr = (r.end.x * r.end.vx + r.end.y * r.end.vy);
        Assert.Greater(vr, 0, "still climbing when the burn ends");
    }

    [Test]
    public void TheGuidedForecast_IgnoresTheGravityTurnSliders_AndIsNotTheGravityTurn()
    {
        var a = Guided(900).Fly(5, 40, 1);
        var b = Guided(900).Fly(15, 60, 1);
        Assert.IsTrue(a.ok && b.ok);
        Assert.AreEqual(a.delta_v, b.delta_v);
        var turn = new AscentPredictor(Kerbin(), Rocket(900), new AscentPredictor.Start { radius = 600100, rotation_speed = 174.5, mass = 30, full_thrust = 900 },
            Control(), 80, 0.08f);
        Assert.IsNull(turn.Guided);
        var c = turn.Fly(7.5f, 45, 1);
        Assert.IsTrue(c.ok);
        Assert.AreNotEqual(a.delta_v, c.delta_v);
    }

    [Test]
    public void AHighThrustRocket_ReachesTheTarget_WithFuelLeftInTheBooster()
    {
        var r = Guided(1500).Fly(0, 0, 1);
        Assert.IsTrue(r.ok);
        Assert.AreEqual(0, r.end.stage_index, "the booster is still burning its own tanks");
        Assert.Greater(r.end.mass, 8.0);
        var half = Guided(1500, 80, 0.5f).Fly(0, 0, 1);
        Assert.IsTrue(half.ok);
        Assert.Greater(half.ascent_end_s, r.ascent_end_s, "half throttle takes longer");
    }

    [Test]
    public void TheCoast_StopsAtTheFirstStateTheGatesAllow()
    {
        var p = Guided(1500);
        var r = p.Fly(0, 0, 1);
        Assert.IsTrue(p.Coast(r.end, 1, 0, 0, 1e9, out var now));
        Assert.AreEqual(r.end.t, now.t);
        Assert.IsTrue(p.Coast(r.end, 1, r.end.t + 10, 1000, 1e9, out var later));
        Assert.GreaterOrEqual(later.t, r.end.t + 10);
        Assert.Greater(later.altitude, r.end.altitude);
        Assert.AreEqual(r.end.mass, later.mass);
        Assert.IsTrue(p.Coast(r.end, 1, 0, 0, 0.5, out var thin));
        double rho = 1.2 * Math.Exp(-thin.altitude / 5600);
        Assert.Less(rho, 0.01, "waited for thin air");
    }

    // ---- the plan ----

    class FakeSolver : IBoostbackSolver
    {
        public double Dv = 100;
        public BoostbackEstimate Estimate(SeparationState state, ReturnPlace place, ReturnCaseResult previous, ReturnCaseSettings settings) =>
            new BoostbackEstimate(BoostbackEstimateStatus.Ok, null, new ReturnCaseResult(ReturnCaseKind.Boostback, -20000, 0, false, "test"), Dv, 0, 0);
    }

    static LiftReturnInput Input(FakeSolver solver) => new LiftReturnInput
    {
        Place = new ReturnPlace(ReturnPlace.PadId, "Pad", PlaceKind.Pad, "Kerbin", 0, 0, true), Solver = solver,
        Predictor = Guided(1500), Readings = Rocket(1500), PredictorForTarget = km => Guided(1500, (float)km), TargetKm = 80,
        BodyName = "Kerbin", Mu = 3.5316e12, BodyRadiusM = 600000, AtmosphereDepthM = 70000,
        UT0 = 1000, Up0 = new Vec3(1, 0, 0), Downrange = new Vec3(0, 1, 0), SpinAxis = new Vec3(0, 0, 1), SpinRate = 2.9e-4,
        AllStages = new List<StageDv> { new StageDv { Stage = 2, DeltaVVac = 4000 }, new StageDv { Stage = 0, DeltaVVac = 2800 } },
        Stages = new List<StageCase>
        {
            new StageCase
            {
                Candidate = new BoosterStageCandidate { Stage = 1, DroppedPartCount = 14, DroppedEngineCount = 1, BurnoutAltitudeM = double.NaN },
                Model = BoosterModel.Create(2, 21, 1500, 310, 1, new BoosterFlags(true, true, false, true, true)),
                BurnReadoutStage = 2, NameStage = 2, SNumber = 1, OwnPartCount = 14, BurnStartMassT = 30, BurnDvVac = 4000, MayStage = true,
            },
        },
    };

    [Test]
    public void WhenTheAscentBurnEndsFirst_TheSeparationIsExpectedThen_AndTheUpperStageOnlyCircularizes()
    {
        var input = Input(new FakeSolver());
        var ascent = input.Predictor.Fly(0, 0, 1);
        var result = LiftReturnPlanner.Plan(input);
        string log = string.Join("; ", result.Lines);
        Assert.IsTrue(result.Prediction.Found, log);
        Assert.IsTrue(result.Prediction.AtAscentEnd, log);
        Assert.AreEqual(AscentProfile.Guided, result.Profile);
        var gates = new SeparationTriggerParams();
        Assert.GreaterOrEqual(result.ExpectedSeparationS, Math.Max(ascent.ascent_end_s, gates.MinCutSeconds) - 1e-9, log);
        Assert.Less(result.ExpectedSeparationS, ascent.ascent_end_s + 120, log);
        Assert.AreEqual(ascent.circularize_dv, result.DvAfterCutMps, 1e-9);
        Assert.IsTrue(result.Upper != null && result.Upper.Computed, log);
        Assert.Greater(result.Prediction.BoosterPropellantT, 0);
        StringAssert.Contains("when the ascent burn ends", result.Verdict.Text);
        StringAssert.Contains("Guided profile", log);
        StringAssert.Contains("booster S1 · stage 2 (14 part(s))", result.Lines[0]);
    }

    [Test]
    public void WhenTheMarginRunsOutFirst_ThatIsTheSeparation()
    {
        // A boostback so big that the booster's margin falls to it early in its burn.
        var probe = Input(new FakeSolver());
        double alone = probe.Stages[0].Model.AloneDv();
        var input = Input(new FakeSolver { Dv = alone * 0.6 });
        var ascent = input.Predictor.Fly(0, 0, 1);
        var result = LiftReturnPlanner.Plan(input);
        string log = string.Join("; ", result.Lines);
        Assert.IsTrue(result.Prediction.Found, log);
        Assert.IsFalse(result.Prediction.AtAscentEnd, log);
        Assert.Less(result.ExpectedSeparationS, ascent.ascent_end_s, log);
    }

    [Test]
    public void ABoosterShortAtTheEndOfTheBurn_CannotComeBack()
    {
        var at = new ReturnPlanResult
        {
            Status = PlanStatus.Computed, NeededDv = 1000, AvailableDv = 900, SlackDv = -100,
            Budget = new ReturnBudgetResult { SumDv = 900, MarginDv = 100, NeededDv = 1000 },
        };
        var prediction = new SeparationPrediction { Found = true, Outcome = PredictionOutcome.Found, AtAscentEnd = true, CutTimeS = 60, AtCut = at };
        var verdict = ReturnPlanVerdict.Decide(prediction, null);
        Assert.AreEqual(ReturnPlanVerdictKind.NotRecoverable, verdict.Kind);
        StringAssert.Contains("short by 100 m/s", verdict.Text);
    }
}
