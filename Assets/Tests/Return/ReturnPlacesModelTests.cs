using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SkySpaceAgency.AppUI;
using SkySpaceAgency.Return;

// Spec, "Tests": tab model: the visible state for no vessel, no place, wrong body, a valid choice (and the sea).
public class ReturnPlacesModelTests
{
    const double KerbinRadius = 600000.0;

    static ReturnPlace Pad() =>
        new ReturnPlace(ReturnPlace.PadId, "KSC · Landing pad 1", PlaceKind.Pad, "Kerbin", -0.0972, -74.5575, true);

    static ReturnPlace Barge() =>
        new ReturnPlace(ReturnPlace.BargeId, "Kerbin · Landing barge", PlaceKind.Barge, "Kerbin", -0.8, -64.0, true);

    static ReturnPlace Saved(string name, string body = "Kerbin", double lat = 10, double lon = 20) =>
        new ReturnPlace("11111111-1111-1111-1111-111111111111", name, PlaceKind.Picked, body, lat, lon);

    static ReturnPointInput OnKerbin(ReturnPlace chosen = null, string chosenId = null)
    {
        return new ReturnPointInput
        {
            HasVessel = true,
            VesselBody = "Kerbin",
            VesselLatitude = -0.0972,
            VesselLongitude = -74.5575,
            Chosen = chosen,
            ChosenId = chosenId ?? (chosen != null ? chosen.Id : null),
            Pad = Pad(),
            ChosenBodyRadius = KerbinRadius,
        };
    }

    // ---- the box ----

    [Test]
    public void NoVessel_SaysSo_AndOffersNothing()
    {
        var v = ReturnPlacesModel.Build(new ReturnPointInput());
        Assert.AreEqual(ReturnPointState.NoVessel, v.State);
        Assert.AreEqual("No active vessel", v.Title);
        Assert.IsFalse(v.CanRename);
        Assert.IsFalse(v.CanDelete);
        Assert.AreEqual("", v.FromVessel);
        Assert.AreEqual(ReturnPointState.NoVessel, ReturnPlacesModel.Build(null).State);
    }

    [Test]
    public void NoPlace_AsksToChoose()
    {
        var v = ReturnPlacesModel.Build(OnKerbin());
        Assert.AreEqual(ReturnPointState.NoPlace, v.State);
        Assert.AreEqual("No return point", v.Title);
        StringAssert.Contains("choose a place", v.Detail);
        Assert.IsFalse(v.CanRename);
        Assert.AreEqual(ReturnNoteKind.None, v.NoteKind);
    }

    [Test]
    public void PadChoiceKept_ButPadAbsent_SaysThePadIsNotAvailable()
    {
        var v = ReturnPlacesModel.Build(OnKerbin(null, ReturnPlace.PadId));
        Assert.AreEqual(ReturnPointState.PlaceMissing, v.State);
        Assert.AreEqual("Return point not available", v.Title);
        Assert.AreEqual("KSC pad not available here", v.Detail);
        Assert.AreEqual(ReturnNoteKind.Info, v.NoteKind);
        Assert.IsFalse(v.CanDelete);
    }

    [Test]
    public void OtherMissingPlace_SaysItIsGone()
    {
        var v = ReturnPlacesModel.Build(OnKerbin(null, "22222222-2222-2222-2222-222222222222"));
        Assert.AreEqual(ReturnPointState.PlaceMissing, v.State);
        StringAssert.Contains("not in the list", v.Detail);
    }

    [Test]
    public void ValidChoice_ShowsNameCoordinatesAndDistanceFromThePad()
    {
        var input = OnKerbin(Barge());
        var v = ReturnPlacesModel.Build(input);
        Assert.AreEqual(ReturnPointState.Chosen, v.State);
        Assert.AreEqual("Kerbin · Landing barge", v.Title);
        StringAssert.StartsWith("0.80° S · 64.00° W · ", v.Detail);
        StringAssert.EndsWith(" km from the pad", v.Detail);
        StringAssert.StartsWith("From the vessel: ", v.FromVessel);
        StringAssert.Contains("111 km, bearing 94°", v.FromVessel);   // east of the pad, 0.7° further south (initial bearing)
        Assert.IsFalse(v.CanRename, "a built-in cannot be renamed");
        Assert.IsFalse(v.CanDelete, "a built-in cannot be deleted");
        Assert.AreEqual(ReturnPlacesModel.BargeNote, v.Note);
    }

    [Test]
    public void ThePadItself_HasNoDistanceFromThePad()
    {
        var v = ReturnPlacesModel.Build(OnKerbin(Pad()));
        Assert.AreEqual("0.10° S · 74.56° W", v.Detail);
        Assert.AreEqual(ReturnPointState.Chosen, v.State);
    }

    [Test]
    public void SavedPlace_CanBeRenamedAndDeleted_AndShowsTheDistanceFromTheVessel()
    {
        var v = ReturnPlacesModel.Build(OnKerbin(Saved("Island pad")));
        Assert.AreEqual(ReturnPointState.Chosen, v.State);
        Assert.IsTrue(v.CanRename);
        Assert.IsTrue(v.CanDelete);
        Assert.AreNotEqual("", v.FromVessel);
        StringAssert.EndsWith(" km from the pad", v.Detail);
    }

    [Test]
    public void NoPadAnswer_ShowsOnlyTheCoordinates()
    {
        var input = OnKerbin(Saved("Island pad"));
        input.Pad = null;
        Assert.AreEqual("10.00° N · 20.00° E", ReturnPlacesModel.Build(input).Detail);
    }

    [Test]
    public void UnknownRadius_ShowsNoDistance()
    {
        var input = OnKerbin(Saved("Island pad"));
        input.ChosenBodyRadius = double.NaN;
        var v = ReturnPlacesModel.Build(input);
        Assert.AreEqual("10.00° N · 20.00° E", v.Detail);
        Assert.AreEqual("", v.FromVessel);
    }

    [Test]
    public void WrongBody_WarnsAndShowsNoDistance()
    {
        var v = ReturnPlacesModel.Build(OnKerbin(Saved("Mun crater", "Mun", -3.5, 120.25)));
        Assert.AreEqual(ReturnPointState.WrongBody, v.State);
        Assert.AreEqual("Mun crater", v.Title);
        Assert.AreEqual(ReturnNoteKind.Warning, v.NoteKind);
        StringAssert.Contains("Mun", v.Note);
        StringAssert.Contains("Kerbin", v.Note);
        Assert.AreEqual("", v.FromVessel);
        Assert.IsTrue(v.CanRename, "a saved place can still be renamed or deleted");
    }

    [Test]
    public void UnderTheSea_IsAWarningNotARefusal()
    {
        var input = OnKerbin(Saved("Offshore"));
        input.TerrainHeight = -35.4;
        var v = ReturnPlacesModel.Build(input);
        Assert.AreEqual(ReturnPointState.UnderSea, v.State);
        Assert.AreEqual(ReturnNoteKind.Warning, v.NoteKind);
        StringAssert.Contains("under the sea", v.Note);
        StringAssert.Contains("-35 m", v.Note);
        Assert.AreEqual("Offshore", v.Title);
        StringAssert.StartsWith("From the vessel: ", v.FromVessel, "it still shows where the point is");
    }

    [Test]
    public void LandTerrain_NoWarning()
    {
        var input = OnKerbin(Saved("Dry land"));
        input.TerrainHeight = 72.0;
        Assert.AreEqual(ReturnPointState.Chosen, ReturnPlacesModel.Build(input).State);
        input.TerrainHeight = double.NaN;
        Assert.AreEqual(ReturnPointState.Chosen, ReturnPlacesModel.Build(input).State);
        input.TerrainHeight = null;
        Assert.AreEqual(ReturnPointState.Chosen, ReturnPlacesModel.Build(input).State);
    }

    [Test]
    public void TheBarge_IsAtSeaOnPurpose_NoSeaWarning()
    {
        var input = OnKerbin(Barge());
        input.TerrainHeight = -120.0;
        var v = ReturnPlacesModel.Build(input);
        Assert.AreEqual(ReturnPointState.Chosen, v.State);
        Assert.AreEqual(ReturnPlacesModel.BargeNote, v.Note);
        Assert.IsFalse(ReturnPlacesModel.HasSeaWarning(Barge(), -120.0));
        Assert.IsTrue(ReturnPlacesModel.HasSeaWarning(Saved("x"), -1.0));
    }

    // ---- the dropdown ----

    [Test]
    public void Dropdown_NoneFirst_ThenThePlaces_AndTheChosenOneIsSelected()
    {
        var places = new List<ReturnPlace> { Pad(), Barge(), Saved("Island pad") };
        var m = ReturnPlacesModel.Dropdown(places, places[1]);
        CollectionAssert.AreEqual(new[] { "(none)", "KSC · Landing pad 1", "Kerbin · Landing barge", "Island pad" }, m.Labels);
        Assert.IsNull(m.Places[0]);
        Assert.AreSame(places[2], m.Places[3]);
        Assert.AreEqual(2, m.Selected);
    }

    [Test]
    public void Dropdown_NoChoice_SelectsNone()
    {
        var m = ReturnPlacesModel.Dropdown(new List<ReturnPlace> { Barge() }, null);
        Assert.AreEqual(0, m.Selected);
        Assert.AreEqual(2, m.Labels.Count);
        m = ReturnPlacesModel.Dropdown(null, null);
        Assert.AreEqual(1, m.Labels.Count);
        Assert.AreEqual(0, m.Selected);
    }

    [Test]
    public void Dropdown_AChoiceOnAnotherBody_IsAppendedSoTheListShowsIt()
    {
        var mun = Saved("Mun crater", "Mun");
        var m = ReturnPlacesModel.Dropdown(new List<ReturnPlace> { Barge() }, mun);
        Assert.AreEqual(3, m.Labels.Count);
        Assert.AreEqual("Mun crater · Mun", m.Labels[2]);
        Assert.AreEqual(2, m.Selected);
        Assert.AreSame(mun, m.Places[2]);
    }

    // ---- guards ----

    [Test]
    public void ChooseRefusal_OnlyForAnotherBody()
    {
        Assert.IsNull(ReturnPlacesModel.ChooseRefusal(Barge(), "Kerbin"));
        Assert.IsNull(ReturnPlacesModel.ChooseRefusal(null, "Kerbin"));
        string why = ReturnPlacesModel.ChooseRefusal(Saved("Mun crater", "Mun"), "Kerbin");
        StringAssert.Contains("Mun", why);
        StringAssert.Contains("cannot be chosen", why);
        Assert.IsNotNull(ReturnPlacesModel.ChooseRefusal(Barge(), null), "no vessel: nothing to choose for");
    }

    // ---- names and sentences ----

    [Test]
    public void AutoName_TakesTheLowestFreeNumber_WithoutCase()
    {
        Assert.AreEqual("Here Kerbin 1", ReturnPlacesModel.AutoName(PlaceKind.Captured, "Kerbin", new string[0]));
        Assert.AreEqual("Here Kerbin 3", ReturnPlacesModel.AutoName(PlaceKind.Captured, "Kerbin",
            new[] { "here kerbin 1", "Here Kerbin 2", "Other" }));
        Assert.AreEqual("Picked Mun 1", ReturnPlacesModel.AutoName(PlaceKind.Picked, "Mun", null));
        Assert.AreEqual("Point Kerbin 1", ReturnPlacesModel.AutoName(PlaceKind.Typed, "Kerbin", null));
    }

    [Test]
    public void AutoName_IsAlwaysAValidName()
    {
        string name = ReturnPlacesModel.AutoName(PlaceKind.Captured, new string('B', 80), new string[0]);
        Assert.AreEqual(PlaceVerdict.None, PlaceRules.NameVerdict(name, new string[0], null), name);
        Assert.LessOrEqual(name.Length, PlaceRules.MaxNameLength);
    }

    [Test]
    public void AddedNote_SaysChosenOrNotChosen_AndWarnsAboutTheSea()
    {
        var p = Saved("Offshore");
        string chosen = ReturnPlacesModel.AddedNote(p, true, "Kerbin", null);
        Assert.AreEqual("Added 'Offshore' and chosen for this rocket.", chosen);
        string sea = ReturnPlacesModel.AddedNote(p, true, "Kerbin", -10.0);
        StringAssert.StartsWith("Added 'Offshore' and chosen for this rocket. ", sea);
        StringAssert.Contains("under the sea", sea);
        var mun = Saved("Mun crater", "Mun");
        string other = ReturnPlacesModel.AddedNote(mun, false, "Kerbin", null);
        StringAssert.Contains("not chosen", other);
        StringAssert.Contains("Mun", other);
        Assert.AreEqual("", ReturnPlacesModel.AddedNote(null, true, "Kerbin", null));
    }
}
