using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    // Looks up ScavSex methods at runtime so Aqua can load without the optional DLL.
    internal static partial class ScavSexLocalizationPatch
    {
        private const string Id = "mods.ScavSexMod.";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private static readonly HashSet<string> ActiveModules = new HashSet<string>();
        private static readonly ProducerUiBindings Bindings = new ProducerUiBindings();
        private static readonly Dictionary<ConfigEntryBase, ConfigDescription> OriginalDescriptions = new Dictionary<ConfigEntryBase, ConfigDescription>();
        private static readonly Dictionary<Command, (string Description, (string, string)[] Arguments)> OriginalCommands =
            new Dictionary<Command, (string, (string, string)[])>();
        private static readonly string[] CommandNames = { "sethorny", "sethardness", "setbody", "setdicktype", "setrep", "setprotection", "setstd" };
        private static ConfigFile? _config;
        private static FieldInfo? _description;
        private static GlobalDark? _banner;

        internal static void ProbeModule(string module, CompatibilityProbe probe)
        {
            if (module == "ConfigMetadata")
            {
                probe.Method(probe.Type("ScavPrototypeSexMod.Plugin"), "get_SexModConfig", Type.EmptyTypes);
                probe.Require(typeof(ConfigEntryBase).GetField("<Description>k__BackingField", Members)?.FieldType == typeof(ConfigDescription),
                    "ConfigEntryBase.Description metadata backing field");
            }
        }

        internal static void Activate(string module, Assembly assembly)
        {
            ActiveModules.Add(module);
            if (module == "Ui")
                foreach (GlobalDark banner in Resources.FindObjectsOfTypeAll<GlobalDark>())
                    if (banner != null) BannerPostfix(banner);
            if (module == "ConfigMetadata")
            {
                _description = typeof(ConfigEntryBase).GetField("<Description>k__BackingField", Members)!;
                _config = (ConfigFile?)assembly.GetType("ScavPrototypeSexMod.Plugin")!
                    .GetProperty("SexModConfig", Members)!.GetValue(null);
            }
            RefreshForCurrentLocale();
        }

        internal static void Clear(string module)
        {
            ActiveModules.Remove(module);
            if (module == "Ui") { Bindings.Clear(); _banner = null; }
            if (module == "ConfigMetadata")
            {
                foreach (var entry in OriginalDescriptions) _description?.SetValue(entry.Key, entry.Value);
                OriginalDescriptions.Clear(); _config = null; _description = null;
            }
            if (module == "Console") { ApplyCommands(false); OriginalCommands.Clear(); }
        }

        internal static void RefreshForCurrentLocale()
        {
            if (ActiveModules.Contains("NativeLocale")) ApplyNative(Locale.currentLang);
            if (ActiveModules.Contains("Items") && Item.GlobalItems != null)
                foreach (string id in ItemNames.Keys)
                    if (Item.GlobalItems.TryGetValue(id, out ItemInfo info)) ApplyItem(id, info);
            if (ActiveModules.Contains("ConfigMetadata")) RefreshConfig();
            if (ActiveModules.Contains("Console")) RefreshCommands();
            if (ActiveModules.Contains("Ui"))
            {
                Bindings.Refresh(LocaleIdentity.IsActive());
                if (_banner != null) BannerPostfix(_banner);
            }
        }

        internal static void ApplyNative(Language? language)
        {
            if (language == null || !LocaleIdentity.IsActive()) return;
            foreach (var entry in NativeEnglish)
            {
                int separator = entry.Key.IndexOf('.');
                string category = entry.Key.Substring(0, separator), key = entry.Key.Substring(separator + 1);
                Dictionary<string, string>? section = category == "item" ? language.main :
                    category == "building" ? language.buildings : category == "moodle" ? language.moodles : language.other;
                if (section != null) section[key] = ExternalLocalization.Get(Id + "native." + entry.Key, entry.Value);
            }
        }

        private static void InjectPostfix(Language __0) => ApplyNative(__0);

        // ScavSex also uses LoadLocale("en") for persistent keys.
        // Translate the result of GetLocale instead.
        internal static bool GetLocalePrefix(string __0, string __1, ref string __result)
        {
            if (!LocaleIdentity.IsActive() || !NativeEnglish.TryGetValue(__0 + "." + __1, out string english)) return true;
            __result = ExternalLocalization.Get(Id + "native." + __0 + "." + __1, english);
            return false;
        }

        private static void RegisterItemPrefix(string __0, ItemInfo __1) => ApplyItem(__0, __1);
        internal static void ApplyItem(string id, ItemInfo info)
        {
            if (info == null || !ItemNames.TryGetValue(id, out string name)) return;
            info.fullName = LocaleIdentity.IsActive() ? ExternalLocalization.Get(Id + "items." + id + ".name", name) : name;
            info.description = LocaleIdentity.IsActive() ? ExternalLocalization.Get(Id + "items." + id + ".description", ItemDescriptions[id]) : ItemDescriptions[id];
        }

        internal static IEnumerable<CodeInstruction> Literals(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            string producer = __originalMethod.DeclaringType!.FullName + "::" + __originalMethod.Name;
            return LiteralIds.TryGetValue(producer, out Dictionary<string, string> ids)
                ? SemanticLiteralTranspiler.Wrap(instructions, ids) : instructions;
        }

        private static IEnumerable<CodeInstruction> Ui(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
            => ProducerUiTranspiler.Wrap(KeepUiSourceEnglish(instructions), __originalMethod, typeof(ScavSexLocalizationPatch));

        // Keep the English source inside UIManager so switching
        // languages twice restores the original labels.
        internal static IEnumerable<CodeInstruction> KeepUiSourceEnglish(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method &&
                    method.DeclaringType?.FullName == "ScavPrototypeSexMod.Managers.FileLoader" && method.Name == "GetLocale")
                    instruction.operand = AccessTools.Method(typeof(ScavSexLocalizationPatch), nameof(NativeUiEnglish));
                yield return instruction;
            }
        }
        private static string NativeUiEnglish(string category, string key)
            => NativeEnglish.TryGetValue(category + "." + key, out string value) ? value : key;

        private static void SetText(TMP_Text target, string original, string producer)
        {
            Bindings.SetText(target, original, (active, value) => RenderUi(active, value), producer);
            if (LocaleIdentity.IsActive()) PixelFontResolver.TryApplyCompatiblePixelFont(target, "ScavSexMod");
        }
        private static void SetTooltipName(UITooltip target, string original, string producer)
            => Bindings.SetTooltip(target, false, original, RenderUi);
        private static void SetTooltipDescription(UITooltip target, string original, string producer)
            => Bindings.SetTooltip(target, true, original, RenderUi);

        internal static string RenderUi(bool active, string original)
        {
            if (!active) return original;
            if (original == "GENDER") return ExternalLocalization.Get(Id + "ui.gender", original);
            foreach (string status in new[] { "Male", "Female", "Intersex", "NonBinary" })
                if (original == "You are " + status + ".")
                    return ExternalLocalization.Format(Id + "ui.status", "You are {0}.",
                        ExternalLocalization.Get(Id + "ui.status." + status, status));
            return UiIds.TryGetValue(original, out string id) ? ExternalLocalization.Get(id, original) : original;
        }

        private static void BannerPostfix(GlobalDark __0)
        {
            // The full game no longer draws the beta banner.
            _banner = __0;
        }

        internal static void RefreshBannerIfInstalled()
        {
            if (ActiveModules.Contains("Ui") && _banner != null) BannerPostfix(_banner);
        }

        private static string Metadata(Dictionary<string, string> ids, string original, bool active)
            => active && ids.TryGetValue(original, out string id) ? ExternalLocalization.Get(id, original) : original;

        private static void RefreshConfig()
        {
            if (_config == null || _description == null) return;
            foreach (var pair in _config)
            {
                ConfigEntryBase entry = pair.Value;
                if (!OriginalDescriptions.TryGetValue(entry, out ConfigDescription original))
                    OriginalDescriptions[entry] = original = entry.Description;
                string text = Metadata(ConfigIds, original.Description, LocaleIdentity.IsActive());
                if (LocaleIdentity.IsActive() && UiIds.TryGetValue(original.Description, out string id))
                    text = ExternalLocalization.Get(id, original.Description);
                _description.SetValue(entry, text == original.Description ? original :
                    new ConfigDescription(text, original.AcceptableValues, original.Tags));
            }
        }

        private static void RefreshCommands()
        {
            foreach (string name in CommandNames)
            {
                Command? command = ConsoleScript.SearchExact(name);
                if (command != null && !OriginalCommands.ContainsKey(command))
                    OriginalCommands[command] = (command.description, command.argDescription?.ToArray() ?? Array.Empty<(string, string)>());
            }
            ApplyCommands(LocaleIdentity.IsActive());
        }

        private static void ApplyCommands(bool active)
        {
            foreach (var entry in OriginalCommands)
            {
                entry.Key.description = Metadata(CommandIds, entry.Value.Description, active);
                var arguments = entry.Value.Arguments;
                if (entry.Key.argDescription == null || entry.Key.argDescription.Length != arguments.Length) continue;
                for (int index = 0; index < arguments.Length; index++)
                    entry.Key.argDescription[index] = (Metadata(CommandIds, arguments[index].Item1, active),
                        Metadata(CommandIds, arguments[index].Item2, active));
            }
        }
    }
}
