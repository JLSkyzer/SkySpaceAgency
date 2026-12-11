using System;
using SkySpaceAgency.Return.Pilot.Game;
using NUnit.Framework;

// R2.3 groundwork: the start rule of the Return pilot (pure). A good booster: 40 km up, 1.2 km/s, coming down, still above
// part of the atmosphere on Kerbin (70 km deep), one engine, propellant, a place chosen.
public class ReturnStartRulesTests
{
    static ReturnStartInput Good() => new ReturnStartInput
    {
        HasVessel = true,
        IsActiveVessel = true,
        Landed = false,
        OnRails = false,
        Paused = false,
        HasControlSource = true,
        HasBody = true,
        BodyName = "Kerbin",
        BodyHasAtmosphere = true,
        AtmosphereDepthM = 70000,
        AltitudeAboveGroundM = 40000,
        SurfaceSpeedMps = 1200,
        PeriapsisAltitudeM = -450000,
        PlaceChosen = true,
        EngineCount = 1,
        DeltaVMps = 2400,
    };

    static ReturnStartVerdict Run(Action<ReturnStartInput> change = null, ReturnStartParams p = null)
    {
        var s = Good();
        change?.Invoke(s);
        return ReturnStartRules.Check(s, p);
    }

    [Test]
    public void GoodBooster_CanStart()
    {
        var v = Run();
        Assert.IsTrue(v.CanStart, v.Reason);
        Assert.IsNull(v.Reason);
        Assert.AreEqual(0, v.Problems.Count);
        StringAssert.Contains("can start", v.Describe());
    }

    [Test]
    public void AboveTheAtmosphere_StillStarts_WithANote()
    {
        // The difference with BoostBackStart: a booster just separated is often above the atmosphere.
        var v = Run(s => s.AltitudeAboveGroundM = 95000);
        Assert.IsTrue(v.CanStart, v.Reason);
        Assert.AreEqual(1, v.Warnings.Count);
        StringAssert.Contains("above the atmosphere", v.Warnings[0]);
        StringAssert.Contains("note:", v.Describe());
    }

    [Test]
    public void NoAtmosphereBody_NoAtmosphereNote()
    {
        var v = Run(s => { s.BodyHasAtmosphere = false; s.AtmosphereDepthM = 0; s.AltitudeAboveGroundM = 20000; });
        Assert.IsTrue(v.CanStart, v.Reason);
        Assert.AreEqual(0, v.Warnings.Count);
    }

    [Test]
    public void NoVessel_Refuses()
    {
        var v = ReturnStartRules.Check(new ReturnStartInput { HasVessel = false });
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.NoVesselMessage, v.Reason);
        Assert.IsFalse(ReturnStartRules.Check(null).CanStart);
    }

    [Test]
    public void NotTheActiveVessel_Refuses()
    {
        var v = Run(s => s.IsActiveVessel = false);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.NotActiveMessage, v.Reason);
    }

    [Test]
    public void Landed_Refuses_AndSaysOnlyThat()
    {
        // On the ground the altitude and the periapsis are meaningless: no noise about them.
        var v = Run(s => { s.Landed = true; s.AltitudeAboveGroundM = 0; s.PeriapsisAltitudeM = double.NaN; s.SurfaceSpeedMps = double.NaN; });
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.LandedMessage, v.Reason);
        Assert.AreEqual(1, v.Problems.Count);
    }

    [Test]
    public void OnRails_Refuses()
    {
        var v = Run(s => s.OnRails = true);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.OnRailsMessage, v.Reason);
    }

    [Test]
    public void Paused_Refuses()
    {
        var v = Run(s => s.Paused = true);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.PausedMessage, v.Reason);
    }

    [Test]
    public void NoControlSource_Refuses()
    {
        var v = Run(s => s.HasControlSource = false);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.NoControlMessage, v.Reason);
    }

    [Test]
    public void NoBody_Refuses()
    {
        var v = Run(s => s.HasBody = false);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.NoBodyMessage, v.Reason);
    }

    [Test]
    public void NoPlaceChosen_Refuses()
    {
        var v = Run(s => s.PlaceChosen = false);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.NoPlaceMessage, v.Reason);
    }

    [Test]
    public void NoEngine_Refuses()
    {
        var v = Run(s => s.EngineCount = 0);
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(ReturnStartRules.NoEngineMessage, v.Reason);
    }

    [Test]
    public void InOrbit_Refuses_WithThePeriapsis()
    {
        var v = Run(s => s.PeriapsisAltitudeM = 75000);
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("periapsis is 75 km", v.Reason);
        StringAssert.Contains("Kerbin", v.Reason);
    }

    [Test]
    public void PeriapsisExactlyAtTheSurface_CountsAsOrbit()
    {
        Assert.IsFalse(Run(s => s.PeriapsisAltitudeM = 0).CanStart);
        Assert.IsTrue(Run(s => s.PeriapsisAltitudeM = -0.001).CanStart);
    }

    [Test]
    public void TooLow_Refuses_WithNumbers()
    {
        var v = Run(s => s.AltitudeAboveGroundM = 400);
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("only 400 m above the ground", v.Reason);
        StringAssert.Contains("minimum 1000 m", v.Reason);
    }

    [Test]
    public void AltitudeWindow_IsInclusiveAtBothEnds()
    {
        Assert.IsTrue(Run(s => s.AltitudeAboveGroundM = 1000).CanStart);
        Assert.IsFalse(Run(s => s.AltitudeAboveGroundM = 999.9).CanStart);
        Assert.IsTrue(Run(s => s.AltitudeAboveGroundM = 400000).CanStart);
        Assert.IsFalse(Run(s => s.AltitudeAboveGroundM = 400000.1).CanStart);
    }

    [Test]
    public void TooHigh_Refuses_WithNumbers()
    {
        var v = Run(s => s.AltitudeAboveGroundM = 800000);
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("800 km above the ground", v.Reason);
        StringAssert.Contains("maximum 400 km", v.Reason);
    }

    [Test]
    public void TooFast_Refuses_WithNumbers()
    {
        var v = Run(s => s.SurfaceSpeedMps = 6000);
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("6000 m/s", v.Reason);
        StringAssert.Contains("maximum 4500 m/s", v.Reason);
    }

    [Test]
    public void NoPropellant_Refuses_WithNumbers()
    {
        var v = Run(s => s.DeltaVMps = 0.2);
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("no propellant left", v.Reason);
        StringAssert.Contains("0.2 m/s", v.Reason);
    }

    [Test]
    public void UnknownDeltaV_IsANote_NotARefusal()
    {
        var v = Run(s => s.DeltaVMps = double.NaN);
        Assert.IsTrue(v.CanStart, v.Reason);
        Assert.AreEqual(1, v.Warnings.Count);
        StringAssert.Contains("no Δv figure", v.Warnings[0]);
    }

    [Test]
    public void NoEngines_DoesNotAlsoComplainAboutPropellant()
    {
        var v = Run(s => { s.EngineCount = 0; s.DeltaVMps = 0; });
        Assert.AreEqual(1, v.Problems.Count);
        Assert.AreEqual(ReturnStartRules.NoEngineMessage, v.Reason);
    }

    [Test]
    public void NaNNumbers_Refuse_NeverThrow()
    {
        foreach (Action<ReturnStartInput> bad in new Action<ReturnStartInput>[]
        {
            s => s.AltitudeAboveGroundM = double.NaN,
            s => s.SurfaceSpeedMps = double.NaN,
            s => s.PeriapsisAltitudeM = double.NaN,
            s => s.AltitudeAboveGroundM = double.PositiveInfinity,
            s => s.SurfaceSpeedMps = double.NegativeInfinity,
        })
        {
            ReturnStartVerdict v = null;
            Assert.DoesNotThrow(() => v = Run(bad));
            Assert.IsFalse(v.CanStart);
            StringAssert.Contains("not known", v.Reason);
        }
    }

    [Test]
    public void DefaultInput_RefusesEverythingUnknown()
    {
        var v = ReturnStartRules.Check(new ReturnStartInput { HasVessel = true });
        Assert.IsFalse(v.CanStart);
        Assert.Greater(v.Problems.Count, 3);
    }

    [Test]
    public void SeveralProblems_AreAllListed_FirstIsTheReason()
    {
        var v = Run(s => { s.PlaceChosen = false; s.HasControlSource = false; s.OnRails = true; });
        Assert.IsFalse(v.CanStart);
        Assert.AreEqual(3, v.Problems.Count);
        Assert.AreEqual(v.Problems[0], v.Reason);
        Assert.AreEqual(ReturnStartRules.OnRailsMessage, v.Reason);
        StringAssert.Contains("+2 more", v.Describe());
    }

    [Test]
    public void CustomParameters_Apply()
    {
        var p = new ReturnStartParams { MinAltitudeM = 5000, MaxAltitudeM = 60000, MaxSurfaceSpeedMps = 1000 };
        Assert.IsFalse(Run(s => s.AltitudeAboveGroundM = 4000, p).CanStart);
        Assert.IsFalse(Run(s => s.AltitudeAboveGroundM = 70000, p).CanStart);
        Assert.IsFalse(Run(null, p).CanStart);   // 1200 m/s > 1000
        Assert.IsTrue(Run(s => s.SurfaceSpeedMps = 900, p).CanStart);
    }

    [Test]
    public void BadParameters_Refuse_WithAReason()
    {
        var v = Run(null, new ReturnStartParams { MinAltitudeM = double.NaN });
        Assert.IsFalse(v.CanStart);
        StringAssert.Contains("bad start parameters", v.Reason);
        Assert.IsFalse(Run(null, new ReturnStartParams { MinAltitudeM = 5000, MaxAltitudeM = 1000 }).CanStart);
        Assert.IsFalse(Run(null, new ReturnStartParams { MaxSurfaceSpeedMps = 0 }).CanStart);
    }

    [Test]
    public void Describe_UsesInvariantCulture()
    {
        var old = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
            var v = Run(s => s.AltitudeAboveGroundM = 12.4);
            StringAssert.Contains("only 12 m", v.Reason);
            Assert.IsFalse(v.Describe().Contains(","));
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
    }
}
