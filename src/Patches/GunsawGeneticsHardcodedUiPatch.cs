using System.Collections.Generic;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Traduzo os rótulos que o seletor de espécies ainda monta sem passar por Localization.Get.
    /// </summary>
    internal static class GunsawGeneticsHardcodedUiPatch
    {
        private static IEnumerable<CodeInstruction> LocalizeInjectedSettings(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["Ability Keybind"] = "mods.GunsawGenetics.settings.abilityKeybind",
                    ["The universal key used to activate species abilities."] =
                        "mods.GunsawGenetics.settings.abilityKeybind.description",
                    ["Disable XP Rate Modifiers"] = "mods.GunsawGenetics.settings.disableXpModifiers",
                    ["Disables all per-species experience rate changes. Every species gains STR/RES/INT at the normal rate, and the modifier display is hidden."] =
                        "mods.GunsawGenetics.settings.disableXpModifiers.description",
                    ["Mercenary: Levitation"] = "mods.GunsawGenetics.settings.mercenaryLevitation",
                    ["Key used to grab objects with Mercenary's Levitation chip."] =
                        "mods.GunsawGenetics.settings.mercenaryLevitation.description",
                    ["Mercenary: Reformation"] = "mods.GunsawGenetics.settings.mercenaryReformation",
                    ["Key used to Reform during Mercenary's death sequence."] =
                        "mods.GunsawGenetics.settings.mercenaryReformation.description",
                    ["WoundView Recolor"] = "mods.GunsawGenetics.settings.woundViewRecolor",
                    ["Enable per-species WoundView color theming."] =
                        "mods.GunsawGenetics.settings.woundViewRecolor.description",
                    ["Text Effects"] = "mods.GunsawGenetics.settings.textEffects",
                    ["Enable animated colors/motion for {Keyword} status text. If disabled, tagged words are underlined instead."] =
                        "mods.GunsawGenetics.settings.textEffects.description",
                    ["Tendril Mode"] = "mods.GunsawGenetics.settings.tendrilMode",
                    ["Show Velvet tendril limbs in WoundView."] =
                        "mods.GunsawGenetics.settings.tendrilMode.description",
                    ["Disable Tail Sprites"] = "mods.GunsawGenetics.settings.disableTailSprites",
                    ["Hides species tail sprites in WoundView. Enabled by default."] =
                        "mods.GunsawGenetics.settings.disableTailSprites.description",
                    ["Disable Diet Restrictions"] = "mods.GunsawGenetics.settings.disableDietRestrictions",
                    ["Disables all species dietary restrictions and their penalties. Species-specific food bonuses (like Leapy's foliage tolerance) are unaffected."] =
                        "mods.GunsawGenetics.settings.disableDietRestrictions.description",
                    ["Mod Language"] = "mods.GunsawGenetics.settings.language",
                    ["Language file to use for Gunsaw Genetics' own dialogue/text."] =
                        "mods.GunsawGenetics.settings.language.description",
                    ["English"] = "mods.GunsawGenetics.settings.language.english",
                    ["Russian"] = "mods.GunsawGenetics.settings.language.russian",
                    ["Simplified Chinese"] = "mods.GunsawGenetics.settings.language.chinese",
                    ["Sprite Switch: Slot {0}"] = "mods.GunsawGenetics.settings.spriteSwitch",
                    ["Key used to preview sprite slot {0} (debug/testing tool)."] =
                        "mods.GunsawGenetics.settings.spriteSwitch.description",
                    ["Unlock "] = "mods.GunsawGenetics.settings.unlock.prefix",
                    [" without meeting its normal requirement."] =
                        "mods.GunsawGenetics.settings.unlock.suffix",
                    ["Unlock Mercenary"] = "mods.GunsawGenetics.settings.unlockMercenary",
                    ["Manually unlock Mercenary without meeting his normal requirement."] =
                        "mods.GunsawGenetics.settings.unlockMercenary.description",
                });
        }

        private static IEnumerable<CodeInstruction> LocalizeRemainingLabels(
            IEnumerable<CodeInstruction> instructions)
        {
            return SemanticLiteralTranspiler.Wrap(
                instructions,
                new Dictionary<string, string>
                {
                    ["Ctrl + Click"] = "mods.GunsawGenetics.selection.experimentHint",
                    ["MODIFIED"] = "mods.GunsawGenetics.balance.modified",
                    ["STR"] = "mods.GunsawGenetics.editor.strengthShort",
                    ["RES"] = "mods.GunsawGenetics.editor.resilienceShort",
                    ["INT"] = "mods.GunsawGenetics.editor.intellectShort",
                    ["MOVE SPEED MULT"] = "mods.GunsawGenetics.editor.moveMultiplier",
                    ["HEALTH MULT"] = "mods.GunsawGenetics.editor.healthMultiplier",
                    ["JUMP SPEED MULT"] = "mods.GunsawGenetics.editor.jumpMultiplier",
                    ["SKIN HEAL MULT"] = "mods.GunsawGenetics.editor.skinHealMultiplier",
                    ["IMMUNITY BONUS"] = "mods.GunsawGenetics.editor.immunityBonus",
                    ["NAME"] = "mods.GunsawGenetics.editor.name",
                    ["Species name..."] = "mods.GunsawGenetics.editor.namePlaceholder",
                    ["DESCRIPTION"] = "mods.GunsawGenetics.editor.description",
                    ["Short description..."] = "mods.GunsawGenetics.editor.descriptionPlaceholder",
                    ["TRAITS"] = "mods.GunsawGenetics.editor.traits",
                    ["Flavor traits text..."] = "mods.GunsawGenetics.editor.traitsPlaceholder",
                    ["WOUNDVIEW COLOR"] = "mods.GunsawGenetics.editor.woundViewColor",
                    ["Name can't be empty."] = "mods.GunsawGenetics.editor.error.emptyName",
                    ["That name is already taken."] = "mods.GunsawGenetics.editor.error.duplicateName",
                    ["[ GOT IT ]"] = "mods.GunsawGenetics.common.gotIt",
                    ["[ DELETE ]"] = "mods.GunsawGenetics.common.delete",
                    ["Delete \""] = "mods.GunsawGenetics.delete.prefix",
                    ["\"?\nThis can't be undone."] = "mods.GunsawGenetics.delete.suffix",
                    ["Nothing is generated automatically beyond the empty Body and Head folders. You'll need to add the sprites yourself."] =
                        "mods.GunsawGenetics.slot.manualSprites",
                });
        }
    }
}
