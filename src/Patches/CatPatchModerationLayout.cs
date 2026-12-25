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
    // Fits the translated moderation controls inside the rectangles CatPatch already uses for clicks.
    internal static partial class CatPatchLocalizationPatch
    {
        private const string ModerationType = "CatPatchspace.CatPatchHostModerationMenu";
        private static FieldInfo? _moderationSelectedTab, _moderationRowMain, _moderationRowMeta;

        private static void ProbeModerationLayout(CompatibilityProbe probe)
        {
            Type? menu = probe.Type(ModerationType);
            foreach (string name in new[] { "_tabSelectedStyle", "_rowMainStyle", "_rowMetaStyle" })
                probe.Require(menu?.GetField(name, AllMembers)?.FieldType == typeof(GUIStyle), ModerationType + "." + name);
            foreach (var target in Targets.Where(t => t.ModuleId == "ModerationLayout"))
            {
                MethodBase? method = probe.Producer(target);
                if (method == null) continue;
                string api = method.Name.EndsWith("Button", StringComparison.Ordinal) ? "Button" : "Label";
                int expected = api == "Button" ? 1 : method.Name == "DrawTabs" ? 5 : method.Name == "DrawMuteTab" ? 5 : 3;
                probe.Require(ManagedMethodReferences.Read(method).Count(r =>
                    r.Member is MethodInfo call && IsModerationGuiCall(call, api)) == expected,
                    target.Capability + " GUI." + api + " x" + expected);
            }
        }

        private static void ConfigureModerationLayout(Assembly assembly)
        {
            Type menu = assembly.GetType(ModerationType, true)!;
            _moderationSelectedTab = menu.GetField("_tabSelectedStyle", AllMembers);
            _moderationRowMain = menu.GetField("_rowMainStyle", AllMembers);
            _moderationRowMeta = menu.GetField("_rowMetaStyle", AllMembers);
        }

        private static void ClearModerationLayout()
            => _moderationSelectedTab = _moderationRowMain = _moderationRowMeta = null;

        private static bool IsModerationGuiCall(MethodInfo method, string name)
            => method.DeclaringType == typeof(GUI) && method.Name == name &&
                method.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(Rect), typeof(string), typeof(GUIStyle) });

        // Run after translation so we measure the final label. CatPatch still handles clicks and
        // restores GUI.enabled.
        [HarmonyPriority(Priority.Last)]
        internal static IEnumerable<CodeInstruction> FitModerationDisplay(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            bool target = __originalMethod.DeclaringType?.FullName == ModerationType &&
                Targets.Any(t => t.ModuleId == "ModerationLayout" && t.MethodName == __originalMethod.Name);
            foreach (CodeInstruction original in instructions)
            {
                var instruction = new CodeInstruction(original);
                if (target && instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo call)
                {
                    string? wrapper = IsModerationGuiCall(call, "Button") ? nameof(ModerationButton)
                        : IsModerationGuiCall(call, "Label") ? nameof(ModerationLabel) : null;
                    if (wrapper != null) instruction.operand = typeof(CatPatchLocalizationPatch).GetMethod(wrapper, AllMembers);
                }
                yield return instruction;
            }
        }

        private static bool ModerationButton(Rect rect, string text, GUIStyle original)
            => GUI.Button(rect, text, ModerationButtonStyle(rect, text, original));

        private static void ModerationLabel(Rect rect, string text, GUIStyle original)
        {
            GUIStyle style = original;
            if (ReferenceEquals(original, _moderationSelectedTab?.GetValue(null)))
                style = ModerationButtonStyle(rect, text, original);
            else if (ReferenceEquals(original, _moderationRowMain?.GetValue(null)) ||
                     ReferenceEquals(original, _moderationRowMeta?.GetValue(null)))
                style = ModerationRowStyle(rect, text, original);
            GUI.Label(rect, text, style);
        }

        internal static GUIStyle ModerationButtonStyle(Rect rect, string text, GUIStyle original)
        {
            bool compact = rect.height <= 44;
            // Krok scales the border, but CatPatch keeps the button at 42 px. Leave room for two lines.
            int limit = compact ? 5 : 8;
            var border = new RectOffset(Math.Min(limit, original.border.left), Math.Min(limit, original.border.right),
                Math.Min(limit, original.border.top), Math.Min(limit, original.border.bottom));
            var style = new GUIStyle(original)
            {
                fontSize = compact ? 11 : 13,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip,
                fixedWidth = 0,
                fixedHeight = 0,
                contentOffset = Vector2.zero,
                border = border,
                // The skin refresh copies the border into the padding. Fix the local style only.
                padding = new RectOffset(Math.Max(6, border.left + 1), Math.Max(6, border.right + 1),
                    Math.Max(4, border.top + 1), Math.Max(4, border.bottom + 1))
            };
            FitModerationFont(rect, text, style);
            return style;
        }

        internal static GUIStyle ModerationRowStyle(Rect rect, string text, GUIStyle original)
        {
            var style = new GUIStyle(original)
            {
                fontSize = Math.Min(12, Math.Max(10, original.fontSize)),
                // The name and mute status get just 16 or 18 px each.
                // Extra padding cuts off the baseline.
                padding = new RectOffset(0, 0, 0, 0),
                wordWrap = false,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                fixedHeight = 0,
                contentOffset = Vector2.zero
            };
            var content = new GUIContent(text);
            while (style.fontSize > 10 && style.CalcHeight(content, Math.Max(1, rect.width)) > rect.height)
                style.fontSize--;
            return style;
        }

        private static void FitModerationFont(Rect rect, string text, GUIStyle style)
        {
            var content = new GUIContent(text);
            string[] words = (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            // Unity can split “Administrador” halfway through. Measure the longest word before
            // shrinking the text.
            while (style.fontSize > 10)
            {
                float wordWidth = words.Length == 0 ? 0 : words.Max(word => style.CalcSize(new GUIContent(word)).x);
                if (wordWidth <= rect.width && style.CalcHeight(content, Math.Max(1, rect.width)) <= rect.height) break;
                style.fontSize--;
            }
        }
    }
}
