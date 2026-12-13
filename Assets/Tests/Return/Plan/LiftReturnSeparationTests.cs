using System;
using System.Collections.Generic;
using System.Linq;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.3: the cut-and-separate sequence, driven with a fake clock, fake vessel facts and a fake world. Every failure path must hand the throttle back
// (HoldsThrottle false), nothing is retried, and a failed read decides nothing.
public class LiftReturnSeparationTests
{
    class FakeWorld : ISeparationWorld
    {
        public int BoosterChecks, BoosterFires, NextChecks, NextFires, WarpStops;
        public GateResult BoosterGate = GateResult.Pass, BoosterFire = GateResult.Pass, NextGate = GateResult.Pass, NextFire = GateResult.Pass;
        public bool ThrowOnBoosterFire, ThrowOnBoosterGate;

        public GateResult CheckBoosterGate() { BoosterChecks++; if (ThrowOnBoosterGate) throw new InvalidOperationException("gate boom"); return BoosterGate; }
        public GateResult FireBoosterStage() { BoosterFires++; if (ThrowOnBoosterFire) throw new InvalidOperationException("fire boom"); return BoosterFire; }
        public GateResult CheckNextStage() { NextChecks++; return NextGate; }
        public GateResult FireNextStage() { NextFires++; return NextFire; }
        public void StopWarp() { WarpStops++; }
    }

    static ReturnPlanResult Plan(double slack) =>
        new ReturnPlanResult { Status = PlanStatus.Computed, SlackDv = slack, NeededDv = 1000, AvailableDv = 1000 + slack };

    static ReturnPlanResult Lost() => new ReturnPlanResult { Status = PlanStatus.NoImpact, Reason = "no impact" };

    // One flight: a clock that advances by Dt per Step, facts of a healthy two-stage rocket, a plan with a healthy margin.
    class Flight
    {
        public readonly FakeWorld World = new FakeWorld();
        public readonly List<string> Log = new List<string>();
        public readonly LiftReturnSeparation M;
        public double T = 100, Dt = 0.25;
        public double Since = 60, Altitude = 20000, Q = 3;
        public bool FactsOk = true;
        public ReturnPlanResult PlanNow = Plan(900);
        public SeparationFacts F;

        public Flight(SeparationParams p = null)
        {
            M = new LiftReturnSeparation(World, Log.Add, null, p);
            F = new SeparationFacts
            {
                VesselKey = "v1", StageCount = 4, LastStageActive = true, SeparationStage = 2, BoosterPartsAttached = 10, BoosterPartsTotal = 10, KeptPartsAllPresent = true,
                BoosterThrustKn = 800, BoosterFullThrustKn = 800, UpperEnginesLit = 0,
            };
        }

        public void Step()
        {
            T += Dt;
            Since += Dt;
            var input = new SeparationInput { TimeS = T, FactsOk = FactsOk, Facts = F, SecondsSinceLiftoff = Since, AltitudeM = Altitude, DynamicPressureKpa = Q };
            if (M.WantsPlan(T))
            {
                input.PlanEvaluated = true;
                input.Plan = PlanNow;
            }
            M.Update(input);
        }

        public void Steps(int n) { for (int i = 0; i < n; i++) Step(); }

        public void StepsFor(double seconds) { int n = (int)Math.Ceiling(seconds / Dt); Steps(n); }

        // Healthy margin first, then a slack that has run out: the trigger cuts after its debounce.
        public void DriveToCut()
        {
            PlanNow = Plan(5);
            Steps(2);
            Assert.AreEqual(SeparationPhase.Armed, M.Phase, "a margin of 5 m/s is not a cut yet");
            PlanNow = Plan(-1);
            for (int i = 0; i < 12 && M.Phase == SeparationPhase.Armed; i++) Step();
            Assert.AreEqual(SeparationPhase.Cutting, M.Phase, string.Join(" | ", Log));
        }

        // Engines quiet, then the stage is fired (two ticks: the thrust settles, then the activation).
        public void QuietAndFire()
        {
            F.BoosterThrustKn = 0.4;
            Steps(3);
            Assert.AreEqual(SeparationPhase.Verifying, M.Phase, string.Join(" | ", Log));
        }

        // The game's answer to the activation: staging moved on, the booster is gone.
        public void Split()
        {
            F.StageCount = 3;
            F.BoosterPartsAttached = 0;
            F.BoosterThrustKn = 0;
        }

        public bool Logged(string text) => Log.Any(l => l.Contains(text));
    }

    // ---------------------------------------------------------------------------------------------------------------- the normal run

    [Test]
    public void TheAscentBurnEndingEarly_HoldsThePilotAndCutsWithSlackLeft()
    {
        var f = new Flight();
        f.Steps(4);
        Assert.IsFalse(f.M.HoldsPilot, "armed during the ascent: Lift flies as always");
        for (int i = 0; i < 12 && f.M.Phase == SeparationPhase.Armed; i++)
        {
            f.M.NoteAscentEnded(f.T);
            Assert.IsTrue(f.M.HoldsPilot, "no later burn before the decision");
            f.Step();
        }
        Assert.AreEqual(SeparationPhase.Cutting, f.M.Phase, string.Join(" | ", f.Log));
        Assert.IsTrue(f.M.HoldsPilot);
    }

    [Test]
    public void TheAscentEndHold_IsBounded_WhenTheCutCannotBeMade()
    {
        var f = new Flight();
        f.PlanNow = null;
        f.M.NoteAscentEnded(f.T);
        for (int i = 0; i < 20; i++)
        {
            f.M.NoteAscentEnded(f.T);
            f.Step();
        }
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
        Assert.IsFalse(f.M.HoldsPilot, "a few seconds at most, then Lift goes on");
    }

    [Test]
    public void ANormalRun_CutsQuietsFiresOnceSeesTheSplitHandsBackAndLightsTheUpperStackOnce()
    {
        var f = new Flight();
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.IsFalse(f.M.StandsDownAutoStaging, "armed: nothing is touched, the auto-staging works as always");

        f.DriveToCut();
        Assert.IsTrue(f.M.HoldsThrottle, "the cut holds the throttle at 0");
        Assert.IsTrue(f.M.StandsDownAutoStaging);
        Assert.AreEqual(0, f.World.BoosterFires, "nothing is fired before the engines are quiet");
        f.Steps(4);
        Assert.AreEqual(SeparationPhase.Cutting, f.M.Phase, "800 kN is not quiet");
        Assert.AreEqual(0, f.World.BoosterChecks);

        f.QuietAndFire();
        Assert.AreEqual(1, f.World.BoosterChecks, "the guard is asked right before the activation");
        Assert.AreEqual(1, f.World.BoosterFires);
        Assert.IsTrue(f.M.HoldsThrottle, "the throttle stays at 0 until the split is seen");

        f.Split();
        f.Step();
        Assert.AreEqual(SeparationPhase.WaitingUpper, f.M.Phase);
        Assert.IsFalse(f.M.HoldsThrottle, "the split is seen: the throttle goes back to Lift");
        Assert.IsTrue(f.M.StandsDownAutoStaging, "the auto-staging stays away until the upper stack is settled");
        Assert.IsFalse(double.IsNaN(f.M.SplitTimeS));

        f.StepsFor(2.0);
        Assert.AreEqual(1, f.World.NextChecks);
        Assert.AreEqual(1, f.World.NextFires, "no upper engine lit: the next stage is fired once");
        Assert.AreEqual(SeparationPhase.LightingUpper, f.M.Phase);
        f.F.UpperEnginesLit = 3;
        f.Step();
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
        Assert.AreEqual(UpperIgnition.FiredNextStage, f.M.Ignition);
        Assert.IsFalse(f.M.StandsDownAutoStaging);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(1, f.World.BoosterFires);
        Assert.AreEqual(1, f.World.NextFires);
        Assert.IsTrue(f.Logged("CUT"), string.Join(" | ", f.Log));
        Assert.IsTrue(f.Logged("SEPARATED"));
        Assert.IsTrue(f.Log.All(l => l.StartsWith("return: ")), "every line is a [Lift] return line");
    }

    [Test]
    public void UpperEnginesLightingByThemselves_NoNextStageIsFired()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.F.UpperEnginesLit = 2;
        f.StepsFor(2.0);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
        Assert.AreEqual(UpperIgnition.LitByItself, f.M.Ignition);
        Assert.AreEqual(0, f.World.NextChecks);
        Assert.AreEqual(0, f.World.NextFires);
    }

    [Test]
    public void WithTheOneShotSwitchedOff_NextStageIsNeverChecked()
    {
        var f = new Flight(new SeparationParams { FireNextStageOnce = false });
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.Step();
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
        f.StepsFor(5);
        Assert.AreEqual(0, f.World.NextChecks);
        Assert.AreEqual(0, f.World.NextFires);
    }

    [Test]
    public void NextStageGateRefusing_LeavesTheUpperStackToThePlayer_AndFiresNothing()
    {
        var f = new Flight();
        f.World.NextGate = GateResult.Refuse("it would drop the command part");
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.StepsFor(3.0);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind, "the booster is gone: the separation itself worked");
        Assert.AreEqual(UpperIgnition.NotSafe, f.M.Ignition);
        Assert.AreEqual(1, f.World.NextChecks);
        Assert.AreEqual(0, f.World.NextFires);
        Assert.IsTrue(f.Logged("light the upper stack yourself"));
    }

    [Test]
    public void NextStageFiredButNothingLights_EndsAfterItsOwnTimeout_WithoutASecondFire()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.StepsFor(2.0);
        Assert.AreEqual(1, f.World.NextFires);
        f.StepsFor(3.0);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(UpperIgnition.NotLit, f.M.Ignition);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
        Assert.AreEqual(1, f.World.NextFires, "one shot");
    }

    // ---------------------------------------------------------------------------------------------------------------- failed reads decide nothing

    [Test]
    public void FailedReadsWhileArmed_DecideNothing_NoCutNoAction()
    {
        var f = new Flight();
        f.PlanNow = Plan(-500); // a slack that would cut at once if it were believed
        f.FactsOk = false;
        f.StepsFor(10);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
        Assert.IsFalse(f.M.HoldsThrottle);
        f.FactsOk = true;
        f.PlanNow = null; // the plan could not be computed
        f.StepsFor(10);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
        Assert.AreEqual(0, f.World.BoosterChecks);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.AreEqual(0, f.World.NextFires);
    }

    [Test]
    public void ABadPlanStatus_IsNoDecision()
    {
        var f = new Flight();
        f.PlanNow = new ReturnPlanResult { Status = PlanStatus.NotReady, Reason = "no ground track" };
        f.StepsFor(10);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void FactsUnreadableWhileTheThrottleIsHeld_NothingIsFired_AndTheCutFailsByItsTimeout()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.BoosterThrustKn = 0; // the engines are quiet, but the read says nothing
        f.FactsOk = false;
        f.StepsFor(2.0);
        Assert.AreEqual(SeparationPhase.Cutting, f.M.Phase);
        Assert.AreEqual(0, f.World.BoosterFires);
        f.StepsFor(2.0);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle, "the throttle is handed back");
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void AThrustThatIsNotANumber_IsNoReadEither()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.BoosterThrustKn = double.NaN;
        f.StepsFor(2.0);
        Assert.AreEqual(0, f.World.BoosterFires);
        f.StepsFor(2.0);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    // ---------------------------------------------------------------------------------------------------------------- the failure paths

    [Test]
    public void EnginesNeverCut_NothingIsFired_TheThrottleIsHandedBack()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.BoosterThrustKn = 500; // a solid motor: the throttle cannot cut it
        f.StepsFor(6.0);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        StringAssert.Contains("did not quiet", f.M.EndReason);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.IsFalse(f.M.StandsDownAutoStaging);
        Assert.AreEqual(0, f.World.BoosterChecks);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.AreEqual(0, f.World.NextFires);
    }

    [Test]
    public void TheSplitNeverSeen_FailsByItsTimeout_FiredOnce_ThrottleBack()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        Assert.AreEqual(1, f.World.BoosterFires);
        f.StepsFor(2.0);
        Assert.AreEqual(SeparationPhase.Verifying, f.M.Phase, "still inside the verify window");
        Assert.IsTrue(f.M.HoldsThrottle);
        f.StepsFor(2.0);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        StringAssert.Contains("split was not seen", f.M.EndReason);
        Assert.IsFalse(f.M.HoldsThrottle);
        f.StepsFor(10);
        Assert.AreEqual(1, f.World.BoosterFires, "nothing is retried");
    }

    [Test]
    public void TheStagingMovesButTheBoosterStaysAttached_IsNoSplit()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.F.StageCount = 3; // staged, but the decoupler did not let go
        f.StepsFor(4.0);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.AreEqual(1, f.World.BoosterFires);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void TheBoosterGone_ButTheUpperStackIncompleteOnTheActiveVessel_IsNoSuccess()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.F.KeptPartsAllPresent = false; // the active vessel is something else
        f.StepsFor(4.0);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.AreEqual(0, f.World.NextFires, "nothing more is fired on a vessel that is not the upper stack");
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void TheBoosterGateRefusing_FiresNothing_AndGivesTheThrottleBackAtOnce()
    {
        var f = new Flight();
        f.World.BoosterGate = GateResult.Refuse("the next activation is stage 2, not stage 3");
        f.DriveToCut();
        f.F.BoosterThrustKn = 0;
        f.Steps(3);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Refused, f.M.EndKind);
        StringAssert.Contains("stage 2", f.M.EndReason);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void AGateThatThrows_EndsTheSequence_WithTheThrottleBack_AndNothingFired()
    {
        var f = new Flight();
        f.World.ThrowOnBoosterGate = true;
        f.DriveToCut();
        f.F.BoosterThrustKn = 0;
        f.Steps(3);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        StringAssert.Contains("InvalidOperationException", f.M.EndReason);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void AFireThatThrows_EndsTheSequence_WithTheThrottleBack_AndIsNotRetried()
    {
        var f = new Flight();
        f.World.ThrowOnBoosterFire = true;
        f.DriveToCut();
        f.F.BoosterThrustKn = 0;
        f.Steps(3);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
        f.StepsFor(5);
        Assert.AreEqual(1, f.World.BoosterFires);
    }

    [Test]
    public void AFireThatIsRefusedByTheGame_FailsAndGivesTheThrottleBack()
    {
        var f = new Flight();
        f.World.BoosterFire = GateResult.Refuse("paused");
        f.DriveToCut();
        f.F.BoosterThrustKn = 0;
        f.Steps(3);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(1, f.World.BoosterFires);
    }

    // ---------------------------------------------------------------------------------------------------------------- the vessel changes, Lift stops

    [Test]
    public void ASwitchOfVesselWhileCutting_CancelsBeforeAnythingIsFired()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.VesselKey = "somebody-else";
        f.F.BoosterThrustKn = 0;
        f.Steps(3);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Cancelled, f.M.EndKind);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void ASwitchOfVesselWhileArmed_CancelsThePlan_TheThrottleIsNeverTouched()
    {
        var f = new Flight();
        f.Steps(4);
        f.F.VesselKey = "somebody-else";
        f.PlanNow = Plan(-200);
        f.Steps(6);
        Assert.AreEqual(SeparationEnd.Cancelled, f.M.EndKind);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void TheVesselChangeThatIsTheSplitItself_IsAcceptedWhenItHoldsTheUpperStack()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        Assert.IsTrue(f.M.CanSurviveVesselChange);
        f.Split();
        f.F.VesselKey = "v1-after-split";
        f.F.KeptPartsAllPresent = true;
        f.Step();
        Assert.AreEqual(SeparationPhase.WaitingUpper, f.M.Phase);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.IsTrue(f.Logged("v1-after-split"));
        f.F.UpperEnginesLit = 1;
        f.StepsFor(2.0);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
    }

    [Test]
    public void ACutting_OrArmed_SequenceDoesNotSurviveAVesselChange()
    {
        var f = new Flight();
        Assert.IsFalse(f.M.CanSurviveVesselChange, "armed");
        f.DriveToCut();
        Assert.IsFalse(f.M.CanSurviveVesselChange, "no activation yet");
    }

    [Test]
    public void LiftStoppingMidSequence_AbortsIt_AndReleasesTheThrottle()
    {
        var f = new Flight();
        f.DriveToCut();
        Assert.IsTrue(f.M.HoldsThrottle);
        f.M.Abort("Lift stopped");
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Cancelled, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.IsFalse(f.M.StandsDownAutoStaging);
        f.F.BoosterThrustKn = 0;
        f.StepsFor(5);
        Assert.AreEqual(0, f.World.BoosterFires, "an aborted sequence never fires");
    }

    [Test]
    public void LiftStoppingWhileVerifying_AbortsIt_FiredOnce_NothingMore()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.M.Abort("Lift stopped");
        Assert.IsFalse(f.M.HoldsThrottle);
        f.Split();
        f.StepsFor(5);
        Assert.AreEqual(1, f.World.BoosterFires);
        Assert.AreEqual(0, f.World.NextFires);
        Assert.AreEqual(SeparationEnd.Cancelled, f.M.EndKind);
    }

    [Test]
    public void AbortingAnEndedSequence_ChangesNothing()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.F.UpperEnginesLit = 2;
        f.StepsFor(3);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
        f.M.Abort("Lift stopped later");
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
    }

    // ---------------------------------------------------------------------------------------------------------------- the plan stands down

    [Test]
    public void AStageFiredBySomeoneElse_CancelsThePlan_WithoutTouchingTheThrottle()
    {
        var f = new Flight();
        f.Steps(4);
        f.F.StageCount = 3;
        f.PlanNow = Plan(-200);
        f.Steps(6);
        Assert.AreEqual(SeparationEnd.Cancelled, f.M.EndKind);
        StringAssert.Contains("someone else", f.M.EndReason);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void TheBoosterPartsLeavingByOtherMeans_CancelsThePlan()
    {
        var f = new Flight();
        f.Steps(4);
        f.F.BoosterPartsAttached = 7;
        f.Steps(2);
        Assert.AreEqual(SeparationEnd.Cancelled, f.M.EndKind);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    // Seen in game (2026-12-14): a high thrust-to-weight rocket had left the ground before the next read, and the launch stage
    // was taken for somebody else's staging.
    [Test]
    public void TheLaunchStageFiredBetweenTwoReads_AfterLiftoff_DoesNotCancel()
    {
        var f = new Flight();
        f.F.LastStageActive = false; // on the pad: the next activation is stage 3
        f.Since = 0;
        f.Steps(1);
        f.F.LastStageActive = true; // fired, and already off the ground at the next read
        f.Since = 1;
        f.Steps(4);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase, string.Join(" | ", f.Log));
    }

    [Test]
    public void AnEarlierStageFiredDuringTheAscent_DoesNotCancel()
    {
        var f = new Flight();
        f.F.StageCount = 5;
        f.F.SeparationStage = 1;
        f.Steps(4);
        f.F.StageCount = 4; // side boosters dropped: the next activation is stage 2, ours is still ahead
        f.Steps(4);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase, string.Join(" | ", f.Log));
    }

    [TestCase(4, false, 2, false)]
    [TestCase(4, true, 2, false)]
    [TestCase(3, true, 2, true)]
    [TestCase(1, false, 0, false)]
    [TestCase(1, true, 0, true)]
    [TestCase(0, false, 2, true)]
    public void SeparationPassed_OnlyWhenTheNextActivationIsPastIt(int count, bool lastActive, int separation, bool passed) =>
        Assert.AreEqual(passed, LiftReturnSeparation.SeparationPassed(count, lastActive, separation));

    [Test]
    public void ALitUpperEngineAtTheCut_RefusesTheCut_TheThrottleIsNeverHeld()
    {
        var f = new Flight();
        f.F.UpperEnginesLit = 2; // a parallel burn: the booster cannot be cut alone
        f.PlanNow = Plan(5);
        f.Steps(2);
        f.PlanNow = Plan(-1);
        for (int i = 0; i < 12 && !f.M.IsEnded; i++)
        {
            f.Step();
            Assert.IsFalse(f.M.HoldsThrottle, "never held");
        }
        Assert.AreEqual(SeparationEnd.Refused, f.M.EndKind);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    // ---------------------------------------------------------------------------------------------------------------- the trigger's own minimums hold

    [Test]
    public void NeverCutsBeforeTheMinimumSeconds_WhateverTheSlackSays()
    {
        var f = new Flight();
        f.Since = 2;
        f.PlanNow = Plan(-800);
        f.StepsFor(10); // 12 s after liftoff, the minimum is 20 s
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void NeverCutsBelowTheMinimumAltitude()
    {
        var f = new Flight();
        f.Altitude = 300;
        f.PlanNow = Plan(-800);
        f.StepsFor(10);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase, "below the minimum altitude");
        Assert.IsFalse(f.M.HoldsThrottle);
        f.Altitude = 20000;
        for (int i = 0; i < 8 && f.M.Phase == SeparationPhase.Armed; i++) f.Step();
        Assert.AreEqual(SeparationPhase.Cutting, f.M.Phase, "once the gate opens the cut goes ahead");
    }

    [Test]
    public void NeverCutsInHighDynamicPressure_TheTriggerGivesUpInsteadOfCuttingInTheAir()
    {
        var f = new Flight();
        f.Q = 14; // above the 8 kPa limit
        f.PlanNow = Plan(5);
        f.Steps(2);
        f.PlanNow = Plan(-800);
        f.StepsFor(10);
        Assert.IsFalse(f.M.HoldsThrottle, "the throttle was never held");
        Assert.AreNotEqual(SeparationPhase.Cutting, f.M.Phase);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.AreEqual(0, f.World.BoosterChecks);
    }

    [Test]
    public void ARecoverabilityLostInHighPressure_GivesUpWithoutCutting()
    {
        var f = new Flight();
        f.PlanNow = Plan(50);
        f.Steps(4);
        f.Q = 12;
        f.PlanNow = Lost();
        f.Steps(8);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.GaveUp, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void ARecoverabilityLostInThinAir_CutsLate()
    {
        var f = new Flight();
        f.PlanNow = Plan(50);
        f.Steps(4);
        f.PlanNow = Lost();
        for (int i = 0; i < 12 && f.M.Phase == SeparationPhase.Armed; i++) f.Step();
        Assert.AreEqual(SeparationPhase.Cutting, f.M.Phase);
        Assert.IsTrue(f.M.CutDecision.Late);
    }

    // ---------------------------------------------------------------------------------------------------------------- the clock

    [Test]
    public void AClockGoingBackwardsDuringTheSequence_EndsItAndGivesTheThrottleBack()
    {
        var f = new Flight();
        f.DriveToCut();
        f.T -= 60; // a quickload: the universe time went back
        f.F.BoosterThrustKn = 0;
        f.Step();
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        StringAssert.Contains("clock went back", f.M.EndReason);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void AClockGoingBackwardsWhileArmed_ForgetsTheHistory_NoImmediateCut()
    {
        var f = new Flight();
        f.PlanNow = Plan(5);
        f.Steps(2);
        f.PlanNow = Plan(-1);
        f.Steps(2); // two of the three ticks the debounce needs
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
        f.T -= 80;
        f.Step();
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase, "the history means nothing after a jump back");
        Assert.AreEqual(0, f.World.BoosterFires);
    }

    [Test]
    public void AClockThatIsNotANumber_DecidesNothing_AndIsAbandonedAfterEnoughTicks()
    {
        var f = new Flight(new SeparationParams { MaxBadClockTicks = 5 });
        f.PlanNow = Plan(-500);
        for (int i = 0; i < 10; i++)
            f.M.Update(new SeparationInput { TimeS = double.NaN, FactsOk = true, Facts = f.F, PlanEvaluated = true, Plan = f.PlanNow, SecondsSinceLiftoff = 60, AltitudeM = 20000 });
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase, "armed: a bad clock is simply no decision");
        f.DriveToCut();
        for (int i = 0; i < 5; i++)
            f.M.Update(new SeparationInput { TimeS = double.NaN, FactsOk = true, Facts = f.F });
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    // ---------------------------------------------------------------------------------------------------------------- pause, warp, time limits

    [Test]
    public void APausedGame_DecidesAndFiresNothing()
    {
        var f = new Flight();
        f.F.Paused = true;
        f.PlanNow = Plan(-500);
        f.StepsFor(10);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase, "armed and paused: no read counts");
        f.F.Paused = false;
        f.DriveToCut();
        f.F.BoosterThrustKn = 0;
        f.F.Paused = true;
        f.Steps(6);
        Assert.AreEqual(0, f.World.BoosterFires, "nothing is fired while the game is paused");
    }

    [Test]
    public void TimeWarpOnAtTheCut_IsStopped_AndTheStageWaitsForOneX()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.Warping = true;
        f.F.BoosterThrustKn = 0;
        f.Steps(4);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.Greater(f.World.WarpStops, 0);
        f.F.Warping = false;
        f.Steps(4);
        Assert.AreEqual(1, f.World.BoosterFires, "back at 1x the engines are quiet: the stage is fired");
    }

    [Test]
    public void AWarpThatWillNotStop_FailsTheSequence_WithoutFiring()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.Warping = true;
        f.F.BoosterThrustKn = 0;
        f.StepsFor(14);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        StringAssert.Contains("warp", f.M.EndReason);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    [Test]
    public void TheWholeSequenceHasATimeLimit()
    {
        var f = new Flight(new SeparationParams { MaxSequenceS = 6 });
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.Step();
        Assert.AreEqual(SeparationPhase.WaitingUpper, f.M.Phase);
        f.F.Warping = true; // the upper stack check never gets to run
        f.StepsFor(8);
        Assert.IsTrue(f.M.IsEnded);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        Assert.IsFalse(f.M.HoldsThrottle);
    }

    // ---------------------------------------------------------------------------------------------------------------- one shot

    [Test]
    public void OnceEnded_NeverActsAgain_WhateverTheTicksSay()
    {
        var f = new Flight();
        f.DriveToCut();
        f.QuietAndFire();
        f.Split();
        f.F.UpperEnginesLit = 2;
        f.StepsFor(3);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind);
        int fires = f.World.BoosterFires, next = f.World.NextFires, checks = f.World.BoosterChecks;
        f.PlanNow = Plan(-900);
        f.F.BoosterPartsAttached = 10;
        f.F.StageCount = 4;
        f.F.UpperEnginesLit = 0;
        f.F.BoosterThrustKn = 0;
        f.StepsFor(20);
        Assert.AreEqual(fires, f.World.BoosterFires);
        Assert.AreEqual(next, f.World.NextFires);
        Assert.AreEqual(checks, f.World.BoosterChecks);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.IsFalse(f.M.StandsDownAutoStaging);
        Assert.AreEqual(SeparationEnd.Separated, f.M.EndKind, "the first verdict stands");
    }

    [Test]
    public void AFailedSequence_IsNotRetried_EvenWhenTheCutConditionsStayTrue()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.BoosterThrustKn = 500;
        f.StepsFor(6);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
        f.F.BoosterThrustKn = 0;
        f.PlanNow = Plan(-900);
        f.StepsFor(20);
        Assert.AreEqual(0, f.World.BoosterFires);
        Assert.IsFalse(f.M.HoldsThrottle);
        Assert.AreEqual(SeparationEnd.Failed, f.M.EndKind);
    }

    [Test]
    public void TheCutIsDecidedOnce_TheTriggerIsDeadAfterwards()
    {
        var f = new Flight();
        f.DriveToCut();
        Assert.IsTrue(f.M.Trigger.IsDead);
    }

    // ---------------------------------------------------------------------------------------------------------------- the cost of waiting

    [Test]
    public void WhileArmed_ThePlanIsAskedAboutFourTimesASecond_AndFactsOnlyWhenItIs()
    {
        var f = new Flight();
        int plans = 0, factsWanted = 0;
        double t = 100;
        for (int i = 0; i < 400; i++) // 20 s at 20 Hz
        {
            t += 0.05;
            if (f.M.NeedsFacts(t)) factsWanted++;
            bool wants = f.M.WantsPlan(t);
            if (wants) plans++;
            f.M.Update(new SeparationInput
            {
                TimeS = t, FactsOk = true, Facts = f.F, PlanEvaluated = wants, Plan = wants ? Plan(900) : null,
                SecondsSinceLiftoff = 60, AltitudeM = 20000, DynamicPressureKpa = 3,
            });
        }
        Assert.AreEqual(plans, factsWanted, "facts are read exactly when the plan is due");
        Assert.GreaterOrEqual(plans, 60);
        Assert.LessOrEqual(plans, 82);
        Assert.AreEqual(SeparationPhase.Armed, f.M.Phase);
    }

    [Test]
    public void ARunningSequence_AsksForFactsEveryTick_AnEndedOneNever()
    {
        var f = new Flight();
        f.DriveToCut();
        Assert.IsTrue(f.M.NeedsFacts(f.T + 0.01));
        f.M.Abort("stop");
        Assert.IsFalse(f.M.NeedsFacts(f.T + 1));
        Assert.IsFalse(f.M.WantsPlan(f.T + 1));
    }

    // ---------------------------------------------------------------------------------------------------------------- construction

    [Test]
    public void NoWorld_OrInvalidSettings_MeansNothingWillBeDone()
    {
        var log = new List<string>();
        var noWorld = new LiftReturnSeparation(null, log.Add);
        Assert.IsTrue(noWorld.IsEnded);
        Assert.AreEqual(SeparationEnd.Refused, noWorld.EndKind);
        Assert.IsFalse(noWorld.HoldsThrottle);

        var world = new FakeWorld();
        var bad = new LiftReturnSeparation(world, log.Add, null, new SeparationParams { CutTimeoutS = double.NaN });
        Assert.IsTrue(bad.IsEnded);
        Assert.AreEqual(SeparationEnd.Refused, bad.EndKind);
        bad.Update(new SeparationInput { TimeS = 5, FactsOk = true, PlanEvaluated = true, Plan = Plan(-100) });
        Assert.AreEqual(0, world.BoosterFires);
    }

    [Test]
    public void ALogSinkThatThrows_NeverBreaksTheSequence()
    {
        var world = new FakeWorld();
        var m = new LiftReturnSeparation(world, line => throw new InvalidOperationException("log boom"));
        var f = new Flight();
        for (int i = 0; i < 10; i++)
            m.Update(new SeparationInput { TimeS = 100 + i * 0.25, FactsOk = true, Facts = f.F, PlanEvaluated = true, Plan = Plan(i < 2 ? 5 : -1), SecondsSinceLiftoff = 60, AltitudeM = 20000, DynamicPressureKpa = 3 });
        Assert.AreEqual(SeparationPhase.Cutting, m.Phase, "the cut went ahead although every line threw");
    }

    [Test]
    public void TheEndLineGivesTheReason_AndTheKind()
    {
        var f = new Flight();
        f.DriveToCut();
        f.F.BoosterThrustKn = 500;
        f.StepsFor(6);
        Assert.IsTrue(f.Logged("FAILED"), string.Join(" | ", f.Log));
        Assert.IsTrue(f.Log.Any(l => l.Contains("FAILED") && l.Contains("500")), "the numbers are in the line");
    }
}
