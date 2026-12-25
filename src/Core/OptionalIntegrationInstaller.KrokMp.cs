using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Patches;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Core
{
    // Installs KrokMP text and layout separately so a changed screen can't take down the console.
    internal sealed partial class OptionalIntegrationInstaller
    {
        private void AddKrokMpPresentationModules(SupportedModDescriptor descriptor, Assembly assembly,
            string ownerRoot, List<CompatibilityModuleResult> modules)
        {
            foreach (string module in KrokMpLocalizationData.Targets.Select(target => target.ModuleId).Distinct())
                modules.Add(SafelyEvaluateModule(descriptor, module, module, () => InstallKrokMpPresentationModule(descriptor, assembly, ownerRoot, module)));
            modules.Add(SafelyEvaluateModule(descriptor, "UiLayout", "UiLayout", () => InstallKrokMpLayout(descriptor, assembly, ownerRoot)));
        }
        private CompatibilityModuleResult InstallKrokMpLayout(SupportedModDescriptor descriptor, Assembly assembly, string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            KrokMpLayoutPatch.Probe(probe);
            var targets = KrokMpLayoutPatch.Targets.Select(probe.Producer).ToArray();
            // Resolve the typed prefixes before patching. HarmonyX can't safely round-trip ref and out
            // bool through __args here.
            var prefixes = targets.Select(target => target == null ? null : KrokMpLayoutPatch.EntryPrefix(target)).ToArray();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            MethodInfo Helper(string name) => typeof(KrokMpLayoutPatch).GetMethod(name, flags)!;
            return InstallModule(descriptor, "UiLayout", "UiLayout", probe, ownerRoot, harmony =>
            {
                KrokMpLayoutPatch.Configure(assembly);
                int count = 0;
                for (int index = 0; index < targets.Length; index++)
                {
                    MethodBase? target = targets[index];
                    MethodInfo transpiler = Helper("LayoutProducer");
                    if (HasPatch(target!, harmony.Id, transpiler)) continue;
                    bool dropdown = target!.Name == "Dropdown";
                    harmony.Patch(target,
                        new HarmonyMethod(prefixes[index]),
                        new HarmonyMethod(Helper(dropdown ? "ExitDropdown" : "Exit")),
                        new HarmonyMethod(transpiler), new HarmonyMethod(Helper("Finish")), null);
                    count++;
                }
                return count;
            }, KrokMpLayoutPatch.Clear);
        }
        internal static readonly OptionalPatchTarget[] KrokNativeTargets =
        {
            new OptionalPatchTarget("LocalizationApi", "KrokoshaCasualtiesMP.Locale_LoadLanguage_MultiplayerPatch", "Postfix", TypeNames(), postfix: "RefreshControls"),
            new OptionalPatchTarget("LocalizationApi", "KrokoshaCasualtiesMP.ServerMain", "UpdateSyncClientsToClients", TypeNames(), transpiler: "KeepOutboundLangEnglish"),
            new OptionalPatchTarget("LocalizationApi", "KrokoshaCasualtiesMP.WorldGenerationContinueRunPatch", "Prefix", TypeNames("WorldGeneration"), "System.Boolean", transpiler: "KeepOutboundLangEnglish"),
            new OptionalPatchTarget("LocalizationApi", "KrokoshaCasualtiesMP.DrillPod_Update_MultiplayerPatch+Krokosha_DrillPod_OverrideComponent", "Update", TypeNames(), transpiler: "KeepOutboundLangEnglish"),
        };
        private static string[] TypeNames(params string[] names) => names;
        private static List<(MethodBase? Target, MethodInfo? Postfix, MethodInfo? Transpiler)> ResolveKrokNativeProducers(CompatibilityProbe probe)
        {
            var result = new List<(MethodBase?, MethodInfo?, MethodInfo?)>();
            foreach (var target in KrokNativeTargets)
            {
                MethodBase? method = probe.Producer(target);
                if (target.Transpiler != null && method != null)
                    probe.Require(ManagedMethodReferences.Read(method).Any(reference => reference.Member.DeclaringType?.FullName == "KrokoshaCasualtiesMP.Lang" && reference.Member.Name == "Get"), target.Capability + " original Lang.Get call site");
                result.Add((method, target.Postfix == null ? null : probe.PatchMethod(typeof(KrokMpPresentationPatch), target.Postfix),
                    target.Transpiler == null ? null : probe.PatchMethod(typeof(KrokMpPresentationPatch), target.Transpiler)));
            }
            return result;
        }
        private CompatibilityModuleResult InstallKrokMpPresentationModule(SupportedModDescriptor descriptor, Assembly assembly,
            string ownerRoot, string module)
        {
            var probe = new CompatibilityProbe(assembly);
            var targets = KrokMpLocalizationData.Targets.Where(target => target.ModuleId == module).ToArray();
            var resolved = new List<(MethodBase Target, MethodInfo? Prefix, MethodInfo? Postfix, MethodInfo? Transpiler)>();
            foreach (var target in targets)
            {
                MethodBase? method = probe.Producer(target);
                if (method != null) ProbeKrokProducer(probe, target, method);
                resolved.Add((method!, target.Prefix == null ? null : probe.PatchMethod(typeof(KrokMpPresentationPatch), target.Prefix),
                    target.Postfix == null ? null : probe.PatchMethod(typeof(KrokMpPresentationPatch), target.Postfix),
                    target.Transpiler == null ? null : probe.PatchMethod(typeof(KrokMpPresentationPatch), target.Transpiler)));
            }
            MethodInfo? getEn = null, get = null;
            // Console help and output work even if the native Lang API changed.
            if (module != "ConsoleMetadata" && module != "ConsoleDisplay")
            {
                Type? lang = probe.Type("KrokoshaCasualtiesMP.Lang");
                getEn = probe.Method(lang, "GetEN", new[] { typeof(string) });
                get = probe.Method(lang, "Get", new[] { typeof(string).MakeByRefType(), typeof(bool).MakeByRefType() });
                probe.Require(getEn?.IsStatic == true && getEn.ReturnType == typeof(string) &&
                    get?.IsStatic == true && get.ReturnType == typeof(string), "native Lang APIs return static String");
            }
            KrokMpPresentationPatch.ProbeModule(module, probe);
            if (module == "ConsoleDisplay")
            {
                var game = new CompatibilityProbe(typeof(ConsoleScript).Assembly);
                var log = game.Method(typeof(ConsoleScript), "LogToConsole", new[] { typeof(string) });
                var screen = game.Method(typeof(ConsoleScript), "UpdateLogScreen", Type.EmptyTypes);
                var execute = game.Method(typeof(ConsoleScript), "TryExecuteCommand", new[] { typeof(string[]), typeof(bool) });
                probe.Require(game.MissingCapabilities.Count == 0, "Console display endpoints: " + string.Join(", ", game.MissingCapabilities));
                resolved.Add((log!, probe.PatchMethod(typeof(KrokMpPresentationPatch), "BeforeConsoleLog"), probe.PatchMethod(typeof(KrokMpPresentationPatch), "AfterConsoleLog"), null));
                resolved.Add((screen!, null, probe.PatchMethod(typeof(KrokMpPresentationPatch), "RefreshConsoleScreen"), null));
                resolved.Add((execute!, null, null, probe.PatchMethod(typeof(KrokMpPresentationPatch), "CaptureConsoleComposition")));
            }
            return InstallModule(descriptor, module, module, probe, ownerRoot, harmony =>
            {
                if (getEn != null && get != null) KrokMpLocalizationPatch.Configure(getEn, get);
                KrokMpPresentationPatch.ConfigureModule(module, assembly);
                int count = 0;
                foreach (var target in resolved) count += PatchIfMissing(harmony, target.Target, target.Prefix, target.Postfix, target.Transpiler);
                KrokMpPresentationPatch.ActivateModule(module);
                return count;
            }, () => KrokMpPresentationPatch.ClearModule(module));
        }
        internal static void ProbeKrokProducer(CompatibilityProbe probe, OptionalPatchTarget target, MethodBase method)
        {
            var references = ManagedMethodReferences.Read(method).ToArray();
            bool Has(string type, string name) => references.Any(reference => reference.Member.DeclaringType?.FullName == type && reference.Member.Name == name);
            if (KrokMpLocalizationData.ExpectedCalls.TryGetValue(target.Capability, out string[] calls))
                foreach (var call in calls.GroupBy(name => name))
                    probe.Require(references.Count(reference => (reference.Opcode == OpCodes.Call || reference.Opcode == OpCodes.Callvirt || reference.Opcode == OpCodes.Newobj) &&
                        reference.Member.DeclaringType?.FullName + "::" + reference.Member.Name == call.Key) == call.Count(),
                        target.Capability + " display/composition call site " + call.Key + " x" + call.Count());
            if (target.Transpiler == "TranslateStatusReads") probe.Require(Has("KrokoshaCasualtiesMP.KrokoshaScavMultiplayer", "multiplayer_status_message"), target.Capability + " status display read");
            if (target.Transpiler == "TranslateChatReads") probe.Require(Has("KrokoshaCasualtiesMP.Chat+ChatMsgContainer", "msg"), target.Capability + " chat message display read");
            if (target.Transpiler == "TranslateChatCalls") probe.Require(Has("KrokoshaCasualtiesMP.Chat", "LogMessage"), target.Capability + " local chat display call");
            if (target.Transpiler == "TranslatePromptReads")
                foreach (string name in new[] { "name", "text", "choices" }) probe.Require(Has("KrokoshaCasualtiesMP.UIChoicePrompt+Prompt", name), target.Capability + " prompt." + name);
            if (target.ModuleId == "RulesUi")
                probe.Require(references.Count(reference => reference.Member.DeclaringType == typeof(MemberInfo) && reference.Member.Name == "get_Name") == 6,
                    target.Capability + " three display names + CLR type name + two technical rule names");
        }
    }
}
