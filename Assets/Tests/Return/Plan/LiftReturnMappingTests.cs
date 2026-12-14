using System;
using System.Collections.Generic;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using SkySpaceAgency.Transfer;
using NUnit.Framework;

// R3.2: the pure mapping from the game's raw reads to the R3.1 inputs.
public class LiftReturnMappingTests
{
    static RawPart Tank(string id, double total, double prop) => new RawPart { Id = id, Name = "tank", TotalMassT = total, PropellantT = prop };
    static RawEngine Engine(string part, double asl, double vac, double isp, bool gimbal = false) =>
        new RawEngine { PartId = part, ThrustAslKn = asl, ThrustVacKn = vac, IspVacS = isp, Gimbals = gimbal };

    // ---- the booster model ----

    [Test]
    public void TheBoosterModel_SplitsDryFromPropellant_AndWeighsTheEngines()
    {
        var parts = new List<RawPart>
        {
            Tank("a", 10, 8), Tank("b", 3, 2), new RawPart { Id = "e1", TotalMassT = 1.5 }, new RawPart { Id = "e2", TotalMassT = 1.5 },
        };
        var engines = new List<RawEngine> { Engine("e1", 200, 220, 300), Engine("e2", 200, 220, 330) };
        var m = LiftReturnMapping.BuildBooster(parts, engines, out string note);
        Assert.IsTrue(m.IsValid, m.Problem);
        Assert.AreEqual(16 - 10, m.DryMassT, 1e-9, "everything but the propellant is dry");
        Assert.AreEqual(10, m.PropellantT, 1e-9);
        Assert.AreEqual(400, m.ThrustKn, 1e-9, "sea-level thrust");
        Assert.AreEqual(440 / (220.0 / 300 + 220.0 / 330), m.IspS, 1e-9, "Isp weighted by thrust (the harmonic mean)");
        Assert.AreEqual(2, m.EngineCount);
        StringAssert.Contains("propellant 10.00 t", note);
    }

    [Test]
    public void TheFlags_FollowTheDroppedParts()
    {
        var parts = new List<RawPart>
        {
            Tank("t", 5, 4),
            new RawPart { Id = "core", TotalMassT = 0.2, IsCommand = true, ElectricUnits = 100, HasTorque = true },
        };
        var m = LiftReturnMapping.BuildBooster(parts, new List<RawEngine> { Engine("t", 100, 110, 300) }, out _);
        Assert.IsTrue(m.Flags.HasCommand);
        Assert.IsTrue(m.Flags.CommandPowered, "the dropped parts hold charge");
        Assert.IsFalse(m.Flags.NeedsCrew);
        Assert.IsTrue(m.Flags.HasEcSource);
        Assert.IsTrue(m.Flags.HasControlTorque);
        Assert.IsTrue(m.HasControlSource);

        var crewed = new List<RawPart> { Tank("t", 5, 4), new RawPart { Id = "pod", IsCommand = true, NeedsCrew = true, ElectricUnits = 50, TotalMassT = 1 } };
        var m2 = LiftReturnMapping.BuildBooster(crewed, new List<RawEngine> { Engine("t", 100, 110, 300) }, out _);
        Assert.IsTrue(m2.Flags.NeedsCrew);
        Assert.IsFalse(m2.HasControlSource);

        var noPower = new List<RawPart> { Tank("t", 5, 4), new RawPart { Id = "core", IsCommand = true, TotalMassT = 0.1 } };
        Assert.IsFalse(LiftReturnMapping.BuildBooster(noPower, new List<RawEngine> { Engine("t", 100, 110, 300) }, out _).Flags.CommandPowered);

        var gimbal = LiftReturnMapping.BuildBooster(new List<RawPart> { Tank("t", 5, 4) }, new List<RawEngine> { Engine("t", 100, 110, 300, true) }, out _);
        Assert.IsTrue(gimbal.Flags.HasControlTorque, "a gimbal steers");
    }

    [Test]
    public void ABoosterThatCannotBeRead_IsInvalid_NeverAGuess()
    {
        Assert.IsFalse(LiftReturnMapping.BuildBooster(null, null, out _).IsValid);
        Assert.IsFalse(LiftReturnMapping.BuildBooster(new List<RawPart>(), new List<RawEngine>(), out _).IsValid);
        var noEngine = LiftReturnMapping.BuildBooster(new List<RawPart> { Tank("t", 5, 4) }, new List<RawEngine>(), out _);
        Assert.IsFalse(noEngine.IsValid);
        StringAssert.Contains("no engine", noEngine.Problem);
        var noIsp = LiftReturnMapping.BuildBooster(new List<RawPart> { Tank("t", 5, 4) }, new List<RawEngine> { Engine("t", 100, 110, 0) }, out _);
        Assert.IsFalse(noIsp.IsValid);
    }

    [Test]
    public void AVacuumOnlyEngine_FallsBackToItsVacuumThrust()
    {
        var m = LiftReturnMapping.BuildBooster(new List<RawPart> { Tank("t", 5, 4) }, new List<RawEngine> { Engine("t", 0, 80, 340) }, out _);
        Assert.IsTrue(m.IsValid);
        Assert.AreEqual(80, m.ThrustKn, 1e-9);
    }

    [Test]
    public void TheCrossCheck_ComparesTheModelWithTheReadout()
    {
        var m = BoosterModel.Create(2, 16, 600, 310, 1, default(BoosterFlags));
        double dv = LiftReturnMapping.StackDv(m, 30);
        Assert.AreEqual(310 * 9.80665 * Math.Log(30.0 / 14.0), dv, 1e-6);
        Assert.AreEqual(0.0, LiftReturnMapping.DvDifference(dv, dv), 1e-12);
        Assert.AreEqual(0.1, LiftReturnMapping.DvDifference(1100, 1000), 1e-12);
        Assert.IsTrue(double.IsNaN(LiftReturnMapping.DvDifference(1100, double.NaN)));
        Assert.IsTrue(double.IsNaN(LiftReturnMapping.StackDv(m, 10)), "a stack lighter than the propellant is unknown");
    }

    // ---- the guard ----

    static StageDropResult Drop(bool command = false, bool port = false, bool chute = false, bool leg = false, int dropped = 3) => new StageDropResult
    {
        MayStage = false,
        Flags = new StageDv { HasCommandPart = command, HasDockingPort = port, HasParachute = chute, HasLandingLeg = leg },
        DroppedIds = new List<string>(new string[dropped]),
        KeptIds = new List<string>(),
        Decouplers = new List<string> { "d" },
    };

    [Test]
    public void TheBoostersOwnEquipment_DoesNotStopTheStage_ButADockingPortStillDoes()
    {
        Assert.IsTrue(LiftReturnMapping.MayStageBooster(Drop(command: true), out _));
        Assert.IsFalse(LiftReturnMapping.MayStageBooster(Drop(command: true, port: true), out string r1));
        StringAssert.Contains("docking port", r1);
        Assert.IsTrue(LiftReturnMapping.MayStageBooster(Drop(chute: true), out _), "a booster may carry its parachutes");
        Assert.IsTrue(LiftReturnMapping.MayStageBooster(Drop(command: true, chute: true, leg: true), out _), "and its landing legs");
        Assert.IsFalse(LiftReturnMapping.MayStageBooster(Drop(dropped: 0), out _), "a stage that drops nothing is not a separation");
    }

    [Test]
    public void TheExistingGuard_IsUntouched_ACommandPartStillStopsIt()
    {
        var flags = new StageDv { HasCommandPart = true };
        Assert.IsFalse(StagingGuard.MayDrop(flags, out string reason));
        StringAssert.Contains("command part", reason);
        LiftReturnMapping.MayStageBooster(Drop(command: true), out _);
        Assert.IsFalse(StagingGuard.MayDrop(flags, out _), "the plan path works on a copy: the guard is the same for everyone else");
    }

    [Test]
    public void TheCandidate_CarriesWhatTheStageDropsAndTheEngineCount()
    {
        var c = LiftReturnMapping.Candidate(4, Drop(command: true, port: true), true, 2);
        Assert.AreEqual(4, c.Stage);
        Assert.AreEqual(3, c.DroppedPartCount);
        Assert.AreEqual(2, c.DroppedEngineCount);
        Assert.IsTrue(c.DropsControlOwner);
        Assert.IsTrue(c.DropsCommandPart);
        Assert.IsTrue(c.DropsDockingPort);
        Assert.IsFalse(c.DropsParachute);
        Assert.IsTrue(double.IsNaN(c.BurnoutAltitudeM), "unknown until the ascent is flown");
    }

    // ---- the predicted ascent ----

    static AscentPredictor.FlySample S(double t, int stage, double x, double y, double vx, double vy, double mass, double alt = 0) =>
        new AscentPredictor.FlySample { t = t, x = x, y = y, vx = vx, vy = vy, mass = mass, altitude = alt, stage_index = stage };

    static List<AscentPredictor.FlySample> Flight(int n = 200)
    {
        var list = new List<AscentPredictor.FlySample>();
        for (int i = 0; i < n; i++)
        {
            double t = i * 0.5;
            int stage = i < 100 ? 0 : 1;
            double mass = stage == 0 ? 30 - 0.16 * i : 12 - 0.01 * (i - 100);
            list.Add(S(t, stage, 600000 + 10 * i, 5 * i, 20 * i * 0.1, 174.5 + i, mass, 10 * i));
        }
        return list;
    }

    [Test]
    public void ThePredictorIndex_IsTheIndexInTheBurningStagesNotTheGameNumber()
    {
        var readings = new List<AscentPredictor.StageReading>();
        var first = new AscentPredictor.StageReading { stage = 5, start_mass = 30, end_mass = 14, burn_time_s = 60, thrust_asl = 600, thrust_vac = 650 };
        first.engines.Add(new AscentPredictor.EngineReading { thrust_asl = 600, thrust_vac = 650, isp_vac = 310 });
        readings.Add(first);
        readings.Add(new AscentPredictor.StageReading { stage = 4, start_mass = 14, end_mass = 12 });   // a decoupler: no engine, not burning
        var upper = new AscentPredictor.StageReading { stage = 2, start_mass = 12, end_mass = 5, burn_time_s = 100, thrust_asl = 30, thrust_vac = 60 };
        upper.engines.Add(new AscentPredictor.EngineReading { thrust_asl = 30, thrust_vac = 60, isp_vac = 340 });
        readings.Add(upper);
        Assert.AreEqual(0, LiftReturnMapping.PredictorIndex(readings, 5));
        Assert.AreEqual(1, LiftReturnMapping.PredictorIndex(readings, 2));
        Assert.AreEqual(-1, LiftReturnMapping.PredictorIndex(readings, 4), "the decoupler stage is not a burning stage");
        Assert.AreEqual(-1, LiftReturnMapping.PredictorIndex(null, 5));
    }

    [Test]
    public void TheBurnout_IsTheFirstSampleOfALaterStage()
    {
        Assert.IsTrue(LiftReturnMapping.Burnout(Flight(), 0, out double alt, out double t));
        Assert.AreEqual(1000, alt, 1e-9);
        Assert.AreEqual(50, t, 1e-9);
        Assert.IsFalse(LiftReturnMapping.Burnout(Flight(), 1, out _, out _), "the last stage never burns out in the flight");
        Assert.IsFalse(LiftReturnMapping.Burnout(Flight(), -1, out _, out _));
    }

    [Test]
    public void TheBoosterPropellant_FallsWithTheMassLostInItsStage()
    {
        Assert.AreEqual(16, LiftReturnMapping.BoosterPropellant(16, 30, 0, 1, 25), 0, "before its stage: full");
        Assert.AreEqual(11, LiftReturnMapping.BoosterPropellant(16, 30, 1, 1, 25), 1e-12);
        Assert.AreEqual(0, LiftReturnMapping.BoosterPropellant(16, 30, 1, 1, 10), 0, "never below zero");
        Assert.AreEqual(0, LiftReturnMapping.BoosterPropellant(16, 30, 2, 1, 9), 0, "after it burned out");
        Assert.AreEqual(16, LiftReturnMapping.BoosterPropellant(16, 30, 1, 1, 31), 0, "never above the load");
    }

    [Test]
    public void TheSamples_AreFewStrictlyIncreasing_AndStopAtTheBurnout()
    {
        var samples = LiftReturnMapping.BuildSamples(Flight(), 0, 16, 1000, new Vec3(1, 0, 0), new Vec3(0, 1, 0), Vec3.Zero, 0, 30);
        Assert.LessOrEqual(samples.Count, 31);
        Assert.GreaterOrEqual(samples.Count, 10);
        for (int i = 1; i < samples.Count; i++) Assert.Greater(samples[i].TimeS, samples[i - 1].TimeS);
        Assert.AreEqual(0, samples[0].TimeS, 0);
        Assert.AreEqual(50, samples[samples.Count - 1].TimeS, 0, "up to and including the first sample of the next stage");
        Assert.AreEqual(16, samples[0].BoosterPropellantT, 1e-12);
        Assert.AreEqual(0, samples[samples.Count - 1].BoosterPropellantT, 0);
        Assert.AreEqual(1000, samples[0].State.UT, 0);
        Assert.AreEqual(1050, samples[samples.Count - 1].State.UT, 0);
    }

    [Test]
    public void TheSamples_PutThePlaneInThreeD_AndTurnItBackWithTheBody()
    {
        var flight = new List<AscentPredictor.FlySample> { S(0, 0, 600000, 0, 0, 175, 30), S(10, 0, 600100, 50, 20, 180, 28), S(20, 1, 600300, 120, 40, 190, 20) };
        var up0 = new Vec3(1, 0, 0);
        var down = new Vec3(0, 1, 0);
        var still = LiftReturnMapping.BuildSamples(flight, 0, 16, 0, up0, down, new Vec3(0, 0, 1), 0, 10);
        Assert.AreEqual(600100, still[1].State.Position.X, 1e-9);
        Assert.AreEqual(50, still[1].State.Position.Y, 1e-9);
        Assert.AreEqual(20, still[1].State.Velocity.X, 1e-9);

        double omega = 0.01;
        var turned = LiftReturnMapping.BuildSamples(flight, 0, 16, 0, up0, down, new Vec3(0, 0, 1), omega, 10);
        Vec3 expected = LiftReturnMapping.RotateAbout(new Vec3(600100, 50, 0), new Vec3(0, 0, 1), -omega * 10);
        Assert.AreEqual(expected.X, turned[1].State.Position.X, 1e-6);
        Assert.AreEqual(expected.Y, turned[1].State.Position.Y, 1e-6);
        Assert.AreEqual(Math.Sqrt(600100.0 * 600100 + 2500), turned[1].State.Position.Length, 1e-6, "a rotation keeps the length");
        Assert.AreEqual(0, turned[0].State.Position.Y, 1e-9, "the start is at the pad: nothing to turn back");
    }

    [Test]
    public void UnusableFlights_GiveNoSamples()
    {
        Assert.AreEqual(0, LiftReturnMapping.BuildSamples(null, 0, 16, 0, Vec3.Zero, Vec3.Zero, Vec3.Zero, 0, 30).Count);
        Assert.AreEqual(0, LiftReturnMapping.BuildSamples(Flight(), -1, 16, 0, Vec3.Zero, Vec3.Zero, Vec3.Zero, 0, 30).Count);
        Assert.AreEqual(0, LiftReturnMapping.BuildSamples(Flight(), 0, 16, 0, Vec3.Zero, Vec3.Zero, Vec3.Zero, 0, 1).Count);
    }

    [Test]
    public void TheCutState_IsReadFromTheSampleAtTheCut()
    {
        var flight = new List<AscentPredictor.FlySample> { S(0, 0, 600000, 0, 0, 175, 30), S(10, 0, 600000 + 5000, 100, 100, 100, 28), S(20, 0, 610000, 200, 0, 300, 25) };
        CutFlightState? state = LiftReturnMapping.CutState(flight, 10, 3.5316e12, 600000);
        Assert.IsTrue(state.HasValue);
        Assert.AreEqual(Math.Sqrt(605000.0 * 605000 + 100.0 * 100), state.Value.RadiusM, 1e-6);
        Assert.AreEqual(Math.Sqrt(2) * 100, state.Value.SpeedMps, 1e-9);
        Assert.AreEqual(45.0, state.Value.FlightPathAngleDeg, 0.1, "half radial, half horizontal");
        Assert.IsNull(LiftReturnMapping.CutState(null, 0, 1, 1));
    }

    [Test]
    public void TheHeadingDirection_IsNorthAtZero_EastAtNinety()
    {
        var up = new Vec3(1, 0, 0);
        var spin = new Vec3(0, 0, 1);   // north pole along +z; east = spin x up = +y
        Vec3 east = LiftReturnMapping.Downrange(up, spin, 90).Value;
        Assert.AreEqual(1, east.Y, 1e-9);
        Vec3 north = LiftReturnMapping.Downrange(up, spin, 0).Value;
        Assert.AreEqual(1, north.Z, 1e-9);
        Assert.IsNull(LiftReturnMapping.Downrange(up, Vec3.Zero, 90), "no spin: no east");
        Assert.IsNull(LiftReturnMapping.Downrange(new Vec3(0, 0, 1), spin, 90), "at the pole");
    }

    [Test]
    public void TheUpperStack_IsTheStagesFiredAtOrAfterTheSeparation()
    {
        var all = new List<StageDv> { new StageDv { Stage = 5, DeltaVVac = 2000 }, new StageDv { Stage = 3, DeltaVVac = 100 }, new StageDv { Stage = 1, DeltaVVac = 3000 } };
        var upper = LiftReturnMapping.UpperStages(all, 3);
        Assert.AreEqual(2, upper.Count);
        Assert.AreEqual(3, upper[0].Stage);
        Assert.AreEqual(0, LiftReturnMapping.UpperStages(null, 3).Count);
    }
}
