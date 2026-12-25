using System;
using System.Collections.Generic;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O QoL cria o botão de ordenar e o campo de seed sem passar pelo idioma do jogo. Procuro as
    /// dicas nos próprios controles.
    /// </summary>
    internal static class QolInjectedControlLocalizationPatch
    {
        private static readonly IReadOnlyDictionary<string, string> LiteralIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Sort"] = "mods.QoLUnknown.inventorySort.name",
                ["Sorts your inventory to minimize weight use"] =
                    "mods.QoLUnknown.inventorySort.description",
                ["Seed"] = "mods.QoLUnknown.seed.name",
                ["Start a deterministic seeded run"] =
                    "mods.QoLUnknown.seed.description",
            };

        private static Type? _tooltipType;
        private static FieldInfo? _tipName;
        private static FieldInfo? _tipDescription;

        internal static void Configure(Type tooltipType)
        {
            _tooltipType = tooltipType;
            _tipName = AccessTools.Field(tooltipType, "tipName") ??
                throw new MissingFieldException(tooltipType.FullName, "tipName");
            _tipDescription = AccessTools.Field(tooltipType, "tipDesc") ??
                throw new MissingFieldException(tooltipType.FullName, "tipDesc");
        }

        internal static void ClearConfiguration()
        {
            _tooltipType = null;
            _tipName = null;
            _tipDescription = null;
        }

        private static IEnumerable<CodeInstruction> LocalizeProducerLiterals(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(instructions, LiteralIds);
        }

        private static void RefreshAfterProducer()
        {
            RefreshForCurrentLocale();
        }

        internal static void RefreshForCurrentLocale()
        {
            try
            {
                RefreshTooltips();
                RefreshSeedPlaceholder();
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR] Could not refresh QoL injected controls after the locale changed. " +
                    exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static void RefreshTooltips()
        {
            if (_tooltipType == null || _tipName == null || _tipDescription == null)
            {
                return;
            }

            foreach (UnityEngine.Object candidate in Resources.FindObjectsOfTypeAll(_tooltipType))
            {
                if (candidate is not Component tooltip)
                {
                    continue;
                }

                if (HasNamedAncestor(tooltip.transform, "sort"))
                {
                    _tipName.SetValue(
                        tooltip,
                        ExternalLocalization.Get(
                            "mods.QoLUnknown.inventorySort.name",
                            "Sort"));
                    _tipDescription.SetValue(
                        tooltip,
                        ExternalLocalization.Get(
                            "mods.QoLUnknown.inventorySort.description",
                            "Sorts your inventory to minimize weight use"));
                }
                else if (HasNamedAncestor(tooltip.transform, "SeedInput"))
                {
                    _tipName.SetValue(
                        tooltip,
                        ExternalLocalization.Get("mods.QoLUnknown.seed.name", "Seed"));
                    _tipDescription.SetValue(
                        tooltip,
                        ExternalLocalization.Get(
                            "mods.QoLUnknown.seed.description",
                            "Start a deterministic seeded run"));
                }
            }
        }

        private static void RefreshSeedPlaceholder()
        {
            string value = ExternalLocalization.Get("mods.QoLUnknown.seed.name", "Seed");
            foreach (TMP_InputField input in Resources.FindObjectsOfTypeAll<TMP_InputField>())
            {
                if (input != null && HasNamedAncestor(input.transform, "SeedInput") &&
                    input.placeholder is TMP_Text placeholder)
                {
                    placeholder.text = value;
                }
            }
        }

        private static bool HasNamedAncestor(Transform? transform, string name)
        {
            while (transform != null)
            {
                if (string.Equals(transform.name, name, StringComparison.Ordinal))
                {
                    return true;
                }
                transform = transform.parent;
            }
            return false;
        }
    }
}
