using System;
using System.Collections;
using System.Collections.Generic;
using CasualtiesUnknownPTBR.Audit;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Mantém a família do relatório e ajusta as 14 linhas de dados em português.
    /// </summary>
    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.EndSequence))]
    internal static class EndingReportFontPatch
    {
        internal const int DataLabelCount = 14;
        internal const float MinimumFontSize = 24f;
        internal const float MaximumFontSize = 30f;
        private const string LiberationFontName = "LiberationSans SDF";
        private const string LiberationResourcePath = "Fonts & Materials/LiberationSans SDF";
        private static TMP_FontAsset? _liberationFallback;
        private static bool _missingPixelFontLogged;

        [HarmonyPrefix]
        private static void ConfigurePortugueseReport(PlayerCamera __instance)
        {
            if (!LocaleIdentity.IsActive() || __instance == null || __instance.deathStats == null)
            {
                return;
            }

            var labels = new List<TMP_Text>();
            int count = Math.Min(DataLabelCount, __instance.deathStats.childCount);
            for (int index = 0; index < count; index++)
            {
                TMP_Text? label = __instance.deathStats.GetChild(index).GetComponent<TMP_Text>();
                if (label == null)
                {
                    continue;
                }

                labels.Add(label);
                bool pixelApplied = PixelFontResolver.TryApplyCompatiblePixelFont(
                    label,
                    "Ending Report");
                if (!pixelApplied && !PixelFontResolver.HasCompleteCoverage(label.font))
                {
                    AddLiberationAsLastResort(label);
                }

                label.enableAutoSizing = true;
                label.fontSizeMin = MinimumFontSize;
                label.fontSizeMax = MaximumFontSize;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Truncate;
            }

            __instance.StartCoroutine(ProbeLayoutAfterRendering(labels));
        }

        /// <summary>
        /// Espero a corrotina preencher os valores pra medir o que ficou cortado. FontDiagnostics
        /// mostra os detalhes de cada linha.
        /// </summary>
        private static IEnumerator ProbeLayoutAfterRendering(IReadOnlyList<TMP_Text> labels)
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            int overflowing = 0;
            foreach (TMP_Text label in labels)
            {
                if (label == null)
                {
                    continue;
                }
                label.ForceMeshUpdate();
                if (label.isTextOverflowing)
                {
                    overflowing++;
                    Plugin.Log?.LogWarning(
                        $"[PTBR] Ending Report field '{label.name}' still overflows. " +
                        $"Text='{label.text}' preferred={label.preferredWidth:0.##}x{label.preferredHeight:0.##} " +
                        $"rect={label.rectTransform.rect.width:0.##}x{label.rectTransform.rect.height:0.##}, " +
                        $"font={label.font?.name} size={label.fontSize:0.##}");
                }
            }

            if (FontDiagnosticsService.Enabled)
            {
                Plugin.Log?.LogInfo(
                    $"[PTBR] Ending Report checked {labels.Count} fields. " +
                    $"{overflowing} overflow. Return and Copy were not changed.");
            }
        }

        private static void AddLiberationAsLastResort(TMP_Text label)
        {
            TMP_FontAsset? fallback = FindLiberationFallback();
            if (fallback == null)
            {
                if (!_missingPixelFontLogged)
                {
                    _missingPixelFontLogged = true;
                    Plugin.Log?.LogWarning(
                        "[PTBR] Ending Report could not find a complete pixel font or LiberationSans SDF");
                }
                return;
            }

            if (label.font == null)
            {
                label.font = fallback;
                label.fontSharedMaterial = fallback.material;
                return;
            }

            List<TMP_FontAsset> fallbacks = label.font.fallbackFontAssetTable ??
                new List<TMP_FontAsset>();
            if (!fallbacks.Contains(fallback))
            {
                fallbacks.Add(fallback);
                label.font.fallbackFontAssetTable = fallbacks;
            }
        }

        private static TMP_FontAsset? FindLiberationFallback()
        {
            if (_liberationFallback != null)
            {
                return _liberationFallback;
            }

            TMP_FontAsset loaded = Resources.Load<TMP_FontAsset>(LiberationResourcePath);
            if (loaded != null && loaded.HasCharacters(PixelFontResolver.PortugueseGlyphs))
            {
                _liberationFallback = loaded;
                return loaded;
            }

            foreach (TMP_FontAsset candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (candidate != null &&
                    string.Equals(candidate.name, LiberationFontName, StringComparison.Ordinal) &&
                    candidate.HasCharacters(PixelFontResolver.PortugueseGlyphs))
                {
                    _liberationFallback = candidate;
                    break;
                }
            }
            return _liberationFallback;
        }
    }
}
