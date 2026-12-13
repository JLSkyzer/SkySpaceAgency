using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace SkySpaceAgency.AppUI.Localisation
{
    /// <summary>A view element whose shown text depends on the language.</summary>
    public interface ILocalized
    {
        /// <summary>Shows its text again in the current language.</summary>
        void Relocalise();
    }

    /// <summary>
    /// The language of what the player reads. English until the game says French (GameLanguage), so the
    /// tests and anything built without the game stay in English. Logs never go through here.
    /// </summary>
    public static class Loc
    {
        static Translator _french;
        static readonly ConditionalWeakTable<VisualElement, string> Tips = new ConditionalWeakTable<VisualElement, string>();

        public static bool IsFrench { get; private set; }

        /// <summary>Changes with the language: a window compares it to know when to relocalise.</summary>
        public static int Version { get; private set; }

        public static Translator French => _french ??= new Translator(FrenchTable.Entries());

        public static void SetFrench(bool french)
        {
            if (french == IsFrench) return;
            IsFrench = french;
            Version++;
        }

        /// <summary>The text as the player reads it.</summary>
        public static string Tr(string english)
        {
            if (!IsFrench) return english;
            try { return French.Translate(english); }
            catch (Exception) { return english; }
        }

        /// <summary>Sets a tooltip from its English text (instead of `element.tooltip = …`).</summary>
        public static void SetTip(this VisualElement element, string english)
        {
            if (element == null) return;
            if (!Tips.TryGetValue(element, out var old) || old != english)
            {
                Tips.Remove(element);
                if (english != null) Tips.Add(element, english);
            }
            string shown = Tr(english) ?? "";
            if (element.tooltip != shown) element.tooltip = shown;
        }

        /// <summary>The English text of a tooltip set by SetTip (null when there is none).</summary>
        public static string TipSource(VisualElement element) =>
            element != null && Tips.TryGetValue(element, out var english) ? english : null;

        /// <summary>Shows every text under a root again, after a language change.</summary>
        public static void Relocalise(VisualElement root)
        {
            if (root == null) return;
            var all = new List<VisualElement>();
            root.Query<VisualElement>().ToList(all);
            foreach (var e in all)
            {
                if (e is ILocalized localized) localized.Relocalise();
                if (Tips.TryGetValue(e, out var english)) e.tooltip = Tr(english);
            }
        }
    }

    /// <summary>The localised form of a UI Toolkit label.</summary>
    public static class Localised
    {
        /// <summary>
        /// A label that keeps the English text it is given and draws its translation: `text` reads and
        /// writes English, so the code that compares a label's text does not change, and `Shown` is what
        /// the player sees. Named Label on purpose: the USS "Label" selectors match the exact type name.
        /// </summary>
        public class Label : UnityEngine.UIElements.Label, ILocalized
        {
            string _english;
            int _version = -1;

            public Label() { }
            public Label(string english) { text = english; }

            public override string text
            {
                get => _english ?? base.text;
                set
                {
                    if (_version == Loc.Version && string.Equals(_english, value, StringComparison.Ordinal)) return;
                    _english = value;
                    _version = Loc.Version;
                    base.text = Loc.Tr(value);
                }
            }

            /// <summary>The text on screen.</summary>
            public string Shown => base.text;

            public void Relocalise() => text = _english;
        }
    }
}
