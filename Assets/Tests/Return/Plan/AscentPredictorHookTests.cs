using System;
using System.Collections.Generic;
using SkySpaceAgency.Lift;
using NUnit.Framework;

// R3.1: the additive hook of AscentPredictor.Fly (an early cut of one stage, a sampler of the flight). Off by default: a Fly with no
// options must be the Fly that existed before the hook, which the golden values below (taken from the unmodified code on the same
// fixture as AscentPredictorTests) pin. The tolerance covers floating-point differences between runtimes, not between code versions.
public class AscentPredictorHookTests
{
    static AscentPredictor.Body Kerbin() => new AscentPredictor.Body
    {
        mu = 3.5316e12,
        radius = 600000,
        atmosphere_depth = 70000,
        pressure = h => 101.325 * Math.Exp(-h / 5600),
        density = h => 1.2 * Math.Exp(-h / 5600),
    };

    // The AscentPredictorTests rocket (30 -> 14 t, then a decoupler, then 12 -> 5 t); the upper stage's thrust is a parameter.
    static List<AscentPredictor.StageReading> Rocket(double upperVacKn = 60, double upperAslKn = 30)
    {
        var list = new List<AscentPredictor.StageReading>();
        var first = new AscentPredictor.StageReading
        {
            stage = 2, start_mass = 30, end_mass = 14, burn_time_s = 16 / (650 / (310 * 9.80665)),
            thrust_asl = 600, thrust_vac = 650,
        };
        first.engines.Add(new AscentPredictor.EngineReading { thrust_asl = 600, thrust_vac = 650, isp_vac = 310 });
        list.Add(first);
        list.Add(new AscentPredictor.StageReading { stage = 1, start_mass = 14, end_mass = 12 });   // decoupler
        var upper = new AscentPredictor.StageReading
        {
            stage = 0, start_mass = 12, end_mass = 5, burn_time_s = 7 / (upperVacKn / (340 * 9.80665)),
            thrust_asl = upperAslKn, thrust_vac = upperVacKn,
        };
        upper.engines.Add(new AscentPredictor.EngineReading { thrust_asl = upperAslKn, thrust_vac = upperVacKn, isp_vac = 340 });
        list.Add(upper);
        return list;
    }

    static GravityTurnControl Control() => new GravityTurnControl
    {
        kick_speed_mps = 100, kick_deg = 7.5f, hold_time_s = 45, max_throttle = 1,
        min_throttle = 0.25f, max_twr = 2.5f, max_q_kpa = 40,
    };

    static AscentPredictor.Start Start() => new AscentPredictor.Start
    {
        radius = 601500, vertical_speed = 100, horizontal_speed = 0, rotation_speed = 174.5,
        mass = 29, full_thrust = 604, drag_area = 0.0008,
    };

    static AscentPredictor Predictor(List<AscentPredictor.StageReading> rocket) =>
        new AscentPredictor(Kerbin(), rocket, Start(), Control(), 80, 0.08f);

    struct Golden
    {
        public readonly float Kick, Hold; public readonly double Drag, DeltaV; public readonly float MaxQ;
        public Golden(float kick, float hold, double drag, double deltaV, float maxQ) { Kick = kick; Hold = hold; Drag = drag; DeltaV = deltaV; MaxQ = maxQ; }
    }

    // From the code as it was before the hook (Fly without options), on Rocket() with the default upper stage.
    static readonly Golden[] Goldens =
    {
        new Golden(3f, 40f, 1, 3571.277999714211, 21.998247f),
        new Golden(3f, 40f, 1.6, 3617.6220557153606, 21.433987f),
        new Golden(3f, 60f, 1, 3543.623339686016, 25.02198f),
        new Golden(3f, 60f, 1.6, 3585.795128607853, 23.86246f),
        new Golden(7.5f, 40f, 1, 3324.052558583856, 22.275806f),
        new Golden(7.5f, 40f, 1.6, 3368.0618013195144, 21.540525f),
        new Golden(7.5f, 60f, 1, 3395.2352371883117, 25.173594f),
        new Golden(7.5f, 60f, 1.6, 3443.6544348295547, 24.0012f),
        new Golden(15f, 40f, 1, 3103.1884684113975, 23.04181f),
        new Golden(15f, 40f, 1.6, 3151.9958529439505, 22.627935f),
        new Golden(15f, 60f, 1, 3167.2748684988273, 26.046438f),
        new Golden(15f, 60f, 1.6, 3212.1126066096685, 24.824633f),
    };

    [Test]
    public void FlyWithoutOptions_StillGivesTheNumbersOfTheCodeBeforeTheHook()
    {
        var p = Predictor(Rocket());
        foreach (var g in Goldens)
        {
            var r = p.Fly(g.Kick, g.Hold, g.Drag);
            string label = g.Kick + "/" + g.Hold + "/" + g.Drag;
            Assert.IsTrue(r.ok, label);
            // The goldens were captured on .NET 8 outside Unity; Unity's Mono rounds floats a little differently (4e-6 on 3571 m/s seen),
            // so the pin is 1e-3 m/s: a change of the flight logic moves delta_v by far more.
            Assert.AreEqual(g.DeltaV, r.delta_v, 1e-3, "delta_v " + label);
            Assert.AreEqual(g.MaxQ, r.max_q_kpa, 1e-3, "max q " + label);
        }
    }

    [Test]
    public void FlyWithoutOptions_LeavesTheHookFieldsAtTheirDefaults()
    {
        var r = Predictor(Rocket()).Fly(7.5f, 45, 1);
        Assert.IsFalse(r.cut_done);
        Assert.AreEqual(0.0, r.cut_time_s, 0);
        Assert.AreEqual(0.0, r.delta_v_at_cut, 0);
        Assert.AreEqual(0.0, r.delta_v_after_cut, 0);
    }

    [Test]
    public void AnInertCutAndASampler_ChangeNothingInTheFlight()
    {
        var p = Predictor(Rocket());
        foreach (var g in Goldens)
        {
            var plain = p.Fly(g.Kick, g.Hold, g.Drag);
            int calls = 0;
            var never = p.Fly(g.Kick, g.Hold, g.Drag, null, new AscentPredictor.CutOptions { at_time_s = double.PositiveInfinity, booster_stage_index = 0 }, s => calls++);
            Assert.AreEqual(plain.ok, never.ok);
            Assert.AreEqual(plain.delta_v, never.delta_v, 0, "an inert cut and a sampler leave the result exactly as it was");
            Assert.AreEqual(plain.max_q_kpa, never.max_q_kpa, 0);
            Assert.IsFalse(never.cut_done);
            Assert.Greater(calls, 50, "the sampler saw the flight");
        }
    }

    [Test]
    public void ACutOfAStageThatIsNotThere_ChangesNothing()
    {
        var p = Predictor(Rocket());
        var plain = p.Fly(7.5f, 45, 1);
        var wrong = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = 30, booster_stage_index = 9 });
        Assert.IsFalse(wrong.cut_done);
        Assert.AreEqual(plain.delta_v, wrong.delta_v, 0);
        var negative = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = 30, booster_stage_index = -1 });
        Assert.IsFalse(negative.cut_done);
        Assert.AreEqual(plain.delta_v, negative.delta_v, 0);
    }

    [Test]
    public void ACutAfterTheStageHasBurnedOut_NeverHappens()
    {
        var p = Predictor(Rocket(300, 250));
        var plain = p.Fly(7.5f, 45, 1);
        var late = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = 1e6, booster_stage_index = 0 });
        Assert.IsFalse(late.cut_done);
        Assert.AreEqual(plain.delta_v, late.delta_v, 0);
    }

    [Test]
    public void ACut_IsRecorded_AndTheSplitAddsUp()
    {
        var p = Predictor(Rocket(300, 250));
        var plain = p.Fly(7.5f, 45, 1);
        Assert.IsTrue(plain.ok);
        double lastAtCut = 0;
        foreach (double at in new[] { 20.0, 40.0, 60.0, 80.0 })
        {
            var r = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = at, booster_stage_index = 0 });
            Assert.IsTrue(r.ok, "cut at " + at);
            Assert.IsTrue(r.cut_done, "cut at " + at);
            Assert.GreaterOrEqual(r.cut_time_s, at, "the cut is at the first step at or after the time");
            Assert.Less(r.cut_time_s, at + 1.0);
            Assert.Greater(r.delta_v_at_cut, lastAtCut, "a later cut has spent more Δv");
            Assert.AreEqual(r.delta_v, r.delta_v_at_cut + r.delta_v_after_cut, 1e-9);
            Assert.Greater(r.delta_v_after_cut, 0);
            lastAtCut = r.delta_v_at_cut;
        }
    }

    [Test]
    public void ACutBeforeTheEnd_LeavesTheUpperStageAnAscentToFly_WithLessDvThanTheWholeOne()
    {
        var p = Predictor(Rocket(300, 250));
        var early = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = 25, booster_stage_index = 0 });
        var late = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = 75, booster_stage_index = 0 });
        Assert.IsTrue(early.ok && late.ok);
        Assert.Greater(early.delta_v_after_cut, late.delta_v_after_cut, "the earlier the cut, the more the upper stack has to do");
    }

    [Test]
    public void TheSampler_SeesTheFlightInOrder_FromTheStart()
    {
        var p = Predictor(Rocket(300, 250));
        var samples = new List<AscentPredictor.FlySample>();
        var r = p.Fly(7.5f, 45, 1, null, null, s => samples.Add(s));
        Assert.IsTrue(r.ok);
        Assert.Greater(samples.Count, 100);
        Assert.AreEqual(0.0, samples[0].t, 1e-9);
        Assert.AreEqual(601500.0, samples[0].x, 1e-6);
        Assert.AreEqual(29.0, samples[0].mass, 1e-9);
        for (int i = 1; i < samples.Count; i++)
        {
            Assert.Greater(samples[i].t, samples[i - 1].t, "time rises");
            Assert.LessOrEqual(samples[i].mass, samples[i - 1].mass + 1e-12, "the mass never rises");
            Assert.GreaterOrEqual(samples[i].stage_index, samples[i - 1].stage_index);
        }
        Assert.Greater(samples[samples.Count - 1].altitude, 50000, "it ends near the target apoapsis");
        Assert.Greater(samples[samples.Count - 1].stage_index, 0, "the booster stage has burnt out by the end");
    }

    [Test]
    public void TheSamplerAfterACut_ShowsTheMassDrop_AndTheStageChange()
    {
        var p = Predictor(Rocket(300, 250));
        var samples = new List<AscentPredictor.FlySample>();
        var r = p.Fly(7.5f, 45, 1, null, new AscentPredictor.CutOptions { at_time_s = 40, booster_stage_index = 0 }, s => samples.Add(s));
        Assert.IsTrue(r.cut_done);
        int i = 1;
        while (i < samples.Count && samples[i].stage_index == 0) i++;
        Assert.Less(i, samples.Count, "the stage index moves on after the cut");
        Assert.GreaterOrEqual(samples[i].t, 40);
        Assert.Less(samples[i].mass, samples[i - 1].mass - 3.0, "the booster's dry mass leaves with the stage");
    }
}
