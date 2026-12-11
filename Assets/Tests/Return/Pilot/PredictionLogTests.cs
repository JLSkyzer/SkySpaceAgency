using NUnit.Framework;
using SkySpaceAgency.Return.Pilot;

// R2.1 slice 4: the predicted-against-actual record. Pure maths and text.
public class PredictionLogTests
{
    const double R = 600000.0;

    [Test]
    public void GreatCircle_SamePointIsZero()
    {
        Assert.AreEqual(0, PredictionLog.GreatCircleMetres(10, 20, 10, 20, R), 1e-6);
    }

    [Test]
    public void GreatCircle_OneDegreeOfLatitude()
    {
        double expected = R * System.Math.PI / 180.0;   // ~10 471.98 m
        Assert.AreEqual(expected, PredictionLog.GreatCircleMetres(0, 0, 1, 0, R), 1e-6);
        Assert.AreEqual(expected, PredictionLog.GreatCircleMetres(0, 30, 0, 31, R), 1e-6, "one degree of longitude on the equator");
    }

    [Test]
    public void GreatCircle_HalfTheWorldAndSymmetry()
    {
        Assert.AreEqual(R * System.Math.PI, PredictionLog.GreatCircleMetres(0, 0, 0, 180, R), 1e-3);
        Assert.AreEqual(R * System.Math.PI, PredictionLog.GreatCircleMetres(90, 0, -90, 0, R), 1e-3, "pole to pole");
        double ab = PredictionLog.GreatCircleMetres(10, 20, -30, 100, R);
        double ba = PredictionLog.GreatCircleMetres(-30, 100, 10, 20, R);
        Assert.AreEqual(ab, ba, 1e-6);
    }

    [Test]
    public void GreatCircle_LongitudeShrinksWithLatitude()
    {
        double eq = PredictionLog.GreatCircleMetres(0, 0, 0, 1, R);
        double hi = PredictionLog.GreatCircleMetres(60, 0, 60, 1, R);
        Assert.AreEqual(0.5, hi / eq, 0.01);
    }

    [Test]
    public void GreatCircle_BadInputIsNaN()
    {
        Assert.IsTrue(double.IsNaN(PredictionLog.GreatCircleMetres(double.NaN, 0, 0, 0, R)));
        Assert.IsTrue(double.IsNaN(PredictionLog.GreatCircleMetres(0, 0, 91, 0, R)));
        Assert.IsTrue(double.IsNaN(PredictionLog.GreatCircleMetres(0, 0, 0, 181, R)));
        Assert.IsTrue(double.IsNaN(PredictionLog.GreatCircleMetres(0, 0, 0, 1, 0)));
        Assert.IsTrue(double.IsNaN(PredictionLog.GreatCircleMetres(0, 0, 0, 1, double.PositiveInfinity)));
    }

    [Test]
    public void Predict_RejectsBadPoints()
    {
        var log = new PredictionLog(R);
        Assert.IsFalse(log.Predict(ReturnPhase.Coast, 10, double.NaN, 0));
        Assert.IsFalse(log.Predict(ReturnPhase.Coast, 10, 0, 200));
        Assert.IsFalse(log.Predict(ReturnPhase.Coast, double.NaN, 0, 0));
        Assert.AreEqual(0, log.Records.Count);
        Assert.IsTrue(log.Predict(ReturnPhase.Coast, 10, -0.0972, -74.5577));
        Assert.AreEqual(1, log.Records.Count);
        Assert.IsFalse(log.Records[0].Resolved);
    }

    [Test]
    public void Resolve_MeasuresEveryPendingPrediction()
    {
        var log = new PredictionLog(R);
        log.Predict(ReturnPhase.Coast, 10, 0, 0);
        log.Predict(ReturnPhase.Descent, 50, 0, 0.5);
        int n = log.Resolve(0, 1, 90);
        Assert.AreEqual(2, n);
        double deg = R * System.Math.PI / 180.0;
        Assert.AreEqual(deg, log.Records[0].ErrorMetres, 1e-6);
        Assert.AreEqual(deg / 2, log.Records[1].ErrorMetres, 1e-6);
        Assert.AreEqual(90, log.Records[1].ActualTime);
        Assert.IsTrue(log.Records[0].Resolved);
        Assert.AreEqual(0, log.Resolve(0, 1, 91), "already resolved: nothing left to measure");
    }

    [Test]
    public void Resolve_BadActualChangesNothing()
    {
        var log = new PredictionLog(R);
        log.Predict(ReturnPhase.Coast, 10, 0, 0);
        Assert.AreEqual(0, log.Resolve(double.NaN, 0, 50));
        Assert.AreEqual(0, log.Resolve(0, 0, double.NaN));
        Assert.AreEqual(0, log.ResolvedCount);
        Assert.IsTrue(double.IsNaN(log.Records[0].ErrorMetres));
    }

    [Test]
    public void Summary_MeanAndMax()
    {
        var log = new PredictionLog(R);
        double deg = R * System.Math.PI / 180.0;
        log.Predict(ReturnPhase.Boostback, 1, 0, 0);       // 1 degree off
        log.Predict(ReturnPhase.Descent, 2, 0, -2);        // 3 degrees off
        log.Predict(ReturnPhase.Descent, 3, 0, 1);         // on target
        log.Resolve(0, 1, 100);
        PredictionSummary s = log.Summary();
        Assert.AreEqual(3, s.Count);
        Assert.AreEqual(deg * (1 + 3 + 0) / 3.0, s.MeanErrorMetres, 1e-6);
        Assert.AreEqual(3 * deg, s.MaxErrorMetres, 1e-6);

        PredictionSummary d = log.SummaryFor(ReturnPhase.Descent);
        Assert.AreEqual(2, d.Count);
        Assert.AreEqual(1.5 * deg, d.MeanErrorMetres, 1e-6);
        Assert.AreEqual(0, log.SummaryFor(ReturnPhase.Flip).Count);
    }

    [Test]
    public void Summary_NothingResolvedIsEmptyNotZero()
    {
        var log = new PredictionLog(R);
        log.Predict(ReturnPhase.Coast, 1, 0, 0);
        PredictionSummary s = log.Summary();
        Assert.AreEqual(0, s.Count);
        Assert.IsTrue(double.IsNaN(s.MeanErrorMetres));
        Assert.AreEqual("[Return] prediction error: none resolved yet", s.ToLogLine());
    }

    [Test]
    public void BodyRadius_BadValueFallsBackToKerbin()
    {
        Assert.AreEqual(PredictionLog.KerbinRadius, new PredictionLog(double.NaN).BodyRadius);
        Assert.AreEqual(PredictionLog.KerbinRadius, new PredictionLog(-3).BodyRadius);
        Assert.AreEqual(320000, new PredictionLog(320000).BodyRadius);
    }

    [Test]
    public void Text_PredictionLine()
    {
        var log = new PredictionLog(R);
        log.Predict(ReturnPhase.Boostback, 123.45, 12.34567, -74.5);
        Assert.AreEqual("[Return] predicted lat 12.3457 lon -74.5000 in Boostback at UT 123.5 s",
            PredictionLog.FormatPrediction(log.Records[0]));
        Assert.AreEqual(PredictionLog.FormatPrediction(log.Records[0]), PredictionLog.FormatResolved(log.Records[0]),
            "an unresolved record prints as a prediction");
    }

    [Test]
    public void Text_ResolvedLineAndSummaryLine()
    {
        var log = new PredictionLog(R);
        log.Predict(ReturnPhase.Descent, 200, 0, 0);
        log.Resolve(0, 1, 260);
        string line = PredictionLog.FormatResolved(log.Records[0]);
        Assert.AreEqual("[Return] predicted lat 0.0000 lon 0.0000 in Descent at UT 200.0 s, actual lat 0.0000 lon 1.0000, error 10472 m", line);
        Assert.AreEqual("[Return] prediction error: n=1, mean 10472 m, max 10472 m", log.Summary().ToLogLine());
    }

    [Test]
    public void Text_UsesInvariantCulture()
    {
        var old = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
            var log = new PredictionLog(R);
            log.Predict(ReturnPhase.Coast, 1.5, 1.25, 2.5);
            StringAssert.Contains("lat 1.2500 lon 2.5000", PredictionLog.FormatPrediction(log.Records[0]));
            StringAssert.Contains("UT 1.5 s", PredictionLog.FormatPrediction(log.Records[0]));
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
    }
}
