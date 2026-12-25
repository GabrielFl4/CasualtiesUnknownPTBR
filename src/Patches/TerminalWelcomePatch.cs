using CasualtiesUnknownPTBR.Core;
using System.Collections.Generic;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O terminal abre com um comando log.
    /// Traduzo só a mensagem e deixo o ConsoleScript cuidar do histórico.
    /// </summary>
    [HarmonyPatch(typeof(TerminalScript), nameof(TerminalScript.OnUse))]
    internal static class TerminalWelcomePatch
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeWelcome(IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.WrapLogCommands(instructions, new Dictionary<string,string>
            { ["log Welcome to the console! You can safely use any command in the sandbox. Press (~) to exit."] = "console.terminal.welcome" });
        }
    }
}
