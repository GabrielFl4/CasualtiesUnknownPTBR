using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>Traduzo os quatro rótulos do HUD que a cena carrega sem UILocalizer.</summary>
    [HarmonyPatch(typeof(PlayerCamera), "Start")]
    internal static class PlayerCameraStaticTextPatch
    {
        [HarmonyPostfix]
        private static void LocalizeSerializedHud(PlayerCamera __instance)
        {
            if (__instance == null || __instance.mainCanvas == null)
            {
                return;
            }

            UnityEngine.Transform root = __instance.mainCanvas.transform;
            StaticTextPatchUtility.Set(root, "Image/Speed (1)", "hud.timeScale");
            StaticTextPatchUtility.Set(root, "MainView/Status1", "hud.status.label");
            StaticTextPatchUtility.Set(root, "MainView/Status2", "hud.status.ok");
            StaticTextPatchUtility.Set(root, "Consciousness/Text", "hud.unconscious.sleeping");
        }
    }
}
