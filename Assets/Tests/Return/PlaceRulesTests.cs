using System.Collections.Generic;
using SkySpaceAgency.Return;
using NUnit.Framework;

// Spec, "Tests": every verdict, the sea warning does not block, the wrong body blocks choosing but not saving.
public class PlaceRulesTests
{
    static PlaceVerdict Check(string name = "Landing zone", string body = "Kerbin", double lat = 10, double lon = 20,
        string vesselBody = "Kerbin", double? terrain = 100, IEnumerable<string> existing = null, string ignore = null)
    {
        return PlaceRules.Validate(name, body, lat, lon, vesselBody, terrain, existing, ignore);
    }

    [Test]
    public void AGoodPlaceHasNoVerdict()
    {
        Assert.AreEqual(PlaceVerdict.None, Check());
        Assert.IsTrue(PlaceRules.CanSave(PlaceVerdict.None));
        Assert.IsTrue(PlaceRules.CanChoose(PlaceVerdict.None));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("bad\nname")]
    [TestCase("tab\there")]
    public void BadName_EmptyOrControlCharacters(string name)
    {
        Assert.AreEqual(PlaceVerdict.BadName, Check(name: name));
    }

    [Test]
    public void BadName_LengthLimitsAreAfterTrimming()
    {
        Assert.AreEqual(PlaceVerdict.None, Check(name: new string('a', 40)));
        Assert.AreEqual(PlaceVerdict.None, Check(name: "  " + new string('a', 40) + "  "));
        Assert.AreEqual(PlaceVerdict.BadName, Check(name: new string('a', 41)));
        Assert.AreEqual(PlaceVerdict.None, Check(name: "a"));
    }

    [Test]
    public void DuplicateName_IsCaseInsensitiveAndTrimmed()
    {
        var existing = new[] { "KSC pad", "Barge" };
        Assert.AreEqual(PlaceVerdict.DuplicateName, Check(name: "ksc PAD", existing: existing));
        Assert.AreEqual(PlaceVerdict.DuplicateName, Check(name: "  Barge ", existing: existing));
        Assert.AreEqual(PlaceVerdict.None, Check(name: "Mun field", existing: existing));
    }

    [Test]
    public void DuplicateName_IgnoresThePlacesOwnName()
    {
        var existing = new[] { "KSC pad", "Barge" };
        Assert.AreEqual(PlaceVerdict.None, Check(name: "ksc pad", existing: existing, ignore: "KSC pad"));
        Assert.AreEqual(PlaceVerdict.DuplicateName, Check(name: "Barge", existing: existing, ignore: "KSC pad"));
    }

    [Test]
    public void ABadNameIsNotAlsoReportedAsDuplicate()
    {
        Assert.AreEqual(PlaceVerdict.BadName, Check(name: "", existing: new[] { "" }));
    }

    [TestCase(-90.0, false)]
    [TestCase(90.0, false)]
    [TestCase(0.0, false)]
    [TestCase(90.0001, true)]
    [TestCase(-91.0, true)]
    [TestCase(double.NaN, true)]
    [TestCase(double.PositiveInfinity, true)]
    public void Latitude(double lat, bool bad)
    {
        PlaceVerdict v = Check(lat: lat);
        Assert.AreEqual(bad ? PlaceVerdict.BadLatitude : PlaceVerdict.None, v);
    }

    [TestCase(-180.0, false)]
    [TestCase(180.0, false)]
    [TestCase(0.0, false)]
    [TestCase(180.5, true)]
    [TestCase(-200.0, true)]
    [TestCase(double.NaN, true)]
    [TestCase(double.NegativeInfinity, true)]
    public void Longitude(double lon, bool bad)
    {
        PlaceVerdict v = Check(lon: lon);
        Assert.AreEqual(bad ? PlaceVerdict.BadLongitude : PlaceVerdict.None, v);
    }

    [Test]
    public void WrongBody_BlocksChoosingButNotSaving()
    {
        PlaceVerdict v = Check(body: "Mun", vesselBody: "Kerbin");
        Assert.AreEqual(PlaceVerdict.WrongBody, v);
        Assert.IsTrue(PlaceRules.CanSave(v), "saving is allowed");
        Assert.IsFalse(PlaceRules.CanChoose(v), "choosing is not");
    }

    [Test]
    public void WrongBody_ComparesWithoutCase()
    {
        Assert.AreEqual(PlaceVerdict.None, Check(body: "kerbin", vesselBody: " Kerbin "));
    }

    [TestCase(null)]
    [TestCase("")]
    public void WrongBody_NoVesselCountsAsWrong(string vesselBody)
    {
        Assert.AreEqual(PlaceVerdict.WrongBody, Check(vesselBody: vesselBody));
    }

    [Test]
    public void UnderSea_IsOnlyAWarning()
    {
        PlaceVerdict v = Check(terrain: -12.5);
        Assert.AreEqual(PlaceVerdict.UnderSea, v);
        Assert.IsTrue(PlaceRules.CanSave(v));
        Assert.IsTrue(PlaceRules.CanChoose(v));
    }

    [Test]
    public void UnderSea_NeedsATerrainHeightBelowZero()
    {
        Assert.AreEqual(PlaceVerdict.None, Check(terrain: 0.0));
        Assert.AreEqual(PlaceVerdict.None, Check(terrain: 0.5));
        Assert.AreEqual(PlaceVerdict.None, Check(terrain: null), "unknown height: no warning");
        Assert.AreEqual(PlaceVerdict.None, Check(terrain: double.NaN), "unknown height: no warning");
        Assert.AreEqual(PlaceVerdict.UnderSea, Check(terrain: -0.01));
    }

    [Test]
    public void SeveralVerdictsAtOnce()
    {
        PlaceVerdict v = Check(name: "", lat: 95, lon: 200, body: "Mun", terrain: -5);
        Assert.AreEqual(PlaceVerdict.BadName | PlaceVerdict.BadLatitude | PlaceVerdict.BadLongitude
            | PlaceVerdict.WrongBody | PlaceVerdict.UnderSea, v);
        Assert.IsFalse(PlaceRules.CanSave(v));
        Assert.IsFalse(PlaceRules.CanChoose(v));
    }

    [Test]
    public void ValidateNeverThrows()
    {
        Assert.DoesNotThrow(() => PlaceRules.Validate(null, null, double.NaN, double.NaN, null, double.NaN, null, null));
        Assert.DoesNotThrow(() => PlaceRules.Validate(null, null, 0, 0, null, null, new string[] { null }, null));
    }

    [Test]
    public void Describe_NamesEachFlag()
    {
        Assert.AreEqual("", PlaceRules.Describe(PlaceVerdict.None));
        string text = PlaceRules.Describe(PlaceVerdict.BadName | PlaceVerdict.WrongBody);
        StringAssert.Contains("1 to 40", text);
        StringAssert.Contains("body", text);
        StringAssert.Contains("sea", PlaceRules.Describe(PlaceVerdict.UnderSea));
    }

    [Test]
    public void SameBody_NeverMatchesEmpty()
    {
        Assert.IsFalse(PlaceRules.SameBody("", ""));
        Assert.IsFalse(PlaceRules.SameBody(null, null));
        Assert.IsTrue(PlaceRules.SameBody("Kerbin", "KERBIN"));
    }
}
