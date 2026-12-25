using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Translates the extra Gunsaw 1.9.0 screens and console messages without changing command names.
    /// </summary>
    internal static class Gunsaw19LocalizationPatch
    {
        internal static readonly OptionalPatchTarget[] Targets =
        {
            new OptionalPatchTarget("ExpandedSettings", "GunsawGenetics.GunsawLocaleInjectPatch", "Postfix", Array.Empty<string>(), transpiler: nameof(LocalizeExpandedSettings)),
            new OptionalPatchTarget("SettingsSearch", "GunsawGenetics.GunsawSettingsSearchBoxPatch", "Postfix", new[] { "SettingsMenu" }, transpiler: nameof(LocalizeSearch)),
            new OptionalPatchTarget("BaronInfoDetails", "GunsawGenetics.TaggedTextParser", "Parse", new[] { "System.String", "System.Collections.Generic.List`1<GunsawGenetics.TaggedRange>&" }, "System.String", prefix: nameof(LocalizeEffectTokens)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "SwitchSpecies", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "SetMercHollow", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "DebugLastStand", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "SetBaronHorns", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "ReloadSprites", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "ForceHollow", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "UnforceHollow", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
            new OptionalPatchTarget("ConsoleMessages", "GunsawGenetics.GunsawCommands", "ShowHelp", new[] { "System.String[]" }, transpiler: nameof(LocalizeConsole)),
        };

        internal static readonly Dictionary<string, string> SettingsIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Disable Settings Search"] = "mods.GunsawGenetics.settings.disableSettingsSearch",
            ["Hides the settings search bar entirely, in case it causes visual issues with other mods. Requires a restart to take effect."] = "mods.GunsawGenetics.settings.disableSettingsSearch.description",
            ["Sprite Slot Up"] = "mods.GunsawGenetics.settings.spriteSlotUp",
            ["Switches to the next available sprite slot."] = "mods.GunsawGenetics.settings.spriteSlotUp.description",
            ["Sprite Slot Down"] = "mods.GunsawGenetics.settings.spriteSlotDown",
            ["Switches to the previous available sprite slot."] = "mods.GunsawGenetics.settings.spriteSlotDown.description",
            ["Enable Diet Tooltips"] = "mods.GunsawGenetics.settings.dietTooltips",
            ["Shows a colored tag in the extended item description indicating whether a food is preferred for your current species. Off by default. This is mainly meant to help new players learn GG's diet system."] = "mods.GunsawGenetics.settings.dietTooltips.description",
        };

        internal static readonly Dictionary<string, string> ConsoleIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["[ERROR] Usage: GG switchspecies <species> <true/false> [keepStats true/false]"] = "mods.GunsawGenetics.console.switchSpeciesUsage",
            ["[ERROR] Unknown species: "] = "mods.GunsawGenetics.console.unknownSpecies.prefix",
            ["[ERROR] Invalid heal argument: "] = "mods.GunsawGenetics.console.invalidHeal.prefix",
            ["[ERROR] Invalid keepStats argument: "] = "mods.GunsawGenetics.console.invalidKeepStats.prefix",
            [" (expected true/false)"] = "mods.GunsawGenetics.console.expectedBool",
            ["[ERROR] Species picker not yet initialized."] = "mods.GunsawGenetics.console.pickerMissing",
            ["Switched to "] = "mods.GunsawGenetics.console.switched.prefix",
            ["[ERROR] You must be playing as Mercenary to use this command."] = "mods.GunsawGenetics.console.requiresMercenary",
            ["[ERROR] Usage: GG merchollow <0-10>"] = "mods.GunsawGenetics.console.mercHollowUsage",
            ["Mercenary Hollow level set to {0}."] = "mods.GunsawGenetics.console.mercHollowSet",
            ["[ERROR] PlayerCamera not found."] = "mods.GunsawGenetics.console.playerCameraMissing",
            ["Running Last Stand visual/audio sequence."] = "mods.GunsawGenetics.console.lastStand",
            ["[ERROR] You must be playing as Baron to use this command."] = "mods.GunsawGenetics.console.requiresBaron",
            ["[ERROR] Usage: GG debugbaronhorns <0-{0}>"] = "mods.GunsawGenetics.console.baronHornsUsage",
            ["Baron horns broken set to {0}."] = "mods.GunsawGenetics.console.baronHornsSet",
            ["Cleared {0} cached sprite(s), refreshed WoundView, hands, and in-world sprites for {1}."] = "mods.GunsawGenetics.console.spritesReloaded",
            ["Forced post-mindwipe state (Hollow moodle + aftermath effects)."] = "mods.GunsawGenetics.console.forceHollow",
            ["Cleared forced mindwipe state and vignette."] = "mods.GunsawGenetics.console.unforceHollow",
            ["Gunsaw Genetics debug commands:"] = "mods.GunsawGenetics.console.helpHeading",
        };

        private static readonly ProducerUiBindings SearchBindings = new ProducerUiBindings();
        private static FieldInfo? _speciesName;
        private static IDictionary? _effectPresets;
        private static readonly Dictionary<string, object> AddedAliases = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        internal static bool Has19Capabilities(Assembly assembly) =>
            assembly.GetType("GunsawGenetics.GunsawSettingsSearchBoxPatch", false) != null ||
            assembly.GetType("GunsawGenetics.BaronMarredSideMoodlePatch", false) != null;

        internal static bool ShouldProbe19Modules(Assembly assembly, string detectedVersion) =>
            Has19Capabilities(assembly) ||
            (CompatibilityVersionPolicy.TryParseNumericVersion(detectedVersion, out Version? version, out _) &&
                (version!.Major > 1 || (version.Major == 1 && version.Minor >= 9)));

        internal static void ConfigureBaronDetails(FieldInfo speciesName, IDictionary effectPresets)
        {
            ClearBaronDetails();
            _speciesName = speciesName;
            _effectPresets = effectPresets;
        }

        /// <summary>
        /// RebuildContent already reads four speciesinfo_baron_* entries. The old traits summary would
        /// replace all four with one unfinished line.
        /// </summary>
        internal static bool PreserveNativeBaronEntries(object speciesData) =>
            LocaleIdentity.IsActive() && _speciesName != null &&
            _speciesName.DeclaringType!.IsInstanceOfType(speciesData) &&
            string.Equals(_speciesName.GetValue(speciesData) as string, "Baron", StringComparison.Ordinal);

        /// <summary>
        /// Gunsaw 1.9 kept the old traits and dropped the Prideful tooltip from en.json. Check the 1.9
        /// IDs first so 1.8 keeps its own text.
        /// </summary>
        internal static bool TryGetVersionedEntry(string key, out string value)
        {
            value = string.Empty;
            if (_speciesName == null || !LocaleIdentity.IsActive()) return false;
            string? id = key == "species_baron_traits" ? "mods.GunsawGenetics.v19.species_baron_traits" :
                key == "statustip_prideful_title" ? "mods.GunsawGenetics.v19.keyword.prideful" :
                key == "statustip_prideful_desc" ? "mods.GunsawGenetics.v19.statustip_prideful_desc" : null;
            return id != null && ExternalLocalization.TryGet(id, out value);
        }

        internal static IEnumerable<CodeInstruction> LocalizeExpandedSettings(IEnumerable<CodeInstruction> instructions)
            => SemanticLiteralTranspiler.Wrap(instructions, SettingsIds);

        internal static IEnumerable<CodeInstruction> LocalizeConsole(IEnumerable<CodeInstruction> instructions)
            => SemanticLiteralTranspiler.Wrap(instructions, ConsoleIds);

        internal static IEnumerable<CodeInstruction> LocalizeSearch(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            // This is the title the search code looks for. If it differs from SettingsMenu's localized
            // title, the search box ends up off screen.
            return ProducerUiTranspiler.Wrap(UseCurrentSettingsTitle(instructions), __originalMethod, typeof(Gunsaw19LocalizationPatch));
        }

        internal static IEnumerable<CodeInstruction> UseCurrentSettingsTitle(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getter = typeof(Gunsaw19LocalizationPatch).GetMethod(nameof(CurrentSettingsTitle), BindingFlags.Static | BindingFlags.NonPublic)!;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand as string == "Settings")
                { instruction.opcode = OpCodes.Call; instruction.operand = getter; }
                yield return instruction;
            }
        }

        private static string CurrentSettingsTitle() => Locale.GetOther("settings");

        private static void SetText(TMP_Text target, string original, string producer)
        {
            SearchBindings.SetText(target, original, (active, value) => active && value == "Search"
                ? ExternalLocalization.Get("mods.GunsawGenetics.settings.search", value) : value);
        }

        internal static void RefreshForCurrentLocale()
        {
            bool active = LocaleIdentity.IsActive();
            SearchBindings.Refresh(active);
            if (!active) ClearAliases();
        }
        internal static void ClearSearch() => SearchBindings.Clear();

        private static void LocalizeEffectTokens(ref string rawText)
        {
            if (!LocaleIdentity.IsActive() || _effectPresets == null || string.IsNullOrEmpty(rawText)) return;
            // Point the translated keyword at the original preset. The parser then measures the new
            // word and keeps its colors, motion and tooltip.
            rawText = ReplaceEffectToken(rawText, "Prideful", "mods.GunsawGenetics.v19.keyword.prideful");
            rawText = ReplaceEffectToken(rawText, "Herbivore", "mods.GunsawGenetics.v19.keyword.herbivore");
        }

        private static string ReplaceEffectToken(string rawText, string token, string id)
        {
            if (_effectPresets == null || !rawText.Contains("{" + token + "}") || !_effectPresets.Contains(token)) return rawText;
            if (!ExternalLocalization.TryGet(id, out string display) || string.IsNullOrWhiteSpace(display) ||
                display.IndexOfAny(new[] { '{', '}', '<', '>', '\r', '\n' }) >= 0) return rawText;
            object preset = _effectPresets[token]!;
            if (_effectPresets.Contains(display) && !ReferenceEquals(_effectPresets[display], preset)) return rawText;
            if (!_effectPresets.Contains(display))
            { _effectPresets.Add(display, preset); AddedAliases[display] = preset; }
            return rawText.Replace("{" + token + "}", "{" + display + "}");
        }

        private static void ClearAliases()
        {
            if (_effectPresets != null)
                foreach (var entry in AddedAliases)
                    if (_effectPresets.Contains(entry.Key) && ReferenceEquals(_effectPresets[entry.Key], entry.Value))
                        _effectPresets.Remove(entry.Key);
            AddedAliases.Clear();
        }

        internal static void ClearBaronDetails()
        {
            ClearAliases(); _speciesName = null; _effectPresets = null;
        }
    }
}
