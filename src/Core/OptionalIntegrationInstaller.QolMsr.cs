using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CasualtiesUnknownPTBR.Patches;

namespace CasualtiesUnknownPTBR.Core
{
    // Instalo cada grupo de telas do QoL e do Multiplayer
    // Sprite Replacer pelos métodos declarados no catálogo.
    internal sealed partial class OptionalIntegrationInstaller
    {
        private ModCompatibilitySnapshot EvaluateMultiplayerSprite(
            SupportedModDescriptor descriptor, string version, Assembly assembly, string ownerRoot)
        {
            var modules = new List<CompatibilityModuleResult>();
            foreach (string module in descriptor.ModuleIds)
                modules.Add(SafelyEvaluateModule(descriptor, module, module, () =>
                    InstallQolMsrModule(descriptor, assembly, ownerRoot, module, false)));
            return ModCompatibilitySnapshot.Create(descriptor, version, modules);
        }

        private void AddQolSettingsModules(SupportedModDescriptor descriptor, Assembly assembly,
            string ownerRoot, List<CompatibilityModuleResult> modules)
        {
            foreach (string module in QolSettingsLocalizationPatch.Targets.Select(target => target.ModuleId).Distinct())
                modules.Add(SafelyEvaluateModule(descriptor, module, module, () =>
                    InstallQolMsrModule(descriptor, assembly, ownerRoot, module, true)));
        }

        private CompatibilityModuleResult InstallQolMsrModule(SupportedModDescriptor descriptor,
            Assembly assembly, string ownerRoot, string module, bool qol)
        {
            Type patch = qol ? typeof(QolSettingsLocalizationPatch) : typeof(MultiplayerSpriteLocalizationPatch);
            var targets = (qol ? QolSettingsLocalizationPatch.Targets : MultiplayerSpriteLocalizationPatch.Targets)
                .Where(target => target.ModuleId == module).ToArray();
            var probe = new CompatibilityProbe(assembly);
            probe.Require(targets.Length != 0, "Declared producers for " + module);
            var resolved = new List<(MethodBase Target, MethodInfo? Prefix, MethodInfo? Postfix, MethodInfo? Transpiler)>();
            foreach (var target in targets)
            {
                MethodBase? method = probe.Producer(target);
                if (target.Transpiler == "BindDisplayCalls" && method != null)
                    probe.Require(ManagedMethodReferences.Read(method).Any(reference =>
                        (reference.Opcode == System.Reflection.Emit.OpCodes.Call || reference.Opcode == System.Reflection.Emit.OpCodes.Callvirt ||
                         reference.Opcode == System.Reflection.Emit.OpCodes.Stfld) && ProducerUiTranspiler.Sink(reference.Member) != null),
                        target.Capability + " contains a supported display call site");
                MethodInfo? prefix = target.Prefix == null ? null : probe.PatchMethod(patch, target.Prefix);
                MethodInfo? postfix = target.Postfix == null ? null : probe.PatchMethod(patch, target.Postfix);
                MethodInfo? transpiler = target.Transpiler == null ? null : probe.PatchMethod(patch, target.Transpiler);
                resolved.Add((method!, prefix, postfix, transpiler));
            }
            if (qol) QolSettingsLocalizationPatch.ProbeModule(module, probe);
            else MultiplayerSpriteLocalizationPatch.ProbeModule(module, probe);
            return InstallModule(descriptor, module, module, probe, ownerRoot, harmony =>
            {
                if (qol) QolSettingsLocalizationPatch.ConfigureModule(module, assembly);
                else MultiplayerSpriteLocalizationPatch.ConfigureModule(module, assembly);
                int patched = 0;
                foreach (var target in resolved)
                    patched += PatchIfMissing(harmony, target.Target, target.Prefix, target.Postfix, target.Transpiler);
                if (qol) QolSettingsLocalizationPatch.ActivateModule(module);
                else MultiplayerSpriteLocalizationPatch.ActivateModule(module);
                return patched;
            }, () =>
            {
                if (qol) QolSettingsLocalizationPatch.ClearModule(module);
                else MultiplayerSpriteLocalizationPatch.ClearModule(module);
            });
        }
    }
}
