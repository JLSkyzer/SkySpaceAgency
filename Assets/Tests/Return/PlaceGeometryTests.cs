using System;
using SkySpaceAgency.Return;
using NUnit.Framework;

// Spec, "Tests": known distances and bearings, antimeridian, poles, text formats.
public class PlaceGeometryTests
{
    const double Kerbin = 600000.0;
    // KSC pad (KscLocation, about 0.10 S 74.56 W) and the stock barge (spec: -0.8, -64.0)
    const double PadLat = -0.0972, PadLon = -74.5575;
    const double BargeLat = -0.8, BargeLon = -64.0;
    static readonly double Quarter = Math.PI / 2 * Kerbin;

    [Test]
    public void Distance_SamePointIsZero()
    {
        Assert.AreEqual(0.0, PlaceGeometry.DistanceMeters(PadLat, PadLon, PadLat, PadLon, Kerbin), 1e-6);
    }

    [Test]
    public void Distance_PadToBargeIsAbout110Km()
    {
        double d = PlaceGeometry.DistanceMeters(PadLat, PadLon, BargeLat, BargeLon, Kerbin);
        Assert.That(d, Is.InRange(110000.0, 111500.0));
        Assert.AreEqual(d, PlaceGeometry.DistanceMeters(BargeLat, BargeLon, PadLat, PadLon, Kerbin), 1e-6, "symmetric");
    }

    [Test]
    public void Distance_QuarterOfTheEquator()
    {
        Assert.AreEqual(Quarter, PlaceGeometry.DistanceMeters(0, 0, 0, 90, Kerbin), 1e-3);
    }

    [Test]
    public void Distance_AntipodesAreHalfTheCircumference()
    {
        Assert.AreEqual(Math.PI * Kerbin, PlaceGeometry.DistanceMeters(10, 20, -10, -160, Kerbin), 0.1);
    }

    [Test]
    public void Distance_AcrossTheAntimeridianTakesTheShortWay()
    {
        double expected = 2.0 * Math.PI / 180.0 * Kerbin;
        Assert.AreEqual(expected, PlaceGeometry.DistanceMeters(0, 179, 0, -179, Kerbin), 1e-3);
    }

    [Test]
    public void Distance_AtThePoleLongitudeDoesNotMatter()
    {
        Assert.AreEqual(0.0, PlaceGeometry.DistanceMeters(90, 0, 90, 123, Kerbin), 1e-3);
        Assert.AreEqual(Quarter, PlaceGeometry.DistanceMeters(90, 0, 0, 77, Kerbin), 1e-3);
        Assert.AreEqual(Math.PI * Kerbin, PlaceGeometry.DistanceMeters(90, 0, -90, 50, Kerbin), 0.1);
    }

    [Test]
    public void Distance_ScalesWithTheRadius()
    {
        double a = PlaceGeometry.DistanceMeters(0, 0, 0, 10, 600000.0);
        double b = PlaceGeometry.DistanceMeters(0, 0, 0, 10, 300000.0);
        Assert.AreEqual(a / 2, b, 1e-6);
    }

    [Test]
    public void Distance_BadInputGivesNaN()
    {
        Assert.IsTrue(double.IsNaN(PlaceGeometry.DistanceMeters(double.NaN, 0, 0, 0, Kerbin)));
        Assert.IsTrue(double.IsNaN(PlaceGeometry.DistanceMeters(0, 0, 0, double.PositiveInfinity, Kerbin)));
        Assert.IsTrue(double.IsNaN(PlaceGeometry.DistanceMeters(0, 0, 0, 1, 0)));
        Assert.IsTrue(double.IsNaN(PlaceGeometry.DistanceMeters(0, 0, 0, 1, -5)));
        Assert.IsTrue(double.IsNaN(PlaceGeometry.DistanceMeters(0, 0, 0, 1, double.NaN)));
    }

    [Test]
    public void Bearing_Cardinals()
    {
        Assert.AreEqual(90.0, PlaceGeometry.BearingDegrees(0, 0, 0, 10), 1e-9, "due east");
        Assert.AreEqual(0.0, PlaceGeometry.BearingDegrees(0, 0, 10, 0), 1e-9, "due north");
        Assert.AreEqual(180.0, PlaceGeometry.BearingDegrees(0, 0, -10, 0), 1e-9, "due south");
        Assert.AreEqual(270.0, PlaceGeometry.BearingDegrees(0, 0, 0, -10), 1e-9, "due west");
    }

    [Test]
    public void Bearing_SamePointIsZero()
    {
        Assert.AreEqual(0.0, PlaceGeometry.BearingDegrees(12, 34, 12, 34), 1e-12);
    }

    [Test]
    public void Bearing_AcrossTheAntimeridian()
    {
        Assert.AreEqual(90.0, PlaceGeometry.BearingDegrees(0, 179, 0, -179), 1e-9);
        Assert.AreEqual(270.0, PlaceGeometry.BearingDegrees(0, -179, 0, 179), 1e-9);
    }

    [Test]
    public void Bearing_FromThePoleIsSouth()
    {
        Assert.AreEqual(180.0, PlaceGeometry.BearingDegrees(90, 0, 0, 0), 1e-9);
        Assert.AreEqual(0.0, PlaceGeometry.BearingDegrees(-90, 0, 0, 0), 1e-9);
    }

    [Test]
    public void Bearing_PadToBargeIsEastSouthEast()
    {
        double b = PlaceGeometry.BearingDegrees(PadLat, PadLon, BargeLat, BargeLon);
        Assert.That(b, Is.InRange(90.0, 100.0));
    }

    [Test]
    public void Bearing_IsAlwaysInZeroTo360()
    {
        for (double lon = -180; lon <= 180; lon += 7.5)
            for (double lat = -90; lat <= 90; lat += 7.5)
            {
                double b = PlaceGeometry.BearingDegrees(5, 10, lat, lon);
                Assert.That(b, Is.GreaterThanOrEqualTo(0.0).And.LessThan(360.0), "to " + lat + "," + lon);
            }
    }

    [Test]
    public void Bearing_BadInputGivesNaN()
    {
        Assert.IsTrue(double.IsNaN(PlaceGeometry.BearingDegrees(double.NaN, 0, 0, 0)));
        Assert.IsTrue(double.IsNaN(PlaceGeometry.BearingDegrees(0, 0, 0, double.NegativeInfinity)));
    }

    [TestCase(0.0, 0.0)]
    [TestCase(180.0, 180.0)]
    [TestCase(-180.0, -180.0)]
    [TestCase(74.5, 74.5)]
    [TestCase(190.0, -170.0)]
    [TestCase(-190.0, 170.0)]
    [TestCase(360.0, 0.0)]
    [TestCase(-360.0, 0.0)]
    [TestCase(725.0, 5.0)]
    [TestCase(-725.0, -5.0)]
    [TestCase(270.0, -90.0)]
    [TestCase(-270.0, 90.0)]
    public void NormalizeLongitude_WrapsIntoRange(double input, double expected)
    {
        Assert.AreEqual(expected, PlaceGeometry.NormalizeLongitude(input), 1e-9);
    }

    [Test]
    public void NormalizeLongitude_NotANumberStaysNaN()
    {
        Assert.IsTrue(double.IsNaN(PlaceGeometry.NormalizeLongitude(double.NaN)));
        Assert.IsTrue(double.IsNaN(PlaceGeometry.NormalizeLongitude(double.PositiveInfinity)));
    }

    [Test]
    public void NormalizeLongitude_ResultIsAlwaysInRange()
    {
        for (double lon = -1500; lon <= 1500; lon += 13.7)
        {
            double r = PlaceGeometry.NormalizeLongitude(lon);
            Assert.That(r, Is.InRange(-180.0, 180.0), "input " + lon);
        }
    }

    // ---- texts ----

    [Test]
    public void Text_CoordinatesMatchTheMockup()
    {
        Assert.AreEqual("0.10° S · 74.56° W", PlaceText.Coordinates(PadLat, PadLon));
    }

    [Test]
    public void Text_CoordinatesHemispheres()
    {
        Assert.AreEqual("28.50° N · 45.25° E", PlaceText.Coordinates(28.5, 45.25));
        Assert.AreEqual("12.00° S · 3.00° E", PlaceText.Coordinates(-12, 3));
        Assert.AreEqual("0.00° N · 0.00° E", PlaceText.Coordinates(0, 0));
    }

    [Test]
    public void Text_ARoundedZeroReadsNorthEast()
    {
        Assert.AreEqual("0.00° N · 0.00° E", PlaceText.Coordinates(-0.001, -0.001));
    }

    [Test]
    public void Text_CoordinatesRoundTheSecondDecimal()
    {
        Assert.AreEqual("0.13° N · 1.01° E", PlaceText.Coordinates(0.126, 1.0149));
    }

    [Test]
    public void Text_CoordinatesNotANumber()
    {
        Assert.AreEqual("? · ?", PlaceText.Coordinates(double.NaN, double.PositiveInfinity));
    }

    [Test]
    public void Text_CoordinatesIgnoreTheCurrentCulture()
    {
        var saved = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
            Assert.AreEqual("0.10° S · 74.56° W", PlaceText.Coordinates(PadLat, PadLon));
            Assert.AreEqual("2.3 km", PlaceText.Distance(2300));
        }
        finally
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = saved;
        }
    }

    [Test]
    public void Text_Distance()
    {
        Assert.AreEqual("0 m", PlaceText.Distance(0));
        Assert.AreEqual("840 m", PlaceText.Distance(840));
        Assert.AreEqual("840 m", PlaceText.Distance(839.6));
        Assert.AreEqual("2.3 km", PlaceText.Distance(2300));
        Assert.AreEqual("2.3 km", PlaceText.Distance(2349));
        Assert.AreEqual("2.4 km", PlaceText.Distance(2360));
        Assert.AreEqual("110 km", PlaceText.Distance(110400));
        Assert.AreEqual("?", PlaceText.Distance(double.NaN));
    }

    [Test]
    public void Text_DistanceNeverShows1000Meters()
    {
        Assert.AreEqual("1.0 km", PlaceText.Distance(999.6));
        Assert.AreEqual("1.0 km", PlaceText.Distance(1000));
        Assert.AreEqual("999 m", PlaceText.Distance(999.4));
        Assert.AreEqual("99.9 km", PlaceText.Distance(99940));
        Assert.AreEqual("100 km", PlaceText.Distance(99960));
    }

    [Test]
    public void Text_SummaryIsTheMockupSecondLine()
    {
        var pad = new ReturnPlace(ReturnPlace.PadId, "KSC pad", PlaceKind.Pad, "Kerbin", PadLat, PadLon, true);
        Assert.AreEqual("0.10° S · 74.56° W · 2.3 km from the pad", PlaceText.Summary(pad, 2300));
    }

    [Test]
    public void Text_SummaryWithoutADistanceIsJustTheCoordinates()
    {
        var p = new ReturnPlace("x", "A", PlaceKind.Typed, "Kerbin", 12, 34);
        Assert.AreEqual("12.00° N · 34.00° E", PlaceText.Summary(p, double.NaN));
        Assert.AreEqual("", PlaceText.Summary(null, 5));
    }

    [Test]
    public void Text_FromVessel()
    {
        Assert.AreEqual("2.3 km, bearing 90°", PlaceText.FromVessel(2300, 90));
        Assert.AreEqual("840 m, bearing 0°", PlaceText.FromVessel(840, 359.6));
        Assert.AreEqual("110 km, bearing 270°", PlaceText.FromVessel(110400, 270.2));
        Assert.AreEqual("2.3 km", PlaceText.FromVessel(2300, double.NaN));
        Assert.AreEqual("?", PlaceText.FromVessel(double.NaN, 10));
    }
}
