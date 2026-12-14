using SkySpaceAgency.Return.Pilot;
using NUnit.Framework;

public class StartWaitTests
{
    [Test]
    public void TheStartWaitsForTheFigures_ThenGoesOnce()
    {
        var w = new StartWait();
        Assert.IsFalse(w.Due(0, false, true), "nothing asked");
        w.Begin(10);
        Assert.IsFalse(w.Due(10.05, false, true), "too soon");
        Assert.IsFalse(w.Due(11, false, false), "no figures yet");
        Assert.IsTrue(w.Due(11.5, false, true));
        Assert.IsFalse(w.Pending);
        Assert.IsFalse(w.Due(12, false, true), "once");
    }

    [Test]
    public void APausedGame_DoesNotCount_AndNoFiguresEndsTheWait()
    {
        var w = new StartWait();
        w.Begin(0);
        Assert.IsFalse(w.Due(60, true, false));
        Assert.IsFalse(w.Due(61, false, false));
        Assert.IsTrue(w.Due(60 + StartWait.MaxWaitS, false, false));
    }

    [Test]
    public void ACancelledStart_NeverGoes()
    {
        var w = new StartWait();
        w.Begin(0);
        w.Cancel();
        Assert.IsFalse(w.Due(10, false, true));
    }
}
