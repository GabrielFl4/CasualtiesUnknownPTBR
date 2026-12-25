using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    // Tags KrokMP text where it's created so we can translate it later, when it's drawn.
    internal static partial class KrokMpPresentationPatch
    {
        private static MethodInfo Helper(string name) => typeof(KrokMpPresentationPatch).GetMethod(name, All)!;
        private static MethodInfo TextHelper(string name) => typeof(KrokMpText).GetMethod(name, All)!;
        private static bool Call(CodeInstruction instruction, string type, string name)
            => (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && instruction.operand is MethodInfo method &&
               method.DeclaringType?.FullName == type && method.Name == name;
        private static IEnumerable<CodeInstruction> AppendCall(CodeInstruction original, string source, MethodInfo replacement)
        {
            original.opcode = OpCodes.Ldstr; original.operand = source;
            yield return original; yield return new CodeInstruction(OpCodes.Call, replacement);
        }
        private static IEnumerable<CodeInstruction> TranslateProducer(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            string source = Source(__originalMethod);
            string scope = Scope(source);
            var literalRules = KrokMpLocalizationData.Texts.Where(item => item.Scope == scope ||
                (scope == "console" && item.Scope == "consoleError") || (scope == "menu" && source.Contains("LoadErrorNotifier") && item.Scope == "local"))
                .GroupBy(item => item.English).ToDictionary(group => group.Key, group => group.First().Id);
            int fieldName = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldsfld && instruction.operand is FieldInfo field)
                {
                    string? reader = field.DeclaringType?.FullName == "KrokoshaCasualtiesMP.BugReporter" && field.Name == "user_bugreport_message" ? "ReadBugTemplate" :
                        field.DeclaringType?.FullName == "KrokoshaCasualtiesMP.Plugin+LoadErrorNotifier" && field.Name == "errorstr" ? "ReadLoadError" : null;
                    if (reader != null)
                    { yield return instruction; yield return new CodeInstruction(OpCodes.Call, Helper(reader)); continue; }
                }
                if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string literal && literalRules.TryGetValue(literal, out string id))
                {
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldstr, id);
                    yield return new CodeInstruction(OpCodes.Call, TextHelper("Literal"));
                    continue;
                }
                if (source.EndsWith("::_GUI____RenderRuleField", StringComparison.Ordinal) && Call(instruction, "System.Reflection.MemberInfo", "get_Name") && ++fieldName <= 3)
                { instruction.opcode = OpCodes.Call; instruction.operand = Helper("RuleName"); yield return instruction; continue; }
                if (Call(instruction, "KrokoshaCasualtiesMP.Lang", "Get"))
                { instruction.opcode = OpCodes.Call; instruction.operand = TextHelper("Native"); yield return instruction; continue; }
                if (Call(instruction, "KrokoshaCasualtiesMP.Lang", "MsgTryTranslateIfItsLocaleKey"))
                { instruction.opcode = OpCodes.Call; instruction.operand = TextHelper("NativeMessage"); yield return instruction; continue; }
                if (instruction.operand is MethodInfo composition && KrokMpText.CompositionWrapper(composition) is MethodInfo wrapper)
                {
                    instruction.opcode = OpCodes.Call; instruction.operand = wrapper; yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldstr, scope);
                    yield return new CodeInstruction(OpCodes.Call, TextHelper("Constructed"));
                    continue;
                }
                if (instruction.operand is MemberInfo member && (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Stfld))
                {
                    string? sink = ProducerUiTranspiler.Sink(member);
                    if (sink == "SetText" || sink == "SetTooltipName" || sink == "SetTooltipDescription")
                    { foreach (var replacement in AppendCall(instruction, source, Helper(sink))) yield return replacement; continue; }
                }
                if (Call(instruction, "PlayerCamera", "DoAlert"))
                { foreach (var replacement in AppendCall(instruction, source, Helper("Alert"))) yield return replacement; continue; }
                if (Call(instruction, "ConsoleScript", "LogToConsole") && scope == "console")
                { foreach (var replacement in AppendCall(instruction, source, Helper("ConsoleLog"))) yield return replacement; continue; }
                if (Call(instruction, "KrokoshaCasualtiesMP.UIChoicePrompt", "ShowPrompt"))
                { foreach (var replacement in AppendCall(instruction, source, Helper("ShowPrompt"))) yield return replacement; continue; }
                if (GuiWrapper(instruction.operand as MethodBase) is MethodInfo gui)
                { foreach (var replacement in AppendCall(instruction, source, gui)) yield return replacement; continue; }
                yield return instruction;
            }
        }
        private static IEnumerable<CodeInstruction> TranslateStatusReads(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.opcode == OpCodes.Ldsfld && instruction.operand is FieldInfo field &&
                    field.Name == "multiplayer_status_message" && field.DeclaringType?.FullName == "KrokoshaCasualtiesMP.KrokoshaScavMultiplayer")
                    yield return new CodeInstruction(OpCodes.Call, Helper("Status"));
            }
        }
        private static IEnumerable<CodeInstruction> TranslateChatCalls(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            string source = Source(__originalMethod);
            foreach (var instruction in instructions)
            {
                if (Call(instruction, "KrokoshaCasualtiesMP.Chat", "LogMessage"))
                { foreach (var replacement in AppendCall(instruction, source, Helper("ChatLog"))) yield return replacement; continue; }
                if (Call(instruction, "KrokoshaCasualtiesMP.Lang", "MsgTryTranslateIfItsLocaleKey"))
                { instruction.opcode = OpCodes.Call; instruction.operand = TextHelper("NativeMessage"); }
                if (instruction.operand is MethodInfo composition && KrokMpText.CompositionWrapper(composition) is MethodInfo wrapper)
                { instruction.opcode = OpCodes.Call; instruction.operand = wrapper; }
                yield return instruction;
            }
        }
        private static IEnumerable<CodeInstruction> TranslateChatReads(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldfld && instruction.operand is FieldInfo field &&
                    field.Name == "msg" && field.DeclaringType?.FullName == "KrokoshaCasualtiesMP.Chat+ChatMsgContainer")
                { instruction.opcode = OpCodes.Call; instruction.operand = Helper("ReadChat"); }
                yield return instruction;
            }
        }
        private static IEnumerable<CodeInstruction> TranslatePromptReads(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldfld && instruction.operand is FieldInfo field)
                {
                    string? helper = field.DeclaringType?.FullName == "KrokoshaCasualtiesMP.UIChoicePrompt+Prompt" ?
                        field.Name == "name" ? "ReadPromptName" : field.Name == "text" ? "ReadPromptText" : null :
                        field.DeclaringType?.FullName == "KrokoshaCasualtiesMP.UIChoicePrompt+Prompt+PromptChoice" && field.Name == "text" ? "ReadChoiceText" : null;
                    if (helper != null) { instruction.opcode = OpCodes.Call; instruction.operand = Helper(helper); }
                }
                yield return instruction;
            }
        }
        private static IEnumerable<CodeInstruction> KeepOutboundLangEnglish(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (Call(instruction, "KrokoshaCasualtiesMP.Lang", "Get"))
                { instruction.opcode = OpCodes.Call; instruction.operand = TextHelper("Native"); }
                if (instruction.operand is MethodInfo composition && KrokMpText.CompositionWrapper(composition) is MethodInfo wrapper)
                { instruction.opcode = OpCodes.Call; instruction.operand = wrapper; }
                yield return instruction;
            }
        }
        [HarmonyAfter(Plugin.PluginGuid)]
        private static IEnumerable<CodeInstruction> CaptureConsoleComposition(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (Call(instruction, typeof(ExternalLocalization).FullName!, "Get"))
                { instruction.opcode = OpCodes.Call; instruction.operand = Helper("CaptureCoreConsoleLiteral"); }
                if (instruction.operand is MethodInfo composition && KrokMpText.CompositionWrapper(composition) is MethodInfo wrapper)
                { instruction.opcode = OpCodes.Call; instruction.operand = wrapper; }
                yield return instruction;
            }
        }
        private static string CaptureCoreConsoleLiteral(string id, string fallback)
            => KrokMpText.Literal(fallback, id);
        internal static MethodInfo? GuiWrapper(MethodBase? method)
        {
            if (method == null) return null;
            string? name = method.DeclaringType == typeof(GUIContent) && method.IsConstructor ? "Content" :
                method.DeclaringType == typeof(GUI) ? "Gui" + method.Name :
                method.DeclaringType == typeof(GUILayout) ? "Layout" + method.Name : null;
            if (name == null) return null;
            return typeof(KrokMpPresentationPatch).GetMethod(name, All, null,
                method.GetParameters().Select(parameter => parameter.ParameterType).Concat(new[] { typeof(string) }).ToArray(), null);
        }
        private static GUIContent Content(string text, string source) => new GUIContent(Render(text, source));
        private static void GuiLabel(Rect rect, string text, string source) => GUI.Label(rect, Render(text, source));
        private static void GuiLabel(Rect rect, string text, GUIStyle style, string source) => GUI.Label(rect, Render(text, source), style);
        private static bool GuiButton(Rect rect, string text, string source) => GUI.Button(rect, Render(text, source));
        private static bool GuiButton(Rect rect, string text, GUIStyle style, string source) => GUI.Button(rect, Render(text, source), style);
        private static bool GuiToggle(Rect rect, bool value, string text, string source) => GUI.Toggle(rect, value, Render(text, source));
        private static void LayoutLabel(string text, GUILayoutOption[] options, string source) => GUILayout.Label(Render(text, source), options);
        private static void LayoutLabel(string text, GUIStyle style, GUILayoutOption[] options, string source) => GUILayout.Label(Render(text, source), style, options);
        private static bool LayoutButton(string text, GUILayoutOption[] options, string source) => GUILayout.Button(Render(text, source), options);
        private static bool LayoutButton(string text, GUIStyle style, GUILayoutOption[] options, string source) => GUILayout.Button(Render(text, source), style, options);
        private static bool LayoutToggle(bool value, string text, GUILayoutOption[] options, string source) => GUILayout.Toggle(value, Render(text, source), options);
        private static string LayoutTextArea(string text, GUILayoutOption[] options, string source)
        {
            string shown = Render(text, source);
            string edited = GUILayout.TextArea(shown, options);
            // Once the player edits the report, switching languages must leave it alone.
            return edited == shown ? text : new string(edited.ToCharArray());
        }
    }
}
