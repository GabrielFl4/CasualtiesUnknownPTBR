using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CasualtiesUnknownPTBR.Patches;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Core
{
    // Checks the extra Gunsaw 1.9 methods one module at a time.
    internal sealed partial class OptionalIntegrationInstaller
    {
        private void AddGunsaw19Modules(SupportedModDescriptor descriptor, Assembly assembly,
            string ownerRoot, List<CompatibilityModuleResult> modules, string detectedVersion = "")
        {
            // Gunsaw 1.8 never had these methods. Don't report them as missing there.
            if (!Gunsaw19LocalizationPatch.ShouldProbe19Modules(assembly, detectedVersion)) return;
            foreach (string module in Gunsaw19LocalizationPatch.Targets.Select(target => target.ModuleId).Distinct())
                modules.Add(SafelyEvaluateModule(descriptor, module, module,
                    () => InstallGunsaw19Module(descriptor, assembly, ownerRoot, module)));
        }

        private CompatibilityModuleResult InstallGunsaw19Module(SupportedModDescriptor descriptor,
            Assembly assembly, string ownerRoot, string module)
        {
            var probe = new CompatibilityProbe(assembly);
            var targets = new List<(MethodBase Target, MethodInfo? Prefix, MethodInfo? Transpiler)>();
            foreach (OptionalPatchTarget target in Gunsaw19LocalizationPatch.Targets.Where(item => item.ModuleId == module))
            {
                MethodBase? producer = probe.Producer(target);
                MethodInfo? prefix = target.Prefix == null ? null : probe.PatchMethod(typeof(Gunsaw19LocalizationPatch), target.Prefix);
                MethodInfo? transpiler = target.Transpiler == null ? null : probe.PatchMethod(typeof(Gunsaw19LocalizationPatch), target.Transpiler);
                if (producer != null) targets.Add((producer, prefix, transpiler));
            }
            FieldInfo? speciesName = null;
            FieldInfo? presets = null;
            if (module == "BaronInfoDetails")
            {
                Type? species = probe.Type("GunsawGenetics.SpeciesData");
                speciesName = probe.Field(species, "Name");
                FieldInfo? abilities = probe.Field(species, "AbilityEntries");
                Type? entry = probe.Type("GunsawGenetics.AbilityEntry");
                FieldInfo? header = probe.Field(entry, "Header");
                FieldInfo? description = probe.Field(entry, "Description");
                Type? effects = probe.Type("GunsawGenetics.TextEffectPresets");
                presets = probe.Field(effects, "All");
                FieldInfo? horns = probe.Field(probe.Type("GunsawGenetics.SpeciesAbilityManager"), "BaronHornsBroken");
                probe.Require(speciesName?.FieldType == typeof(string) && header?.FieldType == typeof(string) &&
                    description?.FieldType == typeof(string) && abilities?.FieldType.GetElementType() == entry,
                    "Baron native ability entries retain header and description fields");
                probe.Require(presets?.IsStatic == true && typeof(IDictionary).IsAssignableFrom(presets.FieldType), "TextEffectPresets.All dictionary");
                probe.Require(horns?.IsStatic == true && horns.FieldType == typeof(int), "Baron 1.9 horn state");
                probe.Method(probe.Type("GunsawGenetics.SpeciesInfoPanel"), "RebuildContent", Type.EmptyTypes);
                probe.Method(probe.Type("GunsawGenetics.Localization"), "Get", new[] { typeof(string), typeof(string) });
            }
            if (module == "SettingsSearch")
                probe.Method(typeof(Locale), "GetOther", new[] { typeof(string) }, "Settings title uses Locale.GetOther(String)");

            return InstallModule(descriptor, module, module, probe, ownerRoot, harmony =>
            {
                if (module == "BaronInfoDetails")
                    Gunsaw19LocalizationPatch.ConfigureBaronDetails(speciesName!, (IDictionary)presets!.GetValue(null)!);
                int patched = 0;
                foreach (var target in targets)
                    patched += PatchIfMissing(harmony, target.Target, prefix: target.Prefix, transpiler: target.Transpiler);
                if (module == "ExpandedSettings") ((MethodInfo)targets[0].Target).Invoke(null, null);
                return patched;
            }, module == "SettingsSearch" ? Gunsaw19LocalizationPatch.ClearSearch :
                module == "BaronInfoDetails" ? Gunsaw19LocalizationPatch.ClearBaronDetails : (Action?)null);
        }
    }
}
