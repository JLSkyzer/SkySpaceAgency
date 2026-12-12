using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.4: how the three persisted choices (margin, conflict, booster stage) are read. With the option off none of this runs; with the defaults
// the plan is what it was in R3.3 (15 % margin, recover anyway, Auto).
public class LiftReturnChoicesTests
{
    [Test]
    public void TheDefaults_AreTheUsersDecisions()
    {
        Assert.AreEqual(15.0, LiftReturnChoices.MarginDefaultPercent, 1e-9);
        Assert.AreEqual(-1, LiftReturnChoices.AutoStage);
        Assert.AreEqual(ConflictChoice.RecoverOriginalGoal, LiftReturnSeparationGate.DefaultConflictChoice);
    }

    [Test]
    public void TheDefaultMargin_GivesTheSameFractionAsThePlanDefault()
    {
        Assert.AreEqual(new ReturnPlanParams().MarginFraction, LiftReturnChoices.MarginFraction(LiftReturnChoices.MarginDefaultPercent), 1e-12);
    }

    [Test]
    public void TheDefaultParams_EqualThePlansOwnDefaults()
    {
        LiftReturnParams p = LiftReturnChoices.Params(LiftReturnChoices.MarginDefaultPercent, LiftReturnSeparationGate.DefaultConflictChoice);
        Assert.AreEqual(new ReturnPlanParams().MarginFraction, p.Plan.MarginFraction, 1e-12);
        Assert.AreEqual(ConflictChoice.RecoverOriginalGoal, p.Conflict);
    }

    [Test]
    public void TheMargin_IsClampedToWhatTheTabAllows()
    {
        Assert.AreEqual(0.05, LiftReturnChoices.MarginFraction(1), 1e-12);
        Assert.AreEqual(0.05, LiftReturnChoices.MarginFraction(-30), 1e-12);
        Assert.AreEqual(0.40, LiftReturnChoices.MarginFraction(90), 1e-12);
        Assert.AreEqual(0.25, LiftReturnChoices.MarginFraction(25), 1e-12);
    }

    [Test]
    public void ANumberThatIsNotOne_FallsBackToTheDefaultMargin()
    {
        Assert.AreEqual(0.15, LiftReturnChoices.MarginFraction(double.NaN), 1e-12);
        Assert.AreEqual(0.15, LiftReturnChoices.MarginFraction(double.PositiveInfinity), 1e-12);
    }

    [Test]
    public void TheStage_IsNullForAutoAndTheNumberOtherwise()
    {
        Assert.IsFalse(LiftReturnChoices.PlayerStage(-1).HasValue);
        Assert.IsFalse(LiftReturnChoices.PlayerStage(-7).HasValue);
        Assert.AreEqual(0, LiftReturnChoices.PlayerStage(0).Value);
        Assert.AreEqual(3, LiftReturnChoices.PlayerStage(3).Value);
    }

    // ---- the lower goal ----

    static LiftReturnPlanResult Conflict(bool home = true, double altM = 70000, FallbackKind kind = FallbackKind.Recommended, bool withGoal = true,
        ReturnPlanVerdictKind verdict = ReturnPlanVerdictKind.Conflict)
    {
        var r = new LiftReturnPlanResult { Verdict = new ReturnPlanVerdict { Kind = verdict, ShortfallMps = 120 } };
        r.Fallback = new GoalFallbackResult
        {
            Kind = kind,
            Recommended = withGoal ? new GoalSpec { Id = "kerbin-70", Label = "70 km orbit", IsHomeBody = home, OrbitAltitudeM = altM, NeededDvMps = 3300 } : null,
        };
        return r;
    }

    [Test]
    public void TheLowerGoal_ComesOnlyWithTheChoiceAConflictAndAHomeOrbitBelowTheTarget()
    {
        int? km = LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(), 100, out string why);
        Assert.AreEqual(70, km.Value, why);
    }

    [Test]
    public void TheLowerGoal_IsNotAppliedForTheOtherChoices()
    {
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverOriginalGoal, Conflict(), 100, out string why1).HasValue);
        StringAssert.Contains("not the lower goal", why1);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.ExpendBooster, Conflict(), 100, out _).HasValue);
    }

    [Test]
    public void TheLowerGoal_NeedsAConflict()
    {
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(verdict: ReturnPlanVerdictKind.Recoverable), 100, out string why).HasValue);
        StringAssert.Contains("no conflict", why);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, null, 100, out _).HasValue);
    }

    [Test]
    public void TheLowerGoal_NeedsARecommendedGoalAroundTheHomeBody()
    {
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(kind: FallbackKind.NothingReachable, withGoal: false), 100, out string none).HasValue);
        StringAssert.Contains("no recommended", none);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(home: false), 100, out string other).HasValue);
        StringAssert.Contains("another body", other);
    }

    [Test]
    public void TheLowerGoal_MustBeBelowTheTarget()
    {
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(altM: 120000), 100, out string why).HasValue);
        StringAssert.Contains("not below", why);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(altM: 100000), 100, out _).HasValue);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(altM: 70000), double.NaN, out _).HasValue);
    }

    [Test]
    public void TheLowerGoal_RoundsToWholeKilometres_AndRejectsAnUnusableAltitude()
    {
        Assert.AreEqual(71, LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(altM: 70600), 100, out _).Value);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(altM: double.NaN), 100, out _).HasValue);
        Assert.IsFalse(LiftReturnChoices.LowerGoalKm(ConflictChoice.RecoverLowerGoal, Conflict(altM: 0), 100, out _).HasValue);
    }

    // ---- the live state ----

    [Test]
    public void TheLiveState_FollowsThePhaseWhileRunningAndTheEndKindWhenOver()
    {
        Assert.AreEqual(LiftReturnLiveState.Armed, LiftReturnLive.StateOf(SeparationPhase.Armed, SeparationEnd.None));
        Assert.AreEqual(LiftReturnLiveState.Cutting, LiftReturnLive.StateOf(SeparationPhase.Cutting, SeparationEnd.None));
        Assert.AreEqual(LiftReturnLiveState.Verifying, LiftReturnLive.StateOf(SeparationPhase.Verifying, SeparationEnd.None));
        Assert.AreEqual(LiftReturnLiveState.Settling, LiftReturnLive.StateOf(SeparationPhase.WaitingUpper, SeparationEnd.None));
        Assert.AreEqual(LiftReturnLiveState.Settling, LiftReturnLive.StateOf(SeparationPhase.LightingUpper, SeparationEnd.None));
        Assert.AreEqual(LiftReturnLiveState.Separated, LiftReturnLive.StateOf(SeparationPhase.Ended, SeparationEnd.Separated));
        Assert.AreEqual(LiftReturnLiveState.GaveUp, LiftReturnLive.StateOf(SeparationPhase.Ended, SeparationEnd.GaveUp));
        Assert.AreEqual(LiftReturnLiveState.Refused, LiftReturnLive.StateOf(SeparationPhase.Ended, SeparationEnd.Refused));
        Assert.AreEqual(LiftReturnLiveState.Failed, LiftReturnLive.StateOf(SeparationPhase.Ended, SeparationEnd.Failed));
        Assert.AreEqual(LiftReturnLiveState.Cancelled, LiftReturnLive.StateOf(SeparationPhase.Ended, SeparationEnd.Cancelled));
    }

    [Test]
    public void OnlyTheEndedStates_AreOver()
    {
        Assert.IsFalse(new LiftReturnLive { State = LiftReturnLiveState.Armed }.IsOver);
        Assert.IsFalse(new LiftReturnLive { State = LiftReturnLiveState.Settling }.IsOver);
        Assert.IsFalse(new LiftReturnLive { State = LiftReturnLiveState.NotArmed }.IsOver);
        Assert.IsTrue(new LiftReturnLive { State = LiftReturnLiveState.Separated }.IsOver);
        Assert.IsTrue(new LiftReturnLive { State = LiftReturnLiveState.Cancelled }.IsOver);
    }
}
