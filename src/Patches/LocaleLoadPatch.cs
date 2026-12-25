using System;
using HarmonyLib;
using CasualtiesUnknownPTBR.Welcome;
using CasualtiesUnknownPTBR.Compatibility;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Confiro o idioma antes de carregar e atualizo a tela quando o jogo confirma a troca.
    /// </summary>
    [HarmonyPatch(typeof(Locale), nameof(Locale.LoadLanguage))]
    internal static class LocaleLoadPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool ValidateRequestedLanguage() => Core.LocaleStartup.BeforeNativeLoad();

        // O CUCoreLib 1.0.3 aplica o inglês e depois o idioma ativo. Espero as duas escritas.
        [HarmonyPostfix]
        [HarmonyAfter("net.cucorelib")]
        [HarmonyPriority(Priority.Last)]
        private static void ApplyRegisteredModTranslations()
        {
            Core.LocaleStartup.ConfirmLoaded();
            RefreshForCurrentLocale();
        }

        internal static void RefreshForCurrentLocale()
        {
            if (!Core.LocaleStartup.IsReady) return;
            Refresh("Nomes", Core.CharacterNames.Refresh);
            Core.AquaPixelFontProvider.RefreshDiscovery();
            Refresh("Tipografia", Core.FamilyTypography.Refresh);
            Refresh("Console", ConsoleLocalizationPatch.RefreshForCurrentLocale);
            Refresh("Discord", DiscordRichPresencePatch.RefreshPresence);
            Refresh("Welcome", AquaWelcomeController.RefreshForCurrentLocale);
            Refresh("Compatibility", AquaCompatibilityController.RefreshForCurrentLocale);
        }

        internal static void Refresh(string name, Action action)
        {
            try { action(); }
            catch (Exception exception)
            { Plugin.Log?.LogWarning("[PTBR][Locale] " + name + " refresh failed: " + exception.Message); }
        }
    }
}
