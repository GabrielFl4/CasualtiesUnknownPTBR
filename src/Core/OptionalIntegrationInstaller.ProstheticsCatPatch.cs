using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CasualtiesUnknownPTBR.Patches;

namespace CasualtiesUnknownPTBR.Core
{
    // Reaplico as traduções do Prosthetics e do CatPatch nas
    // telas que já estavam abertas quando o Aqua iniciou.
    internal sealed partial class OptionalIntegrationInstaller
    {
        private ModCompatibilitySnapshot EvaluateProstheticsCatPatch(
            SupportedModDescriptor descriptor, string detectedVersion, Assembly assembly, string ownerRoot)
        {
            bool prosthetics = descriptor.Guid == ProstheticsGuid;
            Type patchType = prosthetics ? typeof(ProstheticsLocalizationPatch) : typeof(CatPatchLocalizationPatch);
            IReadOnlyList<OptionalPatchTarget> targets = prosthetics
                ? ProstheticsLocalizationPatch.Targets : CatPatchLocalizationPatch.Targets;
            Action<string> configure = moduleId =>
            {
                Action reapply = () => Plugin.Translations?.ReapplyForMod(descriptor.Guid);
                if (prosthetics) ProstheticsLocalizationPatch.ConfigureModule(moduleId, assembly, reapply, _warning);
                else CatPatchLocalizationPatch.ConfigureModule(moduleId, assembly, reapply, _warning);
            };
            Action<string> clear = moduleId =>
            {
                if (prosthetics) ProstheticsLocalizationPatch.ClearModule(moduleId);
                else CatPatchLocalizationPatch.ClearModule(moduleId);
            };

            var modules = new List<CompatibilityModuleResult>();
            foreach (string moduleId in descriptor.ModuleIds)
            {
                modules.Add(SafelyEvaluateModule(descriptor, moduleId, moduleId, () =>
                    InstallDeclaredProducerModule(descriptor, assembly, ownerRoot,
                        moduleId, patchType, targets, configure, clear)));
            }

            // O mod pode ter preenchido Language no Awake,
            // antes de eu instalar os patches de interface.
            try
            {
                Plugin.Translations?.ReapplyForMod(descriptor.Guid);
                if (prosthetics) ProstheticsLocalizationPatch.RefreshForLocaleChange();
                else CatPatchLocalizationPatch.RefreshForLocaleChange();
            }
            catch (Exception exception)
            {
                // Se a atualização da tela falhar, mantenho os patches que já entraram.
                _patchInstaller.ReportOptionalFailure(descriptor.DisplayName + " locale refresh", exception);
            }
            return ModCompatibilitySnapshot.Create(descriptor, detectedVersion, modules);
        }

        private CompatibilityModuleResult InstallDeclaredProducerModule(
            SupportedModDescriptor descriptor, Assembly assembly, string ownerRoot, string moduleId,
            Type patchType, IReadOnlyList<OptionalPatchTarget> targets,
            Action<string> configure, Action<string> clear)
        {
            var probe = new CompatibilityProbe(assembly);
            OptionalPatchTarget[] moduleTargets = targets.Where(target => target.ModuleId == moduleId).ToArray();
            probe.Require(moduleTargets.Length > 0, "Declared producers for " + moduleId);
            if (moduleId == "NativeLocale")
                probe.Require(Plugin.Translations?.HasPack(descriptor.Guid) == true, "Indexed native-locale pack");

            var resolved = new List<(MethodBase? Target, MethodInfo? Prefix, MethodInfo? Postfix, MethodInfo? Transpiler)>();
            foreach (OptionalPatchTarget target in moduleTargets)
            {
                MethodBase? producer = probe.Producer(target);
                MethodInfo? prefix = target.Prefix == null ? null : probe.PatchMethod(patchType, target.Prefix);
                MethodInfo? postfix = target.Postfix == null ? null : probe.PatchMethod(patchType, target.Postfix);
                MethodInfo? transpiler = target.Transpiler == null ? null : probe.PatchMethod(patchType, target.Transpiler);
                probe.Require(prefix != null || postfix != null || transpiler != null, "Patch for " + target.Capability);
                resolved.Add((producer, prefix, postfix, transpiler));
            }

            if (descriptor.Guid == ProstheticsGuid && moduleId == "NativeLocale")
            {
                // As duas caixas são BuildingEntity. O CUCoreLib restaura os nomes em inglês depois do
                // Start, então corrijo só esses IDs depois dele.
                MethodInfo? start = probe.Method(typeof(BuildingEntity), "Start", Type.EmptyTypes);
                probe.Require(start?.ReturnType == typeof(void) && start.GetMethodBody() != null,
                    "BuildingEntity.Start(): Void with managed body");
                MethodInfo? postfix = probe.PatchMethod(patchType, "NativeBuildingStartPostfix");
                resolved.Add((start, null, postfix, null));
            }

            if (descriptor.Guid == ProstheticsGuid) ProstheticsLocalizationPatch.ProbeModule(moduleId, probe);
            else CatPatchLocalizationPatch.ProbeModule(moduleId, probe);

            return InstallModule(descriptor, moduleId, moduleId, probe, ownerRoot, harmony =>
            {
                // Resolvo os campos antes do primeiro patch pra
                // poder desfazer o módulo sem tocar na tela.
                configure(moduleId);
                int patched = 0;
                foreach (var entry in resolved)
                    patched += PatchIfMissing(harmony, entry.Target!, entry.Prefix, entry.Postfix, entry.Transpiler);
                return patched;
            }, () => clear(moduleId));
        }
    }
}
