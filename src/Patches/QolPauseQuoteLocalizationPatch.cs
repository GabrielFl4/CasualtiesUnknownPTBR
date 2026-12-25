using System;
using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Espero o QoL acrescentar as frases de pausa e traduzo só as que estão na lista dele.
    /// </summary>
    internal static class QolPauseQuoteLocalizationPatch
    {
        private static readonly Dictionary<string, string> QuoteIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Sleep, those little slices of death. How I loathe them."] = "mods.QoLUnknown.pauseQuote.01",
                ["Also try Custom Structures!"] = "mods.QoLUnknown.pauseQuote.02",
                ["Also try CUCoreLib!"] = "mods.QoLUnknown.pauseQuote.03",
                ["Those burial-clouds that lower victorious soon to devour all"] = "mods.QoLUnknown.pauseQuote.04",
                ["This shall be a story like none other before."] = "mods.QoLUnknown.pauseQuote.05",
                ["I had planned my life's endeavor\nbut my life had plans for me.\nI am lost but not forever,\nI am where I am meant to be."] = "mods.QoLUnknown.pauseQuote.06",
                ["Imagine now unbearably, how unutterly cold the universe would be if one is all alone."] = "mods.QoLUnknown.pauseQuote.07",
                ["There's really no hard limit to how long these pause menu names can be and to be quite honest I'm rather curious to see how far we can go. Adolphus W. Green (1844–1917) started as the Principal of the Groton School in 1864. By 1865, he became second assistant librarian - oh wait nevermind there' a limit."] = "mods.QoLUnknown.pauseQuote.08",
                ["Astralsounds"] = "mods.QoLUnknown.pauseQuote.09",
                ["Everything will be okay."] = "mods.QoLUnknown.pauseQuote.10",
                ["Remember to do an act of good today."] = "mods.QoLUnknown.pauseQuote.11",
                ["Pause and hydrate. It'll help."] = "mods.QoLUnknown.pauseQuote.12",
                ["Don't forget to eat, now..."] = "mods.QoLUnknown.pauseQuote.13",
                ["Little one."] = "mods.QoLUnknown.pauseQuote.14",
                ["You're almost there. Just a couple more steps."] = "mods.QoLUnknown.pauseQuote.15",
                ["To the north, a new future."] = "mods.QoLUnknown.pauseQuote.16",
                ["To reach the antechamber."] = "mods.QoLUnknown.pauseQuote.17",
                ["To remember, to forget. To forget, to remember."] = "mods.QoLUnknown.pauseQuote.18",
                ["Take care of yourself. You deserve it."] = "mods.QoLUnknown.pauseQuote.19",
                ["From now on you’re going to have to think. There’s a reason why we’re born with brains in our heads, not rocks."] = "mods.QoLUnknown.pauseQuote.20",
                ["Remember the past, live in the present, and fear not the future, for it doesn't exist and never shall. There is only now"] = "mods.QoLUnknown.pauseQuote.21",
                ["Change itself is nether good nor bad, but knowledge is always useful."] = "mods.QoLUnknown.pauseQuote.22",
                ["Then I shall keep myself, to myself."] = "mods.QoLUnknown.pauseQuote.23",
                ["Do questions not taste best in the absence of answers?"] = "mods.QoLUnknown.pauseQuote.24",
                ["In the silent, hidden spaces where we watch and wait, we see the artistry of all that is."] = "mods.QoLUnknown.pauseQuote.25",
                ["When a being dies, a world dies."] = "mods.QoLUnknown.pauseQuote.26",
                ["Never is a very, very long time."] = "mods.QoLUnknown.pauseQuote.27",
                ["We're all just stories in the end, so let's make ours a good one."] = "mods.QoLUnknown.pauseQuote.28",
                ["You cannot retreat from this fight. Stand with pride and fight with honor."] = "mods.QoLUnknown.pauseQuote.29",
                ["...to have turned the wheel and approached genius..."] = "mods.QoLUnknown.pauseQuote.30",
                ["We are creatures of habit."] = "mods.QoLUnknown.pauseQuote.31",
                ["Fear is a good servant, but a poor leader."] = "mods.QoLUnknown.pauseQuote.32",
                ["Wisdom is neither a knowing nor a finding but rather a seeking."] = "mods.QoLUnknown.pauseQuote.33",
                ["A box without hinges, key, or lid, yet golden treasure inside is hid."] = "mods.QoLUnknown.pauseQuote.34",
                ["One learns more from defeat than victory. Therefore, fear the general that has never won a battle."] = "mods.QoLUnknown.pauseQuote.35",
                ["The price of entry to being good at something is to suck at that something."] = "mods.QoLUnknown.pauseQuote.36",
                ["Death is only the end if you think the story is about you."] = "mods.QoLUnknown.pauseQuote.37",
                ["If you bring only these quotes, then it will be bereft of the meaning and lesson. You must seek these lessons and live them."] = "mods.QoLUnknown.pauseQuote.38",
                ["The gods envy us, because of our mortality. Death is what makes everything worthwhile and beautiful."] = "mods.QoLUnknown.pauseQuote.39",
                ["When they speak, they shake the very earth."] = "mods.QoLUnknown.pauseQuote.40",
                ["Don't be afraid. Jump."] = "mods.QoLUnknown.pauseQuote.41",
                ["Un du evarínya ono varda."] = "mods.QoLUnknown.pauseQuote.42",
            };

        [HarmonyPriority(Priority.Last)]
        private static void LocalizePauseQuote(ref string __result)
        {
            if (__result != null && QuoteIds.TryGetValue(__result, out string id))
            {
                __result = ExternalLocalization.Get(id, __result);
            }
        }
    }
}
