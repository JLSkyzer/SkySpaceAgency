using System;
using System.Collections.Generic;
using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

// R2.1 lot B: the return budget, every refusal with its numbers, and the separation helper.
public class ReturnBudgetTests
{
    // A booster that makes it: 400 + 100 + 120 = 620, +10 % = 682, 700 available, TWR 1.5, control, heat judged and safe.
    static ReturnBudgetInput Good() => new ReturnBudgetInput
    {
        BoostbackDv = 400, EntryBurnDv = 100, LandingDv = 120, AvailableDv = 700,
        ThrustToWeightAtLanding = 1.5, HasControlSource = true, HasRecoveryComputer = true,
        Heat = ReturnHeatVerdict.Safe, HeatPeakRatio = 0.55,
    };

    [Test]
    public void AGoodBooster_IsFeasible_WithNoReason()
    {
        var r = ReturnBudget.Evaluate(Good());
        Assert.IsTrue(r.Feasible);
        Assert.IsEmpty(r.Refusals);
        Assert.IsEmpty(r.Reasons());
        Assert.AreEqual(0, r.ShortDv);
    }

    [Test]
    public void MarginMaths_TenPercentByDefault()
    {
        var r = ReturnBudget.Evaluate(Good());
        Assert.AreEqual(620, r.SumDv, 1e-9);
        Assert.AreEqual(62, r.MarginDv, 1e-9);
        Assert.AreEqual(682, r.NeededDv, 1e-9);
        Assert.AreEqual(r.NeededDv, r.KeepDv);
        Assert.AreEqual(700, r.AvailableDv);
    }

    [Test]
    public void MarginMaths_ACustomFraction()
    {
        var i = Good(); i.MarginFraction = 0.25;
        var r = ReturnBudget.Evaluate(i);
        Assert.AreEqual(775, r.NeededDv, 1e-9);
        Assert.AreEqual(155, r.MarginDv, 1e-9);
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(75, r.ShortDv, 1e-9);
    }

    [Test]
    public void MarginMaths_ZeroMargin()
    {
        var i = Good(); i.MarginFraction = 0;
        var r = ReturnBudget.Evaluate(i);
        Assert.AreEqual(620, r.NeededDv, 1e-9);
        Assert.AreEqual(0, r.MarginDv);
    }

    [Test]
    public void NoBoostbackCase_CostsOnlyEntryAndLanding()
    {
        var i = Good(); i.BoostbackDv = 0;
        var r = ReturnBudget.Evaluate(i);
        Assert.AreEqual(220, r.SumDv, 1e-9);
        Assert.AreEqual(242, r.NeededDv, 1e-9);
        Assert.IsTrue(r.Feasible);
    }

    [Test]
    public void EverythingZero_NeedsNothing()
    {
        var i = new ReturnBudgetInput { HasControlSource = true, ThrustToWeightAtLanding = 2 };
        var r = ReturnBudget.Evaluate(i);
        Assert.AreEqual(0, r.NeededDv);
        Assert.IsTrue(r.Feasible);
    }

    [Test]
    public void ExactlyEnough_IsFeasible()
    {
        var i = Good(); i.AvailableDv = 682;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsTrue(r.Feasible);
        Assert.AreEqual(0, r.ShortDv, 1e-9);
    }

    // Refusals, one by one.

    [Test]
    public void DeltaVShort_NamesTheNumbers()
    {
        var i = new ReturnBudgetInput
        {
            BoostbackDv = 330, EntryBurnDv = 110, LandingDv = 200, MarginFraction = 0, AvailableDv = 557,
            ThrustToWeightAtLanding = 1.5, HasControlSource = true,
        };
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(1, r.Refusals.Count);
        Assert.AreEqual(ReturnRefusalKind.DeltaV, r.Refusals[0].Kind);
        Assert.AreEqual("Δv short by 83 m/s (need 640, have 557)", r.Refusals[0].Text);
        Assert.AreEqual(83, r.ShortDv, 1e-9);
    }

    [Test]
    public void TwrTooLow_NamesTheNumbers()
    {
        var i = Good(); i.ThrustToWeightAtLanding = 0.9;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(1, r.Refusals.Count);
        Assert.AreEqual(ReturnRefusalKind.Twr, r.Refusals[0].Kind);
        Assert.AreEqual("TWR 0.9 below 1.2 at landing", r.Refusals[0].Text);
    }

    [Test]
    public void TwrAtTheMinimum_Passes()
    {
        var i = Good(); i.ThrustToWeightAtLanding = 1.2;
        Assert.IsTrue(ReturnBudget.Evaluate(i).Feasible);
    }

    [Test]
    public void ACustomMinimumTwr_IsUsed()
    {
        var i = Good(); i.MinLandingTwr = 2.0;
        var r = ReturnBudget.Evaluate(i);
        Assert.AreEqual("TWR 1.5 below 2.0 at landing", r.Refusals[0].Text);
    }

    [Test]
    public void NoControlSource_IsARefusal()
    {
        var i = Good(); i.HasControlSource = false;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(ReturnRefusalKind.NoControlSource, r.Refusals[0].Kind);
        Assert.AreEqual("no control source", r.Refusals[0].Text);
    }

    [Test]
    public void NoRecoveryComputer_IsNotARefusalByDefault()
    {
        var i = Good(); i.HasRecoveryComputer = false;
        Assert.IsTrue(ReturnBudget.Evaluate(i).Feasible);
    }

    [Test]
    public void NoRecoveryComputer_RefusesWhenRequired()
    {
        var i = Good(); i.HasRecoveryComputer = false; i.RequireRecoveryComputer = true;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(ReturnRefusalKind.NoRecoveryComputer, r.Refusals[0].Kind);
        Assert.AreEqual("no recovery computer", r.Refusals[0].Text);
    }

    [Test]
    public void RecoveryComputerPresent_PassesWhenRequired()
    {
        var i = Good(); i.RequireRecoveryComputer = true;
        Assert.IsTrue(ReturnBudget.Evaluate(i).Feasible);
    }

    [Test]
    public void HeatOverTheLimit_NamesTheNumbers()
    {
        var i = Good(); i.Heat = ReturnHeatVerdict.OverLimit; i.HeatPeakRatio = 0.84;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(ReturnRefusalKind.Heat, r.Refusals[0].Kind);
        Assert.AreEqual("heat 84 % over the 70 % limit", r.Refusals[0].Text);
        Assert.IsFalse(r.HeatSkipped);
    }

    [Test]
    public void HeatSafe_NoRefusal()
    {
        var i = Good(); i.Heat = ReturnHeatVerdict.Safe; i.HeatPeakRatio = 0.69;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsTrue(r.Feasible);
        Assert.IsFalse(r.HeatSkipped);
    }

    [Test]
    public void HeatNotJudged_SkipsTheHeatRefusal_EvenWithABadPeak()
    {
        var i = Good(); i.Heat = ReturnHeatVerdict.NotJudged; i.HeatPeakRatio = 0.99; i.HeatNote = "heat is off in this game";
        var r = ReturnBudget.Evaluate(i);
        Assert.IsTrue(r.Feasible);
        Assert.IsTrue(r.HeatSkipped);
        Assert.AreEqual("heat is off in this game", r.HeatNote);
        Assert.IsFalse(r.Has(ReturnRefusalKind.Heat));
    }

    [Test]
    public void HeatNotJudged_IgnoresGarbageHeatNumbers()
    {
        var i = Good(); i.Heat = ReturnHeatVerdict.NotJudged; i.HeatPeakRatio = double.NaN; i.HeatLimit = -3;
        Assert.IsTrue(ReturnBudget.Evaluate(i).Feasible);
    }

    [Test]
    public void HeatVerdictFor_ComparesPeakToLimit()
    {
        Assert.AreEqual(ReturnHeatVerdict.Safe, ReturnBudget.HeatVerdictFor(0.5, 0.7));
        Assert.AreEqual(ReturnHeatVerdict.Safe, ReturnBudget.HeatVerdictFor(0.7, 0.7));
        Assert.AreEqual(ReturnHeatVerdict.OverLimit, ReturnBudget.HeatVerdictFor(0.71, 0.7));
        Assert.AreEqual(ReturnHeatVerdict.OverLimit, ReturnBudget.HeatVerdictFor(double.NaN, 0.7));
    }

    [Test]
    public void CombinedRefusals_AreAllListedInOrder()
    {
        var i = Good();
        i.AvailableDv = 557; i.ThrustToWeightAtLanding = 0.9; i.HasControlSource = false;
        i.RequireRecoveryComputer = true; i.HasRecoveryComputer = false;
        i.Heat = ReturnHeatVerdict.OverLimit; i.HeatPeakRatio = 0.84;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        CollectionAssert.AreEqual(new[]
        {
            ReturnRefusalKind.DeltaV, ReturnRefusalKind.Twr, ReturnRefusalKind.NoControlSource,
            ReturnRefusalKind.NoRecoveryComputer, ReturnRefusalKind.Heat,
        }, r.Refusals.ConvertAll(x => x.Kind));
        Assert.AreEqual(5, r.Reasons().Count);
        Assert.AreEqual("Δv short by 125 m/s (need 682, have 557)", r.Reasons()[0]);
    }

    [Test]
    public void ShortDv_IsZeroWhenThereIsEnough()
    {
        Assert.AreEqual(0, ReturnBudget.Evaluate(Good()).ShortDv);
    }

    // Bad input never throws.

    [Test]
    public void NullInput_IsAnInvalidRefusal()
    {
        ReturnBudgetResult r = null;
        Assert.DoesNotThrow(() => r = ReturnBudget.Evaluate(null));
        Assert.IsFalse(r.Feasible);
        Assert.AreEqual(ReturnRefusalKind.InvalidInput, r.Refusals[0].Kind);
    }

    [TestCase("boost", double.NaN)]
    [TestCase("boost", -5.0)]
    [TestCase("boost", double.PositiveInfinity)]
    [TestCase("entry", double.NaN)]
    [TestCase("entry", -1.0)]
    [TestCase("landing", double.NaN)]
    [TestCase("landing", -1.0)]
    [TestCase("margin", double.NaN)]
    [TestCase("margin", -0.1)]
    [TestCase("available", double.NaN)]
    [TestCase("available", -10.0)]
    public void BadDeltaVNumbers_AreRefusedAndNeverThrow(string which, double value)
    {
        var i = Good();
        switch (which)
        {
            case "boost": i.BoostbackDv = value; break;
            case "entry": i.EntryBurnDv = value; break;
            case "landing": i.LandingDv = value; break;
            case "margin": i.MarginFraction = value; break;
            case "available": i.AvailableDv = value; break;
        }
        ReturnBudgetResult r = null;
        Assert.DoesNotThrow(() => r = ReturnBudget.Evaluate(i));
        Assert.IsFalse(r.Feasible);
        Assert.IsTrue(r.Has(ReturnRefusalKind.InvalidInput));
        Assert.IsTrue(double.IsNaN(r.NeededDv));
        Assert.IsTrue(double.IsNaN(r.ShortDv));
    }

    [TestCase(double.NaN)]
    [TestCase(-1.0)]
    [TestCase(double.PositiveInfinity)]
    public void BadTwr_IsRefusedAndTheDeltaVStillComputed(double twr)
    {
        var i = Good(); i.ThrustToWeightAtLanding = twr;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.IsTrue(r.Has(ReturnRefusalKind.InvalidInput));
        Assert.IsFalse(r.Has(ReturnRefusalKind.Twr));
        Assert.AreEqual(682, r.NeededDv, 1e-9);
    }

    [TestCase(double.NaN, 0.7)]
    [TestCase(-0.1, 0.7)]
    [TestCase(0.8, double.NaN)]
    [TestCase(0.8, 0.0)]
    public void BadHeatNumbers_WhenJudged_AreRefused(double peak, double limit)
    {
        var i = Good(); i.Heat = ReturnHeatVerdict.OverLimit; i.HeatPeakRatio = peak; i.HeatLimit = limit;
        var r = ReturnBudget.Evaluate(i);
        Assert.IsFalse(r.Feasible);
        Assert.IsTrue(r.Has(ReturnRefusalKind.InvalidInput));
    }

    [Test]
    public void NullHeatNote_BecomesEmpty()
    {
        var i = Good(); i.HeatNote = null;
        Assert.AreEqual("", ReturnBudget.Evaluate(i).HeatNote);
    }

    // The separation helper.

    [Test]
    public void Bisection_FallingFunction_FindsTheCrossing()
    {
        // 900 m/s at t = 0, burning 5 m/s per second: 682 is reached at t = 43.6.
        double? t = ReturnBudget.FirstTimeAvailableEquals(x => 900 - 5 * x, 682, 0, 120);
        Assert.IsNotNull(t);
        Assert.AreEqual(43.6, t.Value, 0.02);
    }

    [Test]
    public void Bisection_RisingFunction_FindsTheCrossing()
    {
        double? t = ReturnBudget.FirstTimeAvailableEquals(x => 10 * x, 250, 0, 100);
        Assert.AreEqual(25, t.Value, 0.02);
    }

    [Test]
    public void Bisection_NeverReaches_ReturnsNull()
    {
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(x => 500 - x, 682, 0, 100), "always below");
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(x => 900 - x, 682, 0, 100), "ends above");
    }

    [Test]
    public void Bisection_AlreadyEqualAtTheStart_ReturnsTheStart()
    {
        Assert.AreEqual(10, ReturnBudget.FirstTimeAvailableEquals(x => 682, 682, 10, 50).Value);
        Assert.AreEqual(0, ReturnBudget.FirstTimeAvailableEquals(x => 682 - x, 682, 0, 50).Value, 1e-9);
    }

    [Test]
    public void Bisection_EqualAtTheEnd_IsFound()
    {
        Assert.AreEqual(100, ReturnBudget.FirstTimeAvailableEquals(x => x, 100, 0, 100).Value, 0.02);
    }

    [Test]
    public void Bisection_NonMonotone_ReturnsTheFirstCrossing()
    {
        // Rises from 0 to 1000 at t = 50, then falls to 0 at t = 100: needed 400 is crossed at 20 and again at 80.
        Func<double, double> tent = x => x <= 50 ? 20 * x : 20 * (100 - x);
        double? t = ReturnBudget.FirstTimeAvailableEquals(tent, 400, 0, 100);
        Assert.AreEqual(20, t.Value, 0.02);
    }

    [Test]
    public void Bisection_FlatPlateThenFall_ReturnsTheStartOfTheCrossing()
    {
        // A stage burn with a coast in the middle: 800 until t = 30, then falls 4 m/s per second.
        Func<double, double> f = x => x < 30 ? 800 : 800 - 4 * (x - 30);
        double? t = ReturnBudget.FirstTimeAvailableEquals(f, 700, 0, 100);
        Assert.AreEqual(55, t.Value, 0.02);
    }

    [Test]
    public void Bisection_ASteepDrop_IsLocatedWithinTheTolerance()
    {
        // A step: staging drops the Δv at t = 37.3 from 900 to 100. The crossing is the step.
        Func<double, double> f = x => x < 37.3 ? 900 : 100;
        double? t = ReturnBudget.FirstTimeAvailableEquals(f, 682, 0, 100, 256, 0.001);
        Assert.AreEqual(37.3, t.Value, 0.002);
    }

    [Test]
    public void Bisection_SkipsNaNSamples_AndNeverClaimsACrossingAcrossThem()
    {
        // NaN on [40, 60): the function is above the target before and below it after, but the hole hides the crossing.
        Func<double, double> f = x => (x >= 40 && x < 60) ? double.NaN : 900 - 5 * x;
        double? t = ReturnBudget.FirstTimeAvailableEquals(f, 682, 0, 100, 100, 0.01);
        Assert.IsNull(t);
        // A crossing before the hole is still found.
        t = ReturnBudget.FirstTimeAvailableEquals(f, 750, 0, 100, 100, 0.01);
        Assert.AreEqual(30, t.Value, 0.02);
    }

    [Test]
    public void Bisection_ADelegateThatThrows_IsTreatedAsNoData()
    {
        Func<double, double> f = x => { if (x > 10) throw new InvalidOperationException("boom"); return 900; };
        double? t = null;
        Assert.DoesNotThrow(() => t = ReturnBudget.FirstTimeAvailableEquals(f, 682, 0, 100));
        Assert.IsNull(t);
    }

    [Test]
    public void Bisection_BadArguments_ReturnNull_AndNeverThrow()
    {
        Func<double, double> f = x => 900 - x;
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(null, 682, 0, 100));
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(f, double.NaN, 0, 100));
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(f, -1, 0, 100));
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(f, 682, double.NaN, 100));
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(f, 682, 0, double.PositiveInfinity));
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(f, 682, 100, 0), "window reversed");
        Assert.DoesNotThrow(() => ReturnBudget.FirstTimeAvailableEquals(f, 682, 0, 400, -5, double.NaN));
        Assert.DoesNotThrow(() => ReturnBudget.FirstTimeAvailableEquals(f, 682, 0, 400, int.MaxValue, -1));
    }

    [Test]
    public void Bisection_DegenerateWindow_ChecksTheSinglePoint()
    {
        Assert.AreEqual(5, ReturnBudget.FirstTimeAvailableEquals(x => 682, 682, 5, 5).Value);
        Assert.IsNull(ReturnBudget.FirstTimeAvailableEquals(x => 900, 682, 5, 5));
    }

    [Test]
    public void Bisection_BadToleranceAndSamples_FallBackToDefaults()
    {
        double? t = ReturnBudget.FirstTimeAvailableEquals(x => 900 - 5 * x, 682, 0, 120, 0, double.NaN);
        Assert.AreEqual(43.6, t.Value, 0.02);
    }
}
