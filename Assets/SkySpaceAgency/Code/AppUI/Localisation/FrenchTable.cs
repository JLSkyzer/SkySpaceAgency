using System.Collections.Generic;

namespace SkySpaceAgency.AppUI.Localisation
{
    /// <summary>
    /// The French of the mod's texts: the English string as written in the code is the key. An entry with
    /// {0}, {1}... is a template (Translator). One file per part of the mod. A text missing here is shown
    /// in English; FrenchCoverageTests lists what the built window shows without a translation.
    /// Proper names (SkySpaceAgency, Redux, K2-D2, bodies spelt the same), units and keys stay as they are.
    /// </summary>
    static partial class FrenchTable
    {
        delegate void Add(string english, string french);

        public static List<KeyValuePair<string, string>> Entries()
        {
            var list = new List<KeyValuePair<string, string>>(2048);
            Add t = (english, french) => list.Add(new KeyValuePair<string, string>(english, french));
            Window(t);
            Settings(t);
            Land(t);
            LandPilot(t);
            Lift(t);
            LiftReturn(t);
            OrbitAndNodes(t);
            Rendezvous(t);
            Transfer(t);
            Return(t);
            Vab(t);
            Reasons(t);
            return list;
        }
    }
}
