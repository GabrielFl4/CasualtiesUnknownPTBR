using System;
using System.Collections.Generic;
using HarmonyLib;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Grammar;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Expando as macros numa cópia antes do sorteio. Talker.Talk ainda substitui &lt;limb&gt;.
    /// </summary>
    [HarmonyPatch(
        typeof(Talker),
        nameof(Talker.Talk),
        new[] { typeof(List<string>), typeof(Limb), typeof(bool), typeof(bool) })]
    internal static class TalkerLimbGrammarPatch
    {
        /// <summary>
        /// O Gunsaw pode trocar a lista nesse mesmo método. Preciso da lista que vai pro sorteio.
        /// </summary>
        [HarmonyAfter("GunsawGenetics")]
        [HarmonyPrefix]
        private static void ExpandPortugueseMacros(ref List<string> lines, Limb limb)
        {
            if (!LocaleIdentity.IsActive() || lines == null || limb == null)
            {
                return;
            }

            lines = LimbGrammarProcessor.ProcessLines(lines, limb, Plugin.Log);
        }
    }
}
