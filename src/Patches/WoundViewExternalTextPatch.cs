using System.Collections.Generic;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// No UNI-HEALTH, o alerta já vem na cena. SetCharDetails monta os dados do paciente e
    /// LayerTimerDisplay escreve o tempo.
    /// </summary>
    [HarmonyPatch]
    internal static class WoundViewExternalTextPatch
    {
        private static readonly FieldInfo? CriticalTextField =
            AccessTools.Field(typeof(WoundView), "criticalText");

        [HarmonyPatch(typeof(WoundView), "Awake")]
        [HarmonyPostfix]
        private static void LocalizeCriticalWarning(WoundView __instance)
        {
            if (!LocaleIdentity.IsActive() || __instance == null)
            {
                return;
            }

            TextMeshProUGUI? criticalText =
                CriticalTextField?.GetValue(__instance) as TextMeshProUGUI;
            if (criticalText != null)
            {
                criticalText.text = ExternalLocalization.Get(
                    "health.criticalWarning",
                    criticalText.text);
            }

            // Cada campo usa o complemento da fonte atribuída pelo jogo.
            foreach (TMP_Text label in __instance.GetComponentsInChildren<TMP_Text>(true))
            {
                PixelFontResolver.TryApplyCompatiblePixelFont(label, "UNI-HEALTH/WoundView");
            }
        }

        [HarmonyPatch(typeof(WoundView), nameof(WoundView.SetCharDetails))]
        [HarmonyPostfix]
        private static void LocalizePatientHeader(
            WoundView __instance,
            int height,
            int age,
            int id,
            int ver)
        {
            if (!LocaleIdentity.IsActive() || __instance == null)
            {
                return;
            }

            if (__instance.bodyStatText != null)
            {
                __instance.bodyStatText.text = ExternalLocalization.Format(
                    "health.patientData",
                    "{0}cm | {1}y | #{2}",
                    height,
                    age,
                    id);
            }

            if (__instance.versionText != null)
            {
                __instance.versionText.text = ExternalLocalization.Format(
                    "health.monitorVersion",
                    "UNI-HEALTH v2.0{0}",
                    ver);
            }
        }

        [HarmonyPatch(typeof(WoundView), "LayerTimerDisplay")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeTimerStates(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["   (RETURN--BASE)"] = "health.timer.returnBase",
                    ["   (ALMOST THERE)"] = "health.timer.almostThere",
                    ["      (DISABLED)"] = "health.timer.disabled",
                    ["XX:XX:XX | TRAINING"] = "health.timer.training",
                });
        }
    }
}
