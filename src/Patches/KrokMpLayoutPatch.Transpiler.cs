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
    // Redirects just the layout calls in the KrokMP methods listed in Targets.
    internal static partial class KrokMpLayoutPatch
    {
        internal static void Probe(CompatibilityProbe probe)
        {
            void Field(string type, string name, Type? expected = null)
            {
                FieldInfo? field = probe.Type(type)?.GetField(name, All);
                probe.Require(field != null && (expected == null || field.FieldType == expected), type + "." + name);
            }
            Field("KrokoshaCasualtiesMP.UIMainMenu", "current_tab");
            Field("KrokoshaCasualtiesMP.UIMainMenu", "cur_settings_tab");
            Field("KrokoshaCasualtiesMP.UIMainMenu+MenuTab", "gui_func", typeof(Action<Rect>));
            Field("KrokoshaCasualtiesMP.UIMainMenu", "PANEL_SIZE_X", typeof(float));
            Field("KrokoshaCasualtiesMP.UIBullshit", "uiScale", typeof(float));
            foreach (string name in new[] { "activeID", "id_counter" }) Field("KrokoshaCasualtiesMP.GUILayout_DropdownMenu", name, typeof(int));
            Field("KrokoshaCasualtiesMP.GUILayout_DropdownMenu", "activeRect", typeof(Rect));
            Field("KrokoshaCasualtiesMP.GUILayout_DropdownMenu", "activeOptions", typeof(string[]));
            foreach (var target in Targets)
            {
                MethodBase? method = probe.Producer(target);
                if (method == null) continue;
                var calls = ManagedMethodReferences.Read(method).ToArray();
                foreach (var expected in ExpectedLayoutCalls[target.TypeName + "::" + target.MethodName].GroupBy(x => x))
                    probe.Require(calls.Count(x => x.Member.DeclaringType?.FullName + "::" + x.Member.Name == expected.Key) == expected.Count(),
                        target.Capability + " layout call " + expected.Key + " x" + expected.Count());
                if (method.Name == "_GUI_DrawMPMainMenu")
                    probe.Require(ManagedMethodReferences.ReadOperands(method).Any(x => x.Operand is string s && s == "No tab selected."), "main menu placeholder producer");
                if (method.Name == "_GUI_PlayerInteractionGui")
                    foreach (float size in new[] { 100f, 45f })
                        probe.Require(ManagedMethodReferences.ReadOperands(method).Count(x => x.Opcode == OpCodes.Ldc_R4 && x.Operand is float f && f == size) == 1,
                            "interaction grid has one cell dimension " + size);
            }
        }
        internal static MethodInfo? Wrapper(MethodBase? method)
        {
            if (method == null) return null;
            string? name = method.DeclaringType == typeof(GUILayout) ? "Layout" + method.Name :
                method.DeclaringType == typeof(GUI) ? "Gui" + method.Name :
                method.DeclaringType == typeof(GUILayoutUtility) ? "Utility" + method.Name : null;
            return name == null ? null : typeof(KrokMpLayoutPatch).GetMethod(name, All, null,
                method.GetParameters().Select(p => p.ParameterType).Concat(new[] { typeof(string), typeof(int) }).ToArray(), null);
        }
        // Run before text translation. It still tags the strings,
        // but our wrappers now draw the controls.
        [HarmonyPriority(Priority.First)]
        internal static IEnumerable<CodeInstruction> LayoutProducer(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            if (!Targets.Any(t => t.TypeName == __originalMethod.DeclaringType?.FullName && t.MethodName == __originalMethod.Name))
                return instructions;
            return Rewrite(instructions, __originalMethod);
        }
        private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions, MethodBase method)
        {
            var counters = new Dictionary<string, int>();
            foreach (CodeInstruction original in instructions)
            {
                var instruction = new CodeInstruction(original);
                if (method.Name == "_GUI_PlayerInteractionGui" && instruction.opcode == OpCodes.Ldc_R4 && instruction.operand is float size && (size == 100 || size == 45))
                {
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Call, typeof(KrokMpLayoutPatch).GetMethod(size == 100 ? "PopupWidth" : "PopupHeight", All));
                    continue;
                }
                if (method.Name == "DoPlayerInteractionMenuButton" && instruction.opcode == OpCodes.Newobj && instruction.operand is ConstructorInfo ctor && ctor.DeclaringType == typeof(GUIStyle))
                {
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Call, typeof(KrokMpLayoutPatch).GetMethod("InteractionStyle", All));
                    continue;
                }
                if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && instruction.operand is MethodInfo call && Wrapper(call) is MethodInfo wrapper)
                {
                    counters.TryGetValue(call.Name, out int index);
                    counters[call.Name] = index + 1;
                    // Keep the labels and exception markers on the first instruction. A jump here
                    // still needs the original arguments on the stack.
                    instruction.opcode = OpCodes.Ldstr;
                    instruction.operand = method.Name;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldc_I4, index);
                    yield return new CodeInstruction(OpCodes.Call, wrapper);
                }
                else yield return instruction;
            }
        }
        internal static void EnterDropdown(MethodBase __originalMethod, ref GUILayoutOption[] __2, out Frame? __state)
        {
            // Dropdown has no Rect. Passing __args too could
            // write the old options back over the ref argument.
            Enter(__originalMethod, out __state);
            BeforeDropdown(ref __2);
        }
        internal static MethodInfo EntryPrefix(MethodBase original)
        {
            if (original.Name == "Dropdown") return typeof(KrokMpLayoutPatch).GetMethod("EnterDropdown", All)!;
            ParameterInfo[] parameters = original.GetParameters();
            int rect = Array.FindIndex(parameters, p =>
                (p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType) == typeof(Rect));
            if (rect > 2) throw new InvalidOperationException("Undeclared Krok layout Rect argument: " + original);
            return typeof(KrokMpLayoutPatch).GetMethod(rect < 0 ? "Enter" : "EnterRect" + rect, All)!;
        }
        internal static void ExitDropdown(string[] __1, Frame? __state)
        {
            AfterDropdown(__1);
            Exit(__state);
        }
    }
}
