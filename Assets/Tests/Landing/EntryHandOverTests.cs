using SkySpaceAgency.Landing;
using NUnit.Framework;

public class EntryHandOverTests
{
    [Test]
    public void WithAPlan_TheFixedFloorNoLongerLightsEarly()
    {
        // The flight that landed short: 1,995 m, burn planned 9 s later.
        Assert.IsFalse(AtmoEntryGuidance.HandOverNow(true, 9, 1995, 1882, false));
        Assert.IsFalse(AtmoEntryGuidance.HandOverNow(true, 9, 1995, 1882, true), "slow or not, the plan decides");
        Assert.IsTrue(AtmoEntryGuidance.HandOverNow(true, 0.8, 800, 700, false), "due, with time to turn");
        Assert.IsTrue(AtmoEntryGuidance.HandOverNow(true, 5, 450, 390, false), "too low to keep waiting");
    }

    [Test]
    public void WithoutAPlan_TheFloorStays()
    {
        Assert.IsTrue(AtmoEntryGuidance.HandOverNow(false, double.NaN, 1995, 1882, false));
        Assert.IsTrue(AtmoEntryGuidance.HandOverNow(false, double.NaN, 8000, 7900, true));
        Assert.IsFalse(AtmoEntryGuidance.HandOverNow(false, double.NaN, 3000, 2900, false));
    }
}
