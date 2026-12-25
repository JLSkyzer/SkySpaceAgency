using System;
using System.Linq;
using NUnit.Framework;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Replay;

public class ReplayTests
{
    static FlightSample S(double ut, double x = 0, float thr = 0, float legs = 0, double qw = 1, double qx = 0, double qy = 0, double qz = 0) =>
        new FlightSample(ut, x, 0, 0, qx, qy, qz, qw, thr, legs);

    static FlightRecord Flight(int n = 10, double hz = 5, bool touchdown = false)
    {
        var r = new FlightRecord { RecordId = "rec-1", VesselGuid = "g", VesselName = "Booster", Body = "Kerbin", StartUt = 100, SampleHz = hz };
        for (int i = 0; i < n; i++) r.Samples.Add(S(100 + i / hz, i * 10));
        r.Outcome = touchdown ? FlightOutcome.Landed : FlightOutcome.Recovered;
        r.EndUt = r.LastUt;
        if (touchdown) r.TouchdownUt = r.LastUt;
        return r;
    }

    // ---- recorder ----
    [Test] public void Recorder_KeepsTheRate()
    {
        var rec = new FlightRecorder("a", "g", "n", "Kerbin", 100);
        int kept = 0;
        for (double t = 100; t < 102; t += 0.05) if (rec.Offer(S(t))) kept++;
        Assert.That(kept, Is.InRange(10, 11)); // 5 Hz over 2 s
    }
    [Test] public void Recorder_RefusesBackwardsRepeatedAndNonFinite()
    {
        var rec = new FlightRecorder("a", "g", "n", "Kerbin", 100);
        Assert.IsTrue(rec.Offer(S(100)));
        Assert.IsFalse(rec.Offer(S(100)));
        Assert.IsFalse(rec.Offer(S(99)));
        Assert.IsFalse(rec.Offer(S(double.NaN)));
        Assert.IsFalse(rec.Offer(new FlightSample(101, double.PositiveInfinity, 0, 0, 0, 0, 0, 1, 0, 0)));
        Assert.AreEqual(1, rec.Count);
    }
    [Test] public void Recorder_Due_MatchesOffer()
    {
        var rec = new FlightRecorder("a", "g", "n", "Kerbin", 100);
        Assert.IsTrue(rec.Due(100));
        rec.Offer(S(100));
        Assert.IsFalse(rec.Due(100.1));
        Assert.IsTrue(rec.Due(100.2));
    }
    [Test] public void Recorder_CapsTheCount()
    {
        var rec = new FlightRecorder("a", "g", "n", "Kerbin", 100, hz: 5, maxSeconds: 2); // 10 samples
        for (int i = 0; i < 30; i++) rec.Offer(S(100 + i * 0.2));
        Assert.AreEqual(10, rec.Count);
        Assert.IsTrue(rec.CapReached);
    }
    [Test] public void Recorder_CloseIsFinal_AndTouchdownOnlyWhenLanded()
    {
        var rec = new FlightRecorder("a", "g", "n", "Kerbin", 100);
        rec.Offer(S(100));
        rec.Close(FlightOutcome.Recovered, 130, 120);
        Assert.IsTrue(double.IsNaN(rec.Record.TouchdownUt));
        rec.Close(FlightOutcome.Landed, 140, 135);
        Assert.AreEqual(FlightOutcome.Recovered, rec.Record.Outcome);
        Assert.IsFalse(rec.Offer(S(101)));
    }
    [Test] public void Recorder_LandedKeepsTouchdown()
    {
        var rec = new FlightRecorder("a", "g", "n", "Kerbin", 100);
        rec.Offer(S(100));
        rec.Close(FlightOutcome.Landed, 140, 135);
        Assert.AreEqual(135, rec.Record.TouchdownUt);
        Assert.IsTrue(rec.Record.HasTouchdown);
    }

    // ---- file ----
    [Test] public void File_RoundTrips()
    {
        FlightRecord r = Flight(touchdown: true);
        r.Samples[3] = S(100.6, 33, 0.8f, 1f, 0.5, 0.5, 0.5, 0.5);
        Assert.IsTrue(FlightFile.TryParse(FlightFile.ToJson(r), out FlightRecord back, out string err), err);
        Assert.AreEqual(r.RecordId, back.RecordId);
        Assert.AreEqual(r.Samples.Count, back.Samples.Count);
        Assert.AreEqual(0.8f, back.Samples[3].Throttle, 1e-3);
        Assert.AreEqual(1f, back.Samples[3].Legs, 1e-3);
        Assert.AreEqual(r.TouchdownUt, back.TouchdownUt, 1e-9);
        Assert.AreEqual(FlightOutcome.Landed, back.Outcome);
    }
    [Test] public void File_NaNBecomesNullAndBack()
    {
        FlightRecord r = Flight();
        string json = FlightFile.ToJson(r);
        StringAssert.Contains("\"touchdownUt\":null", json);
        Assert.IsTrue(FlightFile.TryParse(json, out FlightRecord back, out _));
        Assert.IsTrue(double.IsNaN(back.TouchdownUt));
    }
    [Test] public void File_RefusesFewSamples_NewerVersion_AndGarbage()
    {
        Assert.IsFalse(FlightFile.TryParse(FlightFile.ToJson(Flight(4)), out _, out string e1));
        StringAssert.Contains("fewer", e1);
        Assert.IsFalse(FlightFile.TryParse("{\"version\": 99, \"samples\": []}", out _, out string e2));
        StringAssert.Contains("newer", e2);
        Assert.IsFalse(FlightFile.TryParse("not json", out _, out _));
        Assert.IsFalse(FlightFile.TryParse("", out _, out _));
        Assert.IsFalse(FlightFile.TryParse(null, out _, out _));
    }
    [Test] public void File_DropsNonIncreasingTimes()
    {
        FlightRecord r = Flight(8);
        r.Samples.Insert(4, S(100.1)); // goes back in time
        Assert.IsTrue(FlightFile.TryParse(FlightFile.ToJson(r), out FlightRecord back, out _));
        Assert.AreEqual(8, back.Samples.Count);
        for (int i = 1; i < back.Samples.Count; i++) Assert.Greater(back.Samples[i].Ut, back.Samples[i - 1].Ut);
    }
    [Test] public void File_NameIsSafe()
    {
        Assert.AreEqual("flight_a_b_c.json", FlightFile.FileName("a/b\\c"));
        Assert.AreEqual("flight_unknown.json", FlightFile.FileName(""));
    }

    // ---- clock and sampler ----
    [Test] public void Clock_MapsBothWays()
    {
        var c = new ReplayClock(100, 5000);
        Assert.AreEqual(100, c.FlightUt(5000), 1e-9);
        Assert.AreEqual(112.5, c.FlightUt(5012.5), 1e-9);
        Assert.AreEqual(5012.5, c.MissionUt(112.5), 1e-9);
    }
    [Test] public void Sampler_ClampsAndInterpolates()
    {
        FlightRecord r = Flight(10);
        Assert.AreEqual(0, ReplaySampler.At(r.Samples, 50).Px, 1e-9);
        Assert.AreEqual(90, ReplaySampler.At(r.Samples, 999).Px, 1e-9);
        Assert.AreEqual(25, ReplaySampler.At(r.Samples, 100.5).Px, 1e-9); // between 20 (t=100.4) and 30 (t=100.6)
        Assert.AreEqual(30, ReplaySampler.At(r.Samples, 100.6).Px, 1e-9);
    }
    [Test] public void Sampler_BlendsEffects()
    {
        var list = new[] { S(0, 0, 0f, 0f), S(1, 10, 1f, 1f) };
        FlightSample m = ReplaySampler.At(list, 0.5);
        Assert.AreEqual(0.5f, m.Throttle, 1e-4);
        Assert.AreEqual(0.5f, m.Legs, 1e-4);
    }
    [Test] public void Sampler_SlerpShortestArc_AndNormalised()
    {
        double s = Math.Sqrt(0.5);
        var a = S(0, 0, qw: 1);
        var b = S(1, 0, qw: -s, qx: -s); // same rotation as (s, s) with the sign flipped: the arc must still be 90 degrees
        FlightSample m = ReplaySampler.At(new[] { a, b }, 0.5);
        double len = Math.Sqrt(m.Qx * m.Qx + m.Qy * m.Qy + m.Qz * m.Qz + m.Qw * m.Qw);
        Assert.AreEqual(1, len, 1e-9);
        // halfway of a 90 degree turn about x = 45 degrees: qx = sin(22.5), qw = cos(22.5), whatever the sign
        Assert.AreEqual(Math.Sin(Math.PI / 8), Math.Abs(m.Qx), 1e-6);
        Assert.AreEqual(Math.Cos(Math.PI / 8), Math.Abs(m.Qw), 1e-6);
    }
    [Test] public void Sampler_NoSamplesThrows() => Assert.Throws<ArgumentException>(() => ReplaySampler.At(new FlightSample[0], 1));

    // ---- range ----
    [Test] public void Range_Rules()
    {
        FlightRecord f = Flight(10, touchdown: true); // 100 .. 101.8, touchdown 101.8
        Assert.AreEqual(ReplayEnd.Continue, ReplayRange.Decide(f, 101, 5000, true, 20));
        Assert.AreEqual(ReplayEnd.CopyInvalid, ReplayRange.Decide(f, 101, 5000, false, 20));
        Assert.AreEqual(ReplayEnd.OutOfRange, ReplayRange.Decide(f, 101, 25000, true, 20));
        Assert.AreEqual(ReplayEnd.Continue, ReplayRange.Decide(f, 101, double.NaN, true, 20));
        Assert.AreEqual(ReplayEnd.Touchdown, ReplayRange.Decide(f, 101.8, 5000, true, 20));
        FlightRecord g = Flight(10);
        Assert.AreEqual(ReplayEnd.RecordingEnded, ReplayRange.Decide(g, 102, 5000, true, 20));
        Assert.AreEqual(ReplayEnd.RecordingEnded, ReplayRange.Decide(null, 100, 5000, true, 20));
    }
    [Test] public void Range_Clamp()
    {
        Assert.AreEqual(5, ReplayRange.ClampKm(1));
        Assert.AreEqual(80, ReplayRange.ClampKm(500));
        Assert.AreEqual(20, ReplayRange.ClampKm(double.NaN));
    }

    // ---- policy ----
    [TestCase("Landed", true, true, MergeDecision.KeepCopyStoreTerminal)]
    [TestCase("Splashed", true, true, MergeDecision.KeepCopyStoreTerminal)]
    [TestCase("Recovered", true, true, MergeDecision.KeepCopyReplayOnly)]
    [TestCase("Lost", true, true, MergeDecision.KeepCopyReplayOnly)]
    [TestCase("Landed", false, true, MergeDecision.ReduxDefault)]
    [TestCase("Landed", true, false, MergeDecision.ReduxDefault)]
    [TestCase("Weird", true, true, MergeDecision.ReduxDefault)]
    [TestCase(null, true, true, MergeDecision.ReduxDefault)]
    public void Policy(string outcome, bool hasFlight, bool enabled, MergeDecision expected) =>
        Assert.AreEqual(expected, MergePolicy.Decide(outcome, hasFlight, enabled));

    // ---- pending + swap ----
    static PendingBooster Pending(double touchdown = 140, bool done = false) => new PendingBooster
    {
        RecordId = "r", VesselGuid = "g", VesselName = "B", AnchorUt = 1000, FlightStartUt = 100, CaptureUt = 1000,
        TouchdownUt = touchdown, AssemblyJson = double.IsNaN(touchdown) ? "" : "{}", ReplayDone = done
    };

    [Test] public void Pending_RoundTrips()
    {
        PendingBooster p = Pending(); p.Adopted = true;
        Assert.IsTrue(PendingBooster.TryParse(p.ToJson(), out PendingBooster b, out string err), err);
        Assert.AreEqual("g", b.VesselGuid); Assert.AreEqual(140, b.TouchdownUt); Assert.IsTrue(b.Adopted); Assert.AreEqual("{}", b.AssemblyJson);
    }
    [Test] public void Pending_ReplayOnlyHasNoTouchdown()
    {
        PendingBooster p = Pending(double.NaN);
        Assert.IsFalse(p.WillLand);
        Assert.IsTrue(PendingBooster.TryParse(p.ToJson(), out PendingBooster b, out _));
        Assert.IsTrue(double.IsNaN(b.TouchdownUt));
    }
    [Test] public void Pending_RefusesBadFiles()
    {
        Assert.IsFalse(PendingBooster.TryParse("{}", out _, out _));
        Assert.IsFalse(PendingBooster.TryParse("{\"version\":1}", out _, out _));
        Assert.IsFalse(PendingBooster.TryParse("{\"version\":9,\"recordId\":\"a\",\"vesselGuid\":\"b\"}", out _, out _));
    }
    [Test] public void Swap_Table()
    {
        // touchdown (flight time 140) plays at mission time 1040
        Assert.AreEqual(SwapAction.Wait, LandedSwap.Decide(Pending(), 1020));
        Assert.AreEqual(SwapAction.Spawn, LandedSwap.Decide(Pending(), 1040));
        Assert.AreEqual(SwapAction.Spawn, LandedSwap.Decide(Pending(), 5000));
        Assert.AreEqual(SwapAction.DropStale, LandedSwap.Decide(Pending(), 900)); // an older save was loaded
        Assert.AreEqual(SwapAction.Wait, LandedSwap.Decide(Pending(double.NaN), 1100));
        Assert.AreEqual(SwapAction.Finished, LandedSwap.Decide(Pending(double.NaN, done: true), 1100));
        Assert.AreEqual(SwapAction.Finished, LandedSwap.Decide(null, 1100));
    }
    [Test] public void Swap_NoLandingKeepsWaitingEvenAtTouchdownTime()
    {
        PendingBooster p = Pending(double.NaN);
        Assert.AreEqual(SwapAction.Wait, LandedSwap.Decide(p, 99999));
    }
}

// The patch sits on an internal Redux method: the names must resolve against the Ksp2Redux.dll of the project.
public class ReplayMergePatchTargetTests
{
    [Test] public void ReduxMethodResolves_WithTheParametersTheHooksExpect()
    {
        System.Reflection.MethodBase m = SkySpaceAgency.Return.Replay.Game.ReplayMergePatch.Target();
        Assert.IsNotNull(m, "StageRecoveryReconciler.TryReconcile not found in Ksp2Redux.dll");
        string[] names = m.GetParameters().Select(p => p.Name).ToArray();
        CollectionAssert.AreEqual(new[] { "mission", "terminalStage", "stageGuid", "outcome", "result", "error" }, names);
    }

    // 2026-12-25 regression: a postfix that took __args made Harmony write a default value over the out parameter "result",
    // so Redux's CompleteReplay read a null RecoveredResources and never reloaded the mission.
    [Test] public void PatchedMerge_StillHandsBackTheResult_AndTheError()
    {
        System.Reflection.MethodBase m = SkySpaceAgency.Return.Replay.Game.ReplayMergePatch.Target();
        Assert.IsNotNull(m);
        SkySpaceAgency.Return.Replay.Game.ReplayMergePatch.Install();
        try
        {
            var mission = new KSP.Sim.SerializedSavedGame { Vessels = new KSP.Sim.SerializedAssembly[0] };
            object lost = Enum.Parse(m.GetParameters()[3].ParameterType.GetElementType() ?? m.GetParameters()[3].ParameterType, "Lost");
            var args = new object[] { mission, null, KSP.Sim.impl.IGGuid.NewGuid(), lost, null, null };
            bool ok = (bool)m.Invoke(null, args);
            Assert.IsTrue(ok, "TryReconcile refused: " + args[5]);
            object result = args[4];
            Assert.IsNotNull(result);
            object resources = result.GetType().GetProperty("RecoveredResources").GetValue(result);
            Assert.IsNotNull(resources, "the out parameter 'result' was clobbered by the patch");
            Assert.AreEqual(string.Empty, args[5]);
        }
        finally { SkySpaceAgency.Return.Replay.Game.ReplayMergePatch.Uninstall(); }
    }
}

public class ReturnStageNoteTests
{
    static StageDvLine L(int stage, double dv) => new StageDvLine(stage, dv);

    [Test] public void ListsStagesInFiringOrder_WithTheShareOfTheNeed()
    {
        string note = ReturnStageNote.Build(new[] { L(1, 150), L(3, 310), L(2, 0) }, 682);
        Assert.AreEqual("By stage: stage 3 310 m/s (45 % of the 682 needed); stage 1 150 m/s (22 % of the 682 needed); 1 stage without Δv", note);
    }
    [Test] public void NothingToSay_ReturnsNull()
    {
        Assert.IsNull(ReturnStageNote.Build(null, 600));
        Assert.IsNull(ReturnStageNote.Build(new StageDvLine[0], 600));
        Assert.IsNull(ReturnStageNote.Build(new[] { L(1, 100) }, double.NaN));
        Assert.IsNull(ReturnStageNote.Build(new[] { L(1, 100) }, 0));
        Assert.IsNull(ReturnStageNote.Build(new[] { L(1, double.NaN) }, 600));
    }
    [Test] public void OnlyEmptyStages_SaysSo()
    {
        Assert.AreEqual("By stage: 2 stages without Δv", ReturnStageNote.Build(new[] { L(1, 0), L(2, 0.1) }, 600));
    }
}

public class ReturnSessionSettingsTests
{
    [Test] public void Keys_AndDefaults()
    {
        Assert.AreEqual("return.start_on_control", SkySpaceAgency.Return.Session.ReturnSessionSettings.StartOnControl.key);
        Assert.AreEqual("return.record_flights", ReplaySettings.RecordFlights.key);
        Assert.AreEqual("return.replay_booster", ReplaySettings.ReplayBooster.key);
        Assert.AreEqual("return.replay_range_km", ReplaySettings.RangeKm.key);
        // Other tests may have moved the settings: look at the defaults themselves.
        SkySpaceAgency.Return.Session.ReturnSessionSettings.StartOnControl.Reset();
        ReplaySettings.ReplayBooster.Reset();
        ReplaySettings.RecordFlights.Reset();
        ReplaySettings.RangeKm.Reset();
        Assert.IsFalse(SkySpaceAgency.Return.Session.ReturnSessionSettings.StartOnControl.V);
        Assert.IsFalse(ReplaySettings.ReplayBooster.V);
        Assert.IsTrue(ReplaySettings.RecordFlights.V);
        Assert.AreEqual(20f, ReplaySettings.RangeKm.V);
    }
}
