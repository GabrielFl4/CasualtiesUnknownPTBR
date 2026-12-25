using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// CatPatch 1.0.4 keeps English labels in its state. Translate them when IMGUI draws them so saved
    /// presets and packets stay intact.
    /// </summary>
    internal static partial class CatPatchLocalizationPatch
    {
        private const BindingFlags AllMembers = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Static | BindingFlags.Instance;
        private static readonly HashSet<string> ConfiguredModules = new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<RescueTextBinding> RescueTexts = new List<RescueTextBinding>();
        private static readonly List<WeakReference> NativeTooltips = new List<WeakReference>();
        private static ConditionalWeakTable<object, SyntheticName> SyntheticNames = new ConditionalWeakTable<object, SyntheticName>();
        private static Action<string>? _warning;

        internal static void ProbeModule(string moduleId, CompatibilityProbe probe)
        {
            if (moduleId == "ModerationLayout") ProbeModerationLayout(probe);
            if (moduleId == "NativeLocale")
            {
                probe.Field(typeof(UITooltip), "tipName", "CatPatch keybind UITooltip.tipName");
                probe.Field(typeof(UITooltip), "tipDesc", "CatPatch keybind UITooltip.tipDesc");
            }
            if (moduleId == "Gameplay")
            {
                probe.Field(typeof(MinigameBase), "itemText", "CatPatch rescue MinigameBase.itemText");
                probe.Field(typeof(MinigameBase), "guideText", "CatPatch rescue MinigameBase.guideText");
                probe.Field(typeof(MinigameBase), "currentMinigame", "CatPatch rescue MinigameBase.currentMinigame");
            }
        }

        internal static void ConfigureModule(
            string moduleId, Assembly assembly, Action reapplyNative, Action<string> warning)
        {
            _warning = warning;
            if (moduleId == "ModerationLayout") ConfigureModerationLayout(assembly);
            ConfiguredModules.Add(moduleId);
            if (moduleId == "NativeLocale") reapplyNative();
        }

        internal static void ClearModule(string moduleId)
        {
            ConfiguredModules.Remove(moduleId);
            if (moduleId == "ModerationLayout") ClearModerationLayout();
            if (moduleId == "Gameplay")
            {
                foreach (RescueTextBinding binding in RescueTexts) binding.Restore();
                RescueTexts.Clear();
                SyntheticNames = new ConditionalWeakTable<object, SyntheticName>();
            }
            if (moduleId == "NativeLocale") { RefreshNativeTooltips(false); NativeTooltips.Clear(); }
            if (moduleId == "Menus") SetConsoleDescription(false);
        }

        internal static void RefreshForLocaleChange()
        {
            if (ConfiguredModules.Contains("NativeLocale")) RefreshNativeTooltips(LocaleIdentity.IsActive());
            if (ConfiguredModules.Contains("Menus")) RefreshConsoleCommand();
            if (!ConfiguredModules.Contains("Gameplay")) return;
            if (MinigameBase.main == null || MinigameBase.main.currentMinigame == null ||
                !(MinigameBase.main.currentMinigame.GetType().FullName ?? string.Empty)
                    .StartsWith("CatPatchspace.SelfHarmRescueController+Rescue", StringComparison.Ordinal))
            {
                RescueTexts.Clear();
                return;
            }
            for (int index = RescueTexts.Count - 1; index >= 0; index--)
            {
                if (!RescueTexts[index].Refresh()) RescueTexts.RemoveAt(index);
            }
        }

        private static void PreferArmorNative(string __0, ref string __1, bool __result)
        {
            if (__result && TryNativeOther(__0, out string value)) __1 = value;
        }

        private static bool PreferOtherNative(string __0, ref string __1)
        {
            if (!TryNativeOther(__0, out string value)) return true;
            __1 = value;
            return false;
        }

        private static bool TryNativeOther(string key, out string value)
        {
            value = string.Empty;
            return !string.IsNullOrEmpty(key) && LocaleIdentity.IsActive() &&
                (key.StartsWith("runsetcatpatch", StringComparison.Ordinal) ||
                 key.StartsWith("gamesetcat_patch_", StringComparison.Ordinal)) &&
                Locale.currentLang?.other != null && Locale.currentLang.other.TryGetValue(key, out value);
        }

        private static string NativeTooltipText(string fallback)
        {
            string key = fallback == "Host Moderation" ? "gamesetcat_patch_host_moderation" :
                "gamesetcat_patch_host_moderationdsc";
            return TryNativeOther(key, out string value) ? value : fallback;
        }

        private static IEnumerable<CodeInstruction> LocalizeNativeTooltip(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo lookup = typeof(CatPatchLocalizationPatch).GetMethod(nameof(NativeTooltipText), AllMembers)!;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Stfld && instruction.operand is FieldInfo field &&
                    field.DeclaringType == typeof(UITooltip) && (field.Name == "tipName" || field.Name == "tipDesc"))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = typeof(CatPatchLocalizationPatch).GetMethod(
                        field.Name == "tipName" ? nameof(SetNativeTooltipName) : nameof(SetNativeTooltipDescription), AllMembers)!;
                }
                yield return instruction;
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string text &&
                    (text == "Host Moderation" || text == "(usable in singleplayer with disabled mp mod)"))
                    yield return new CodeInstruction(OpCodes.Call, lookup);
            }
        }

        private static void RememberNativeTooltip(UITooltip tooltip)
        {
            if (tooltip != null && !NativeTooltips.Any(reference => ReferenceEquals(reference.Target, tooltip)))
                NativeTooltips.Add(new WeakReference(tooltip));
        }
        private static void SetNativeTooltipName(UITooltip tooltip, string value)
        { tooltip.tipName = value; RememberNativeTooltip(tooltip); }
        private static void SetNativeTooltipDescription(UITooltip tooltip, string value)
        { tooltip.tipDesc = value; RememberNativeTooltip(tooltip); }
        private static void RefreshNativeTooltips(bool active)
        {
            for (int index = NativeTooltips.Count - 1; index >= 0; index--)
            {
                if (!(NativeTooltips[index].Target is UITooltip tooltip) || tooltip == null)
                { NativeTooltips.RemoveAt(index); continue; }
                tooltip.tipName = active ? NativeTooltipText("Host Moderation") : "Host Moderation";
                tooltip.tipDesc = active ? NativeTooltipText("(usable in singleplayer with disabled mp mod)") :
                    "(usable in singleplayer with disabled mp mod)";
            }
        }

        private static IEnumerable<CodeInstruction> LocalizePlayerEntryFallbacks(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo lookup = typeof(CatPatchLocalizationPatch).GetMethod(nameof(PlayerEntryFallback), AllMembers)!;
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string text &&
                    (text == "Local Player" || text == "Player "))
                    yield return new CodeInstruction(OpCodes.Call, lookup);
            }
        }
        private static string PlayerEntryFallback(string original) => original == "Local Player" ?
            ExternalLocalization.Get("mods.CatPatch.common.localPlayer", original) :
            ExternalLocalization.Format("mods.CatPatch.host.numberedPlayer", "Player {0}", string.Empty);

        private static void RecordSyntheticPromptName(object __instance, string __1)
        {
            SyntheticNames.Remove(__instance);
            if (!string.IsNullOrWhiteSpace(__1)) return;
            SyntheticNames.Add(__instance, new SyntheticName(
                __instance.GetType().FullName == "CatPatchspace.HugPromptState" ? "numbered" : "player"));
        }
        private static void LocalizeSyntheticPromptName(object __instance, ref string __result)
        {
            if (LocaleIdentity.IsActive() && SyntheticNames.TryGetValue(__instance, out SyntheticName name))
                __result = name.Translate(__result);
        }
        private static void RecordSyntheticRescueName(object __instance, object[] __args)
        {
            SyntheticNames.Remove(__instance);
            if (__args.Length == 0 || !string.IsNullOrWhiteSpace(__args[__args.Length - 1] as string)) return;
            SyntheticNames.Add(__instance, new SyntheticName(
                __instance.GetType().Name == "RescueObserverMinigame" ? "another" : "player"));
        }

        private static string TranslateRescueValue(string producer, string original, object? minigame)
        {
            if (!LocaleIdentity.IsActive() || minigame == null || !SyntheticNames.TryGetValue(minigame, out SyntheticName name))
                return TranslateForProducer(producer, original);
            string rawName = name.Kind == "another" ? "Another player" : "Player";
            string localizedName = name.Translate(rawName);
            // Someone can actually be called "Player". Only translate the name the minigame made up.
            if (original == "Being rescued by " + rawName)
                return ExternalLocalization.Format("mods.CatPatch.rescue.beingRescued", "Being rescued by {0}", localizedName);
            if (original == "Watch " + rawName + " try to help.")
                return ExternalLocalization.Format("mods.CatPatch.rescue.watchHelper", "Watch {0} try to help.", localizedName);
            if (original == "Stop: " + rawName)
                return ExternalLocalization.Format("mods.CatPatch.rescue.stopTarget", "Stop: {0}", localizedName);
            return TranslateForProducer(producer, original);
        }

        /// <summary>
        /// Match the whole line within the method that produced it.
        /// Names, versions and paths go back in unchanged.
        /// </summary>
        internal static string TranslateForProducer(string producer, string original)
        {
            if (original == null || !LocaleIdentity.IsActive() ||
                !ProducerEntries.TryGetValue(producer, out int[] indices)) return original!;

            // Try exact matches first. Braces can be part of the label.
            foreach (int index in indices)
            {
                CatPatchTextEntry entry = TextEntries[index];
                if (string.Equals(original, entry.English, StringComparison.Ordinal))
                    return ExternalLocalization.Get(entry.Id, entry.English);
            }
            foreach (int index in indices)
            {
                CatPatchTextEntry entry = TextEntries[index];
                if (entry.TryFormat(producer, original, out string translated)) return translated;
            }
            // The hazard heading adds one of these glyphs after looking up the category.
            if (producer == "CatPatchspace.CatPatchHostModerationMenu::DrawMfcCategorySection" &&
                (original.StartsWith("> ", StringComparison.Ordinal) || original.StartsWith("v ", StringComparison.Ordinal)))
                return original.Substring(0, 2) + TranslateForProducer(producer, original.Substring(2));
            return original;
        }

        private static string ProjectArgument(string original, string producer) => TranslateForProducer(producer, original);

        /// <summary>
        /// Save the arguments and replace just the text the control displays. Editable fields and
        /// control IDs keep their original values.
        /// </summary>
        private static IEnumerable<CodeInstruction> ProjectDisplayCalls(
            IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodBase __originalMethod)
        {
            string producer = __originalMethod.DeclaringType!.FullName + "::" + __originalMethod.Name;
            MethodInfo lookup = typeof(CatPatchLocalizationPatch).GetMethod(nameof(ProjectArgument), AllMembers)!;
            foreach (CodeInstruction instruction in instructions)
            {
                if ((instruction.opcode != OpCodes.Call && instruction.opcode != OpCodes.Callvirt &&
                     instruction.opcode != OpCodes.Newobj) || !(instruction.operand is MethodBase method))
                {
                    yield return instruction;
                    continue;
                }
                ParameterInfo[] parameters = method.GetParameters();
                int[] textArguments = Enumerable.Range(0, parameters.Length)
                    .Where(index => IsDisplayArgument(method, parameters, index)).ToArray();
                if (textArguments.Length == 0)
                {
                    yield return instruction;
                    continue;
                }
                // Leave the receiver on the stack.
                // This keeps value types and callvirt's null check intact.
                LocalBuilder[] locals = parameters.Select(parameter => generator.DeclareLocal(parameter.ParameterType)).ToArray();
                LocalBuilder[] projectedReferences = parameters.Select(parameter =>
                    parameter.ParameterType == typeof(string).MakeByRefType() ? generator.DeclareLocal(typeof(string)) : null!).ToArray();
                OpCode callOpcode = instruction.opcode;
                object callOperand = instruction.operand;
                bool first = true;
                for (int index = parameters.Length - 1; index >= 0; index--)
                {
                    var spill = new CodeInstruction(OpCodes.Stloc, locals[index]);
                    if (first)
                    {
                        // Reuse the instruction so Harmony keeps its labels and exception blocks from
                        // the game's mscorlib.
                        instruction.opcode = OpCodes.Stloc;
                        instruction.operand = locals[index];
                        spill = instruction;
                        first = false;
                    }
                    yield return spill;
                }
                for (int index = 0; index < parameters.Length; index++)
                {
                    yield return new CodeInstruction(OpCodes.Ldloc, locals[index]);
                    if (Array.IndexOf(textArguments, index) < 0) continue;
                    bool byReference = parameters[index].ParameterType.IsByRef;
                    if (byReference) yield return new CodeInstruction(OpCodes.Ldind_Ref);
                    yield return new CodeInstruction(OpCodes.Ldstr, producer);
                    yield return new CodeInstruction(OpCodes.Call, lookup);
                    if (byReference)
                    {
                        // DoAlert takes a ref string. Pass a temporary so the translated alert doesn't
                        // overwrite the caller's local.
                        yield return new CodeInstruction(OpCodes.Stloc, projectedReferences[index]);
                        yield return new CodeInstruction(OpCodes.Ldloca, projectedReferences[index]);
                    }
                }
                yield return new CodeInstruction(callOpcode, callOperand);
            }
        }

        private static bool IsDisplayArgument(MethodBase method, ParameterInfo[] parameters, int index)
        {
            string type = method.DeclaringType?.FullName ?? string.Empty;
            string name = method.Name;
            if (type == "KrokoshaCasualtiesUtils.Util" && name == "DoAlert" && index == 0 &&
                parameters[index].ParameterType == typeof(string).MakeByRefType()) return true;
            if (parameters[index].ParameterType != typeof(string)) return false;
            if (type == "UnityEngine.GUI" || type == "UnityEngine.GUILayout")
                return name == "Label" || name == "Button" || name == "Box" || name == "Window";
            if (type == "UnityEngine.GUIContent" && name == ".ctor") return true;
            if (type == "ConsoleScript" && name == "LogToConsole") return index == 0;
            if (type == "PlayerCamera" && name == "DoAlert") return index == 0;
            if (type == "Talker" && name == "Talk") return index == 0;
            if (type == "CatPatchspace.CatPatchHostModerationMenu" || type == "CatPatchspace.CatPatchHostSettingsMenu")
            {
                if (name == "DrawMpButton" || name == "DrawActionButton" || name == "DrawPlayerButton" || name == "DrawToggleRow") return true;
                // The slider label doubles as its input ID. Translate it inside GUI.Label.
            }
            return false;
        }

        private static void LocalizeDialogue(ref string __1) =>
            __1 = TranslateForProducer("CatPatchspace.KissDialogue::TrySayExactLine", __1);

        // A host without Aqua can send the English hug line. Look it up in the same dialogue list
        // CatPatch reads through Locale.GetCharacter.
        private static void LocalizeHugDialogue(Body __0, ref string __1)
        {
            if (!LocaleIdentity.IsActive() || Locale.currentLang?.character == null) return;
            foreach ((string key, int index, string english) in HugEntries)
            {
                if (!string.Equals(__1, english, StringComparison.Ordinal)) continue;
                var character = Locale.currentLang.character;
                int charType = __0 != null ? __0.charType : 0;
                if (charType >= 0 && charType < character.Length && character[charType].TryGetValue(key, out List<string> lines) && index < lines.Count)
                    __1 = lines[index];
                return;
            }
        }

        private static void LocalizeSelectorResult(ref Tuple<bool, string> __2)
        {
            if (__2 == null) return;
            string localized = TranslateForProducer("CatPatchspace.TeamColorPlayerSelectorPatch::Prefix", __2.Item2);
            if (localized != __2.Item2) __2 = Tuple.Create(__2.Item1, localized);
        }

        private static void LocalizeRescueUiText(object __0, string __1, ref string __2, MethodBase __originalMethod)
        {
            if (!(__0 is MinigameBase minigame) || (__1 != "itemText" && __1 != "guideText")) return;
            TMP_Text text = __1 == "itemText" ? minigame.itemText : minigame.guideText;
            if (text == null) return;
            string producer = __originalMethod.DeclaringType!.FullName + "::" + __originalMethod.Name;
            RescueTextBinding? binding = RescueTexts.FirstOrDefault(item => ReferenceEquals(item.Target.Target, text));
            if (binding == null)
            {
                binding = new RescueTextBinding(text);
                RescueTexts.Add(binding);
            }
            binding.Original = __2;
            binding.Producer = producer;
            binding.Minigame = new WeakReference(minigame.currentMinigame);
            __2 = TranslateRescueValue(producer, __2, minigame.currentMinigame);
        }

        private static void RefreshConsoleCommand() => SetConsoleDescription(LocaleIdentity.IsActive());

        private static void SetConsoleDescription(bool active)
        {
            if (ConsoleScript.Commands == null) return;
            const string english = "Opens or closes the CatPatch Host Moderation menu.";
            foreach (Command command in ConsoleScript.Commands)
                if (command != null && command.name == "catpatchmoderation")
                    command.description = active ? ExternalLocalization.Get("mods.CatPatch.console.moderationDescription", english) : english;
        }

        // Keep the original rescue line for language changes without keeping the minigame alive.
        private sealed class RescueTextBinding
        {
            public RescueTextBinding(TMP_Text target) { Target = new WeakReference(target); }
            public WeakReference Target { get; }
            public string Original = string.Empty;
            public string Producer = string.Empty;
            public WeakReference? Minigame;
            public bool Refresh()
            {
                if (!(Target.Target is TMP_Text text) || text == null) return false;
                text.text = TranslateRescueValue(Producer, Original, Minigame?.Target);
                return true;
            }
            public void Restore()
            {
                if (Target.Target is TMP_Text text && text != null) text.text = Original;
            }
        }

        // Marks the placeholder CatPatch picked when it couldn't use a player's name.
        private sealed class SyntheticName
        {
            public SyntheticName(string kind) { Kind = kind; }
            public string Kind { get; }
            public string Translate(string original)
            {
                if (Kind == "another") return ExternalLocalization.Get("mods.CatPatch.common.anotherPlayer", "Another player");
                if (Kind == "numbered" && original.StartsWith("Player ", StringComparison.Ordinal))
                    return ExternalLocalization.Format("mods.CatPatch.host.numberedPlayer", "Player {0}", original.Substring(7));
                return ExternalLocalization.Get("mods.CatPatch.common.player", "Player");
            }
        }

        // Matches one CatPatch label or template and puts
        // each captured value back in its numbered slot.
        private sealed class CatPatchTextEntry
        {
            private static readonly Regex Placeholder = new Regex(@"\{(\d+)(?:[^{}]*)\}", RegexOptions.CultureInvariant);
            private readonly Regex? _pattern;
            private readonly int[] _argumentIndices;
            public CatPatchTextEntry(string id, string english)
            {
                Id = id;
                English = english;
                MatchCollection placeholders = Placeholder.Matches(english);
                _argumentIndices = placeholders.Cast<Match>().Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray();
                if (placeholders.Count == 0) return;
                var pattern = new StringBuilder("\\A");
                int offset = 0;
                foreach (Match placeholder in placeholders)
                {
                    pattern.Append(Regex.Escape(english.Substring(offset, placeholder.Index - offset)));
                    pattern.Append("(.*?)");
                    offset = placeholder.Index + placeholder.Length;
                }
                pattern.Append(Regex.Escape(english.Substring(offset))).Append("\\z");
                _pattern = new Regex(pattern.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline);
            }
            public string Id { get; }
            public string English { get; }
            public bool TryFormat(string producer, string original, out string translated)
            {
                translated = original;
                if (_pattern == null) return false;
                Match match = _pattern.Match(original);
                if (!match.Success) return false;
                var arguments = new object[_argumentIndices.Max() + 1];
                for (int index = 0; index < _argumentIndices.Length; index++)
                    arguments[_argumentIndices[index]] = match.Groups[index + 1].Value;
                // These fields contain states like "muted" or channel names like "Voice". The other
                // captures can be player names.
                if (Id == "mods.CatPatch.host.muteState")
                {
                    for (int index = 0; index < arguments.Length; index++)
                        if ((string)arguments[index] == "muted")
                            arguments[index] = ExternalLocalization.Get("mods.CatPatch.host.chatMuted", "muted");
                }
                else if (Id == "mods.CatPatch.hostCompatibility.missingHost")
                    arguments[0] = TranslateForProducer(producer, (string)arguments[0]);
                else if (Id == "mods.CatPatch.host.clientMuted" || Id == "mods.CatPatch.host.clientUnmuted")
                {
                    if ((string)arguments[0] == "Voice") arguments[0] = ExternalLocalization.Get("mods.CatPatch.host.voice", "Voice");
                    else if ((string)arguments[0] == "Chat") arguments[0] = ExternalLocalization.Get("mods.CatPatch.host.chat", "Chat");
                }
                else if (Id == "mods.CatPatch.updater.error")
                {
                    string error = (string)arguments[0];
                    // Match known updater errors exactly.
                    // A changelog or stack trace can contain the same words.
                    if (ProducerEntries.TryGetValue(producer, out int[] candidates))
                        foreach (int candidate in candidates)
                        {
                            CatPatchTextEntry entry = TextEntries[candidate];
                            if (entry.Id.StartsWith("mods.CatPatch.updater.", StringComparison.Ordinal) && entry.English == error)
                            { arguments[0] = ExternalLocalization.Get(entry.Id, entry.English); break; }
                        }
                }
                try
                {
                    translated = ExternalLocalization.Format(Id, English, arguments);
                    return true;
                }
                catch (FormatException)
                {
                    _warning?.Invoke("[PTBR] CatPatch malformed template: " + Id);
                    return false;
                }
            }
        }
    }
}
