using System;
using SkySpaceAgency.Return.Pilot;
using SkySpaceAgency.Return.Pilot.Game;
using NUnit.Framework;

// R2.4: may the Return hand the vessel to Land at the end of the coast (pure rule), and what the start can already see of it.
public class ReturnRelayTests
{
    static RelayInput Good() => new RelayInput
    {
        HasLand = true,
        LandRunning = false,
        HasVessel = true,
        Landed = false,
        HasBody = true,
        BodyName = "Kerbin",
        BodyHasAtmosphere = true,
        PeriapsisAltitudeM = -450000,
        FullAccelMps2 = 18,
        DeltaVMps = 1500,
        LandingReserveMps = 600,
        Latitude = -0.097,
        Longitude = -74.557,
        ReduxSettingsProblem = null,
    };

    static RelayVerdict Run(Action<RelayInput> change = null)
    {
        var i = Good();
        change?.Invoke(i);
        return ReturnRelay.Check(i);
    }

    [Test]
    public void GoodBooster_MayHandOver_WithNoReasonAndNoWarning()
    {
        var v = Run();
        Assert.IsTrue(v.May, v.Reason);
        Assert.IsNull(v.Reason);
        Assert.IsEmpty(v.Problems);
        Assert.IsEmpty(v.Warnings);
        StringAssert.Contains("may hand over", v.Describe());
    }

    [Test]
    public void NullInput_Refuses_WithoutThrowing()
    {
        var v = ReturnRelay.Check(null);
        Assert.IsFalse(v.May);
        Assert.IsNotEmpty(v.Reason);
    }

    [Test]
    public void NoLandPilot_Refuses()
    {
        var v = Run(i => i.HasLand = false);
        Assert.IsFalse(v.May);
        Assert.AreEqual(ReturnRelay.NoLandMessage, v.Reason);
    }

    [Test]
    public void LandAlreadyRunning_Refuses_SoItIsNeverDisturbed()
    {
        var v = Run(i => i.LandRunning = true);
        Assert.IsFalse(v.May);
        Assert.AreEqual(ReturnRelay.LandRunningMessage, v.Reason);
    }

    [Test]
    public void NoVessel_AndLanded_Refuse()
    {
        Assert.AreEqual(ReturnRelay.NoVesselMessage, Run(i => i.HasVessel = false).Reason);
        Assert.AreEqual(ReturnRelay.LandedMessage, Run(i => i.Landed = true).Reason);
    }

    [Test]
    public void AirlessBody_Refuses_AndSaysItIsTheNoAtmosphereCase()
    {
        var v = Run(i => { i.BodyHasAtmosphere = false; i.BodyName = "Mun"; });
        Assert.IsFalse(v.May);
        Assert.IsTrue(v.NoAtmosphere);
        StringAssert.Contains("Mun has no atmosphere", v.Reason);
    }

    [Test]
    public void NoAtmosphere_IsNotTheReason_WhenSomethingElseIsWrongFirst()
    {
        var v = Run(i => { i.BodyHasAtmosphere = false; i.LandRunning = true; });
        Assert.IsFalse(v.NoAtmosphere);
        Assert.AreEqual(ReturnRelay.LandRunningMessage, v.Reason);
    }

    [Test]
    public void CoastThatNoLongerComesDown_Refuses_WithTheNumber()
    {
        var v = Run(i => i.PeriapsisAltitudeM = 25000);
        Assert.IsFalse(v.May);
        StringAssert.Contains("25", v.Reason);
        Assert.IsFalse(Run(i => i.PeriapsisAltitudeM = 0).May, "a periapsis exactly at the surface does not come down");
        Assert.IsFalse(Run(i => i.PeriapsisAltitudeM = double.NaN).May);
    }

    [Test]
    public void NoThrustFigure_Refuses()
    {
        Assert.AreEqual(ReturnRelay.NoThrustMessage, Run(i => i.FullAccelMps2 = 0).Reason);
        Assert.AreEqual(ReturnRelay.NoThrustMessage, Run(i => i.FullAccelMps2 = double.NaN).Reason);
        Assert.AreEqual(ReturnRelay.NoThrustMessage, Run(i => i.FullAccelMps2 = double.PositiveInfinity).Reason);
    }

    [Test]
    public void ReduxSettingsProblem_Refuses_AndQuotesIt()
    {
        var v = Run(i => i.ReduxSettingsProblem = "turn the prediction on");
        Assert.IsFalse(v.May);
        StringAssert.Contains("turn the prediction on", v.Reason);
    }

    [Test]
    public void BadPlace_Refuses()
    {
        Assert.AreEqual(ReturnRelay.BadPlaceMessage, Run(i => i.Latitude = 91).Reason);
        Assert.AreEqual(ReturnRelay.BadPlaceMessage, Run(i => i.Longitude = double.NaN).Reason);
        Assert.IsTrue(Run(i => { i.Latitude = 90; i.Longitude = 400; }).May, "a longitude outside [-180, 180) is wrapped by Land, not refused");
    }

    [Test]
    public void ShortTank_IsAWarning_NotARefusal()
    {
        var v = Run(i => i.DeltaVMps = 350);
        Assert.IsTrue(v.May, v.Reason);
        Assert.AreEqual(1, v.Warnings.Count);
        StringAssert.Contains("350", v.Warnings[0]);
        StringAssert.Contains("600", v.Warnings[0]);
    }

    [Test]
    public void UnknownDeltaV_IsAWarning_NotARefusal()
    {
        var v = Run(i => i.DeltaVMps = double.NaN);
        Assert.IsTrue(v.May);
        CollectionAssert.Contains(v.Warnings, ReturnRelay.NoDvFigureWarning);
    }

    [Test]
    public void EveryProblemIsListed_FirstOneIsTheReason()
    {
        var v = Run(i => { i.HasLand = false; i.FullAccelMps2 = 0; i.PeriapsisAltitudeM = 10; });
        Assert.IsFalse(v.May);
        Assert.AreEqual(3, v.Problems.Count);
        Assert.AreEqual(v.Problems[0], v.Reason);
        StringAssert.Contains("+2 more", v.Describe());
    }

    [Test]
    public void StartProblem_OnlyForABodyWithAir_AndOnlyWhenReduxSaysSo()
    {
        Assert.IsNull(ReturnRelay.StartProblem(true, null));
        Assert.IsNull(ReturnRelay.StartProblem(true, ""));
        Assert.IsNull(ReturnRelay.StartProblem(false, "turn it on"), "an airless body has no hand-over, nothing to refuse early");
        string p = ReturnRelay.StartProblem(true, "turn it on");
        StringAssert.Contains("turn it on", p);
        StringAssert.StartsWith("Return:", p);
    }

    [Test]
    public void StartRules_RefuseWithTheRelayProblem_AndNotWithout()
    {
        var good = new ReturnStartInput
        {
            HasVessel = true, IsActiveVessel = true, HasControlSource = true, HasBody = true, BodyName = "Kerbin",
            BodyHasAtmosphere = true, AtmosphereDepthM = 70000, AltitudeAboveGroundM = 40000, SurfaceSpeedMps = 1200,
            PeriapsisAltitudeM = -450000, PlaceChosen = true, EngineCount = 1, DeltaVMps = 2400,
        };
        Assert.IsTrue(ReturnStartRules.Check(good).CanStart);
        good.RelayProblem = ReturnRelay.StartProblem(true, "turn it on");
        var v = ReturnStartRules.Check(good);
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("turn it on", v.Reason);
    }
}
