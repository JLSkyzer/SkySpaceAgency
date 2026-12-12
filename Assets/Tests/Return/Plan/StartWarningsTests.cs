using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.1: the warnings of the Lift start check: what blocks, what warns, what informs, and in which order.
public class StartWarningsTests
{
    static BoosterModel Booster(bool command = true, bool powered = true, bool crew = false, bool ec = true, bool torque = true) =>
        BoosterModel.Create(2, 6, 200, 300, 1, new BoosterFlags(command, powered, crew, ec, torque));

    // Everything known and fine.
    static StartFacts Good() => new StartFacts
    {
        BoosterStageKnown = true,
        StageOnlyProposed = false,
        Booster = Booster(),
        RecoveryPoints = FactState.Yes,
        SaveDelaySeconds = 2,
        AllowQuickLoad = FactState.Yes,
        CrossfeedInfoKnown = true,
    };

    [Test]
    public void AGoodStart_HasNoWarning()
    {
        var list = StartWarnings.Evaluate(Good());
        Assert.AreEqual(0, list.Count);
        Assert.IsFalse(list.HasBlock);
        Assert.IsFalse(list.HasWarn);
        Assert.IsNull(list.FirstBlockText);
    }

    [Test]
    public void NoFacts_Blocks()
    {
        var list = StartWarnings.Evaluate(null);
        Assert.AreEqual(1, list.Count);
        Assert.IsTrue(list.HasBlock);
        Assert.IsTrue(list.Has(WarningCode.BoosterInvalid));
        Assert.IsNotEmpty(list.FirstBlockText);
    }

    [Test]
    public void NoBoosterStage_Blocks_AndAProposedOneOnlyInforms()
    {
        var f = Good(); f.BoosterStageKnown = false;
        var none = StartWarnings.Evaluate(f);
        Assert.IsTrue(none.HasBlock);
        Assert.IsTrue(none.Has(WarningCode.NoBoosterStage));
        StringAssert.Contains("No booster stage", none.FirstBlockText);

        var g = Good(); g.StageOnlyProposed = true;
        var proposed = StartWarnings.Evaluate(g);
        Assert.IsFalse(proposed.HasBlock);
        Assert.IsFalse(proposed.HasWarn);
        Assert.IsTrue(proposed.Has(WarningKind.Info));
        Assert.IsTrue(proposed.Has(WarningCode.StageNotConfirmed));
        Assert.AreEqual(1, proposed.Count);

        // No stage: the "proposed" note does not also appear.
        var h = Good(); h.BoosterStageKnown = false; h.StageOnlyProposed = true;
        Assert.IsFalse(StartWarnings.Evaluate(h).Has(WarningCode.StageNotConfirmed));
    }

    [Test]
    public void ABoosterThatCouldNotBeMeasured_Blocks_WithTheProblem()
    {
        var f = Good(); f.Booster = null;
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.HasBlock);
        Assert.IsTrue(list.Has(WarningCode.BoosterInvalid));
        StringAssert.Contains("no booster model", list.FirstBlockText);

        f.Booster = BoosterModel.Create(0, 6, 200, 300, 1, new BoosterFlags(true, true, false, true, true));
        list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.HasBlock);
        StringAssert.Contains("dry mass", list.FirstBlockText);
        Assert.IsFalse(list.Has(WarningCode.NoCommandPart), "an invalid booster has no flags to judge");
    }

    [Test]
    public void NoCommandPart_Warns_AndSaysNothingAboutPowerOrCrewOrEc()
    {
        var f = Good(); f.Booster = Booster(command: false, powered: false, ec: false);
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.NoCommandPart));
        Assert.IsFalse(list.Has(WarningCode.CommandNoPower));
        Assert.IsFalse(list.Has(WarningCode.NeedsCrew));
        Assert.IsFalse(list.Has(WarningCode.NoEcSource), "no command part: no EC note");
        Assert.IsFalse(list.HasBlock);
        Assert.IsTrue(list.HasWarn);
        StringAssert.Contains("no command part", list[0].Text);
    }

    [Test]
    public void ACrewedCommandPart_Warns_TakingPrecedenceOverPower()
    {
        var f = Good(); f.Booster = Booster(crew: true, powered: false);
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.NeedsCrew));
        Assert.IsFalse(list.Has(WarningCode.CommandNoPower));
    }

    [Test]
    public void ACommandPartWithoutPower_Warns()
    {
        var f = Good(); f.Booster = Booster(powered: false);
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.CommandNoPower));
        Assert.IsTrue(list.HasWarn);
    }

    [Test]
    public void NoEcSource_Informs_WithACommandPart()
    {
        var f = Good(); f.Booster = Booster(ec: false);
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.NoEcSource));
        Assert.IsFalse(list.HasWarn);
        Assert.IsFalse(list.HasBlock);
        Assert.AreEqual(WarningKind.Info, list[0].Kind);
    }

    [Test]
    public void NoControlTorque_Warns()
    {
        var f = Good(); f.Booster = Booster(torque: false);
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.NoControlTorque));
        Assert.IsTrue(list.HasWarn);
    }

    [Test]
    public void Crossfeed_NotKnown_Informs()
    {
        var f = Good(); f.CrossfeedInfoKnown = false;
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.NoCrossfeedInfo));
        Assert.AreEqual(1, list.Count);
    }

    [Test]
    public void RecoveryPoints_OffWarns_UnknownInforms_OnIsSilent()
    {
        var f = Good(); f.RecoveryPoints = FactState.No;
        var off = StartWarnings.Evaluate(f);
        Assert.IsTrue(off.Has(WarningCode.RecoveryPointsOff));
        Assert.IsTrue(off.HasWarn);
        f.RecoveryPoints = FactState.Unknown;
        var unknown = StartWarnings.Evaluate(f);
        Assert.IsTrue(unknown.Has(WarningCode.RecoveryPointsUnknown));
        Assert.IsFalse(unknown.HasWarn);
        f.RecoveryPoints = FactState.Yes;
        Assert.AreEqual(0, StartWarnings.Evaluate(f).Count);
    }

    [Test]
    public void TheSaveDelay_WarnsAboveTheLimit_InformsWhenUnreadable()
    {
        var f = Good();
        f.SaveDelaySeconds = 5;
        Assert.AreEqual(0, StartWarnings.Evaluate(f).Count, "the limit itself is fine");
        f.SaveDelaySeconds = 5.1;
        var large = StartWarnings.Evaluate(f);
        Assert.IsTrue(large.Has(WarningCode.SaveDelayLarge));
        StringAssert.Contains("5.1 s", large[0].Text);
        Assert.IsTrue(large.HasWarn);

        foreach (double bad in new[] { double.NaN, double.PositiveInfinity, -1.0 })
        {
            f.SaveDelaySeconds = bad;
            var unknown = StartWarnings.Evaluate(f);
            Assert.IsTrue(unknown.Has(WarningCode.SaveDelayUnknown), "delay " + bad);
            Assert.IsFalse(unknown.HasWarn);
        }
        f.SaveDelaySeconds = 3;
        Assert.IsTrue(StartWarnings.Evaluate(f, new StartWarningParams { SaveDelayLimitSeconds = 2 }).Has(WarningCode.SaveDelayLarge));
        Assert.AreEqual(0, StartWarnings.Evaluate(f, new StartWarningParams { SaveDelayLimitSeconds = double.NaN }).Count, "a NaN limit warns about nothing");
    }

    [Test]
    public void QuickLoadOff_Warns_WithTheWordsTheUserAsked()
    {
        var f = Good(); f.AllowQuickLoad = FactState.No;
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.QuickLoadOff));
        Assert.IsTrue(list.HasWarn);
        Assert.AreEqual("Quick load is off: a failed attempt is final.", list[0].Text);
        StringAssert.Contains("a failed return attempt is final", list[0].Detail);
        Assert.AreEqual(StartWarnings.QuickLoadDetail, list[0].Detail);
    }

    [Test]
    public void QuickLoadUnknown_Informs_AndStillSaysTheConsequence()
    {
        var f = Good(); f.AllowQuickLoad = FactState.Unknown;
        var list = StartWarnings.Evaluate(f);
        Assert.IsTrue(list.Has(WarningCode.QuickLoadUnknown));
        Assert.IsFalse(list.HasWarn);
        StringAssert.Contains("a failed attempt is final", list[0].Text);
    }

    [Test]
    public void TheDefaultFacts_AreAllUnknown_AndBlock()
    {
        var list = StartWarnings.Evaluate(new StartFacts());
        Assert.IsTrue(list.HasBlock);
        Assert.IsTrue(list.Has(WarningCode.NoBoosterStage));
        Assert.IsTrue(list.Has(WarningCode.BoosterInvalid));
        Assert.IsTrue(list.Has(WarningCode.NoCrossfeedInfo));
        Assert.IsTrue(list.Has(WarningCode.RecoveryPointsUnknown));
        Assert.IsTrue(list.Has(WarningCode.SaveDelayUnknown));
        Assert.IsTrue(list.Has(WarningCode.QuickLoadUnknown));
    }

    [Test]
    public void TheWarnings_AreOrdered_BlockThenWarnThenInfo()
    {
        var f = new StartFacts
        {
            BoosterStageKnown = false,
            Booster = Booster(command: false, torque: false),
            RecoveryPoints = FactState.No,
            AllowQuickLoad = FactState.No,
            CrossfeedInfoKnown = false,
            SaveDelaySeconds = 9,
        };
        var list = StartWarnings.Evaluate(f);
        Assert.Greater(list.Count, 5);
        int lastKind = -1;
        foreach (var w in list)
        {
            // Block (2) first, then Warn (1), then Info (0): the kind never rises again.
            int rank = 2 - (int)w.Kind;
            Assert.GreaterOrEqual(rank, lastKind, "out of order at " + w);
            lastKind = rank;
        }
        Assert.AreEqual(WarningKind.Block, list[0].Kind);
        Assert.AreEqual(WarningKind.Info, list[list.Count - 1].Kind);
        Assert.AreEqual(list[0].Text, list.FirstBlockText);
    }

    [Test]
    public void TheListIsEnumerable_AndIndexable()
    {
        var f = Good(); f.AllowQuickLoad = FactState.No; f.RecoveryPoints = FactState.No;
        var list = StartWarnings.Evaluate(f);
        int n = 0;
        foreach (var w in list) { Assert.IsNotEmpty(w.Text); n++; }
        Assert.AreEqual(list.Count, n);
        Assert.AreEqual(2, n);
    }
}
