using System.Collections.Generic;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O QoL substitui clicktocontinue por uma dica maior. Troco só a frase pra manter o efeito de
    /// digitação do ScrollableText.
    /// </summary>
    internal static class QolIntroHintPatch
    {
        private static IEnumerable<CodeInstruction> LocalizeExtendedHint(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["Click to continue...\n Or, click RMB/Esc to instantly close."] =
                        "intro.continueHint",
                });
        }
    }
}
