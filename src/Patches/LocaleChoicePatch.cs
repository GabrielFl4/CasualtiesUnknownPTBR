using System;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    // Confiro a escolha do jogador antes de o jogo trocar o idioma.
    [HarmonyPatch(typeof(Locale), nameof(Locale.ChangeLanguage))]
    internal static class LocaleChoicePatch
    {
        [HarmonyPrefix]
        private static bool ValidateChoice(string __0)
        {
            try { return LocaleStartup.TryBeginManualChoice(__0); }
            catch (Exception exception)
            { Plugin.Log?.LogWarning("[PTBR][Locale] Rejected unverified language choice: " + exception.Message); return false; }
        }
    }
}
