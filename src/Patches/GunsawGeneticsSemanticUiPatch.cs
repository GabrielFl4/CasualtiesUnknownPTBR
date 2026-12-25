using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// No Gunsaw 1.7.0 não existe RefreshForSpecies.
    /// O seletor precisa funcionar mesmo sem o painel do UNI-HEALTH.
    /// </summary>
    internal static class GunsawGeneticsSemanticUiPatch
    {
        // Pro seletor, bastam o nome, os traços e os métodos que leem e atualizam esses textos.
        private sealed class PickerConfiguration
        {
            public MethodInfo NativeGet = null!;
            public Type PickerType = null!;
            public MethodInfo PickerRefresh = null!;
            public FieldInfo SpeciesName = null!;
            public FieldInfo SpeciesTraits = null!;
        }

        // O painel de espécie também precisa do construtor de cada habilidade pra refazer a lista.
        private sealed class SpeciesInfoConfiguration
        {
            public MethodInfo NativeGet = null!;
            public Type PanelType = null!;
            public FieldInfo PanelData = null!;
            public MethodInfo PanelRefreshForSpecies = null!;
            public FieldInfo SpeciesName = null!;
            public FieldInfo SpeciesTraits = null!;
            public FieldInfo AbilityEntries = null!;
            public Type AbilityEntryType = null!;
            public ConstructorInfo AbilityEntryConstructor = null!;
        }

        // Guardo o array de habilidades do painel pra restaurar o original ao trocar de idioma.
        private sealed class AbilityEntriesState
        {
            public FieldInfo AbilityEntries = null!;
            public object Data = null!;
            public Array Original = null!;
        }

        private static PickerConfiguration? _picker;
        private static SpeciesInfoConfiguration? _speciesInfo;

        internal static void ConfigurePicker(
            MethodInfo nativeGet,
            Type pickerType,
            MethodInfo pickerRefresh,
            FieldInfo speciesName,
            FieldInfo speciesTraits)
        {
            _picker = new PickerConfiguration
            {
                NativeGet = nativeGet,
                PickerType = pickerType,
                PickerRefresh = pickerRefresh,
                SpeciesName = speciesName,
                SpeciesTraits = speciesTraits,
            };
        }

        internal static void ConfigureSpeciesInfo(
            MethodInfo nativeGet,
            Type panelType,
            FieldInfo panelData,
            MethodInfo panelRefreshForSpecies,
            FieldInfo speciesName,
            FieldInfo speciesTraits,
            FieldInfo abilityEntries,
            Type abilityEntryType,
            ConstructorInfo abilityEntryConstructor)
        {
            _speciesInfo = new SpeciesInfoConfiguration
            {
                NativeGet = nativeGet,
                PanelType = panelType,
                PanelData = panelData,
                PanelRefreshForSpecies = panelRefreshForSpecies,
                SpeciesName = speciesName,
                SpeciesTraits = speciesTraits,
                AbilityEntries = abilityEntries,
                AbilityEntryType = abilityEntryType,
                AbilityEntryConstructor = abilityEntryConstructor,
            };
        }

        internal static void Configure(
            MethodInfo nativeGet,
            Type pickerType,
            MethodInfo pickerRefresh,
            Type panelType,
            FieldInfo panelData,
            MethodInfo panelRefreshForSpecies,
            FieldInfo speciesName,
            FieldInfo speciesTraits,
            FieldInfo abilityEntries,
            Type abilityEntryType,
            ConstructorInfo abilityEntryConstructor)
        {
            ConfigurePicker(
                nativeGet,
                pickerType,
                pickerRefresh,
                speciesName,
                speciesTraits);
            ConfigureSpeciesInfo(
                nativeGet,
                panelType,
                panelData,
                panelRefreshForSpecies,
                speciesName,
                speciesTraits,
                abilityEntries,
                abilityEntryType,
                abilityEntryConstructor);
        }

        internal static void ClearPickerConfiguration()
        {
            _picker = null;
        }

        internal static void ClearSpeciesInfoConfiguration()
        {
            _speciesInfo = null;
        }

        private static IEnumerable<CodeInstruction> UseLocalizedPickerTraits(
            IEnumerable<CodeInstruction> instructions)
        {
            PickerConfiguration? configuration = _picker;
            MethodInfo helper = AccessTools.Method(
                typeof(GunsawGeneticsSemanticUiPatch),
                nameof(GetLocalizedPickerTraits));
            foreach (CodeInstruction instruction in instructions)
            {
                if (configuration != null &&
                    instruction.opcode == OpCodes.Ldfld &&
                    Equals(instruction.operand, configuration.SpeciesTraits))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = helper;
                }
                yield return instruction;
            }
        }

        private static string GetLocalizedPickerTraits(object speciesData)
        {
            PickerConfiguration? configuration = _picker;
            return configuration == null
                ? string.Empty
                : GetLocalizedTraits(
                    speciesData,
                    configuration.NativeGet,
                    configuration.SpeciesName,
                    configuration.SpeciesTraits);
        }

        private static string GetLocalizedTraits(
            object speciesData,
            MethodInfo nativeGet,
            FieldInfo speciesName,
            FieldInfo speciesTraits)
        {
            string fallback = speciesTraits.GetValue(speciesData) as string ?? string.Empty;
            if (!LocaleIdentity.IsActive())
            {
                return fallback;
            }

            string name = speciesName.GetValue(speciesData) as string ?? string.Empty;
            string key = "species_" + name.ToLowerInvariant() + "_traits";
            return nativeGet.Invoke(null, new object[] { key, fallback }) as string ?? fallback;
        }

        private static void ReplaceInfoEntries(object __instance, out AbilityEntriesState? __state)
        {
            __state = null;
            SpeciesInfoConfiguration? configuration = _speciesInfo;
            if (!LocaleIdentity.IsActive() || configuration == null)
            {
                return;
            }

            try
            {
                object? data = configuration.PanelData.GetValue(__instance);
                if (data == null || configuration.AbilityEntries.GetValue(data) is not Array original)
                {
                    return;
                }

                if (Gunsaw19LocalizationPatch.PreserveNativeBaronEntries(data))
                {
                    return;
                }

                string traits = GetLocalizedTraits(
                    data,
                    configuration.NativeGet,
                    configuration.SpeciesName,
                    configuration.SpeciesTraits);
                string[] lines = traits.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                var entries = new List<object>();
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0)
                    {
                        continue;
                    }

                    int separator = line.IndexOf(" - ", StringComparison.Ordinal);
                    string header = separator >= 0 ? line.Substring(0, separator) : line;
                    string description = separator >= 0 ? line.Substring(separator + 3) : string.Empty;
                    header = header.Trim().TrimStart('[').TrimEnd(']');
                    entries.Add(configuration.AbilityEntryConstructor.Invoke(
                        new object[] { header, new[] { description } }));
                }

                if (entries.Count == 0)
                {
                    return;
                }

                Array localized = Array.CreateInstance(configuration.AbilityEntryType, entries.Count);
                for (int index = 0; index < entries.Count; index++)
                {
                    localized.SetValue(entries[index], index);
                }

                __state = new AbilityEntriesState
                {
                    AbilityEntries = configuration.AbilityEntries,
                    Data = data,
                    Original = original,
                };
                configuration.AbilityEntries.SetValue(data, localized);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR] Gunsaw species information refresh failed: " +
                    exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static void RestoreInfoEntries(AbilityEntriesState? __state)
        {
            if (__state != null)
            {
                __state.AbilityEntries.SetValue(__state.Data, __state.Original);
            }
        }

        internal static void RefreshForCurrentLocale()
        {
            RefreshPicker();
            RefreshSpeciesInfo();
        }

        private static void RefreshPicker()
        {
            PickerConfiguration? configuration = _picker;
            if (configuration == null)
            {
                return;
            }

            try
            {
                foreach (UnityEngine.Object picker in
                    Resources.FindObjectsOfTypeAll(configuration.PickerType))
                {
                    if (picker != null)
                    {
                        configuration.PickerRefresh.Invoke(picker, null);
                    }
                }
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR] Gunsaw species picker refresh failed: " +
                    exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static void RefreshSpeciesInfo()
        {
            SpeciesInfoConfiguration? configuration = _speciesInfo;
            if (configuration == null)
            {
                return;
            }

            try
            {
                foreach (UnityEngine.Object panel in
                    Resources.FindObjectsOfTypeAll(configuration.PanelType))
                {
                    object? data = panel != null ? configuration.PanelData.GetValue(panel) : null;
                    string? name = data != null
                        ? configuration.SpeciesName.GetValue(data) as string
                        : null;
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        configuration.PanelRefreshForSpecies.Invoke(panel, new object[] { name });
                    }
                }
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR] Gunsaw species information refresh failed: " +
                    exception.GetType().Name + ": " + exception.Message);
            }
        }
    }
}
