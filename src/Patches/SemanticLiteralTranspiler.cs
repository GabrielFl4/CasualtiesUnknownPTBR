using System.Collections.Generic;
using System;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>Troco só as frases que cada patch associou a uma chave naquele método.</summary>
    internal static class SemanticLiteralTranspiler
    {
        private static readonly MethodInfo Lookup = typeof(ExternalLocalization).GetMethod(nameof(ExternalLocalization.Get),
            BindingFlags.Static | BindingFlags.Public)!;
        private static readonly MethodInfo LogLookup = typeof(SemanticLiteralTranspiler).GetMethod(nameof(LogCommand),
            BindingFlags.Static | BindingFlags.NonPublic)!;

        internal static string LogCommand(string id, string command) => command.StartsWith("log ", StringComparison.Ordinal)
            ? "log " + ExternalLocalization.Get(id, command.Substring(4)) : command;

        internal static IEnumerable<CodeInstruction> WrapLogCommands(IEnumerable<CodeInstruction> instructions,
            IReadOnlyDictionary<string,string> ids)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string command && ids.TryGetValue(command, out string id))
                {
                    instruction.operand = id;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldstr, command);
                    yield return new CodeInstruction(OpCodes.Call, LogLookup);
                }
                else yield return instruction;
            }
        }

        public static IEnumerable<CodeInstruction> Wrap(
            IEnumerable<CodeInstruction> instructions,
            IReadOnlyDictionary<string, string> idsByFallback)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldstr &&
                    instruction.operand is string fallback &&
                    idsByFallback.TryGetValue(fallback, out string id))
                {
                    // Reaproveito a primeira instrução pra manter os saltos e os blocos de exceção.
                    // Assim também evito depender dos tipos Emit
                    // do mscorlib usado pelo Harmony do jogo.
                    instruction.operand = id;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldstr, fallback);
                    yield return new CodeInstruction(OpCodes.Call, Lookup);
                    continue;
                }

                yield return instruction;
            }
        }
    }
}
