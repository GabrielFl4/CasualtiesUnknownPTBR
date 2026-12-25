using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    // Keeps the QoL settings menu and its preview in sync when the player changes languages.
    internal static partial class QolSettingsLocalizationPatch
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        // Saves the name and description on the original setting so we can restore both in place.
        private sealed class MetadataSnapshot
        {
            internal object Definition = null!;
            internal string Id = string.Empty;
            internal string Name = string.Empty;
            internal string Description = string.Empty;
            internal FieldInfo NameField = null!;
            internal FieldInfo DescriptionField = null!;
        }
        // Keeps each module's controls and original labels together for the next language change.
        private sealed class Module
        {
            internal Assembly Assembly = null!;
            internal readonly ProducerUiBindings Ui = new ProducerUiBindings();
            internal readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();
            internal readonly List<MetadataSnapshot> Metadata = new List<MetadataSnapshot>();
            internal readonly Dictionary<string, string> OriginalLiterals = new Dictionary<string, string>();
            internal Func<string, string, string>? NativeGet;
            internal Action? RefreshPreview;
            internal bool Restoring;
        }
        private static readonly Dictionary<string, Module> Modules = new Dictionary<string, Module>();
        private static readonly Dictionary<string, string> ProducerModules;
        static QolSettingsLocalizationPatch()
        {
            ProducerModules = Targets.ToDictionary(target => target.TypeName + "::" + target.MethodName,
                target => target.ModuleId, StringComparer.Ordinal);
        }
        private static readonly Dictionary<string, (string NameKey, string DescriptionKey, string Name, string Description)> NativeMetadata =
            new Dictionary<string, (string, string, string, string)>(StringComparer.Ordinal)
            {
                ["qol.input.quickstash"] = ("qol.keybind.quick_stash.name", "qol.keybind.quick_stash.description", "Quick Stash",
                    "Quickly move the item under the cursor into an available inventory slot, wearable slot, or carried container."),
                ["qol.input.inventoryinteraction"] = ("qol.keybind.inventory_interaction.name", "qol.keybind.inventory_interaction.description",
                    "Inventory Interaction Modifier", "Hold while dragging items to swap containers or move compatible tools and batteries into containers."),
            };

        private static IEnumerable<(string Type, string Name, string Expected)> FieldsFor(string module)
        {
            if (module == "Settings")
            {
                yield return ("QoL_Unknown.ModOptionsMenu", "Definitions", "System.Collections.Generic.List`1<QoL_Unknown.ModOptionDefinition>");
                yield return ("QoL_Unknown.ModOptionsMenu", "CustomDefinitions", "System.Collections.Generic.List`1<QoL_Unknown.ModCustomSettingDefinition>");
                yield return ("QoL_Unknown.ModOptionsMenu", "LiteralLocale", "System.Collections.Generic.Dictionary`2<System.String,System.String>");
                foreach (string type in new[] { "QoL_Unknown.ModOptionDefinition", "QoL_Unknown.ModCustomSettingDefinition" })
                    foreach (string name in new[] { "Id", "Label", "Description" }) yield return (type, name, "System.String");
            }
            if (module == "ModuleMenu")
            {
                yield return ("QoL_Unknown.QoLSettingsMenu", "geofruitOptionsList", "UnityEngine.GameObject");
                yield return ("QoL_Unknown.QoLMenuButton", "label", "TMPro.TextMeshProUGUI");
            }
            if (module == "PresenceEditor") yield return ("QoL_Unknown.DiscordPresenceEditor", "panel", "UnityEngine.GameObject");
        }

        internal static void ProbeModule(string module, CompatibilityProbe probe)
        {
            foreach (var member in FieldsFor(module))
            {
                Type? type = probe.Type(member.Type);
                FieldInfo? field = type?.GetField(member.Name, Members);
                probe.Require(field != null && CompatibilityProbe.SignatureTypeName(field.FieldType) == member.Expected,
                    member.Type + "." + member.Name + ": " + member.Expected);
            }
            if (module == "Settings")
            {
                ProducerUiBindings.ProbeDropdown(probe);
                FieldInfo? spawned = typeof(SettingsMenu).GetField("spawnedSettings", Members);
                probe.Require(spawned?.FieldType == typeof(List<GameObject>), "SettingsMenu.spawnedSettings: List<GameObject>");
                probe.Producer(new OptionalPatchTarget(module, "QoL_Unknown.ModLocale", "Get",
                    new[] { "System.String", "System.String" }, "System.String"));
                probe.Producer(new OptionalPatchTarget(module, "QoL_Unknown.QoLModSettings", "BindLayerModifierFrequencyRow",
                    new[] { "UnityEngine.GameObject" }));
            }
        }

        internal static void ConfigureModule(string module, Assembly assembly)
        {
            if (Modules.ContainsKey(module)) return;
            var state = new Module { Assembly = assembly };
            foreach (var member in FieldsFor(module))
                state.Fields[member.Type + "." + member.Name] = assembly.GetType(member.Type)!.GetField(member.Name, Members)!;
            if (module == "Settings")
            {
                state.Fields["spawnedSettings"] = typeof(SettingsMenu).GetField("spawnedSettings", Members)!;
                state.NativeGet = (Func<string, string, string>)assembly.GetType("QoL_Unknown.ModLocale")!
                    .GetMethod("Get", Members)!.CreateDelegate(typeof(Func<string, string, string>));
            }
            if (module == "PresenceEditor")
                state.RefreshPreview = (Action)assembly.GetType("QoL_Unknown.DiscordPresenceEditor")!
                    .GetMethod("RefreshPreview", Members)!.CreateDelegate(typeof(Action));
            Modules[module] = state;
        }

        internal static void ActivateModule(string module)
        {
            if (module == "Settings") { CaptureMetadata(); ApplyMetadata(LocaleIdentity.IsActive()); }
            if (module == "ModuleMenu") BindExistingModuleMenu();
        }

        internal static void ClearModule(string module)
        {
            if (!Modules.TryGetValue(module, out Module state)) return;
            state.Restoring = true;
            if (module == "Settings")
            {
                foreach (MetadataSnapshot entry in state.Metadata)
                { entry.NameField.SetValue(entry.Definition, entry.Name); entry.DescriptionField.SetValue(entry.Definition, entry.Description); }
                if (state.Fields["QoL_Unknown.ModOptionsMenu.LiteralLocale"].GetValue(null) is IDictionary<string, string> literals)
                    foreach (var entry in state.OriginalLiterals) literals[entry.Key] = entry.Value;
            }
            state.Ui.Clear();
            Modules.Remove(module);
        }

        internal static void RefreshForCurrentLocale()
        {
            foreach (var entry in Modules.ToArray())
            {
                try
                {
                    if (entry.Key == "Settings") { CaptureMetadata(); ApplyMetadata(LocaleIdentity.IsActive()); }
                    entry.Value.Ui.Refresh(LocaleIdentity.IsActive());
                    if (entry.Key == "PresenceEditor" && entry.Value.Fields["QoL_Unknown.DiscordPresenceEditor.panel"].GetValue(null) is GameObject panel && panel != null)
                        entry.Value.RefreshPreview!();
                }
                catch (Exception exception)
                { Plugin.Log?.LogWarning("[PTBR] QoL " + entry.Key + " locale refresh: " + exception.Message); }
            }
        }

        private static void RegisterMetadataPostfix(bool __result)
        { if (__result) { CaptureMetadata(); ApplyMetadata(LocaleIdentity.IsActive()); } }
        private static void RefreshMetadataPostfix() => ApplyMetadata(LocaleIdentity.IsActive());
        private static void CaptureMetadata()
        {
            if (!Modules.TryGetValue("Settings", out Module state)) return;
            foreach (string list in new[] { "Definitions", "CustomDefinitions" })
            {
                if (!(state.Fields["QoL_Unknown.ModOptionsMenu." + list].GetValue(null) is IEnumerable definitions)) continue;
                foreach (object definition in definitions)
                {
                    if (definition == null || state.Metadata.Any(item => ReferenceEquals(item.Definition, definition))) continue;
                    string type = definition.GetType().FullName!;
                    if (!state.Fields.TryGetValue(type + ".Id", out FieldInfo idField)) continue;
                    string id = (string)idField.GetValue(definition);
                    if (!MetadataIds.ContainsKey(id) && !NativeMetadata.ContainsKey(id)) continue;
                    FieldInfo label = state.Fields[type + ".Label"], description = state.Fields[type + ".Description"];
                    state.Metadata.Add(new MetadataSnapshot { Definition = definition, Id = id,
                        NameField = label, DescriptionField = description,
                        Name = (string)label.GetValue(definition),
                        Description = (string)description.GetValue(definition) });
                }
            }
        }
        private static string MetadataText(Module state, MetadataSnapshot entry, bool description, bool active)
        {
            string original = description ? entry.Description : entry.Name;
            if (state.Restoring) return original;
            if (NativeMetadata.TryGetValue(entry.Id, out var native))
                return state.NativeGet!(description ? native.DescriptionKey : native.NameKey,
                    description ? native.Description : native.Name);
            if (!active) return original;
            var ids = MetadataIds[entry.Id];
            return ExternalLocalization.Get(description ? ids.Description : ids.Name, original);
        }
        private static void ApplyMetadata(bool active)
        {
            if (!Modules.TryGetValue("Settings", out Module state)) return;
            var literals = state.Fields["QoL_Unknown.ModOptionsMenu.LiteralLocale"].GetValue(null) as IDictionary<string, string>;
            foreach (MetadataSnapshot entry in state.Metadata)
            {
                string name = MetadataText(state, entry, false, active), description = MetadataText(state, entry, true, active);
                entry.NameField.SetValue(entry.Definition, name);
                entry.DescriptionField.SetValue(entry.Definition, description);
                foreach (var text in new[] { (Key: "gameset" + entry.Id, Value: name, Original: entry.Name),
                    (Key: "gameset" + entry.Id + "dsc", Value: description, Original: entry.Description) })
                {
                    if (literals == null || !literals.ContainsKey(text.Key)) continue;
                    if (!state.OriginalLiterals.ContainsKey(text.Key)) state.OriginalLiterals[text.Key] = literals[text.Key];
                    literals[text.Key] = text.Value;
                }
            }
        }
        private static void BindMetadataRowsPostfix(SettingsMenu __0, Setting.SettingCategory __1)
        {
            if (!Modules.TryGetValue("Settings", out Module state) || __0 == null ||
                !(state.Fields["spawnedSettings"].GetValue(__0) is List<GameObject> rows)) return;
            // Follow RelabelStandardRows so each label stays with its setting.
            var settings = Settings.GetAllSettings().Where(setting => setting != null && setting.category == __1).ToArray();
            for (int index = 0; index < rows.Count; index++)
            {
                GameObject row = rows[index];
                if (row == null || row.transform.childCount == 0) continue;
                MetadataSnapshot? metadata = state.Metadata.FirstOrDefault(item => item.Id == row.name);
                if (metadata == null && index < settings.Length) metadata = state.Metadata.FirstOrDefault(item => item.Id == settings[index].name);
                if (metadata == null) continue;
                MetadataSnapshot captured = metadata;
                Transform labelRoot = row.transform.GetChild(0);
                TMP_Text label = labelRoot.GetComponent<TMP_Text>();
                if (label != null) state.Ui.SetText(label, captured.Name, (active, _) => MetadataText(state, captured, false, active),
                    "QoL_Unknown.ModOptionsMenu::RelabelStandardRows [" + captured.Id + "]");
                UITooltip tip = labelRoot.GetComponent<UITooltip>();
                if (tip == null) continue;
                state.Ui.SetTooltip(tip, false, captured.Name, (active, _) => MetadataText(state, captured, false, active));
                state.Ui.SetTooltip(tip, true, captured.Description, (active, _) => MetadataText(state, captured, true, active));
            }
        }

        private static void BindExistingModuleMenu()
        {
            if (!Modules.TryGetValue("ModuleMenu", out Module state)) return;
            const string source = "QoL_Unknown.QoLSettingsMenu+<SetupCustomMenu>d__13::MoveNext";
            if (state.Fields["QoL_Unknown.QoLSettingsMenu.geofruitOptionsList"].GetValue(null) is GameObject root && root != null)
                foreach (Transform row in root.transform)
                {
                    // Limit this pass to the labels SetupCustomMenu adds directly.
                    if (!row.name.StartsWith("Toggle_qol_", StringComparison.Ordinal)) continue;
                    TMP_Text? label = row.Find("Label")?.GetComponent<TMP_Text>();
                    if (label != null) SetText(label, label.text, source);
                }
            FieldInfo header = state.Fields["QoL_Unknown.QoLMenuButton.label"];
            foreach (UnityEngine.Object controller in Resources.FindObjectsOfTypeAll(header.DeclaringType))
                if (controller != null && header.GetValue(controller) is TMP_Text label && label != null)
                    SetText(label, "QoL\nSettings", source);
        }

        private static IEnumerable<CodeInstruction> BindDisplayCalls(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
            => ProducerUiTranspiler.Wrap(instructions, __originalMethod, typeof(QolSettingsLocalizationPatch));
        private static IEnumerable<CodeInstruction> LocalizeAlerts(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            string producer = __originalMethod.DeclaringType!.FullName + "::" + __originalMethod.Name;
            var ids = ProducerIds[producer].Select(id => Rules[id]).Where(rule => !rule.Formatted)
                .ToDictionary(rule => rule.English, rule => rule.Id, StringComparer.Ordinal);
            return SemanticLiteralTranspiler.Wrap(instructions, ids);
        }
        private static Module? State(string producer) => ProducerModules.TryGetValue(producer, out string module) &&
            Modules.TryGetValue(module, out Module state) ? state : null;
        private static void SetText(TMP_Text label, string original, string producer)
        {
            Module? state = State(producer);
            if (state == null) { label.text = original; return; }
            state.Ui.SetText(label, original, (active, text) => Translate(producer, active, text), producer);
        }
        private static void SetTooltipName(UITooltip tip, string original, string producer) => SetTooltip(tip, original, producer, false);
        private static void SetTooltipDescription(UITooltip tip, string original, string producer) => SetTooltip(tip, original, producer, true);
        private static void SetTooltip(UITooltip tip, string original, string producer, bool description)
        {
            Module? state = State(producer);
            if (state == null) { if (description) tip.tipDesc = original; else tip.tipName = original; return; }
            state.Ui.SetTooltip(tip, description, original, (active, text) => Translate(producer, active, text));
        }
        private static void AddOptions(TMP_Dropdown dropdown, List<string> original, string producer)
        {
            Module? state = State(producer);
            if (state == null) { dropdown.AddOptions(original); return; }
            // BindDensityRow also lists entity IDs and resource paths. Only the modifier row has
            // labels we can translate.
            string displayProducer = producer == "QoL_Unknown.QoLModSettings::BindDensityRow" &&
                dropdown.transform.parent != null && dropdown.transform.parent.name == "qol.game.layermodifierdensity"
                ? "QoL_Unknown.QoLModSettings::BindLayerModifierFrequencyRow" : producer;
            state.Ui.AddOptions(dropdown, original, (active, text) => Translate(displayProducer, active, text));
        }

        internal static string Translate(string producer, bool active, string original)
        {
            if (!active || original == null || !ProducerIds.TryGetValue(producer, out string[] ids)) return original!;
            if (producer.Contains("<SetupCustomMenu>b__1"))
            {
                const string begin = "<color=#FFEA00>";
                const string boundary = "</color>\n<color=#aaaaaa>";
                int end = original.IndexOf(boundary, StringComparison.Ordinal);
                if (original.StartsWith(begin, StringComparison.Ordinal) && end >= begin.Length)
                {
                    string raw = original.Substring(begin.Length, end - begin.Length) + original.Substring(end + "</color>".Length);
                    string translated = TranslateRules(ids, raw);
                    if (translated != raw)
                    {
                        int newline = translated.IndexOf('\n');
                        return newline < 0 ? begin + translated + "</color>" : begin + translated.Substring(0, newline) + "</color>" + translated.Substring(newline);
                    }
                }
            }
            if (producer == "QoL_Unknown.ModManagementSettings::PrepareSpawnedRow")
            {
                Match row = ManagementRow.Match(original);
                if (row.Success)
                {
                    string version = row.Groups[3].Success ? " <color=#E6A15A>" + Format("modManagement.nexusVersion", row.Groups[3].Value) + "</color>" : "";
                    string queued = row.Groups[7].Success ? "  <color=#7CFF7C>" + Format("modManagement.queued",
                        Get("modManagement." + (row.Groups[7].Value == "Enable" ? "enable" : "disable"))) + "</color>" : "";
                    return row.Groups[1].Value + row.Groups[2].Value + version + "\n<size=80%><color=#b6b6b6>" + row.Groups[4].Value +
                        "</color>  <color=" + row.Groups[5].Value + ">" + Get("modManagement." + (row.Groups[6].Value == "Enabled" ? "enabled" : "disabled")) + "</color>" + queued + "</size>";
                }
            }
            if (producer == "QoL_Unknown.DiscordPresenceEditor::SetStatus")
            {
                const string error = "State rule error: ";
                if (original.StartsWith(error, StringComparison.Ordinal)) return Format("presenceEditor.ruleError", TranslateRuleError(original.Substring(error.Length)));
                foreach (string field in new[] { "State", "Details", "Large tooltip", "Small tooltip" })
                    if (original == "Reset " + field + ".") return Format("presenceEditor.resetField", field == "State" ? Get("presenceEditor.stateRules") :
                        Translate("QoL_Unknown.DiscordPresenceEditor::CreateText", true, field));
            }
            return TranslateRules(ids, original);
        }
        private static readonly Regex ManagementRow = new Regex(
            @"\A(.*?)( <color=#9a9a9a>\(v.*?\)</color>)?(?: <color=#E6A15A>\(v(.*?) Nexus version\)</color>)?\n<size=80%><color=#b6b6b6>(.*?)</color>  <color=(#[A-Fa-f0-9]+)>(Enabled|Disabled)</color>(?:  <color=#7CFF7C>Queued: (Enable|Disable)</color>)?</size>\z", RegexOptions.Singleline);
        private static string TranslateRuleError(string error)
        {
            // Translate the error after parsing. The rule editor needs the original literals and
            // variable names.
            var errorRules = Rules.Values.Where(rule => rule.Id.StartsWith("mods.QoLUnknown.presenceEditor.error.", StringComparison.Ordinal));
            foreach (ProducerTextRule rule in errorRules) if (rule.Matches(error)) return rule.Render(true, error, ExternalLocalization.Get);
            Match line = Regex.Match(error, @"\ALine ([0-9]+): (.*)\z", RegexOptions.Singleline);
            return line.Success ? Format("presenceEditor.errorLine", line.Groups[1].Value, TranslateRuleError(line.Groups[2].Value)) : error;
        }
        private static string TranslateRules(IEnumerable<string> ids, string original)
        {
            foreach (ProducerTextRule rule in ids.Select(id => Rules[id]).OrderBy(rule => rule.Formatted).ThenByDescending(rule => rule.English.Length))
                if (rule.Matches(original)) return rule.Render(true, original, ExternalLocalization.Get);
            return original;
        }
        private static string Get(string suffix)
        { var rule = Rules["mods.QoLUnknown." + suffix]; return ExternalLocalization.Get(rule.Id, rule.English); }
        private static string Format(string suffix, params object[] args)
        { var rule = Rules["mods.QoLUnknown." + suffix]; return ExternalLocalization.Format(rule.Id, rule.English, args); }
    }
}
