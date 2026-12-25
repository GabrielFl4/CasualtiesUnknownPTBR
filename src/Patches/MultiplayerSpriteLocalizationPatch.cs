using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;

namespace CasualtiesUnknownPTBR.Patches
{
    // Translates Multiplayer Sprite Replacer controls and console help while keeping the commands
    // players type intact.
    internal static partial class MultiplayerSpriteLocalizationPatch
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        // Saves the original descriptions and arguments so each module can restore its own controls.
        private sealed class Module
        {
            internal readonly ProducerUiBindings Ui = new ProducerUiBindings();
            internal readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();
            internal readonly Dictionary<ConfigEntryBase, ConfigDescription> Descriptions = new Dictionary<ConfigEntryBase, ConfigDescription>();
            internal readonly Dictionary<Command, (string Description, (string, string)[] Arguments)> Commands =
                new Dictionary<Command, (string, (string, string)[])>();
        }
        private static readonly Dictionary<string, Module> Modules = new Dictionary<string, Module>();

        private static IEnumerable<(string Type, string Name, string Expected)> FieldsFor(string module)
        {
            if (module == "ConfigMetadata")
            {
                yield return ("MsrConfig", "SlotKeybinds", "System.Collections.Generic.Dictionary`2<System.String,BepInEx.Configuration.ConfigEntry`1<UnityEngine.KeyCode>>");
                yield return ("MsrConfig", "VerboseLogging", "BepInEx.Configuration.ConfigEntry`1<System.Boolean>");
                yield return ("MsrConfig", "AutoRefreshSkins", "BepInEx.Configuration.ConfigEntry`1<System.Boolean>");
                yield return ("MsrConfig", "AutoRefreshInterval", "BepInEx.Configuration.ConfigEntry`1<System.Single>");
            }
            if (module == "ConsoleMessages") yield return ("MsrConsoleCommands", "_command", "Command");
        }
        internal static void ProbeModule(string module, CompatibilityProbe probe)
        {
            foreach (var member in FieldsFor(module))
            {
                FieldInfo? field = probe.Type(member.Type)?.GetField(member.Name, Members);
                probe.Require(field != null && field.IsStatic && CompatibilityProbe.SignatureTypeName(field.FieldType) == member.Expected,
                    member.Type + "." + member.Name + ": " + member.Expected);
            }
            if (module == "ConfigMetadata")
                probe.Require(typeof(ConfigEntryBase).GetField("<Description>k__BackingField", Members)?.FieldType == typeof(ConfigDescription),
                    "ConfigEntryBase.Description display metadata backing field");
        }
        internal static void ConfigureModule(string module, Assembly assembly)
        {
            if (Modules.ContainsKey(module)) return;
            var state = new Module();
            foreach (var member in FieldsFor(module))
                state.Fields[member.Name] = assembly.GetType(member.Type)!.GetField(member.Name, Members)!;
            if (module == "ConfigMetadata") state.Fields["Description"] = typeof(ConfigEntryBase).GetField("<Description>k__BackingField", Members)!;
            Modules[module] = state;
        }
        internal static void ActivateModule(string module)
        {
            if (module == "ConfigMetadata") RefreshConfigPostfix();
            if (module == "ConsoleMessages") RefreshCommandPostfix();
        }
        internal static void ClearModule(string module)
        {
            if (!Modules.TryGetValue(module, out Module state)) return;
            if (module == "ConfigMetadata")
                foreach (var entry in state.Descriptions) state.Fields["Description"].SetValue(entry.Key, entry.Value);
            if (module == "ConsoleMessages") ApplyCommands(state, false);
            state.Ui.Clear();
            Modules.Remove(module);
        }
        internal static void RefreshForCurrentLocale()
        {
            foreach (var entry in Modules.ToArray())
            {
                try
                {
                    if (entry.Key == "ConfigMetadata") RefreshConfigPostfix();
                    if (entry.Key == "ConsoleMessages") RefreshCommandPostfix();
                    entry.Value.Ui.Refresh(LocaleIdentity.IsActive());
                }
                catch (Exception exception)
                { Plugin.Log?.LogWarning("[PTBR] MSR " + entry.Key + " locale refresh: " + exception.Message); }
            }
        }

        private static IEnumerable<CodeInstruction> BindDisplayCalls(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
            => ProducerUiTranspiler.Wrap(instructions, __originalMethod, typeof(MultiplayerSpriteLocalizationPatch));
        private static void SetText(TMP_Text target, string original, string producer)
        {
            if (!Modules.TryGetValue("SettingsUi", out Module state)) { target.text = original; return; }
            state.Ui.SetText(target, original, (active, value) => Translate(producer, active, value), producer);
        }

        // Translate the line where MSR displays it. The network still needs the original.
        private static void LocalizeConsole(ref string __0) => __0 = Translate("MsrUtil::ConsoleLog", LocaleIdentity.IsActive(), __0);
        internal static string Translate(string producer, bool active, string original)
        {
            if (!active || original == null || !ProducerIds.TryGetValue(producer, out string[] ids)) return original!;
            const string consolePrefix = "[MSR] ";
            if (producer == "MsrUtil::ConsoleLog" && original.StartsWith(consolePrefix, StringComparison.Ordinal))
                return consolePrefix + Translate(producer, true, original.Substring(consolePrefix.Length));
            foreach (ProducerTextRule rule in ids.Select(id => Rules[id]).OrderBy(rule => rule.Formatted))
                if (rule.Matches(original)) return rule.Render(true, original, ExternalLocalization.Get);
            return original;
        }

        private static void RefreshConfigPostfix()
        {
            if (!Modules.TryGetValue("ConfigMetadata", out Module state)) return;
            var entries = new List<ConfigEntryBase>();
            if (state.Fields["SlotKeybinds"].GetValue(null) is IDictionary slots)
                foreach (object value in slots.Values) if (value is ConfigEntryBase entry) entries.Add(entry);
            foreach (string name in new[] { "VerboseLogging", "AutoRefreshSkins", "AutoRefreshInterval" })
                if (state.Fields[name].GetValue(null) is ConfigEntryBase entry) entries.Add(entry);
            foreach (ConfigEntryBase entry in entries)
            {
                if (!state.Descriptions.TryGetValue(entry, out ConfigDescription original))
                    state.Descriptions[entry] = original = entry.Description;
                string translated = Translate("MsrConfig::Bind", LocaleIdentity.IsActive(), original.Description);
                // Only the description changes. BepInEx still uses the same key, range and tags.
                state.Fields["Description"].SetValue(entry, translated == original.Description ? original :
                    new ConfigDescription(translated, original.AcceptableValues, original.Tags));
            }
        }
        private static void RefreshCommandPostfix()
        {
            if (!Modules.TryGetValue("ConsoleMessages", out Module state)) return;
            if (state.Fields["_command"].GetValue(null) is Command command && !state.Commands.ContainsKey(command))
                state.Commands[command] = (command.description, command.argDescription?.ToArray() ?? Array.Empty<(string, string)>());
            ApplyCommands(state, LocaleIdentity.IsActive());
        }
        private static void ApplyCommands(Module state, bool active)
        {
            foreach (var entry in state.Commands)
            {
                Command command = entry.Key;
                command.description = active ? Get("console.description") : entry.Value.Description;
                // These names appear in the help. The parser reads the original arguments.
                if (entry.Value.Arguments.Length != 2 || command.argDescription == null || command.argDescription.Length != 2) continue;
                command.argDescription[0] = active ? (Get("console.action"), entry.Value.Arguments[0].Item2) : entry.Value.Arguments[0];
                command.argDescription[1] = active ? (Get("console.value"), Get("console.valueDescription")) : entry.Value.Arguments[1];
            }
        }
        private static string Get(string suffix)
        { var rule = Rules["mods.MultiplayerSpriteReplacer." + suffix]; return ExternalLocalization.Get(rule.Id, rule.English); }
    }
}
