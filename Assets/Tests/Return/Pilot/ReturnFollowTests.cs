using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

// R2.4: following Land after the hand-over (pure): which Return phase and phase-strip step each Land step is, how the run ends,
// and the progress along the path the live marker (R2.5) will need.
public class ReturnFollowTests
{
    static FollowInput Running(LandStep step, string status = null) =>
        new FollowInput { Step = step, LandRunning = true, LandStatus = status };

    [Test]
    public void LandSteps_MapToThePhaseStripSteps()
    {
        Assert.AreEqual(ReturnPhase.Descent, ReturnFollow.PhaseOf(LandStep.Entry, ReturnPhase.Coast));
        Assert.AreEqual(ReturnPhase.EntryBurn, ReturnFollow.PhaseOf(LandStep.EntryHeatGuard, ReturnPhase.Descent));
        Assert.AreEqual(ReturnPhase.LandingBurn, ReturnFollow.PhaseOf(LandStep.LandingBurn, ReturnPhase.Descent));
        Assert.AreEqual(ReturnPhase.LandingBurn, ReturnFollow.PhaseOf(LandStep.FinalDescent, ReturnPhase.LandingBurn));
        // The strip: "Entry burn" (4) for the entry, "Landing burn" (5) for the burn and the final descent.
        Assert.AreEqual(4, ReturnPhases.UiStep(ReturnFollow.PhaseOf(LandStep.Entry, ReturnPhase.Coast)));
        Assert.AreEqual(4, ReturnPhases.UiStep(ReturnFollow.PhaseOf(LandStep.EntryHeatGuard, ReturnPhase.Coast)));
        Assert.AreEqual(5, ReturnPhases.UiStep(ReturnFollow.PhaseOf(LandStep.LandingBurn, ReturnPhase.Coast)));
        Assert.AreEqual(5, ReturnPhases.UiStep(ReturnFollow.PhaseOf(LandStep.FinalDescent, ReturnPhase.Coast)));
    }

    [Test]
    public void AStepWithNoCounterpart_KeepsTheCurrentPhase()
    {
        foreach (ReturnPhase p in new[] { ReturnPhase.Descent, ReturnPhase.LandingBurn, ReturnPhase.EntryBurn })
            Assert.AreEqual(p, ReturnFollow.PhaseOf(LandStep.Other, p));
    }

    [Test]
    public void WhileLandRuns_TheViewFollowsItAndDoesNotEnd()
    {
        var v = ReturnFollow.Evaluate(Running(LandStep.LandingBurn, "Braking Ends 50 m up"), ReturnPhase.Descent);
        Assert.IsFalse(v.Ended);
        Assert.AreEqual(ReturnPhase.LandingBurn, v.Phase);
        StringAssert.Contains("landing burn", v.Text);
        StringAssert.Contains("Braking Ends 50 m up", v.Text, "Land's own status line is shown too");
        Assert.IsNull(v.FailReason);
    }

    [Test]
    public void AStepWithNoCounterpart_ShowsTheHandOverText()
    {
        var v = ReturnFollow.Evaluate(Running(LandStep.Other), ReturnPhase.Descent);
        Assert.AreEqual(ReturnPhase.Descent, v.Phase);
        Assert.AreEqual(ReturnFollow.HandedToLandText, v.Text);
    }

    [Test]
    public void LandStoppedOnTheGround_IsLanded()
    {
        var v = ReturnFollow.Evaluate(new FollowInput { LandRunning = false, LandedFinish = true, Step = LandStep.Other }, ReturnPhase.LandingBurn);
        Assert.IsTrue(v.Ended);
        Assert.AreEqual(ReturnPhase.Landed, v.Phase);
        Assert.AreEqual(6, ReturnPhases.UiStep(v.Phase));
    }

    [Test]
    public void LandedWins_OverALeftoverError()
    {
        var v = ReturnFollow.Evaluate(new FollowInput { LandRunning = false, LandedFinish = true, LandError = "old" }, ReturnPhase.LandingBurn);
        Assert.AreEqual(ReturnPhase.Landed, v.Phase);
    }

    [Test]
    public void LandStoppedWithAnError_IsFailed_WithItsReason()
    {
        var v = ReturnFollow.Evaluate(new FollowInput { LandRunning = false, LandError = "Atmospheric landing burn: no thrust" }, ReturnPhase.Descent);
        Assert.IsTrue(v.Ended);
        Assert.AreEqual(ReturnPhase.Failed, v.Phase);
        StringAssert.Contains("no thrust", v.FailReason);
        StringAssert.Contains("no thrust", v.Text);
    }

    [Test]
    public void LandStoppedWithoutAReason_IsAborted()
    {
        foreach (string none in new string[] { null, "", "   " })
        {
            var v = ReturnFollow.Evaluate(new FollowInput { LandRunning = false, LandError = none }, ReturnPhase.Descent);
            Assert.IsTrue(v.Ended);
            Assert.AreEqual(ReturnPhase.Aborted, v.Phase);
            Assert.AreEqual(ReturnFollow.LandStoppedText, v.Text);
        }
    }

    [Test]
    public void Progress_StartsAtZero_EndsAtOne_AndNeverGoesBackwardsAlongThePhases()
    {
        Assert.AreEqual(0, ReturnProgress.At(ReturnPhase.Separation, 0.5), 1e-12);
        Assert.AreEqual(0, ReturnProgress.At(ReturnPhase.Clearance, 1), 1e-12);
        Assert.AreEqual(1, ReturnProgress.At(ReturnPhase.Landed, 0), 1e-12);
        var order = new[]
        {
            ReturnPhase.Separation, ReturnPhase.Clearance, ReturnPhase.Flip, ReturnPhase.Boostback, ReturnPhase.Coast,
            ReturnPhase.Descent, ReturnPhase.LandingBurn, ReturnPhase.Landed,
        };
        double last = -1;
        foreach (ReturnPhase p in order)
        {
            ReturnProgress.Range(p, out double from, out double to);
            Assert.GreaterOrEqual(from, last - 1e-12, p + " starts where the one before ended");
            Assert.LessOrEqual(from, to + 1e-12);
            last = to;
        }
        Assert.AreEqual(1, last, 1e-12);
    }

    [Test]
    public void Progress_WithinIsClamped_AndNaNIsTheStartOfThePhase()
    {
        ReturnProgress.Range(ReturnPhase.Descent, out double from, out double to);
        Assert.AreEqual(from, ReturnProgress.At(ReturnPhase.Descent, double.NaN), 1e-12);
        Assert.AreEqual(from, ReturnProgress.At(ReturnPhase.Descent, -3), 1e-12);
        Assert.AreEqual(to, ReturnProgress.At(ReturnPhase.Descent, 7), 1e-12);
        Assert.AreEqual((from + to) / 2, ReturnProgress.At(ReturnPhase.Descent, 0.5), 1e-12);
    }

    [Test]
    public void Progress_EntryBurnAndDescentShareTheStripStep_AndTheRange()
    {
        ReturnProgress.Range(ReturnPhase.EntryBurn, out double a, out double b);
        ReturnProgress.Range(ReturnPhase.Descent, out double c, out double d);
        Assert.AreEqual(a, c, 1e-12);
        Assert.AreEqual(b, d, 1e-12);
        Assert.AreEqual(ReturnPhases.UiStep(ReturnPhase.EntryBurn), ReturnPhases.UiStep(ReturnPhase.Descent));
    }

    [Test]
    public void Progress_OfAnAbortedOrFailedState_KeepsThePlaceOfTheRunningPhase()
    {
        var s = ReturnPhases.Begin(100);
        var aborted = ReturnPhases.Step(s, new ReturnInput { Time = 101, AbortRequested = true }).State;
        Assert.AreEqual(ReturnPhase.Aborted, aborted.Phase);
        Assert.AreEqual(ReturnProgress.At(ReturnPhase.Separation, 0), ReturnProgress.At(aborted, 0.5), 1e-12);
    }
}
