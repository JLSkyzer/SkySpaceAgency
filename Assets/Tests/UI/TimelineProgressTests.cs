using NUnit.Framework;
using SkySpaceAgency.AppUI;
using SkySpaceAgency.Landing;
using SkySpaceAgency.Node;
using SkySpaceAgency.Return.Pilot;
using UnityEngine;

// The fill of the timeline's current phase (from its dot toward the next one), and the Lift tab's
// predicted trajectory. All pure.
public class TimelineProgressTests
{
    static readonly string[] Three = { "a", "b", "c" };

    [Test]
    public void Model_FillsFromTheCurrentDotTowardTheNext()
    {
        Assert.AreEqual(0.75f, new PhaseTimelineModel(Three, 1, 0.5f).Progress, 1e-5f);
        Assert.AreEqual(1f, new PhaseTimelineModel(Three, 2, 0.5f).Progress, 1e-5f, "nothing past the last dot");
        Assert.AreEqual(0.5f, new PhaseTimelineModel(Three, 1, float.NaN).Progress, 1e-5f);
        Assert.AreEqual(1f, new PhaseTimelineModel(Three, 1, 7f).Fraction);
        Assert.AreEqual(0f, new PhaseTimelineModel(Three, 1, -1f).Fraction);
        Assert.AreEqual(0f, new PhaseTimelineModel(new[] { "only" }, 0, 0.5f).Progress);
    }

    [Test]
    public void PhaseProgress_NeverGoesBackInsideAPhase()
    {
        var p = new PhaseProgress();
        Assert.AreEqual(0f, p.Toward("climb", 10, 100), "the first value is the start");
        Assert.AreEqual(0.5f, p.Toward("climb", 55, 100), 1e-5f);
        Assert.AreEqual(0.5f, p.Toward("climb", 40, 100), 1e-5f, "a fall keeps the fill");
        Assert.AreEqual(0.5f, p.Toward("climb", double.NaN, 100), 1e-5f);
        Assert.AreEqual(1f, p.Toward("climb", 130, 100));
        Assert.AreEqual(0f, p.Toward("coast", 130, 200), "a new phase starts again, from its own start");
        Assert.AreEqual(0.5f, p.Toward("coast", 165, 200), 1e-5f);
        p.Reset();
        Assert.AreEqual(0f, p.Value);
    }

    [Test]
    public void PhaseProgress_IsNaNSafe()
    {
        var p = new PhaseProgress();
        Assert.AreEqual(0f, p.Set("a", double.NaN));
        Assert.AreEqual(0f, p.Set("a", double.PositiveInfinity));
        Assert.AreEqual(0f, p.Toward("b", double.NaN, 100));
        Assert.AreEqual(0f, p.Toward("b", 20, 100), "the start is the first known value");
        Assert.AreEqual(0.5f, p.Toward("b", 60, 100), 1e-5f);
        Assert.AreEqual(0f, PhaseProgress.Between(5, 5, 5));
        Assert.AreEqual(0f, PhaseProgress.Between(double.NaN, 1, 2));
    }

    [Test]
    public void PhaseProgress_CountsAChangeSinceTheStart()
    {
        var p = new PhaseProgress();
        Assert.AreEqual(0f, p.Over("burn", 1000, -200));
        Assert.AreEqual(0.25f, p.Over("burn", 950, -200), 1e-5f);
        Assert.AreEqual(1f, p.Over("burn", 700, -200));
        Assert.AreEqual(0f, p.Over("other", 700, double.NaN));
    }

    [Test]
    public void BurnStep_WaitsThenBurns()
    {
        var p = new BurnStepProgress();
        Assert.AreEqual(0f, p.Update("1", 100, 300, 1000, 200));
        Assert.AreEqual(0.25f, p.Update("1", 200, 300, 1000, 200), 1e-5f, "half the wait: a quarter of the segment");
        Assert.AreEqual(0.75f, p.Update("1", 301, 300, 900, 200), 1e-5f, "half the burn");
        Assert.AreEqual(1f, p.Update("1", 320, 300, 790, 200), 1e-5f);
        Assert.AreEqual(0f, new BurnStepProgress().Update("2", 100, double.NaN, double.NaN, 100), "nothing known");

        var noBurn = new BurnStepProgress();
        noBurn.Update("flyby", 0, 100, 1000, 0);
        Assert.AreEqual(0.5f, noBurn.Update("flyby", 50, 100, 1000, 0), 1e-5f, "a step without a burn is all wait");
    }

    // ---- the Lift trajectory ----

    static void Climbs(System.Collections.Generic.List<Vector2> path)
    {
        Assert.AreEqual(Vector2.zero, path[0]);
        for (int i = 1; i < path.Count; i++)
        {
            Assert.GreaterOrEqual(path[i].x, path[i - 1].x);
            Assert.GreaterOrEqual(path[i].y, path[i - 1].y - 0.01f);
        }
    }

    [TestCase(80)]
    [TestCase(100)]
    [TestCase(250)]
    [TestCase(500)]
    public void PlannedPath_EndsAtTheAltitudeAskedFor(int target)
    {
        // The Lift tab's default pitch points: 2 km, then 20 % and 50 % of the way to the target.
        float mid = Mathf.Lerp(2, target, 0.2f), end = Mathf.Lerp(2, target, 0.5f);
        var path = LiftProfileModel.PlannedPath(2, mid, end, target, target * 10);
        Climbs(path);
        Assert.AreEqual(target, path[path.Count - 1].y, target * 0.05f);
        Assert.Less(path.Count, 500);
    }

    [Test]
    public void PlannedPath_CoastsAboveTheLastPitchPoint()
    {
        // The report: the curve levelled off at the "5° at" altitude (51 km) under a 100 km target.
        var path = LiftProfileModel.PlannedPath(2, 22, 51, 100, 1000);
        Vector2 last = path[path.Count - 1];
        Assert.AreEqual(100, last.y, 5);
        Assert.Greater(last.x, 50);
        Assert.Less(last.x, 600);
        Assert.AreEqual(0, path[1].x, 1e-4f, "straight up first");
    }

    [Test]
    public void PlannedPath_EdgeAndBadInput()
    {
        var cut = LiftProfileModel.PlannedPath(2, 20, 50, 100, 30);
        Assert.AreEqual(30, cut[cut.Count - 1].x, 0.01f, "stops at the right edge");
        Assert.AreEqual(1, LiftProfileModel.PlannedPath(2, 20, 50, 0, 100).Count);
        Assert.AreEqual(1, LiftProfileModel.PlannedPath(2, 20, 50, float.NaN, 100).Count);
        var mun = LiftProfileModel.PlannedPath(2, 12, 26, 50, 1000, new AscentBody(200000, 6.5138e10, 9));
        Assert.AreEqual(50, mun[mun.Count - 1].y, 3);
    }

    [Test]
    public void Range_HoldsThePlannedPath_UpToAWidth()
    {
        var planned = new System.Collections.Generic.List<Vector2> { Vector2.zero, new Vector2(230, 100) };
        Assert.AreEqual(241.5f, LiftProfileModel.Range(100, null, null, 1.5f, planned).x, 0.01f);
        planned[1] = new Vector2(100000, 100);
        Assert.AreEqual(112 * LiftProfileModel.MaxPlotAspect * 1.05f, LiftProfileModel.Range(100, null, null, 1.5f, planned).x, 0.5f);
    }

    // ---- each tab's readings ----

    [Test]
    public void Lift_Phases()
    {
        var p = new PhaseProgress();
        var r = new LiftReadings
        {
            AltitudeKm = 1, ApoapsisKm = 20, PeriapsisKm = -500, TargetKm = 100, AtmosphereKm = 70,
            StartAltitudeKm = 2, VerticalSpeed = 30, KickSpeed = 100, Now = 0, LaunchUT = 100,
        };
        Assert.AreEqual(0.5f, LiftPhases.Progress(p, "1", LiftPhases.VerticalClimb, r), 1e-5f);
        r.GravityTurnProfile = true;
        Assert.AreEqual(0.3f, LiftPhases.Progress(p, "2", LiftPhases.VerticalClimb, r), 1e-5f);
        LiftPhases.Progress(p, "3", LiftPhases.GravityTurn, r);
        r.ApoapsisKm = 60;
        Assert.AreEqual(0.5f, LiftPhases.Progress(p, "3", LiftPhases.GravityTurn, r), 1e-5f);
        r.AltitudeKm = 40;
        LiftPhases.Progress(p, "4", LiftPhases.Coast, r);
        r.AltitudeKm = 55;
        Assert.AreEqual(0.5f, LiftPhases.Progress(p, "4", LiftPhases.Coast, r), 1e-5f);
        r.ApoapsisKm = 100;
        LiftPhases.Progress(p, "5", LiftPhases.Circularize, r);
        r.PeriapsisKm = -200;
        Assert.AreEqual(0.5f, LiftPhases.Progress(p, "5", LiftPhases.Circularize, r), 1e-5f);
        Assert.AreEqual(0f, LiftPhases.Progress(p, "6", LiftPhases.PlaneTrim, r));
        LiftPhases.Progress(p, "0", LiftPhases.LaunchWindow, r);
        r.Now = 25;
        Assert.AreEqual(0.25f, LiftPhases.Progress(p, "0", LiftPhases.LaunchWindow, r), 1e-5f);
    }

    [Test]
    public void Land_Phases()
    {
        var p = new PhaseProgress();
        var r = new LandReadings { Now = 0, StartBurnUT = 100, AltitudeM = 2000, SurfaceSpeed = 400, BurnedDv = 50, PlannedDv = 100 };
        LandPhases.Progress(p, "0", LandPhases.Deorbit, LandingPilot.Mode.Deorbit, r);
        r.BurnedDv = 100;
        Assert.AreEqual(0.5f, LandPhases.Progress(p, "0", LandPhases.Deorbit, LandingPilot.Mode.Deorbit, r), 1e-5f);
        LandPhases.Progress(p, "1", LandPhases.Warp, LandingPilot.Mode.QuickWarp, r);
        r.Now = 40;
        Assert.AreEqual(0.4f, LandPhases.Progress(p, "1", LandPhases.Warp, LandingPilot.Mode.Waiting, r), 1e-5f);
        LandPhases.Progress(p, "2", LandPhases.Brake, LandingPilot.Mode.Brake, r);
        r.SurfaceSpeed = 100;
        Assert.AreEqual(0.75f, LandPhases.Progress(p, "2", LandPhases.Brake, LandingPilot.Mode.Brake, r), 1e-5f);
        LandPhases.Progress(p, "3", LandPhases.TouchDown, LandingPilot.Mode.TouchDown, r);
        r.AltitudeM = 500;
        Assert.AreEqual(0.75f, LandPhases.Progress(p, "3", LandPhases.TouchDown, LandingPilot.Mode.TouchDown, r), 1e-5f);
        Assert.AreEqual(0f, LandPhases.Progress(p, "4", LandPhases.Jettison, LandingPilot.Mode.Jettison, r));
    }

    [Test]
    public void Nodes_Phases()
    {
        var p = new PhaseProgress();
        var r = new NodeReadings
        {
            Now = 0, IgnitionUT = 100, NodeUT = 200, AttitudeAngle = 90, RequiredDv = 100, DvLeft = 40, ClosedLoopDvLeft = 80,
        };
        NodesLogic.Progress(p, "0", NodeExPilot.Mode.Turn, "Align", r);
        r.AttitudeAngle = 45;
        Assert.AreEqual(0.5f, NodesLogic.Progress(p, "0", NodeExPilot.Mode.Turn, "Align", r), 1e-5f);
        NodesLogic.Progress(p, "1", NodeExPilot.Mode.Warp, "Warp to node", r);
        r.Now = 30;
        Assert.AreEqual(0.3f, NodesLogic.Progress(p, "1", NodeExPilot.Mode.Warp, "Warp to node", r), 1e-5f);
        Assert.AreEqual(0.6f, NodesLogic.Progress(p, "3", NodeExPilot.Mode.Burn, "Burn", r), 1e-5f);
        NodesLogic.Progress(p, "2", NodeExPilot.Mode.TargetOrbit, "Burn", r);
        r.ClosedLoopDvLeft = 20;
        Assert.AreEqual(0.75f, NodesLogic.Progress(p, "2", NodeExPilot.Mode.TargetOrbit, "Burn", r), 1e-5f);
        Assert.AreEqual(0f, NodesLogic.Progress(p, "4", NodeExPilot.Mode.NextStep, "Done", r));
    }

    [Test]
    public void Rendezvous_Phases()
    {
        var p = new PhaseProgress();
        var burn = new BurnStepProgress();
        var r = new RendezvousReadings
        {
            Now = 0, BurnUT = 100, BurnDv = 50, TanksDv = 500, ArrivalUT = 1000, DockDistance = 250, TransferShare = 0.4,
        };
        Assert.AreEqual(0.4f, RendezvousTabPhases.Progress(p, burn, "0", "Transfer", r), 1e-5f);
        RendezvousTabPhases.Progress(p, burn, "1", "Intercept", r);
        r.Now = 50;
        Assert.AreEqual(0.25f, RendezvousTabPhases.Progress(p, burn, "1", "Intercept", r), 1e-5f);
        RendezvousTabPhases.Progress(p, burn, "2", "Coast", r);
        r.Now = 525;
        Assert.AreEqual(0.5f, RendezvousTabPhases.Progress(p, burn, "2", "Coast", r), 1e-5f);
        RendezvousTabPhases.Progress(p, burn, "3", "Hold 50 m", r);
        r.DockDistance = 150;
        Assert.AreEqual(0.5f, RendezvousTabPhases.Progress(p, burn, "3", "Hold 50 m", r), 1e-5f);
        r.DockDistance = double.NaN;
        Assert.AreEqual(0f, RendezvousTabPhases.Progress(p, burn, "4", "Hold 10 m", r));
        Assert.AreEqual(0f, RendezvousTabPhases.Progress(p, burn, "5", "Plan", r));
    }

    [Test]
    public void Return_Phases()
    {
        ReturnProgress.Range(ReturnPhase.LandingBurn, out double from, out double to);
        Assert.AreEqual(0.5f, ReturnLiveModel.PhaseFill(ReturnPhase.LandingBurn, (from + to) / 2, 0), 1e-4f);
        Assert.AreEqual(0.25f, ReturnLiveModel.PhaseFill(ReturnPhase.Boostback, 0, 0.5f), 1e-5f);
        ReturnProgress.Range(ReturnPhase.Coast, out from, out to);
        Assert.AreEqual(0.5f, ReturnLiveModel.PhaseFill(ReturnPhase.Coast, from, 0), 1e-4f);
        Assert.AreEqual(1f, ReturnLiveModel.PhaseFill(ReturnPhase.Coast, to, 0), 1e-4f);
        Assert.AreEqual(0f, ReturnLiveModel.PhaseFill(ReturnPhase.Flip, 0.1, 1));
        Assert.AreEqual(0f, ReturnLiveModel.PhaseFill(ReturnPhase.LandingBurn, double.NaN, 0));
    }
}
