using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SkySpaceAgency;
using SkySpaceAgency.AppUI;
using SkySpaceAgency.AppUI.Localisation;
using UnityEngine;
using UnityEngine.UIElements;

// French when the game is French: the translator, the table and what the built UI shows.
public class LocalisationTests
{
    static readonly string[] Tabs = { "lift", "orbit", "transfer", "rendezvous", "land", "return", "nodes", "settings" };

    // Shown in English on purpose: proper names, keys, vessel and file names of the samples.
    static readonly HashSet<string> SameInFrench = new HashSet<string>
    {
        "SkySpaceAgency", "SKYSPACEAGENCY", "KSC", "Kerbal Explorer II", "heavy trip-5.json",
        "Duna", "Eve", "Jool", "Minmus", "Moho", "Mun",                    // bodies spelt the same in French
        "Alt + Y", "Δv", "LV-T45 engine",                           // keys, units, the sample part
        "@IanMealworm", "@schlosrat", "Christophe Floutier (cfloutier)", "LeoMarinDev", "Lexi (KSP2Community/K2D2Redux)",
        "KSP2Community", "Mole", "Opus", "Halbann", "cheese3660", "CC BY-SA 4.0",   // credits and licence
    };

    // A number with its unit, or a file name: nothing to translate.
    static readonly System.Text.RegularExpressions.Regex Measure = new System.Text.RegularExpressions.Regex(@"^([\d\s.,]+\s)?km$|\.json$");

    [TearDown]
    public void BackToEnglish() => Loc.SetFrench(false);

    [TestCase("fr", "French", true)]
    [TestCase("fr-FR", "", true)]
    [TestCase("", "Français", true)]
    [TestCase("en", "English", false)]
    [TestCase("de", "German", false)]
    [TestCase(null, null, false)]
    public void Language_FrenchOnlyWhenTheGameIsFrench(string code, string name, bool french) =>
        Assert.AreEqual(french, GameLanguage.IsFrenchLanguage(code, name));

    static Translator Small() => new Translator(new[]
    {
        Entry("Start", "Démarrer"),
        Entry("the target", "la cible"),
        Entry("plane change", "changement de plan"),
        Entry("brake", "freinage"),
        Entry("Land {0}", "Atterrir sur {0}"),
        Entry("Stage {#0}: {1}", "Étage {0} : {1}"),
        Entry("{=0} in {1}", "{0} dans {1}"),
        Entry("It drops {0}.", "Il emporte {0}."),
        Entry("Nothing left.", "Plus rien."),
    });

    static KeyValuePair<string, string> Entry(string english, string french) => new KeyValuePair<string, string>(english, french);

    [Test]
    public void Translator_ExactTemplatesAndCompositions()
    {
        var t = Small();
        Assert.AreEqual("Démarrer", t.Translate("Start"));
        Assert.AreEqual("DÉMARRER", t.Translate("START"), "upper-cased titles");
        Assert.AreEqual("Atterrir sur la cible", t.Translate("Land the target"), "a captured known text");
        Assert.AreEqual("Atterrir sur Duna", t.Translate("Land Duna"), "a captured value");
        Assert.AreEqual("Étage 2 : freinage", t.Translate("Stage 2: brake"));
        Assert.AreEqual("Stage two: brake", t.Translate("Stage two: brake"), "{#0} takes a number only");
        Assert.AreEqual("freinage dans 3 s", t.Translate("brake in 3 s"));
        Assert.AreEqual("sold in shops", t.Translate("sold in shops"), "{=0} takes a known text only");
        Assert.AreEqual("Démarrer\nfreinage", t.Translate("Start\nbrake"), "line by line");
        Assert.AreEqual("Démarrer · freinage", t.Translate("Start · brake"), "segment by segment");
        Assert.AreEqual("changement de plan, freinage", t.Translate("plane change, brake"), "a list of known words");
        Assert.AreEqual("Il emporte la cible. Plus rien.", t.Translate("It drops the target. Nothing left."), "a value stays in its sentence");
        Assert.AreEqual("Atterrir sur Duna. Plus rien.", t.Translate("Land Duna. Nothing left."), "a template stays in its sentence");
        Assert.AreEqual("12:00:01  Démarrer", t.Translate("12:00:01  Start"), "journal time stamp");
        Assert.AreEqual("Unknown words", t.Translate("Unknown words"), "English when there is no entry");
        Assert.AreEqual("12.5 m/s", t.Translate("12.5 m/s"));
        CollectionAssert.AreEqual(new[] { "Unknown words" }, t.Misses("Start\nUnknown words"));
    }

    [Test]
    public void Translator_CachesAndStaysBounded()
    {
        var t = Small();
        t.Translate("Land Duna");
        int computed = t.Computed;
        for (int i = 0; i < 100; i++) t.Translate("Land Duna");
        Assert.AreEqual(computed, t.Computed, "a seen string is not computed again");
        for (int i = 0; i < Translator.CacheCapacity * 2; i++) t.Translate("Land body " + i);
        Assert.LessOrEqual(t.Cached, Translator.CacheCapacity);
    }

    [Test]
    public void Table_HasNoDuplicateKey_AndKeepsThePlaceholders()
    {
        CollectionAssert.IsEmpty(Loc.French.Duplicates);
        Assert.Greater(Loc.French.Count, 1500);
    }

    [TestCase("Stage 1: 1200 m/s, pays the plane change, injection burn", "Étage 1 : 1200 m/s, pour : changement de plan, injection")]
    [TestCase("Departure: Y1, D12, 3h 05m, in 2d 3h", "Départ : A1, J12, 3h 05m, dans 2j 3h")]
    [TestCase("Recoverable · cut at T+1:23", "Récupérable · coupure à T+1:23")]
    [TestCase("Translation: refused. No RCS and no active engine: cannot dock", "Translation : impossible. Ni RCS ni moteur actif : amarrage impossible")]
    public void Table_ComposedTexts(string english, string french) => Assert.AreEqual(french, Loc.French.Translate(english));

    // ------------------------------------------------------------ the built UI

    static IEnumerable<string> ShownTexts(VisualElement root)
    {
        foreach (var e in root.Query<VisualElement>().ToList().Prepend(root))
        {
            if (e is TextElement te && te.parent?.ClassListContains("unity-text-input") != true)
                yield return te.text;   // a localised label gives its English
            if (!string.IsNullOrEmpty(e.tooltip)) yield return e.tooltip;
            if (e is DropdownField drop)
                foreach (var choice in drop.choices) yield return choice;
        }
    }

    static void Collect(VisualElement root, SortedSet<string> misses)
    {
        foreach (var text in ShownTexts(root))
        {
            if (string.IsNullOrEmpty(text)) continue;
            foreach (var miss in Loc.French.Misses(text))
                if (!SameInFrench.Contains(miss) && !Measure.IsMatch(miss)) misses.Add(miss);
        }
    }

    static void AssertNoMiss(SortedSet<string> misses) =>
        Assert.IsEmpty(misses, misses.Count + " text(s) without French:\n" + string.Join("\n", misses.Select(m => "  «" + m.Replace("\n", "\\n") + "»")));

    [Test]
    public void Coverage_IdleWindow()
    {
        var view = AppWindow.BuildView(new VisualElement(), AppTabContext.Editor(), SmallWindowMode.Reflow);
        foreach (var tab in Tabs)
        {
            view.Select(tab);
            view.Tick();
        }
        var misses = new SortedSet<string>();
        Collect(view, misses);
        AssertNoMiss(misses);
    }

    [Test]
    public void Coverage_SampleStates()
    {
        var misses = new SortedSet<string>();
        foreach (var tab in Tabs)
        {
            using var o = AppUiHarness.Open(tab, new Rect(20, 20, 1322, 731), new Vector2(1400, 805));
            Collect(o.View, misses);
            var hud = o.View.TabFor(tab)?.Hud;
            if (hud == null) continue;
            var bar = new AppHudView();
            bar.Show(hud);
            Collect(bar, misses);
        }
        var sample = new AppHudView();
        sample.Show(AppUiHarness.SampleHud());
        Collect(sample, misses);
        AssertNoMiss(misses);
    }

    [Test]
    public void Coverage_VabTools()
    {
        var view = new VabToolsView(ModIdentity.Title, "VAB tools", null, null, null, null, null, null);
        var misses = new SortedSet<string>();
        Collect(view, misses);
        view.SetFiles(new[] { "heavy trip-5.json" });
        view.SetStatus("Put a .json file in vab/imports first (Open folder), then press Refresh.");
        view.SetStatus("Exported to C:/exports/heavy trip-5.json");
        view.SetStatus("Importing heavy trip-5.json...");
        view.SetStatus("Imported as the main rocket (212 parts). Previous workspace saved to exports/before_import_20261120.json.");
        view.SetStatus("Refused: the game reports that this rocket uses parts not unlocked in this campaign. Your rocket was not changed.");
        view.SetStatus("Import failed: after 12 s the VAB shows main 3 part(s), workspace 3 part(s) in 1 assembly(ies). Your previous rocket was restored (backup: exports/a.json).");
        Collect(view, misses);
        AssertNoMiss(misses);
    }

    // In French, nothing on screen is an English text left without its translation (a plain Label or Button
    // that was never wired to the translator).
    [Test]
    public void French_EveryShownElementIsLocalised()
    {
        Loc.SetFrench(true);
        var left = new SortedSet<string>();
        foreach (var tab in Tabs)
        {
            using var o = AppUiHarness.Open(tab, new Rect(20, 20, 1322, 731), new Vector2(1400, 805));
            Unwired(o.View, left);
        }
        var vab = new VabToolsView(ModIdentity.Title, "VAB tools", null, null, null, null, null, null);
        Unwired(vab, left);
        var bar = new AppHudView();
        bar.Show(AppUiHarness.SampleHud());
        Unwired(bar, left);
        Assert.IsEmpty(left, "shown in English though the table has them:\n  " + string.Join("\n  ", left));
    }

    static void Unwired(VisualElement root, SortedSet<string> left)
    {
        foreach (var e in root.Query<VisualElement>().ToList().Prepend(root))
        {
            if (e is TextElement te && !(e is Localised.Label) && te.parent?.ClassListContains("unity-text-input") != true
                && !string.IsNullOrEmpty(te.text) && Loc.French.Translate(te.text) != te.text)
                left.Add(te.GetType().Name + " [" + string.Join(" ", te.GetClasses()) + "] «" + te.text + "»");
            if (!string.IsNullOrEmpty(e.tooltip) && Loc.French.Translate(e.tooltip) != e.tooltip)
                left.Add("tooltip «" + e.tooltip + "»");
        }
    }

    // French is longer than English: it must not clip or overlap where English does not.
    [TestCaseSource(nameof(LayoutCases))]
    public void French_FitsTheLayout(string shot)
    {
        var s = AppUiHarness.Shots.First(x => x.Name == shot);
        List<string> english;
        using (var o = AppUiHarness.Open(s))
            english = AppUiHarness.Check(o);
        Loc.SetFrench(true);
        using (var o = AppUiHarness.Open(s))
        {
            var french = AppUiHarness.Check(o);
            Assert.LessOrEqual(french.Count, english.Count, "French layout issues:\n  " + string.Join("\n  ", french));
            CollectionAssert.IsEmpty(ClippedButtons(o.Root), "button texts wider than their button");
        }
    }

    static List<string> ClippedButtons(VisualElement root) => root.Query<Localised.Label>(className: "ssa-button__label").ToList()
        .Where(l => l.parent.layout.width > 0 && l.resolvedStyle.whiteSpace != WhiteSpace.Normal)
        .Where(l => l.MeasureTextSize(l.Shown, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x
                    > l.parent.layout.width + 0.5f)
        .Select(l => l.Shown)
        .ToList();

    static IEnumerable<string> LayoutCases() => AppUiHarness.Shots.Select(s => s.Name);
}
