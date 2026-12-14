using SkySpaceAgency.Landing;
using NUnit.Framework;

public class AttitudeSlewTests
{
    [Test]
    public void FarOff_TheSasPoints_AndItLocksOnlyWhenClose()
    {
        Assert.IsTrue(AtmoAttitudeHold.SlewNeeded(150, false));
        Assert.IsFalse(AtmoAttitudeHold.SlewNeeded(20, false), "a small change stays locked");
        Assert.IsTrue(AtmoAttitudeHold.SlewNeeded(20, true), "no flapping on the way in");
        Assert.IsFalse(AtmoAttitudeHold.SlewNeeded(8, true));
        Assert.IsFalse(AtmoAttitudeHold.SlewNeeded(double.NaN, true));
    }
}
