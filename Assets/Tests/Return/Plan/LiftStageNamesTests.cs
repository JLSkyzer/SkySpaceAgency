using System.Collections.Generic;
using SkySpaceAgency.Lift;
using NUnit.Framework;

// The names of the stages: the Lift tab's right panel and the "Booster to recover" choice use the same ones.
public class LiftStageNamesTests
{
    [Test]
    public void TheList_KeepsStagesWithDeltaV_InFiringOrder()
    {
        var rows = new List<(int stage, double dv)>();
        LiftStageNames.Add(rows, 0, 1200, 1300);
        LiftStageNames.Add(rows, 2, 0, 0);
        LiftStageNames.Add(rows, 3, double.NaN, 2000);
        LiftStageNames.Add(rows, 1, double.PositiveInfinity, double.NaN);
        LiftStageNames.Add(rows, 4, 0.4, 900);
        LiftStageNames.Sort(rows);
        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual(3, rows[0].stage);
        Assert.AreEqual(2000.0, rows[0].dv);
        Assert.AreEqual(0, rows[1].stage);
        Assert.AreEqual(1, LiftStageNames.SNumber(rows, 3));
        Assert.AreEqual(2, LiftStageNames.SNumber(rows, 0));
        Assert.AreEqual(0, LiftStageNames.SNumber(rows, 2));
        Assert.AreEqual("S1 · stage 3", LiftStageNames.Name(1, 3));
        Assert.AreEqual("stage 3", LiftStageNames.Name(0, 3));
    }

    [Test]
    public void ABooster_IsNamedByTheLastStageItBurnsIn_BeforeItLeaves()
    {
        // A booster under an upper stage: burns in stage 3, leaves when stage 2 fires.
        Assert.AreEqual(3, LiftStageNames.BoosterStage(new[] { 3 }, 2));
        // The second stage of the same rocket: burns in stage 2, leaves when stage 1 fires.
        Assert.AreEqual(2, LiftStageNames.BoosterStage(new[] { 2 }, 1));
        // A core that outlives its side boosters: named where it burns alone.
        Assert.AreEqual(2, LiftStageNames.BoosterStage(new[] { 3, 2 }, 1));
        // Engines still listed after the separation do not count.
        Assert.AreEqual(3, LiftStageNames.BoosterStage(new[] { 1, 3 }, 2));
        // Nothing above the separation: the first stage it burns in; none at all: unknown.
        Assert.AreEqual(1, LiftStageNames.BoosterStage(new[] { 1 }, 2));
        Assert.AreEqual(int.MinValue, LiftStageNames.BoosterStage(new int[0], 2));
        Assert.AreEqual(int.MinValue, LiftStageNames.BoosterStage(null, 2));
    }
}
