using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>Traduzo os créditos e os avisos que já vêm na cena PreGen.</summary>
    [HarmonyPatch(typeof(PreRunScript), "Start")]
    internal static class MainMenuExternalTextPatch
    {
        [HarmonyPostfix]
        private static void LocalizeSerializedMainMenu(PreRunScript __instance)
        {
            if (__instance == null || __instance.mainCanvas == null)
            {
                return;
            }

            UnityEngine.Transform root = __instance.mainCanvas.transform;
            StaticTextPatchUtility.Set(root, "Credits/Oro", "main.credits.publisher");
            StaticTextPatchUtility.Set(root, "Credits/Wick", "main.credits.additionalArt");
            StaticTextPatchUtility.Set(root, "Credits/Taco", "main.credits.menuArt");
            StaticTextPatchUtility.Set(root, "Credits/Orsoniks", "main.credits.developer");
            StaticTextPatchUtility.Set(root, "Credits/Community", "main.credits.community");
            StaticTextPatchUtility.Set(root, "Credits/Taco (1)", "main.credits.steamArt");
            StaticTextPatchUtility.Set(root, "Credits/Taco (2)", "main.credits.bonusThanks");
            StaticTextPatchUtility.Set(root, "Credits/Wick (1)", "main.credits.creativeAssistance");
            StaticTextPatchUtility.Set(root, "VersionWarning/Text (TMP)", "main.versionWarning.title");
            StaticTextPatchUtility.Set(root, "VersionWarning/Text (TMP) (1)", "main.versionWarning.body");
            StaticTextPatchUtility.Set(root, "LANGWARNING", "main.languageLoadFailure");
        }
    }
}
