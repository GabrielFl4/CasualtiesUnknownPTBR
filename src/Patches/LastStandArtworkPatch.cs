using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Patches
{
    // Só preparo a arte do Last Stand se o painel ainda tiver as três imagens originais.
    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.LastStandSequence))]
    internal static class LastStandArtworkPatch
    {
        [HarmonyPostfix]
        private static void PreparePanel(PlayerCamera __instance)
        {
            var panel = __instance.lastStandPanel;
            if (!panel || __instance.lastStandImages?.Length != 3 || !panel.TryGetComponent<Image>(out var image))
                return;

            if (!panel.TryGetComponent<LastStandArtwork>(out var artwork))
                artwork = panel.AddComponent<LastStandArtwork>();
            artwork.Begin(image, __instance.lastStandImages);
        }
    }
}
