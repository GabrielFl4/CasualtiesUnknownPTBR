using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Patches
{
    // Aplico o complemento antes de o TMP ler o texto e restauro os glifos quando ele reconstrói a
    // tabela. Os campos antigos usam Text.
    [HarmonyPatch]
    internal static class FamilyTypographyPatch
    {
        [HarmonyPatch(typeof(TMP_FontAsset), nameof(TMP_FontAsset.ReadFontAssetDefinition))]
        [HarmonyPostfix]
        private static void RefreshOverrides(TMP_FontAsset __instance) => FamilyTypography.RestoreOverrides(__instance);

        [HarmonyPatch(typeof(TMP_Text), "ParseInputText")]
        [HarmonyPrefix]
        private static void PrepareText(TMP_Text __instance)
        {
            if (LocaleIdentity.IsActive()) FamilyTypography.Attach(__instance.font);
        }

        [HarmonyPatch(typeof(Text), "OnEnable")]
        [HarmonyPostfix]
        private static void PrepareLegacyText(Text __instance)
        {
            if (LocaleIdentity.IsActive()) LegacyTypography.Apply(__instance);
        }

        [HarmonyPatch(typeof(Text), nameof(Text.font), MethodType.Setter)]
        [HarmonyPostfix]
        private static void PrepareLegacyFont(Text __instance)
        {
            if (LocaleIdentity.IsActive()) LegacyTypography.Apply(__instance);
        }
    }
}
