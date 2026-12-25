using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O título da pausa ficou sem UILocalizer. Uso a referência que o PauseHandler já tem.
    /// </summary>
    [HarmonyPatch(typeof(PauseHandler), "Start")]
    internal static class PauseTitlePatch
    {
        [HarmonyPostfix]
        private static void LocalizePauseTitle(PauseHandler __instance)
        {
            if (LocaleIdentity.IsActive() && __instance?.pauseText != null)
            {
                __instance.pauseText.text = ExternalLocalization.Get("pause.title", __instance.pauseText.text);
            }
        }
    }
}
