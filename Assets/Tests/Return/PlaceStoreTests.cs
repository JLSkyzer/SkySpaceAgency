using System.Collections.Generic;
using System.Linq;
using SkySpaceAgency.Return;
using NUnit.Framework;

// Spec, "Tests": store: add, duplicate names, rename, remove clears choices, built-ins never saved, PlacesFor.
public class PlaceStoreTests
{
    const string VesselA = "11111111-1111-1111-1111-111111111111";
    const string VesselB = "22222222-2222-2222-2222-222222222222";

    static ReturnPlace Pad() =>
        new ReturnPlace(ReturnPlace.PadId, "KSC pad", PlaceKind.Pad, "Kerbin", -0.0972, -74.5575);

    static ReturnPlace Barge() =>
        new ReturnPlace(ReturnPlace.BargeId, "Landing barge", PlaceKind.Barge, "Kerbin", -0.8, -64.0);

    static PlaceStore WithBuiltIns()
    {
        var s = new PlaceStore();
        s.SetBuiltIns(new[] { Pad(), Barge() });
        return s;
    }

    static ReturnPlace Typed(string name, string body = "Kerbin", double lat = 1, double lon = 2) =>
        ReturnPlace.Create(name, PlaceKind.Typed, body, lat, lon);

    static ReturnPlace AddOk(PlaceStore s, ReturnPlace p)
    {
        string error;
        ReturnPlace stored = s.Add(p, out error);
        Assert.IsNotNull(stored, error);
        return stored;
    }

    [Test]
    public void Add_StoresThePlaceAndKeepsItsData()
    {
        var s = new PlaceStore();
        ReturnPlace p = AddOk(s, Typed("Mun crater", "Mun", -3.5, 120.25));
        Assert.AreEqual(1, s.Saved.Count);
        Assert.AreEqual("Mun crater", p.Name);
        Assert.AreEqual("Mun", p.Body);
        Assert.AreEqual(-3.5, p.Latitude);
        Assert.AreEqual(120.25, p.Longitude);
        Assert.AreEqual(PlaceKind.Typed, p.Kind);
        Assert.IsFalse(p.BuiltIn);
        Assert.AreSame(p, s.Find(p.Id));
    }

    [Test]
    public void Add_GivesAFreshGuidWhenTheIdIsEmpty()
    {
        var s = new PlaceStore();
        string error;
        ReturnPlace a = s.Add(new ReturnPlace("", "A", PlaceKind.Picked, "Kerbin", 0, 0), out error);
        ReturnPlace b = s.Add(new ReturnPlace(null, "B", PlaceKind.Picked, "Kerbin", 0, 0), out error);
        Assert.AreNotEqual(a.Id, b.Id);
        System.Guid g;
        Assert.IsTrue(System.Guid.TryParse(a.Id, out g));
    }

    [Test]
    public void Add_TrimsTheName()
    {
        var s = new PlaceStore();
        Assert.AreEqual("Field", AddOk(s, Typed("   Field  ")).Name);
    }

    [Test]
    public void Add_RefusesDuplicateNamesWithoutCaseOrSpaces()
    {
        var s = new PlaceStore();
        AddOk(s, Typed("Field"));
        string error;
        Assert.IsNull(s.Add(Typed("  fIELD "), out error));
        StringAssert.Contains("already exists", error);
        Assert.AreEqual(1, s.Saved.Count);
    }

    [Test]
    public void Add_RefusesTheNameOfABuiltIn()
    {
        PlaceStore s = WithBuiltIns();
        string error;
        Assert.IsNull(s.Add(Typed("ksc pad"), out error));
        Assert.AreEqual(0, s.Saved.Count);
    }

    [TestCase("")]
    [TestCase("    ")]
    [TestCase("this name is definitely longer than forty characters")]
    public void Add_RefusesBadNames(string name)
    {
        var s = new PlaceStore();
        string error;
        Assert.IsNull(s.Add(Typed(name), out error));
        StringAssert.Contains("name", error);
    }

    [Test]
    public void Add_RefusesCoordinatesOutOfRange()
    {
        var s = new PlaceStore();
        string error;
        Assert.IsNull(s.Add(Typed("A", lat: 91), out error));
        StringAssert.Contains("latitude", error);
        Assert.IsNull(s.Add(Typed("B", lon: -181), out error));
        StringAssert.Contains("longitude", error);
        Assert.IsNull(s.Add(Typed("C", lat: double.NaN), out error));
        Assert.AreEqual(0, s.Saved.Count);
    }

    [Test]
    public void Add_RefusesAnEmptyBody()
    {
        var s = new PlaceStore();
        string error;
        Assert.IsNull(s.Add(Typed("A", body: "  "), out error));
        StringAssert.Contains("body", error);
    }

    [Test]
    public void Add_RefusesNullBuiltInsAndReservedOrUsedIds()
    {
        PlaceStore s = WithBuiltIns();
        string error;
        Assert.IsNull(s.Add(null, out error));
        Assert.IsNull(s.Add(Pad(), out error), "a built-in");
        Assert.IsNull(s.Add(new ReturnPlace("builtin:mine", "Mine", PlaceKind.Typed, "Kerbin", 0, 0), out error), "reserved id");
        ReturnPlace a = AddOk(s, Typed("A"));
        Assert.IsNull(s.Add(new ReturnPlace(a.Id.ToUpperInvariant(), "A2", PlaceKind.Typed, "Kerbin", 0, 0), out error), "used id");
        Assert.AreEqual(1, s.Saved.Count);
    }

    [Test]
    public void Rename_ChangesTheNameOnly()
    {
        var s = new PlaceStore();
        ReturnPlace p = AddOk(s, Typed("Old", "Mun", 4, 5));
        string error;
        Assert.IsTrue(s.Rename(p.Id, "  New name ", out error), error);
        ReturnPlace q = s.Find(p.Id);
        Assert.AreEqual("New name", q.Name);
        Assert.AreEqual(p.Id, q.Id);
        Assert.AreEqual("Mun", q.Body);
        Assert.AreEqual(4, q.Latitude);
        Assert.AreEqual(5, q.Longitude);
        Assert.AreEqual(1, s.Saved.Count);
    }

    [Test]
    public void Rename_KeepsTheChoices()
    {
        var s = new PlaceStore();
        ReturnPlace p = AddOk(s, Typed("Old"));
        s.Choose(VesselA, p.Id);
        string error;
        s.Rename(p.Id, "New", out error);
        Assert.AreEqual("New", s.ChoiceFor(VesselA).Name);
    }

    [Test]
    public void Rename_CanChangeOnlyTheCase()
    {
        var s = new PlaceStore();
        ReturnPlace p = AddOk(s, Typed("field"));
        string error;
        Assert.IsTrue(s.Rename(p.Id, "FIELD", out error), error);
        Assert.AreEqual("FIELD", s.Find(p.Id).Name);
    }

    [Test]
    public void Rename_RefusesDuplicatesBadNamesAndUnknownIds()
    {
        PlaceStore s = WithBuiltIns();
        ReturnPlace a = AddOk(s, Typed("A"));
        AddOk(s, Typed("B"));
        string error;
        Assert.IsFalse(s.Rename(a.Id, "b", out error));
        StringAssert.Contains("already exists", error);
        Assert.IsFalse(s.Rename(a.Id, "landing BARGE", out error), "a built-in's name");
        Assert.IsFalse(s.Rename(a.Id, "", out error));
        Assert.IsFalse(s.Rename("nope", "X", out error));
        Assert.IsFalse(s.Rename(null, "X", out error));
        Assert.AreEqual("A", s.Find(a.Id).Name);
    }

    [Test]
    public void Rename_RefusesBuiltIns()
    {
        PlaceStore s = WithBuiltIns();
        string error;
        Assert.IsFalse(s.Rename(ReturnPlace.PadId, "My pad", out error));
        StringAssert.Contains("built-in", error);
        Assert.AreEqual("KSC pad", s.Find(ReturnPlace.PadId).Name);
    }

    [Test]
    public void Remove_DeletesThePlaceAndFreesItsName()
    {
        var s = new PlaceStore();
        ReturnPlace p = AddOk(s, Typed("A"));
        Assert.IsTrue(s.Remove(p.Id));
        Assert.AreEqual(0, s.Saved.Count);
        Assert.IsNull(s.Find(p.Id));
        AddOk(s, Typed("A"));
    }

    [Test]
    public void Remove_ClearsTheChoicesThatNamedIt()
    {
        var s = new PlaceStore();
        ReturnPlace a = AddOk(s, Typed("A"));
        ReturnPlace b = AddOk(s, Typed("B"));
        s.Choose(VesselA, a.Id);
        s.Choose(VesselB, b.Id);
        s.Choose("33333333-3333-3333-3333-333333333333", a.Id);
        Assert.IsTrue(s.Remove(a.Id));
        Assert.IsNull(s.ChoiceFor(VesselA));
        Assert.IsNull(s.ChoiceIdFor(VesselA));
        Assert.AreEqual(b.Id, s.ChoiceFor(VesselB).Id, "other choices stay");
        Assert.AreEqual(1, s.Choices.Count);
    }

    [Test]
    public void Remove_RefusesBuiltInsAndUnknownIds()
    {
        PlaceStore s = WithBuiltIns();
        Assert.IsFalse(s.Remove(ReturnPlace.PadId));
        Assert.IsFalse(s.Remove("nope"));
        Assert.IsFalse(s.Remove(null));
        Assert.AreEqual(2, s.BuiltIns.Count);
    }

    [Test]
    public void Choose_KeepsOneChoicePerVessel()
    {
        var s = new PlaceStore();
        ReturnPlace a = AddOk(s, Typed("A"));
        ReturnPlace b = AddOk(s, Typed("B"));
        Assert.IsNull(s.ChoiceFor(VesselA));
        Assert.IsTrue(s.Choose(VesselA, a.Id));
        Assert.IsTrue(s.Choose(VesselB, a.Id));
        Assert.IsTrue(s.Choose(VesselA, b.Id), "choosing again replaces");
        Assert.AreEqual(b.Id, s.ChoiceFor(VesselA).Id);
        Assert.AreEqual(a.Id, s.ChoiceFor(VesselB).Id);
        Assert.AreEqual(2, s.Choices.Count);
    }

    [Test]
    public void Choose_WorksWithABuiltIn()
    {
        PlaceStore s = WithBuiltIns();
        Assert.IsTrue(s.Choose(VesselA, ReturnPlace.BargeId));
        Assert.AreEqual("Landing barge", s.ChoiceFor(VesselA).Name);
        Assert.IsTrue(s.ChoiceFor(VesselA).BuiltIn);
    }

    [Test]
    public void Choose_RefusesUnknownPlacesAndEmptyVessels()
    {
        var s = new PlaceStore();
        ReturnPlace a = AddOk(s, Typed("A"));
        Assert.IsFalse(s.Choose(VesselA, "nope"));
        Assert.IsFalse(s.Choose(VesselA, null));
        Assert.IsFalse(s.Choose("", a.Id));
        Assert.IsFalse(s.Choose(null, a.Id));
        Assert.AreEqual(0, s.Choices.Count);
    }

    [Test]
    public void Choose_AnAbsentBuiltInIsRefused()
    {
        var s = new PlaceStore();
        Assert.IsFalse(s.Choose(VesselA, ReturnPlace.PadId));
    }

    [Test]
    public void ClearChoice_ForgetsTheChoice()
    {
        var s = new PlaceStore();
        ReturnPlace a = AddOk(s, Typed("A"));
        s.Choose(VesselA, a.Id);
        Assert.IsTrue(s.ClearChoice(VesselA));
        Assert.IsFalse(s.ClearChoice(VesselA));
        Assert.IsNull(s.ChoiceFor(VesselA));
    }

    [Test]
    public void ChoiceFor_IsNullWhenNoVesselOrNoChoice()
    {
        var s = new PlaceStore();
        Assert.IsNull(s.ChoiceFor(null));
        Assert.IsNull(s.ChoiceFor(""));
        Assert.IsNull(s.ChoiceFor(VesselA));
    }

    [Test]
    public void ChoiceFor_VesselGuidIsCaseInsensitive()
    {
        var s = new PlaceStore();
        ReturnPlace a = AddOk(s, Typed("A"));
        s.Choose("ABCDEF00-0000-0000-0000-000000000001", a.Id);
        Assert.AreEqual(a.Id, s.ChoiceFor("abcdef00-0000-0000-0000-000000000001").Id);
    }

    [Test]
    public void BuiltIns_AreMarkedAndNeverInTheSavedList()
    {
        PlaceStore s = WithBuiltIns();
        Assert.IsTrue(s.BuiltIns.All(p => p.BuiltIn));
        Assert.AreEqual(0, s.Saved.Count);
        AddOk(s, Typed("A"));
        Assert.AreEqual(1, s.Saved.Count);
        Assert.AreEqual(3, s.All.Count);
        Assert.IsTrue(s.All[0].BuiltIn && s.All[1].BuiltIn && !s.All[2].BuiltIn, "built-ins first");
    }

    [Test]
    public void SetBuiltIns_CanBeCalledAgainAndIgnoresJunk()
    {
        PlaceStore s = WithBuiltIns();
        s.SetBuiltIns(new ReturnPlace[] { Barge(), null, new ReturnPlace("", "No id", PlaceKind.Pad, "Kerbin", 0, 0), Barge() });
        Assert.AreEqual(1, s.BuiltIns.Count);
        Assert.IsNull(s.Find(ReturnPlace.PadId), "the pad is gone");
        s.SetBuiltIns(null);
        Assert.AreEqual(0, s.BuiltIns.Count);
    }

    [Test]
    public void SetBuiltIns_KeepsAChoiceIdWhileTheBuiltInIsAbsent()
    {
        PlaceStore s = WithBuiltIns();
        s.Choose(VesselA, ReturnPlace.PadId);
        s.SetBuiltIns(new[] { Barge() });
        Assert.IsNull(s.ChoiceFor(VesselA), "the pad is not there now");
        Assert.AreEqual(ReturnPlace.PadId, s.ChoiceIdFor(VesselA), "but the choice is kept");
        s.SetBuiltIns(new[] { Pad(), Barge() });
        Assert.AreEqual("KSC pad", s.ChoiceFor(VesselA).Name);
    }

    [Test]
    public void PlacesFor_ListsBuiltInsFirstThenSavedInOrderOfTheBody()
    {
        PlaceStore s = WithBuiltIns();
        AddOk(s, Typed("Zeta", "Kerbin"));
        AddOk(s, Typed("Mun field", "Mun"));
        AddOk(s, Typed("Alpha", "Kerbin"));
        List<ReturnPlace> kerbin = s.PlacesFor("Kerbin");
        CollectionAssert.AreEqual(new[] { "KSC pad", "Landing barge", "Zeta", "Alpha" }, kerbin.Select(p => p.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "Mun field" }, s.PlacesFor("mun").Select(p => p.Name).ToArray());
    }

    [Test]
    public void PlacesFor_UnknownOrEmptyBodyIsEmpty()
    {
        PlaceStore s = WithBuiltIns();
        Assert.AreEqual(0, s.PlacesFor("Duna").Count);
        Assert.AreEqual(0, s.PlacesFor("").Count);
        Assert.AreEqual(0, s.PlacesFor(null).Count);
    }

    [Test]
    public void Find_UnknownOrEmptyIdIsNull()
    {
        PlaceStore s = WithBuiltIns();
        Assert.IsNull(s.Find(null));
        Assert.IsNull(s.Find(""));
        Assert.IsNull(s.Find("zzz"));
        Assert.IsNotNull(s.Find(ReturnPlace.PadId));
    }
}
