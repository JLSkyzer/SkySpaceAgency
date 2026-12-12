using System.Collections.Generic;
using System.Linq;
using SkySpaceAgency.AppUI;
using SkySpaceAgency.Lift;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.4: the words and numbers of the Lift tab's return group and of the Return tab's borrowed tiles. Pure: a plan result in, text out.
public class LiftReturnUiModelTests
{
    // A computed plan at the cut: boostback 300, entry 0, landing 600, margin 15 % of 900 = 135 -> needed 1035, the booster holds 1100: slack +65.
    static LiftReturnPlanResult Plan(ReturnPlanVerdictKind kind = ReturnPlanVerdictKind.Recoverable, bool upperOk = true, double slack = 65,
        bool computed = true, PredictionOutcome outcome = PredictionOutcome.Found, double cutS = 95)
    {
        var at = new ReturnPlanResult
        {
            Status = computed ? PlanStatus.Computed : PlanStatus.BadInput,
            BoostbackDv = 300, EntryDv = 0, LandingDv = 600, NeededDv = 1035, AvailableDv = 1035 + slack, SlackDv = slack,
            Budget = new ReturnBudgetResult { SumDv = 900, MarginDv = 135, NeededDv = 1035 },
        };
        var r = new LiftReturnPlanResult
        {
            Verdict = new ReturnPlanVerdict { Kind = kind, Text = "Verdict sentence.", ShortfallMps = upperOk ? 0 : 120 },
            Prediction = new SeparationPrediction { Found = outcome == PredictionOutcome.Found, Outcome = outcome, CutTimeS = cutS, AtCut = computed ? at : null },
            Upper = new UpperStageResult { Computed = true, Ok = upperOk, AvailableMps = 3300, NeededMps = upperOk ? 3200 : 3420, SpareMps = upperOk ? 100 : 0, ShortfallMps = upperOk ? 0 : 120 },
        };
        r.Pick.Kind = BoosterPickKind.Proposed;
        r.Pick.Stage = 2;
        return r;
    }

    static string RowValue(LiftReturnPreflight p, string label) => p.Rows.First(r => r.Label == label).Value;
    static ReturnRow Row(LiftReturnPreflight p, string label) => p.Rows.First(r => r.Label == label);
    static bool HasRow(LiftReturnPreflight p, string label) => p.Rows.Any(r => r.Label == label);

    static LiftReturnPreflight Pre(LiftReturnPlanResult r, ConflictChoice c = ConflictChoice.RecoverOriginalGoal, bool stale = false, double km = 100, bool orbit = true)
        => LiftReturnUiModel.Preflight(r, c, stale, km, orbit);

    // ---- the verdict ----

    [Test]
    public void Recoverable_IsOk_AndNamesTheCut()
    {
        var p = Pre(Plan());
        Assert.AreEqual(StatusKind.Ok, p.PillKind);
        StringAssert.Contains("Recoverable", p.PillText);
        StringAssert.Contains("T+", p.PillText);
        Assert.AreEqual("Verdict sentence.", p.Summary);
        Assert.IsTrue(p.HasPlan);
    }

    [Test]
    public void Tight_IsInfo()
    {
        var p = Pre(Plan(ReturnPlanVerdictKind.RecoverableTight));
        Assert.AreEqual(StatusKind.Info, p.PillKind);
        StringAssert.Contains("tight", p.PillText);
    }

    [Test]
    public void Conflict_IsAlert_AndNotRecoverableToo()
    {
        Assert.AreEqual(StatusKind.Alert, Pre(Plan(ReturnPlanVerdictKind.Conflict, upperOk: false)).PillKind);
        var p = Pre(Plan(ReturnPlanVerdictKind.NotRecoverable, outcome: PredictionOutcome.NeverEnough));
        Assert.AreEqual(StatusKind.Alert, p.PillKind);
        StringAssert.Contains("Not recoverable", p.PillText);
    }

    [Test]
    public void NotChecked_IsNeutral()
    {
        var r = Plan(ReturnPlanVerdictKind.NotChecked, computed: false, outcome: PredictionOutcome.NoData);
        var p = Pre(r);
        Assert.AreEqual(StatusKind.Neutral, p.PillKind);
        Assert.AreEqual("Not checked", p.PillText);
        Assert.IsFalse(HasRow(p, "Boostback"));
    }

    [Test]
    public void NoNumbers_ForAPlanThatWasNotComputed_AndNoInventedOnes()
    {
        var p = Pre(Plan(computed: false));
        Assert.IsFalse(HasRow(p, "Needed"));
        Assert.IsFalse(HasRow(p, "Slack at the cut"));
        Assert.AreEqual("", p.Footer);
    }

    [Test]
    public void ANullPlan_IsNothingChecked()
    {
        var p = Pre(null);
        Assert.IsFalse(p.HasPlan);
        Assert.AreEqual("Not checked", p.PillText);
        Assert.AreEqual(LiftReturnUiModel.NothingCheckedText, p.Summary);
        Assert.AreEqual(0, p.Rows.Count);
    }

    [Test]
    public void NoPlan_SaysWhyTheCheckCouldNotRun()
    {
        var p = LiftReturnUiModel.NoPlan("there is no active vessel to check");
        Assert.IsFalse(p.HasPlan);
        Assert.AreEqual("There is no active vessel to check.", p.Summary);
    }

    // ---- the budget ----

    [Test]
    public void TheBudgetRows_CarryTheNumbers_AndMarkThePlaceholders()
    {
        var p = Pre(Plan());
        Assert.AreEqual("300 m/s", RowValue(p, "Boostback"));
        Assert.AreEqual("0 m/s*", RowValue(p, "Entry burn"));
        Assert.AreEqual("600 m/s*", RowValue(p, "Landing"));
        Assert.AreEqual("135 m/s", RowValue(p, "Margin"));
        Assert.AreEqual("1035 m/s", RowValue(p, "Needed"));
        Assert.AreEqual("1100 m/s", RowValue(p, "Booster holds"));
        Assert.AreEqual("+65 m/s", RowValue(p, "Slack at the cut"));
        Assert.AreEqual(StatusKind.Ok, Row(p, "Slack at the cut").Kind);
        StringAssert.Contains("Placeholders", p.Footer);
    }

    [Test]
    public void ANegativeSlack_IsAlert_WithItsSign()
    {
        var p = Pre(Plan(slack: -40));
        Assert.AreEqual("-40 m/s", RowValue(p, "Slack at the cut"));
        Assert.AreEqual(StatusKind.Alert, Row(p, "Slack at the cut").Kind);
    }

    [Test]
    public void TheExpectedSeparation_IsAMissionElapsedTime_OrSaysNoCutIsNeeded()
    {
        var p = Pre(Plan(cutS: 95));
        Assert.AreEqual("T+" + ReturnLiveModel.Met(95), RowValue(p, "Expected separation"));
        var spare = Pre(Plan(outcome: PredictionOutcome.KeepsSpare));
        Assert.AreEqual("no early cut needed", RowValue(spare, "Expected separation"));
    }

    [Test]
    public void TheBoosterStage_SaysProposedOrChosen()
    {
        var r = Plan();
        Assert.AreEqual("stage 2 (proposed)", RowValue(Pre(r), "Booster stage"));
        r.Pick.Kind = BoosterPickKind.Chosen;
        Assert.AreEqual("stage 2 (chosen)", RowValue(Pre(r), "Booster stage"));
        r.Pick.Kind = BoosterPickKind.None;
        r.Pick.Stage = -1;
        Assert.AreEqual("none", RowValue(Pre(r), "Booster stage"));
    }

    [Test]
    public void TheUpperStage_IsOkWithItsSpare_OrShortByTheShortfall()
    {
        var ok = Pre(Plan());
        Assert.AreEqual("OK, 100 m/s spare", RowValue(ok, "Upper stage"));
        Assert.AreEqual(StatusKind.Ok, Row(ok, "Upper stage").Kind);
        var short_ = Pre(Plan(ReturnPlanVerdictKind.Conflict, upperOk: false));
        Assert.AreEqual("short by 120 m/s", RowValue(short_, "Upper stage"));
        Assert.AreEqual(StatusKind.Alert, Row(short_, "Upper stage").Kind);
    }

    // ---- the warnings ----

    static LiftReturnPlanResult WithWarnings(params StartWarning[] ws)
    {
        var r = Plan();
        r.Warnings = (StartWarningList)typeof(StartWarningList).GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)[0]
            .Invoke(new object[] { new List<StartWarning>(ws) });
        return r;
    }

    [Test]
    public void Warnings_KeepTheirKind_AndTheDetailOfBlockAndWarnIsAppended()
    {
        var r = WithWarnings(
            new StartWarning(WarningKind.Block, WarningCode.NoBoosterStage, "a parachute is on the booster", "Lift would drop it"),
            new StartWarning(WarningKind.Warn, WarningCode.NoBoosterStage, "legs are on the stage", "they come off"),
            new StartWarning(WarningKind.Info, WarningCode.NoBoosterStage, "the ascent has no drag", "ignored detail"));
        var p = Pre(r);
        Assert.AreEqual(3, p.Lines.Count);
        Assert.AreEqual(WarningKind.Block, p.Lines[0].Kind);
        StringAssert.Contains("Lift would drop it", p.Lines[0].Text);
        Assert.AreEqual(WarningKind.Warn, p.Lines[1].Kind);
        Assert.AreEqual(WarningKind.Info, p.Lines[2].Kind);
        StringAssert.DoesNotContain("ignored detail", p.Lines[2].Text);
        Assert.AreEqual("A parachute is on the booster. Lift would drop it", p.Lines[0].Text);
    }

    [Test]
    public void AStalePlan_SaysSoFirst()
    {
        var p = Pre(Plan(), stale: true);
        Assert.AreEqual(LiftReturnUiModel.StaleText, p.Lines[0].Text);
        Assert.AreEqual(WarningKind.Warn, p.Lines[0].Kind);
        Assert.AreEqual(0, Pre(Plan(), stale: false).Lines.Count(l => l.Text == LiftReturnUiModel.StaleText));
    }

    // ---- the conflict ----

    static LiftReturnPlanResult ConflictPlan(FallbackKind kind = FallbackKind.Recommended, bool home = true, double altM = 70000)
    {
        var r = Plan(ReturnPlanVerdictKind.Conflict, upperOk: false);
        r.Fallback = new GoalFallbackResult
        {
            Kind = kind, Text = "no text",
            Recommended = kind == FallbackKind.Recommended ? new GoalSpec { Id = "k70", Label = "70 km orbit", IsHomeBody = home, OrbitAltitudeM = altM, NeededDvMps = 3250 } : null,
        };
        return r;
    }

    string Joined(LiftReturnPreflight p) => string.Join("\n", p.Lines.Select(l => l.Text));

    [Test]
    public void AConflict_ShowsTheRecommendedLowerGoal()
    {
        var p = Pre(ConflictPlan());
        StringAssert.Contains("Recommended lower goal: 70 km orbit", Joined(p));
        StringAssert.Contains("3250 m/s", Joined(p));
    }

    [Test]
    public void AConflictWithNoLowerGoal_SaysSo()
    {
        var p = Pre(ConflictPlan(FallbackKind.NothingReachable));
        StringAssert.Contains("No lower goal fits", Joined(p));
    }

    [Test]
    public void TheChoice_IsShown_ForEachOfTheThree()
    {
        var recover = Pre(ConflictPlan(), ConflictChoice.RecoverOriginalGoal);
        StringAssert.Contains("Your choice: recover the booster", Joined(recover));
        StringAssert.Contains("120 m/s short", Joined(recover));

        var lower = Pre(ConflictPlan(), ConflictChoice.RecoverLowerGoal);
        StringAssert.Contains("fly the upper stage to 70 km instead of 100 km", Joined(lower));

        var expend = Pre(ConflictPlan(), ConflictChoice.ExpendBooster);
        StringAssert.Contains("expend the booster", Joined(expend));
        StringAssert.Contains("no early separation", Joined(expend));
    }

    [Test]
    public void TheLowerGoalChoice_SaysItIsNotApplied_WhenItCannotBe()
    {
        var other = Pre(ConflictPlan(home: false), ConflictChoice.RecoverLowerGoal);
        StringAssert.Contains("another body", Joined(other));
        StringAssert.Contains("falls 120 m/s short", Joined(other));
        var notOrbit = Pre(ConflictPlan(), ConflictChoice.RecoverLowerGoal, orbit: false);
        StringAssert.Contains("Orbit launch only", Joined(notOrbit));
        var notBelow = Pre(ConflictPlan(altM: 150000), ConflictChoice.RecoverLowerGoal);
        StringAssert.Contains("not below", Joined(notBelow));
    }

    [Test]
    public void NoConflict_NoChoiceLines()
    {
        var p = Pre(Plan(), ConflictChoice.ExpendBooster);
        StringAssert.DoesNotContain("Your choice", Joined(p));
    }

    // ---- the choices ----

    [Test]
    public void EveryChoice_HasALabelAndAHelpLine()
    {
        Assert.AreEqual(LiftReturnUiModel.ChoiceValues.Length, LiftReturnUiModel.ChoiceLabels.Length);
        Assert.AreEqual(3, LiftReturnUiModel.ChoiceValues.Length);
        Assert.AreEqual(ConflictChoice.RecoverOriginalGoal, LiftReturnUiModel.ChoiceValues[0]);
        foreach (ConflictChoice c in LiftReturnUiModel.ChoiceValues) Assert.IsTrue(LiftReturnUiModel.ChoiceHelp(c).Length > 20);
        Assert.AreNotEqual(LiftReturnUiModel.ChoiceHelp(ConflictChoice.RecoverOriginalGoal), LiftReturnUiModel.ChoiceHelp(ConflictChoice.ExpendBooster));
    }

    [Test]
    public void TheStageList_StartsWithAuto_AndSelectsTheStoredStage()
    {
        var options = new List<ReturnStageOption> { new ReturnStageOption(3, null), new ReturnStageOption(2, null), new ReturnStageOption(1, "a parachute") };
        var auto = LiftReturnUiModel.StageChoicesFor(options, 2, -1);
        Assert.AreEqual("Auto (stage 2)", auto.Labels[0]);
        Assert.AreEqual(-1, auto.Values[0]);
        Assert.AreEqual(0, auto.SelectedIndex);
        Assert.AreEqual(4, auto.Labels.Count);
        Assert.AreEqual("Stage 1 (not possible)", auto.Labels[3]);

        var chosen = LiftReturnUiModel.StageChoicesFor(options, 2, 3);
        Assert.AreEqual(3, chosen.Values[chosen.SelectedIndex]);
    }

    [Test]
    public void AStoredStage_NotInTheList_StillAppears_SoTheChoiceIsNotLostSilently()
    {
        var options = new List<ReturnStageOption> { new ReturnStageOption(2, null) };
        var c = LiftReturnUiModel.StageChoicesFor(options, -1, 5);
        Assert.AreEqual("Auto", c.Labels[0]);
        Assert.AreEqual(5, c.Values[c.SelectedIndex]);
        StringAssert.Contains("not in the list", c.Labels[c.SelectedIndex]);
    }

    [Test]
    public void TheStageList_WithNoPlanAndNoCount_IsAutoAlone()
    {
        var c = LiftReturnUiModel.StageChoicesFromCount(-1, -1);
        Assert.AreEqual(1, c.Labels.Count);
        Assert.AreEqual("Auto", c.Labels[0]);
        Assert.AreEqual(0, c.SelectedIndex);
        Assert.AreEqual(1, LiftReturnUiModel.StageChoicesFromCount(1, -1).Labels.Count);
    }

    [Test]
    public void TheStageList_FromTheStageCount_RunsFromTheTopStageDown()
    {
        var c = LiftReturnUiModel.StageChoicesFromCount(4, -1);
        CollectionAssert.AreEqual(new List<int> { -1, 2, 1, 0 }, c.Values);
    }

    [Test]
    public void TheKeys_ChangeWhenWhatIsShownChanges_AndOnlyThen()
    {
        string a = Pre(Plan()).Key;
        Assert.AreEqual(a, Pre(Plan()).Key);
        Assert.AreNotEqual(a, Pre(Plan(slack: 10)).Key);
        Assert.AreNotEqual(a, Pre(Plan(), stale: true).Key);
    }

    // ---- in flight ----

    static LiftReturnLive Live(LiftReturnLiveState state, double slack = 80, string reason = "")
        => new LiftReturnLive { State = state, Reason = reason, SlackMps = slack, NeededMps = 1035, AvailableMps = 1035 + slack, SinceLiftoffS = 40, ExpectedCutS = 95, CutAtS = double.NaN };

    [Test]
    public void NothingToShow_WithoutALiveState()
    {
        Assert.IsFalse(LiftReturnUiModel.Live(null).Shown);
    }

    [Test]
    public void Armed_ShowsTheMarginNow_AndTheEstimate()
    {
        var v = LiftReturnUiModel.Live(Live(LiftReturnLiveState.Armed, 80));
        Assert.IsTrue(v.Shown);
        Assert.AreEqual(StatusKind.Info, v.PillKind);
        StringAssert.Contains("+80 m/s", v.PillText);
        Assert.AreEqual("+80 m/s", v.Rows.First(r => r.Label == "Margin now").Value);
        Assert.AreEqual("T+" + ReturnLiveModel.Met(95), v.Rows.First(r => r.Label == "Expected cut").Value);
        Assert.AreEqual("55 s", v.Rows.First(r => r.Label == "Cut in about").Value);
    }

    [Test]
    public void Armed_WithNoMeasureYet_SaysMeasuring_AndInventsNoNumber()
    {
        var live = Live(LiftReturnLiveState.Armed);
        live.SlackMps = double.NaN;
        live.NeededMps = double.NaN;
        live.AvailableMps = double.NaN;
        var v = LiftReturnUiModel.Live(live);
        StringAssert.Contains("measuring", v.PillText);
        Assert.AreEqual(ReturnLiveModel.Dash, v.Rows.First(r => r.Label == "Margin now").Value);
        Assert.AreEqual(ReturnLiveModel.Dash + " m/s", v.Rows.First(r => r.Label == "Needed").Value);
    }

    [Test]
    public void EveryState_HasAPill_AndTheEndedOnesAreTruthful()
    {
        foreach (LiftReturnLiveState s in System.Enum.GetValues(typeof(LiftReturnLiveState)))
        {
            var v = LiftReturnUiModel.Live(Live(s, 10, "some reason"));
            Assert.IsTrue(v.Shown, s.ToString());
            Assert.IsTrue(v.PillText.Length > 0, s.ToString());
        }
        Assert.AreEqual(StatusKind.Ok, LiftReturnUiModel.Live(Live(LiftReturnLiveState.Separated)).PillKind);
        Assert.AreEqual(StatusKind.Alert, LiftReturnUiModel.Live(Live(LiftReturnLiveState.Failed)).PillKind);
        Assert.AreEqual(StatusKind.Alert, LiftReturnUiModel.Live(Live(LiftReturnLiveState.Refused)).PillKind);
        var failed = LiftReturnUiModel.Live(Live(LiftReturnLiveState.Failed, reason: "the stage did not fire"));
        Assert.AreEqual(WarningKind.Block, failed.Lines[0].Kind);
        var sep = LiftReturnUiModel.Live(Live(LiftReturnLiveState.Separated));
        Assert.IsTrue(sep.Lines.Any(l => l.Text.Contains("press Return")), "by hand: the player switches to the booster");
    }

    [Test]
    public void NotArmed_GivesTheReason()
    {
        var v = LiftReturnUiModel.Live(LiftReturnLive.NotArmed("not armed: the booster is a parallel burn"));
        StringAssert.Contains("Return: not armed", v.PillText);
        Assert.AreEqual("The booster is a parallel burn.", v.Lines[0].Text);
        var none = LiftReturnUiModel.Live(LiftReturnLive.NotArmed(null));
        StringAssert.Contains("Nothing was armed", none.Lines[0].Text);
    }

    // ---- the Return tab ----

    [Test]
    public void TheReturnTab_BorrowsTheNumbers_OnlyFromAComputedPlan()
    {
        var n = LiftReturnUiModel.ForReturnTab(Plan(), "the barge");
        Assert.IsTrue(n.Any);
        Assert.AreEqual("1035", n.Keep);
        Assert.AreEqual("300", n.Boostback);
        Assert.AreEqual("600", n.Landing);
        Assert.AreEqual(ReturnLiveModel.Met(95), n.Separation);
        StringAssert.Contains("the barge", n.Note);
        StringAssert.Contains("yourself", n.Note);

        Assert.IsFalse(LiftReturnUiModel.ForReturnTab(Plan(computed: false), "x").Any);
        Assert.IsFalse(LiftReturnUiModel.ForReturnTab(null, "x").Any);
        var none = LiftReturnUiModel.ForReturnTab(Plan(computed: false), "x");
        Assert.AreEqual(ReturnLiveModel.Dash, none.Keep);
        Assert.AreEqual("", none.Note);
    }

    [Test]
    public void TheReturnTab_ShowsNoSeparationTime_WhenThePlanFoundNone()
    {
        var n = LiftReturnUiModel.ForReturnTab(Plan(outcome: PredictionOutcome.KeepsSpare), "x");
        Assert.IsTrue(n.Any);
        Assert.AreEqual(ReturnLiveModel.Dash, n.Separation);
    }
}
