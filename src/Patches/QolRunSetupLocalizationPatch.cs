using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O jogo saiu do beta e perdeu o banner. As chamadas do QoL ainda podem passar por aqui sem
    /// alterar a tela.
    /// </summary>
    internal static class QolBetaBannerPatch
    {
        private static bool _installed;

        internal static void MarkInstalledAndRefresh()
        {
            _installed = true;
            RefreshForCurrentLocale();
        }

        internal static void ClearInstalled()
        {
            _installed = false;
        }

        private static void LocalizeModdedBanner()
        {
            RefreshForCurrentLocale();
        }

        internal static void RefreshForCurrentLocale()
        {
            if (!_installed)
            {
                return;
            }
        }
    }

    /// <summary>
    /// Traduzo os rótulos dos presets do QoL sem mudar os nomes que o jogo salva no PlayerPrefs.
    /// </summary>
    internal static class QolRunSetupLocalizationPatch
    {
        private static IEnumerable<CodeInstruction> LocalizeRunSetupLabels(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["Custom settings"] = "mods.QoLUnknown.customSettings.title",
                    ["Type to rename"] = "mods.QoLUnknown.customSettings.renamePlaceholder",
                    ["Custom Setting "] = "mods.QoLUnknown.customSettings.presetPrefix",
                    ["Custom Settings Preset {0}"] = "mods.QoLUnknown.customSettings.presetTooltip",
                    ["Right click to delete"] = "mods.QoLUnknown.customSettings.deleteTooltip",
                });
        }
    }
}
