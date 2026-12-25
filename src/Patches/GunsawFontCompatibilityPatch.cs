using CasualtiesUnknownPTBR.Core;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>Só ajusto as fontes que o resolver reconhece dentro do SpeciesPickerUI do Gunsaw.</summary>
    internal static class GunsawFontCompatibilityPatch
    {
        private static void ApplyPixelFontToPicker(object __instance)
        {
            if (!LocaleIdentity.IsActive() || !(__instance is Component component))
            {
                return;
            }

            foreach (TMP_Text label in component.GetComponentsInChildren<TMP_Text>(true))
            {
                PixelFontResolver.TryApplyCompatiblePixelFont(
                    label,
                    "Gunsaw Genetics/SpeciesPickerUI");
            }
        }
    }
}
