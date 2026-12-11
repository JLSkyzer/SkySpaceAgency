using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using SkySpaceAgency.Return;
using NUnit.Framework;

// Spec, "Tests": file: round trip, unknown version, damaged file, a choice that names a missing place.
public class PlaceFileTests
{
    const string VesselA = "11111111-1111-1111-1111-111111111111";
    const string VesselB = "22222222-2222-2222-2222-222222222222";

    static PlaceStore Sample(out ReturnPlace a, out ReturnPlace b)
    {
        var s = new PlaceStore();
        s.SetBuiltIns(new[]
        {
            new ReturnPlace(ReturnPlace.PadId, "KSC pad", PlaceKind.Pad, "Kerbin", -0.0972, -74.5575),
            new ReturnPlace(ReturnPlace.BargeId, "Landing barge", PlaceKind.Barge, "Kerbin", -0.8, -64.0),
        });
        string error;
        a = s.Add(ReturnPlace.Create("Field A", PlaceKind.Picked, "Kerbin", 12.3456789012345, -45.5), out error);
        b = s.Add(ReturnPlace.Create("Mun crater", PlaceKind.Captured, "Mun", -3.25, 179.99999), out error);
        s.Choose(VesselA, a.Id);
        s.Choose(VesselB, ReturnPlace.PadId);
        return s;
    }

    [Test]
    public void ToJson_HasTheVersion1Shape()
    {
        ReturnPlace a, b;
        PlaceStore s = Sample(out a, out b);
        JObject root = JObject.Parse(PlaceFile.ToJson(s));
        Assert.AreEqual(1, (int)root["version"]);
        var places = (JArray)root["places"];
        Assert.AreEqual(2, places.Count);
        Assert.AreEqual(a.Id, (string)places[0]["id"]);
        Assert.AreEqual("Field A", (string)places[0]["name"]);
        Assert.AreEqual("Picked", (string)places[0]["kind"]);
        Assert.AreEqual("Kerbin", (string)places[0]["body"]);
        Assert.AreEqual(12.3456789012345, (double)places[0]["latitude"]);
        Assert.AreEqual(-45.5, (double)places[0]["longitude"]);
        var choices = (JObject)root["choices"];
        Assert.AreEqual(a.Id, (string)choices[VesselA]);
        Assert.AreEqual(ReturnPlace.PadId, (string)choices[VesselB]);
    }

    [Test]
    public void ToJson_NeverWritesBuiltIns()
    {
        ReturnPlace a, b;
        string json = PlaceFile.ToJson(Sample(out a, out b));
        JObject root = JObject.Parse(json);
        foreach (JToken p in (JArray)root["places"])
            StringAssert.DoesNotStartWith("builtin:", (string)p["id"]);
        StringAssert.DoesNotContain("KSC pad", json);
        StringAssert.DoesNotContain("Landing barge", json);
    }

    [Test]
    public void ToJson_OfAnEmptyOrNullStore()
    {
        foreach (PlaceStore s in new[] { new PlaceStore(), null })
        {
            JObject root = JObject.Parse(PlaceFile.ToJson(s));
            Assert.AreEqual(1, (int)root["version"]);
            Assert.AreEqual(0, ((JArray)root["places"]).Count);
            Assert.AreEqual(0, ((JObject)root["choices"]).Count);
        }
    }

    [Test]
    public void ToJson_IsDeterministic()
    {
        ReturnPlace a, b;
        PlaceStore s = Sample(out a, out b);
        Assert.AreEqual(PlaceFile.ToJson(s), PlaceFile.ToJson(s));
    }

    [Test]
    public void RoundTrip_KeepsPlacesAndChoices()
    {
        ReturnPlace a, b;
        PlaceStore original = Sample(out a, out b);
        string error;
        PlaceStore loaded = PlaceFile.FromJson(PlaceFile.ToJson(original), out error);
        Assert.IsNotNull(loaded, error);
        Assert.IsNull(error);
        Assert.AreEqual(2, loaded.Saved.Count);
        for (int i = 0; i < 2; i++)
        {
            ReturnPlace x = original.Saved[i], y = loaded.Saved[i];
            Assert.AreEqual(x.Id, y.Id);
            Assert.AreEqual(x.Name, y.Name);
            Assert.AreEqual(x.Kind, y.Kind);
            Assert.AreEqual(x.Body, y.Body);
            Assert.AreEqual(x.Latitude, y.Latitude, "exact round trip");
            Assert.AreEqual(x.Longitude, y.Longitude, "exact round trip");
            Assert.IsFalse(y.BuiltIn);
        }
        Assert.AreEqual(a.Id, loaded.ChoiceFor(VesselA).Id);
        Assert.AreEqual(ReturnPlace.PadId, loaded.ChoiceIdFor(VesselB), "a choice on a built-in survives");
        Assert.AreEqual(0, loaded.BuiltIns.Count, "built-ins arrive later from the game");
    }

    [Test]
    public void RoundTrip_OfTheBuiltInChoiceOnceTheBuiltInsAreBack()
    {
        ReturnPlace a, b;
        string error;
        PlaceStore loaded = PlaceFile.FromJson(PlaceFile.ToJson(Sample(out a, out b)), out error);
        Assert.IsNull(loaded.ChoiceFor(VesselB), "pad not supplied yet");
        loaded.SetBuiltIns(new[] { new ReturnPlace(ReturnPlace.PadId, "KSC pad", PlaceKind.Pad, "Kerbin", 0, 0) });
        Assert.AreEqual("KSC pad", loaded.ChoiceFor(VesselB).Name);
    }

    [Test]
    public void RoundTrip_IsIndependentOfTheCurrentCulture()
    {
        ReturnPlace a, b;
        PlaceStore s = Sample(out a, out b);
        var saved = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            string json = PlaceFile.ToJson(s);
            StringAssert.Contains("12.3456789012345", json);
            string error;
            PlaceStore loaded = PlaceFile.FromJson(json, out error);
            Assert.IsNotNull(loaded, error);
            Assert.AreEqual(12.3456789012345, loaded.Saved[0].Latitude);
        }
        finally
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = saved;
        }
    }

    [Test]
    public void FromJson_ReadsAHandWrittenFile()
    {
        const string text = @"{ ""version"": 1,
          ""places"": [ { ""id"": ""p1"", ""name"": ""Dune sea"", ""kind"": ""typed"", ""body"": ""Duna"", ""latitude"": 5, ""longitude"": -20 } ],
          ""choices"": { ""v1"": ""p1"" } }";
        string error;
        PlaceStore s = PlaceFile.FromJson(text, out error);
        Assert.IsNotNull(s, error);
        Assert.AreEqual("Dune sea", s.Saved[0].Name);
        Assert.AreEqual(PlaceKind.Typed, s.Saved[0].Kind);
        Assert.AreEqual(5.0, s.Saved[0].Latitude);
        Assert.AreEqual("p1", s.ChoiceFor("v1").Id);
    }

    [TestCase(2)]
    [TestCase(0)]
    [TestCase(99)]
    public void FromJson_RefusesAnUnknownVersion(int version)
    {
        string text = "{ \"version\": " + version + ", \"places\": [], \"choices\": {} }";
        string error;
        Assert.IsNull(PlaceFile.FromJson(text, out error));
        StringAssert.Contains("version", error);
    }

    [Test]
    public void FromJson_RefusesAMissingOrOddVersion()
    {
        string error;
        Assert.IsNull(PlaceFile.FromJson("{ \"places\": [] }", out error));
        StringAssert.Contains("version", error);
        Assert.IsNull(PlaceFile.FromJson("{ \"version\": \"1\", \"places\": [] }", out error));
        Assert.IsNull(PlaceFile.FromJson("{ \"version\": 1.5, \"places\": [] }", out error));
        Assert.IsNull(PlaceFile.FromJson("{ \"version\": null }", out error));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    [TestCase("{ \"version\": 1, \"places\": [")]
    [TestCase("not json at all")]
    [TestCase("\0\0\0\0")]
    [TestCase("[1, 2, 3]")]
    [TestCase("42")]
    [TestCase("\"text\"")]
    [TestCase("{ \"version\": 1 } trailing")]
    public void FromJson_RefusesDamagedFiles(string text)
    {
        string error = null;
        PlaceStore s = null;
        Assert.DoesNotThrow(() => s = PlaceFile.FromJson(text, out error));
        Assert.IsNull(s);
        Assert.IsFalse(string.IsNullOrEmpty(error));
    }

    [Test]
    public void FromJson_ADroppedChoiceNamesAMissingPlaceAndLeavesANote()
    {
        const string text = @"{ ""version"": 1,
          ""places"": [ { ""id"": ""p1"", ""name"": ""A"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": 0, ""longitude"": 0 } ],
          ""choices"": { ""v1"": ""p1"", ""v2"": ""gone"", ""v3"": ""builtin:ksc-pad-1"" } }";
        string error;
        IReadOnlyList<string> notes;
        PlaceStore s = PlaceFile.FromJson(text, out error, out notes);
        Assert.IsNotNull(s, error);
        Assert.AreEqual("p1", s.ChoiceIdFor("v1"));
        Assert.IsNull(s.ChoiceIdFor("v2"), "dropped");
        Assert.AreEqual(ReturnPlace.PadId, s.ChoiceIdFor("v3"), "built-in ids are kept");
        Assert.AreEqual(1, notes.Count);
        StringAssert.Contains("v2", notes[0]);
        StringAssert.Contains("gone", notes[0]);
    }

    [Test]
    public void FromJson_ACleanFileHasNoNotes()
    {
        ReturnPlace a, b;
        string error;
        IReadOnlyList<string> notes;
        PlaceStore s = PlaceFile.FromJson(PlaceFile.ToJson(Sample(out a, out b)), out error, out notes);
        Assert.IsNotNull(s);
        Assert.AreEqual(0, notes.Count);
    }

    [Test]
    public void FromJson_DropsUnusablePlacesWithNotesAndKeepsTheRest()
    {
        const string text = @"{ ""version"": 1, ""places"": [
          { ""id"": ""ok"", ""name"": ""Good"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          42,
          { ""name"": ""No id"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          { ""id"": ""x1"", ""name"": ""Bad lat"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": ""north"", ""longitude"": 2 },
          { ""id"": ""x2"", ""name"": ""Far"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": 99, ""longitude"": 2 },
          { ""id"": ""x3"", ""name"": ""good"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          { ""id"": ""ok"", ""name"": ""Same id"", ""kind"": ""Typed"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          { ""id"": ""builtin:ksc-pad-1"", ""name"": ""Fake pad"", ""kind"": ""Pad"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          { ""id"": ""x4"", ""name"": ""Nobody"", ""kind"": ""Typed"", ""body"": """", ""latitude"": 1, ""longitude"": 2 }
        ] }";
        string error;
        IReadOnlyList<string> notes;
        PlaceStore s = PlaceFile.FromJson(text, out error, out notes);
        Assert.IsNotNull(s, error);
        CollectionAssert.AreEqual(new[] { "Good" }, s.Saved.Select(p => p.Name).ToArray());
        Assert.AreEqual(8, notes.Count, string.Join("\n", notes.ToArray()));
        Assert.IsTrue(notes.All(n => n.Contains("dropped")));
    }

    [Test]
    public void FromJson_AnUnknownKindIsReadAsTypedWithANote()
    {
        const string text = @"{ ""version"": 1, ""places"": [
          { ""id"": ""a"", ""name"": ""A"", ""kind"": ""Rocket"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          { ""id"": ""b"", ""name"": ""B"", ""kind"": ""7"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 },
          { ""id"": ""c"", ""name"": ""C"", ""body"": ""Kerbin"", ""latitude"": 1, ""longitude"": 2 } ] }";
        string error;
        IReadOnlyList<string> notes;
        PlaceStore s = PlaceFile.FromJson(text, out error, out notes);
        Assert.AreEqual(3, s.Saved.Count);
        Assert.IsTrue(s.Saved.All(p => p.Kind == PlaceKind.Typed));
        Assert.AreEqual(3, notes.Count);
    }

    [Test]
    public void FromJson_WrongShapesOfPlacesAndChoicesAreIgnoredWithNotes()
    {
        string error;
        IReadOnlyList<string> notes;
        PlaceStore s = PlaceFile.FromJson("{ \"version\": 1, \"places\": 5, \"choices\": [] }", out error, out notes);
        Assert.IsNotNull(s, error);
        Assert.AreEqual(0, s.Saved.Count);
        Assert.AreEqual(2, notes.Count);
    }

    [Test]
    public void FromJson_ChoicesWithBadValuesAreDropped()
    {
        string error;
        IReadOnlyList<string> notes;
        PlaceStore s = PlaceFile.FromJson(
            "{ \"version\": 1, \"places\": [], \"choices\": { \"v1\": 5, \"v2\": \"\", \"v3\": null } }", out error, out notes);
        Assert.IsNotNull(s, error);
        Assert.AreEqual(0, s.Choices.Count);
        Assert.AreEqual(3, notes.Count);
    }

    [Test]
    public void FromJson_AFileWithOnlyTheVersionIsAnEmptyStore()
    {
        string error;
        PlaceStore s = PlaceFile.FromJson("{ \"version\": 1 }", out error);
        Assert.IsNotNull(s, error);
        Assert.AreEqual(0, s.Saved.Count);
        Assert.AreEqual(0, s.Choices.Count);
    }

    [Test]
    public void FromJson_UnknownExtraKeysAreIgnored()
    {
        string error;
        PlaceStore s = PlaceFile.FromJson("{ \"version\": 1, \"places\": [], \"choices\": {}, \"future\": [1, 2] }", out error);
        Assert.IsNotNull(s, error);
    }

    [Test]
    public void FromJson_ALoadedStoreStillEnforcesTheRules()
    {
        ReturnPlace a, b;
        string error;
        PlaceStore s = PlaceFile.FromJson(PlaceFile.ToJson(Sample(out a, out b)), out error);
        Assert.IsNull(s.Add(ReturnPlace.Create("field a", PlaceKind.Typed, "Kerbin", 0, 0), out error), "duplicate name");
        Assert.IsTrue(s.Remove(a.Id));
        Assert.IsNull(s.ChoiceFor(VesselA));
    }
}
