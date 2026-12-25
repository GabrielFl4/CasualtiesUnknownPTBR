using System;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    // O jogo monta os atributos em inglês toda vez que o jogador escolhe outra ficha.
    [HarmonyPatch(typeof(PreRunScript), "UpdateCharacterText")]
    internal static class CharacterSelectionPatch
    {
        [HarmonyPostfix]
        private static void TranslateStrength(PreRunScript __instance)
        {
            if (!LocaleIdentity.IsActive() || __instance.charSelectStats == null) return;
            var stats = __instance.charSelectStats;
            if (stats.text.StartsWith("[STR] ", StringComparison.Ordinal))
                stats.text = "[FOR]" + stats.text.Substring(5);
        }

        internal static void OnNamesChanged(object sender, EventArgs args)
        {
            if (!LocaleIdentity.IsActive() || !LocaleStartup.IsReady) return;
            CharacterNames.Refresh();

            // SelectCharacter toca o som de clique e muda a seleção. Só preciso redesenhar a ficha aberta.
            var menu = PreRunScript.instance;
            int index = PreRunScript.characterSelected;
            if (menu == null || index < 0 || index > 2) return;
            if (menu.charSelectName != null) menu.charSelectName.text = Locale.GetOther($"char{index}name");
            if (menu.charSelectNotes != null) menu.charSelectNotes.text = Locale.GetOther($"char{index}desc");
        }
    }
}
