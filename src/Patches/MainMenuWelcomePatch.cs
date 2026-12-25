using CasualtiesUnknownPTBR.Welcome;
using CasualtiesUnknownPTBR.Compatibility;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Espero o menu iniciar pra saber se o aviso de idioma vai ocupar a tela antes das boas-vindas.
    /// </summary>
    [HarmonyPatch(typeof(PreRunScript), "Start")]
    internal static class MainMenuWelcomePatch
    {
        [HarmonyPostfix]
        private static void AttachWelcome(PreRunScript __instance)
        {
            try
            {
                Core.LocaleStartup.ConfirmLoaded();
                bool languageWarning = Core.LocaleStartup.ShowMenuStatus(__instance.mainCanvas);
                AquaWelcomeMenuButton.Attach(__instance);
                if (!languageWarning) AquaWelcomeController.TryAttach(__instance);
                AquaCompatibilityController.TryAttach(__instance, languageWarning);
            }
            catch (System.Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR][Welcome] Could not attach the menu controller. " +
                    exception.GetType().Name + ": " + exception.Message);
            }
        }
    }
}
