using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Patches;

namespace CasualtiesUnknownPTBR.Core
{
    // Separo os patches do ScavSexMod por módulo pra uma assinatura ausente não bloquear os outros.
    internal sealed partial class OptionalIntegrationInstaller
    {
        private ModCompatibilitySnapshot EvaluateScavSex(SupportedModDescriptor descriptor, string version, Assembly assembly, string ownerRoot)
        {
            var modules = new List<CompatibilityModuleResult>();
            foreach (string module in descriptor.ModuleIds)
                modules.Add(SafelyEvaluateModule(descriptor, module, module, () =>
                {
                    var probe = new CompatibilityProbe(assembly);
                    var resolved = new List<(MethodBase Target, MethodInfo? Prefix, MethodInfo? Postfix, MethodInfo? Transpiler)>();
                    foreach (OptionalPatchTarget target in ScavSexLocalizationPatch.Targets.Where(t => t.ModuleId == module))
                    {
                        MethodBase? producer = probe.Producer(target);
                        Type patch = typeof(ScavSexLocalizationPatch);
                        MethodInfo? prefix = target.Prefix == null ? null : probe.PatchMethod(patch, target.Prefix);
                        MethodInfo? postfix = target.Postfix == null ? null : probe.PatchMethod(patch, target.Postfix);
                        MethodInfo? transpiler = target.Transpiler == null ? null : probe.PatchMethod(patch, target.Transpiler);
                        if (producer == null) continue;
                        string identity = producer.DeclaringType!.FullName + "::" + producer.Name;
                        if (ScavSexLocalizationPatch.LiteralIds.TryGetValue(identity, out Dictionary<string, string> literals))
                        {
                            var found = new HashSet<string>(ManagedMethodReferences.ReadOperands(producer)
                                .Where(i => i.Opcode == OpCodes.Ldstr).Select(i => (string)i.Operand), StringComparer.Ordinal);
                            probe.Require(literals.Keys.All(found.Contains), "Reviewed display literals in " + identity);
                        }
                        resolved.Add((producer, prefix, postfix, transpiler));
                    }
                    ScavSexLocalizationPatch.ProbeModule(module, probe);
                    return InstallModule(descriptor, module, module, probe, ownerRoot, harmony =>
                    {
                        int count = 0;
                        foreach (var entry in resolved)
                            count += PatchIfMissing(harmony, entry.Target, entry.Prefix, entry.Postfix, entry.Transpiler);
                        ScavSexLocalizationPatch.Activate(module, assembly);
                        return count;
                    }, () => ScavSexLocalizationPatch.Clear(module));
                }));
            return ModCompatibilitySnapshot.Create(descriptor, version, modules);
        }
    }
}
