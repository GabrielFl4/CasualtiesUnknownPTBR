using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Find console callbacks through RegisterAllCommands. The compiler can rename them between builds.
    /// </summary>
    [HarmonyPatch]
    internal static class ReleaseProducerTextPatch
    {
        internal static IReadOnlyList<MethodBase> Producers()
        {
            MethodBase registration = Find(typeof(ConsoleScript), nameof(ConsoleScript.RegisterAllCommands))
                ?? throw new MissingMethodException("ConsoleScript.RegisterAllCommands");
            var visited = new HashSet<MethodBase>();
            var queue = new Queue<MethodBase>(); queue.Enqueue(registration);
            while (queue.Count > 0)
            {
                MethodBase producer = queue.Dequeue();
                if (!visited.Add(producer)) continue;
                foreach (var item in ManagedMethodReferences.Read(producer))
                {
                    if (!(item.Member is MethodBase method) || method.DeclaringType == null) continue;
                    Type root = method.DeclaringType;
                    while (root.DeclaringType != null) root = root.DeclaringType;
                    if (root != typeof(ConsoleScript)) continue;
                    bool callback = item.Opcode == OpCodes.Ldftn || item.Opcode == OpCodes.Ldvirtftn;
                    bool generated = method.IsDefined(typeof(CompilerGeneratedAttribute), false) ||
                        method.DeclaringType.IsDefined(typeof(CompilerGeneratedAttribute), false);
                    if (callback || generated) queue.Enqueue(method);
                }
            }
            visited.Remove(registration);
            foreach (var (owner, methodName) in new[]
            {
                (typeof(ConsoleScript), "CheckForCheats"),
                (typeof(ConsoleScript), "ParseInt"),
                (typeof(ConsoleScript), "ParseFloat"),
                (typeof(ConsoleScript), "ParseBool"),
                (typeof(ConsoleScript), "ParseColor"),
                (typeof(ConsoleScript), "ParseKeycode"),
                (typeof(ConsoleScript), "ParsePosition"),
                (typeof(ConsoleScript), "ParseRangeF"),
                (typeof(ConsoleScript), "WriteConsoleSettings"),
                (typeof(MusicManager), nameof(MusicManager.SkipTime)),
                (typeof(Limb), nameof(Limb.Dismember)),
                (typeof(Locale), "GetAllLanguages"),
                (typeof(WorldGeneration), "ApplySpecificModifier")
            })
            {
                visited.Add(Find(owner, methodName) ?? throw new MissingMethodException(owner.FullName, methodName));
            }
            return visited.Where(method => ManagedMethodReferences.ReadOperands(method).Any(item =>
                item.Opcode == OpCodes.Ldstr && item.Operand is string value && ReleaseProducerTextData.Messages.ContainsKey(value))).ToArray();
        }
        private static MethodInfo? Find(Type type, string name) => type.GetMethod(name,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);

        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets() => Producers();

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Localize(IEnumerable<CodeInstruction> instructions) =>
            SemanticLiteralTranspiler.Wrap(instructions, ReleaseProducerTextData.Messages);
    }

    // Translates the "Something..." placeholder when the item customizer opens.
    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.OpenItemCustomizer))]
    internal static class ItemCustomizerTextPatch
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Localize(IEnumerable<CodeInstruction> instructions) =>
            SemanticLiteralTranspiler.Wrap(instructions, new Dictionary<string,string>
            { ["Something..."] = "item.customizer.unknownPlaceholder" });
    }
}
