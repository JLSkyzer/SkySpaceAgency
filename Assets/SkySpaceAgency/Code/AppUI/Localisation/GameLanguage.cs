using System;
using I2.Loc;
using UnityEngine;

namespace SkySpaceAgency.AppUI.Localisation
{
    /// <summary>The game's language (I2 Localization, in Ksp2Redux.dll) applied to the mod's texts.</summary>
    public static class GameLanguage
    {
        static float _next;

        /// <summary>True for "fr", "fr-FR", "French", "Français".</summary>
        public static bool IsFrenchLanguage(string code, string name)
        {
            if (!string.IsNullOrEmpty(code))
                return code.Equals("fr", StringComparison.OrdinalIgnoreCase) || code.StartsWith("fr-", StringComparison.OrdinalIgnoreCase);
            return name != null && (name.StartsWith("French", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Français", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Reads the game's language, at most once a second unless forced. Keeps the current one if unreadable.</summary>
        public static void Sync(bool force = false)
        {
            float now = Time.realtimeSinceStartup;
            if (!force && now < _next) return;
            _next = now + 1;
            try { Loc.SetFrench(IsFrenchLanguage(LocalizationManager.CurrentLanguageCode, LocalizationManager.CurrentLanguage)); }
            catch (Exception) { }
        }
    }
}
