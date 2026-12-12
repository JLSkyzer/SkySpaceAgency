using System;
using SkySpaceAgency.Return.Plan;
using NUnit.Framework;

// R3.1: the booster as plain numbers (dry mass, propellant, thrust, Isp, flags) and its Δv, mass flow, propellant over time.
public class BoosterModelTests
{
    const double G0 = 9.80665;

    static readonly BoosterFlags Flown = new BoosterFlags(true, true, false, true, true);

    static BoosterModel Booster(double dry = 2, double prop = 6, double thrust = 200, double isp = 300, int engines = 1) =>
        BoosterModel.Create(dry, prop, thrust, isp, engines, Flown);

    [Test]
    public void AloneDv_IsTheRocketEquationWithTheDryMass()
    {
        var b = Booster();
        Assert.IsTrue(b.IsValid, b.Problem);
        Assert.IsNull(b.Problem);
        Assert.AreEqual(300 * G0 * Math.Log(8.0 / 2.0), b.AloneDv(), 1e-9);
        Assert.AreEqual(8.0, b.WetMassT, 1e-12);
        Assert.AreEqual(300 * G0, b.ExhaustVelocity, 1e-12);
    }

    [Test]
    public void AloneDv_WithAGivenPropellant_AndTheEdges()
    {
        var b = Booster();
        Assert.AreEqual(0.0, b.AloneDv(0), 0);
        Assert.AreEqual(300 * G0 * Math.Log(3.0 / 2.0), b.AloneDv(1), 1e-9);
        Assert.IsNaN(b.AloneDv(-0.1));
        Assert.IsNaN(b.AloneDv(double.NaN));
        Assert.IsNaN(b.AloneDv(double.PositiveInfinity));
        Assert.AreEqual(0.0, Booster(prop: 0).AloneDv(), 0, "an empty booster has no Δv");
    }

    [Test]
    public void MassFlow_IsThrustOverExhaustVelocity_ClampedToTheThrottleRange()
    {
        var b = Booster();
        double full = 200 / (300 * G0);   // kN / (m/s) = t/s
        Assert.AreEqual(full, b.MassFlow(), 1e-12);
        Assert.AreEqual(full, b.MassFlow(1), 1e-12);
        Assert.AreEqual(full / 2, b.MassFlow(0.5), 1e-12);
        Assert.AreEqual(0.0, b.MassFlow(0), 0);
        Assert.AreEqual(full, b.MassFlow(7), 1e-12, "above 1 is 1");
        Assert.AreEqual(0.0, b.MassFlow(-3), 0, "below 0 is 0");
        Assert.IsNaN(b.MassFlow(double.NaN));
    }

    [Test]
    public void PropellantAfter_FallsLinearly_AndStopsAtZero()
    {
        var b = Booster();
        double flow = b.MassFlow();
        Assert.AreEqual(6 - flow * 10, b.PropellantAfter(10), 1e-12);
        Assert.AreEqual(6.0, b.PropellantAfter(0), 1e-12);
        Assert.AreEqual(6 - flow * 5 * 0.5, b.PropellantAfter(5, 0.5), 1e-12);
        Assert.AreEqual(0.0, b.PropellantAfter(1e6), 0, "never below 0");
        Assert.IsNaN(b.PropellantAfter(-1));
        Assert.IsNaN(b.PropellantAfter(double.NaN));
        Assert.IsNaN(b.PropellantAfter(1, double.NaN));
    }

    [Test]
    public void PropellantForDv_InvertsAloneDv()
    {
        var b = Booster();
        foreach (double p in new[] { 0.0, 0.5, 3.0, 6.0, 20.0 })
            Assert.AreEqual(p, b.PropellantForDv(b.AloneDv(p)), 1e-9, "round trip at " + p);
        Assert.AreEqual(0.0, b.PropellantForDv(0), 1e-12);
        Assert.IsNaN(b.PropellantForDv(-1));
        Assert.IsNaN(b.PropellantForDv(double.NaN));
    }

    [Test]
    public void LandingTwr_UsesTheDryMassPlusThePropellantOfTheLandingBurn()
    {
        var b = Booster();
        double reserve = b.PropellantForDv(600);
        Assert.AreEqual(200 / ((2 + reserve) * 9.81), b.LandingTwr(600, 9.81), 1e-9);
        Assert.AreEqual(200 / (2 * 9.81), b.LandingTwr(0, 9.81), 1e-9);
        Assert.IsNaN(b.LandingTwr(600, 0));
        Assert.IsNaN(b.LandingTwr(600, double.NaN));
        Assert.IsNaN(b.LandingTwr(-1, 9.81));
    }

    [Test]
    public void WithPropellant_GivesTheSameBoosterWithAMeasuredLoad()
    {
        var b = Booster().WithPropellant(1.5);
        Assert.IsTrue(b.IsValid);
        Assert.AreEqual(1.5, b.PropellantT, 0);
        Assert.AreEqual(2.0, b.DryMassT, 0);
        Assert.AreEqual(Booster().AloneDv(1.5), b.AloneDv(), 1e-12);
        Assert.IsFalse(Booster().WithPropellant(double.NaN).IsValid);
        Assert.IsFalse(Booster().WithPropellant(-1).IsValid);
    }

    [TestCase(0.0, 6.0, 200.0, 300.0, 1)]
    [TestCase(-1.0, 6.0, 200.0, 300.0, 1)]
    [TestCase(double.NaN, 6.0, 200.0, 300.0, 1)]
    [TestCase(2.0, -0.5, 200.0, 300.0, 1)]
    [TestCase(2.0, double.NaN, 200.0, 300.0, 1)]
    [TestCase(2.0, 6.0, 0.0, 300.0, 1)]
    [TestCase(2.0, 6.0, double.NaN, 300.0, 1)]
    [TestCase(2.0, 6.0, 200.0, 0.0, 1)]
    [TestCase(2.0, 6.0, 200.0, double.PositiveInfinity, 1)]
    [TestCase(2.0, 6.0, 200.0, 300.0, 0)]
    public void BadNumbers_GiveAnInvalidModel_WithAProblem_AndNoUsableNumber(double dry, double prop, double thrust, double isp, int engines)
    {
        var b = BoosterModel.Create(dry, prop, thrust, isp, engines, Flown);
        Assert.IsFalse(b.IsValid);
        Assert.IsNotEmpty(b.Problem);
        Assert.IsNaN(b.AloneDv());
        Assert.IsNaN(b.AloneDv(1));
        Assert.IsNaN(b.MassFlow());
        Assert.IsNaN(b.PropellantAfter(1));
        Assert.IsNaN(b.PropellantForDv(100));
        Assert.IsNaN(b.LandingTwr(600, 9.81));
        Assert.IsNaN(b.WetMassT);
        Assert.IsFalse(b.HasControlSource);
        Assert.IsFalse(b.WithPropellant(1).IsValid, "an invalid model stays invalid");
        StringAssert.Contains("not valid", b.ToString());
    }

    [Test]
    public void TheProblemNamesTheBadNumber()
    {
        StringAssert.Contains("dry mass", BoosterModel.Create(0, 6, 200, 300, 1, Flown).Problem);
        StringAssert.Contains("propellant", BoosterModel.Create(2, -1, 200, 300, 1, Flown).Problem);
        StringAssert.Contains("no engine", BoosterModel.Create(2, 6, 200, 300, 0, Flown).Problem);
        StringAssert.Contains("thrust", BoosterModel.Create(2, 6, 0, 300, 1, Flown).Problem);
        StringAssert.Contains("Isp", BoosterModel.Create(2, 6, 200, 0, 1, Flown).Problem);
    }

    [Test]
    public void AnEmptyBooster_IsStillAValidBooster()
    {
        var b = Booster(prop: 0);
        Assert.IsTrue(b.IsValid);
        Assert.AreEqual(2.0, b.WetMassT, 0);
        Assert.AreEqual(0.0, b.PropellantAfter(10), 0);
    }

    [Test]
    public void TheControlSource_NeedsACommandPart_WithPower_AndNoCrewNeed()
    {
        Assert.IsTrue(new BoosterFlags(true, true, false, false, false).HasControlSource);
        Assert.IsFalse(new BoosterFlags(false, true, false, true, true).HasControlSource, "no command part");
        Assert.IsFalse(new BoosterFlags(true, false, false, true, true).HasControlSource, "no power");
        Assert.IsFalse(new BoosterFlags(true, true, true, true, true).HasControlSource, "needs a crew");
        Assert.IsTrue(BoosterModel.Create(2, 6, 200, 300, 1, new BoosterFlags(true, true, false, false, false)).HasControlSource);
        Assert.IsFalse(BoosterModel.Create(2, 6, 200, 300, 1, new BoosterFlags(true, true, true, false, false)).HasControlSource);
    }

    [Test]
    public void ToString_ReadsInInvariantCulture()
    {
        string text = Booster().ToString();
        StringAssert.Contains("2.00 t", text);
        StringAssert.Contains("200 kN", text);
        StringAssert.Contains("Isp 300 s", text);
    }
}
