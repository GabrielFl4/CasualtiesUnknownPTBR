using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Reads Prosthetics 1.0.1 item text from Language and
    /// looks up temporary messages in the external catalog.
    /// </summary>
    internal static partial class ProstheticsLocalizationPatch
    {
        // Keeps each module's reflection results and callback for reapplying the current language.
        private sealed class ModuleState
        {
            internal Assembly Assembly = null!;
            internal Action ReapplyNative = null!;
            internal Action<string> Warning = null!;
            internal readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();
            internal readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();
        }

        // Saves the English metadata CUCore copied into ItemInfo.
        private sealed class ItemSnapshot
        {
            internal ItemInfo Item = null!;
            internal string Id = string.Empty;
            internal string Name = string.Empty;
            internal string Description = string.Empty;
        }

        // Remembers what we last wrote so a later status update wins.
        private sealed class TextBinding
        {
            internal TMP_Text Text = null!;
            internal string Module = string.Empty;
            internal string Id = string.Empty;
            internal string Last = string.Empty;
            internal UILocalizer? Localizer;
        }

        // Keeps each translation key at the same index as its option.
        private sealed class DropdownBinding
        {
            internal TMP_Dropdown Dropdown = null!;
            internal string Module = string.Empty;
            internal string[] Ids = Array.Empty<string>();
        }

        private static readonly Dictionary<string, ModuleState> Modules = new Dictionary<string, ModuleState>();
        private static readonly Dictionary<string, ItemSnapshot> NativeItems = new Dictionary<string, ItemSnapshot>();
        private static readonly List<TextBinding> TextBindings = new List<TextBinding>();
        private static readonly List<DropdownBinding> DropdownBindings = new List<DropdownBinding>();
        private static readonly List<UsableObject> Crates = new List<UsableObject>();
        private static readonly List<Command> Commands = new List<Command>();

        private static readonly (string Type, string Field)[] MenuFields =
        {
            ("NexusUpdater", "_popup"), ("NexusUpdater", "_menuButton"),
            ("CreditsScreen", "Lines"),
        };
        private static readonly (string Type, string Field)[] CyberFields =
        {
            ("CyberneticsUIController", "_instance"), ("CyberneticsUIController", "_panel"),
            ("CyberneticsHotbar", "_rebindPopup"), ("CyberneticsHotbar", "_root"),
        };

        internal static void ProbeModule(string moduleId, CompatibilityProbe probe)
        {
            foreach (var member in FieldsFor(moduleId))
            {
                FieldInfo? field = probe.Field(probe.Type(member.Type), member.Field);
                string expected = member.Field == "Lines" ? "System.String[]" :
                    member.Field == "_instance" ? "CyberneticsUIController" : "UnityEngine.GameObject";
                probe.Require(field != null && field.FieldType.FullName == expected,
                    member.Type + "." + member.Field + ": " + expected);
            }
            if (moduleId == "MenuSettings")
            {
                probe.Method(probe.Type("NexusUpdater"), "RefreshPopupContent", Type.EmptyTypes);
                probe.Method(probe.Type("NexusUpdater"), "RefreshMenuButton", Type.EmptyTypes);
            }
            if (moduleId == "Cybernetics")
            {
                probe.Method(probe.Type("CyberneticsUIController"), "RebuildContent", Type.EmptyTypes);
                FieldInfo? side = probe.Field(probe.Type("CyberneticsHotbar+SlotDef"), "sideLabel");
                probe.Require(side?.FieldType == typeof(string), "Hotbar sideLabel is a display string");
            }
        }

        private static IEnumerable<(string Type, string Field)> FieldsFor(string moduleId)
        {
            return moduleId == "MenuSettings" ? MenuFields : moduleId == "Cybernetics" ? CyberFields :
                Array.Empty<(string, string)>();
        }

        internal static void ConfigureModule(string moduleId, Assembly assembly, Action reapplyNative, Action<string> warning)
        {
            var state = new ModuleState { Assembly = assembly, ReapplyNative = reapplyNative, Warning = warning };
            foreach (var member in FieldsFor(moduleId))
                state.Fields[member.Type + "." + member.Field] =
                    assembly.GetType(member.Type)!.GetField(member.Field,
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!;
            if (moduleId == "MenuSettings")
            {
                state.Methods["RefreshPopupContent"] = GetMethod(assembly, "NexusUpdater", "RefreshPopupContent");
                state.Methods["RefreshMenuButton"] = GetMethod(assembly, "NexusUpdater", "RefreshMenuButton");
            }
            if (moduleId == "Cybernetics")
                state.Methods["RebuildContent"] = GetMethod(assembly, "CyberneticsUIController", "RebuildContent");
            Modules[moduleId] = state;
        }

        private static MethodInfo GetMethod(Assembly assembly, string type, string method) =>
            assembly.GetType(type)!.GetMethod(method,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static,
                null, Type.EmptyTypes, null)!;

        internal static void ClearModule(string moduleId)
        {
            Modules.Remove(moduleId);
            foreach (TextBinding binding in TextBindings.Where(binding => binding.Module == moduleId))
            {
                if (binding.Text != null) binding.Text.text = EnglishById[binding.Id];
                if (binding.Localizer != null && binding.Id == "mods.Prosthetics.menu.title")
                    binding.Localizer.key = EnglishById[binding.Id];
            }
            foreach (DropdownBinding binding in DropdownBindings.Where(binding => binding.Module == moduleId))
            {
                if (binding.Dropdown == null || binding.Dropdown.options.Count != binding.Ids.Length) continue;
                for (int index = 0; index < binding.Ids.Length; index++)
                    if (binding.Ids[index].Length != 0) binding.Dropdown.options[index].text = EnglishById[binding.Ids[index]];
                binding.Dropdown.RefreshShownValue();
            }
            TextBindings.RemoveAll(binding => binding.Module == moduleId);
            DropdownBindings.RemoveAll(binding => binding.Module == moduleId);
            if (moduleId == "NativeLocale")
            {
                foreach (ItemSnapshot snapshot in NativeItems.Values)
                {
                    if (snapshot.Id != "rippeddressing") snapshot.Item.fullName = snapshot.Name;
                    snapshot.Item.description = snapshot.Description;
                }
                NativeItems.Clear();
                ClearNativeBuildings();
            }
            if (moduleId == "Gameplay")
            {
                foreach (UsableObject crate in Crates) if (crate != null) crate.toggleString = "Unlock";
                Crates.Clear();
                ApplyCommands(false);
                Commands.Clear();
            }
        }

        // Wait for SetupItems to fill Language and CUCore to
        // copy it into ItemInfo before saving the originals.
        private static void NativeSetupPostfix()
        {
            if (!Modules.TryGetValue("NativeLocale", out ModuleState state)) return;
            CaptureNativeItems(true);
            state.ReapplyNative();
            ApplyNativeItems();
            ApplyNativeBuildings();
        }

        private static void NativePhantomPostfix()
        {
            if (!Modules.ContainsKey("NativeLocale")) return;
            CaptureNativeItems(false);
            ApplyNativeItems();
        }

        private static void CaptureNativeItems(bool replace)
        {
            if (Item.GlobalItems == null) return;
            foreach (string id in NativeItemIds.Concat(new[] { "_titanium_hand_phantom" }))
            {
                if (!Item.GlobalItems.TryGetValue(id, out ItemInfo item)) continue;
                if ((!replace || id == "_titanium_hand_phantom") && NativeItems.TryGetValue(id, out ItemSnapshot old) && ReferenceEquals(old.Item, item)) continue;
                NativeItems[id] = new ItemSnapshot { Item = item, Id = id, Name = item.fullName, Description = item.description };
            }
        }

        private static void ApplyNativeItems()
        {
            bool active = LocaleIdentity.IsActive();
            foreach (ItemSnapshot snapshot in NativeItems.Values)
            {
                string key = snapshot.Id == "_titanium_hand_phantom" ? "prosthetic_arm_titanium" : snapshot.Id;
                // The phantom and the actual arm have different descriptions. Prosthetics only changes
                // the description of the vanilla dressing.
                if (snapshot.Id != "rippeddressing")
                    snapshot.Item.fullName = ResolveNativeText(active, key, snapshot.Name, Locale.currentLang?.main);
                snapshot.Item.description = ResolveNativeText(active && snapshot.Id != "_titanium_hand_phantom",
                    key + "dsc", snapshot.Description, Locale.currentLang?.main);
            }
        }

        internal static string ResolveNativeText(bool active, string key, string original, IDictionary<string, string>? native) =>
            active && native != null && native.TryGetValue(key, out string value) ? value : original;

        internal static void RefreshForLocaleChange()
        {
            foreach (string module in new[] { "NativeLocale", "MenuSettings", "Cybernetics", "Gameplay" })
            {
                if (!Modules.ContainsKey(module)) continue;
                try
                {
                    ModuleState state = Modules[module];
                    if (module == "NativeLocale")
                    {
                        CaptureNativeItems(false);
                        state.ReapplyNative();
                        ApplyNativeItems();
                        ApplyNativeBuildings();
                    }
                    else if (module == "MenuSettings")
                    {
                        state.Methods["RefreshPopupContent"].Invoke(null, null);
                        state.Methods["RefreshMenuButton"].Invoke(null, null);
                    }
                    else if (module == "Cybernetics")
                    {
                        object? instance = state.Fields["CyberneticsUIController._instance"].GetValue(null);
                        if (instance is Component component && component != null &&
                            state.Fields["CyberneticsUIController._panel"].GetValue(instance) is GameObject panel && panel != null)
                        {
                            state.Methods["RebuildContent"].Invoke(instance, null);
                            BindTree(panel, module);
                        }
                    }
                    else if (module == "Gameplay")
                    {
                        Crates.RemoveAll(crate => crate == null);
                        foreach (UsableObject crate in Crates) crate.toggleString = TranslateKnown("Unlock");
                        RefreshCommands();
                    }
                    RefreshBindings(module);
                }
                catch (Exception exception)
                {
                    Modules[module].Warning("[PTBR] Prosthetics " + module + " refresh: " + exception.Message);
                }
            }
        }

        internal static string TranslateKnown(string original) =>
            IdsByEnglish.TryGetValue(original, out string id) ? ExternalLocalization.Get(id, original) : original;

        private static string[] LocalizeCredits(string[] original) =>
            original.Select(TranslateKnown).ToArray();

        private static void LocalizeSectionPostfix(ref string __result) => __result = TranslateKnown(__result);
        private static void LocalizeCyberTextPrefix(ref string __0)
        {
            // Txt also draws item names and key icons. Only translate the four headings built by
            // AddArmModSlotSection.
            if (!IdsByEnglish.TryGetValue(__0, out string id)) return;
            if (id == "mods.Prosthetics.cyber.scrapArm" || id == "mods.Prosthetics.cyber.scrapLeg" ||
                id == "mods.Prosthetics.cyber.titaniumArm" || id == "mods.Prosthetics.cyber.titaniumLeg")
                __0 = ExternalLocalization.Get(id, __0);
        }

        private static IEnumerable<CodeInstruction> LocalizeProducer(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            string producer = __originalMethod.DeclaringType!.FullName + "::" + __originalMethod.Name;
            ProducerLiterals.TryGetValue(producer, out Dictionary<string, string> ids);
            var source = instructions.ToList();
            MethodInfo lookup = typeof(ExternalLocalization).GetMethod(nameof(ExternalLocalization.Get),
                BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(string) }, null)!;
            MethodInfo known = typeof(ProstheticsLocalizationPatch).GetMethod(nameof(TranslateKnown),
                BindingFlags.NonPublic | BindingFlags.Static)!;
            MethodInfo credits = typeof(ProstheticsLocalizationPatch).GetMethod(nameof(LocalizeCredits),
                BindingFlags.NonPublic | BindingFlags.Static)!;
            for (int index = 0; index < source.Count; index++)
            {
                CodeInstruction instruction = source[index];
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string fallback &&
                    ids != null && ids.TryGetValue(fallback, out string id) &&
                    !(index + 1 < source.Count && source[index + 1].opcode == OpCodes.Stfld &&
                        source[index + 1].operand is FieldInfo keyField && keyField.DeclaringType == typeof(UILocalizer) && keyField.Name == "key"))
                {
                    instruction.operand = id;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldstr, fallback);
                    yield return new CodeInstruction(OpCodes.Call, lookup);
                    continue;
                }
                yield return instruction;
                if (producer == "CreditsScreen::Build" && instruction.opcode == OpCodes.Ldsfld &&
                    instruction.operand is FieldInfo field && field.Name == "Lines" && field.FieldType == typeof(string[]))
                    yield return new CodeInstruction(OpCodes.Call, credits);
                if (producer == "PairedLimbProstheticGate::Prefix" && instruction.opcode == OpCodes.Ldfld &&
                    instruction.operand is FieldInfo tupleField && tupleField.Name == "Item3" && tupleField.FieldType == typeof(string))
                    yield return new CodeInstruction(OpCodes.Call, known);
                if (producer == "CyberneticsHotbar::BuildSlot" && instruction.opcode == OpCodes.Ldfld &&
                    instruction.operand is FieldInfo sideField && sideField.Name == "sideLabel" && sideField.FieldType == typeof(string))
                    yield return new CodeInstruction(OpCodes.Call, known);
            }
        }

        private static void TrackStaticUiPostfix(MethodBase __originalMethod, object[] __args) =>
            TrackUi(__originalMethod, null, __args);
        private static void TrackInstanceUiPostfix(MethodBase __originalMethod, object __instance, object[] __args) =>
            TrackUi(__originalMethod, __instance, __args);

        private static void TrackUi(MethodBase method, object? instance, object[] args)
        {
            string type = method.DeclaringType!.FullName!;
            string module = type.StartsWith("Cybernetics", StringComparison.Ordinal) ? "Cybernetics" : "MenuSettings";
            if (!Modules.TryGetValue(module, out ModuleState state)) return;
            try
            {
                if (type == "NexusUpdater")
                {
                    BindTree(state.Fields["NexusUpdater._menuButton"].GetValue(null) as GameObject, module);
                    BindTree(state.Fields["NexusUpdater._popup"].GetValue(null) as GameObject, module);
                }
                else if (type == "ProstheticsSettingsTab" && args.Length > 0 && args[0] is SettingsMenu menu)
                {
                    foreach (var button in menu.buttons)
                        if (button != null && button.name == "HerobrinesProstheticsTabButton") BindTree(button.gameObject, module);
                    if (method.Name == "ShowTab") BindTree(menu.content.gameObject, module);
                }
                else if (type == "MainMenuWatermark") BindTree(GameObject.Find("ProstheticsMenuWatermark"), module);
                else if (type == "CreditsScreen" && instance is Component credits) BindTree(credits.gameObject, module);
                else if (type == "CyberneticsUIController")
                    BindTree(state.Fields["CyberneticsUIController._panel"].GetValue(instance) as GameObject, module);
                else if (type == "CyberneticsHotbar")
                {
                    BindTree(state.Fields["CyberneticsHotbar._rebindPopup"].GetValue(instance) as GameObject, module);
                    BindTree(state.Fields["CyberneticsHotbar._root"].GetValue(instance) as GameObject, module);
                }
            }
            catch (Exception exception) { state.Warning("[PTBR] Prosthetics UI binding: " + exception.Message); }
        }

        private static string? FindId(string current)
        {
            if (IdsByEnglish.TryGetValue(current, out string id)) return id;
            foreach (var pair in EnglishById)
                if (ExternalLocalization.Get(pair.Key, pair.Value) == current) return pair.Key;
            return null;
        }

        private static void BindTree(GameObject? root, string module)
        {
            if (root == null) return;
            TextBindings.RemoveAll(binding => binding.Text == null);
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (TextBindings.Any(binding => binding.Text == text)) continue;
                string? id = FindId(text.text);
                if (id == null) continue;
                if (id.StartsWith("mods.Prosthetics.hotbar.side.", StringComparison.Ordinal) && text.name != "Side") continue;
                TextBindings.Add(new TextBinding { Text = text, Module = module, Id = id,
                    Last = text.text, Localizer = text.GetComponent<UILocalizer>() });
            }
            DropdownBindings.RemoveAll(binding => binding.Dropdown == null);
            foreach (TMP_Dropdown dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
            {
                if (DropdownBindings.Any(binding => binding.Dropdown == dropdown)) continue;
                string[] ids = dropdown.options.Select(option => FindId(option.text) ?? string.Empty).ToArray();
                if (ids.Any(id => id.Length != 0))
                    DropdownBindings.Add(new DropdownBinding { Dropdown = dropdown, Module = module, Ids = ids });
            }
            RefreshBindings(module);
        }

        private static void RefreshBindings(string module)
        {
            TextBindings.RemoveAll(binding => binding.Text == null);
            foreach (TextBinding binding in TextBindings.Where(binding => binding.Module == module))
            {
                // Don't put "checking" back after the check has finished.
                string current = binding.Text.text;
                if (current != binding.Last && current != EnglishById[binding.Id])
                {
                    string? changedId = FindId(current);
                    if (changedId == null) continue;
                    binding.Id = changedId;
                }
                binding.Last = ExternalLocalization.Get(binding.Id, EnglishById[binding.Id]);
                binding.Text.text = binding.Last;
                // Prosthetics stores the visible fallback in UILocalizer.key on its cloned tab.
                if (binding.Localizer != null && binding.Id == "mods.Prosthetics.menu.title")
                    binding.Localizer.key = binding.Last;
            }
            DropdownBindings.RemoveAll(binding => binding.Dropdown == null);
            foreach (DropdownBinding binding in DropdownBindings.Where(binding => binding.Module == module))
            {
                if (binding.Dropdown.options.Count != binding.Ids.Length) continue;
                for (int index = 0; index < binding.Ids.Length; index++)
                    if (binding.Ids[index].Length != 0)
                        binding.Dropdown.options[index].text = ExternalLocalization.Get(binding.Ids[index], EnglishById[binding.Ids[index]]);
                binding.Dropdown.RefreshShownValue();
            }
        }

        private static void TrackCratePostfix(GameObject __0)
        {
            if (!Modules.ContainsKey("Gameplay") || __0 == null) return;
            foreach (UsableObject usable in __0.GetComponentsInChildren<UsableObject>(true))
                if (FindId(usable.toggleString ?? string.Empty) == "mods.Prosthetics.crate.unlock" && !Crates.Contains(usable)) Crates.Add(usable);
        }

        private static void RefreshCommands()
        {
            if (!Modules.ContainsKey("Gameplay") || ConsoleScript.Commands == null) return;
            foreach (Command command in ConsoleScript.Commands)
                if (command != null && (command.name == "prosthetics" || command.name == "cybernetics" || command.name == "neuromods") &&
                    !Commands.Contains(command)) Commands.Add(command);
            ApplyCommands(LocaleIdentity.IsActive());
        }

        private static void ApplyCommands(bool active)
        {
            foreach (Command command in Commands)
            {
                string suffix = command.name == "prosthetics" ? "prostheticsHelp" :
                    command.name == "cybernetics" ? "toggleCyber" : "spawnNeuromods";
                string id = "mods.Prosthetics.console." + suffix;
                command.description = active ? ExternalLocalization.Get(id, EnglishById[id]) : EnglishById[id];
                if (command.name == "prosthetics" && command.argDescription != null && command.argDescription.Length == 1)
                {
                    string label = "mods.Prosthetics.console.argumentLabel";
                    string description = "mods.Prosthetics.console.prostheticsArguments";
                    command.argDescription[0] = (active ? ExternalLocalization.Get(label, EnglishById[label]) : EnglishById[label],
                        active ? ExternalLocalization.Get(description, EnglishById[description]) : EnglishById[description]);
                }
            }
        }
    }
}
