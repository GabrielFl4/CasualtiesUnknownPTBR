using System.Collections.Generic;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O menu e o SaveSystem montam os avisos de corrupção e migração antes de chamar o console.
    /// Traduzo os trechos fixos pra manter o caminho do save.
    /// </summary>
    [HarmonyPatch]
    internal static class SaveErrorLocalizationPatch
    {
        private static readonly Dictionary<string, string> SharedFragments =
            new Dictionary<string, string>
            {
                ["A save file exists at \""] = "save.error.invalid.prefix",
                ["\\save.sv\", but it could not be parsed. The save is invalid or corrupted.\n"] =
                    "save.error.invalid.suffix",
            };

        [HarmonyPatch(typeof(PreRunScript), "Start")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> LocalizeMenuSaveError(
            IEnumerable<CodeInstruction> instructions)
        {
            var ids = new Dictionary<string,string>(SharedFragments)
            { ["<color=\"red\">Save is corrupted!"] = "save.error.corrupted" };
            return SemanticLiteralTranspiler.Wrap(SemanticLiteralTranspiler.WrapLogCommands(instructions,
                new Dictionary<string,string> { ["log A save file exists at \""] = "save.error.invalid.prefix" }), ids);
        }

        [HarmonyPatch(typeof(SaveSystem), nameof(SaveSystem.TryLoadGame))]
        [HarmonyTranspiler]
        internal static IEnumerable<CodeInstruction> LocalizeLoadErrors(
            IEnumerable<CodeInstruction> instructions)
        {
            var ids = new Dictionary<string, string>(SharedFragments)
            {
                // A partir da 1.1.0, runToLoad já traz o caminho completo do save.
                ["\", but it could not be parsed. The save is invalid or corrupted.\n"] = "save.error.invalid.pathSuffix",
                ["<color=#ff006a>WARNING: This save was previously cheated. Achievements are disabled until you restart the game.</color>"] = "save.warning.cheated",
                ["Trying to load body field \""] = "save.error.bodyField.prefix",
                ["\", but such field does not exist. Loading will continue. Make a bug report?"] =
                    "save.error.missingField.suffix",
                ["Error occured during setting body field \""] = "save.error.bodyFieldSet.prefix",
                ["\nLoading will continue. Make a bug report?"] = "save.error.continue.suffix",
                ["Trying to load limb field \"{0}\" on limb \"{1}\", but such field does not exist. Loading will continue. Make a bug report?"] =
                    "save.error.limbFieldMissing",
                ["Error occured during setting \"{0}\" field \"{1}\".\n{2}\n{3}\nLoading will continue. Make a bug report?"] =
                    "save.error.fieldSet",
                ["Error occured during parsing global item data.\n"] = "save.error.globalItemData",
                ["\nLoading has been cancelled. Make a bug report?"] = "save.error.cancelled.suffix",
                ["Error occured during creating item \""] = "save.error.itemCreate.prefix",
                ["Error occured during picking up item \"{0}\".\n{1}\n{2}\nLoading will continue. Make a bug report?"] =
                    "save.error.itemPickup",
                ["Error occured during loading item \"{0}\". \"{1}\" is not a valid type. Loading will continue. Make a bug report?"] =
                    "save.error.itemInvalidType",
                ["Error occured during loading item \"{0}\". Component for \"{1}\" doesn't exist on object. Loading will continue. Make a bug report?"] =
                    "save.error.itemComponentMissing",
                ["Error occured during loading item \"{0}\". Field for \"{1}\" doesn't exist. Loading will continue. Make a bug report?"] =
                    "save.error.itemFieldMissing",
                ["Error occured during loading item \"{0}\".\n{1}\n{2}\nLoading will continue. Make a bug report?"] =
                    "save.error.itemLoad",
                ["Error occured during applying player components.\n"] = "save.error.playerComponents",
                ["Error occured during applying world state.\n"] = "save.error.worldState",
                ["\nMake a bug report?"] = "save.error.report.suffix",
            };
            return SemanticLiteralTranspiler.Wrap(instructions, ids);
        }
    }
}
