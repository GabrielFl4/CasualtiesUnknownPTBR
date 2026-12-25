using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using CasualtiesUnknownPTBR.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Tracks the controls each mod creates so a language change
    /// can update them without searching the whole screen.
    /// </summary>
    internal sealed class ProducerUiBindings
    {
        // Remembers the last text written to one property without keeping its control alive.
        private sealed class Binding
        {
            internal WeakReference Target = null!;
            internal string Property = string.Empty;
            internal ProducerTextState State = null!;
            internal string Producer = string.Empty;
        }
        // Tracks each dropdown option by its TMP object, even when two options have the same label.
        private sealed class Options
        {
            internal WeakReference Dropdown = null!;
            internal readonly Dictionary<TMP_Dropdown.OptionData, ProducerTextState> States =
                new Dictionary<TMP_Dropdown.OptionData, ProducerTextState>();
        }
        private readonly List<Binding> _bindings = new List<Binding>();
        private static readonly ConditionalWeakTable<TMP_Text, Binding> AuditOwners = new ConditionalWeakTable<TMP_Text, Binding>();
        private readonly List<Options> _options = new List<Options>();
        private static readonly FieldInfo? OpenItems = typeof(TMP_Dropdown).GetField("m_Items", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo? OpenItemText = typeof(TMP_Dropdown).GetNestedType("DropdownItem", BindingFlags.NonPublic | BindingFlags.Public)?
            .GetField("m_Text", BindingFlags.NonPublic | BindingFlags.Instance);

        internal static void ProbeDropdown(CompatibilityProbe probe)
        {
            probe.Require(OpenItems != null && typeof(IList).IsAssignableFrom(OpenItems.FieldType), "TMP_Dropdown.m_Items display instances");
            probe.Require(OpenItemText?.FieldType == typeof(TMP_Text), "TMP_Dropdown.DropdownItem.m_Text display label");
        }

        internal void SetText(TMP_Text text, string original, Func<bool, string, string> render, string producer = "")
            => Set(text, "text", original, render, producer);
        internal void SetTooltip(UITooltip tip, bool description, string original, Func<bool, string, string> render)
            => Set(tip, description ? "tipDesc" : "tipName", original, render);

        private void Set(UnityEngine.Object target, string property, string original, Func<bool, string, string> render, string producer = "")
        {
            _bindings.RemoveAll(binding => !Alive(binding.Target.Target) ||
                (ReferenceEquals(binding.Target.Target, target) && binding.Property == property));
            if (target == null) return;
            var binding = new Binding { Target = new WeakReference(target), Property = property,
                State = new ProducerTextState(original, render), Producer = producer };
            _bindings.Add(binding);
            Write(target, property, binding.State.Apply(LocaleIdentity.IsActive()));
            if (target is TMP_Text label && producer.Length != 0)
            { AuditOwners.Remove(label); AuditOwners.Add(label, binding); }
        }

        internal void AddOptions(TMP_Dropdown dropdown, List<string> originals, Func<bool, string, string> render)
        {
            // TMP creates its own OptionData. Keep the mod's list in its original order.
            int start = dropdown.options.Count;
            dropdown.AddOptions(originals);
            _options.RemoveAll(item => !Alive(item.Dropdown.Target));
            Options? options = _options.FirstOrDefault(item => ReferenceEquals(item.Dropdown.Target, dropdown));
            if (options == null)
            { options = new Options { Dropdown = new WeakReference(dropdown) }; _options.Add(options); }
            foreach (var stale in options.States.Keys.Where(item => !dropdown.options.Contains(item)).ToArray())
                options.States.Remove(stale);
            for (int index = 0; index < originals.Count; index++)
            {
                var state = new ProducerTextState(originals[index], render);
                TMP_Dropdown.OptionData option = dropdown.options[start + index];
                options.States[option] = state;
                option.text = state.Apply(LocaleIdentity.IsActive());
            }
            dropdown.RefreshShownValue();
        }

        internal void Refresh(bool active)
        {
            for (int index = _bindings.Count - 1; index >= 0; index--)
            {
                Binding binding = _bindings[index];
                object? target = binding.Target.Target;
                if (!Alive(target) || !binding.State.Owns(Read(target!, binding.Property)))
                {
                    if (target is TMP_Text label && AuditOwners.TryGetValue(label, out Binding owner) && ReferenceEquals(owner, binding))
                        AuditOwners.Remove(label);
                    _bindings.RemoveAt(index); continue;
                }
                Write(target!, binding.Property, binding.State.Apply(active));
            }
            for (int index = _options.Count - 1; index >= 0; index--)
            {
                Options options = _options[index];
                if (!(options.Dropdown.Target is TMP_Dropdown dropdown) || dropdown == null)
                { _options.RemoveAt(index); continue; }
                foreach (var entry in options.States.ToArray())
                {
                    if (!dropdown.options.Contains(entry.Key) || !entry.Value.Owns(entry.Key.text))
                    { options.States.Remove(entry.Key); continue; }
                    entry.Key.text = entry.Value.Apply(active);
                }
                dropdown.RefreshShownValue();
                // An open popup is a clone. Update its rows by
                // index so the selection and focus stay put.
                if (dropdown.IsExpanded && OpenItems?.GetValue(dropdown) is IList items && items.Count == dropdown.options.Count)
                    for (int item = 0; item < items.Count; item++)
                        if (OpenItemText?.GetValue(items[item]) is TMP_Text label && label != null)
                            label.text = dropdown.options[item].text;
            }
        }

        internal void Clear()
        {
            Refresh(false);
            foreach (Binding binding in _bindings)
                if (binding.Target.Target is TMP_Text label && AuditOwners.TryGetValue(label, out Binding owner) && ReferenceEquals(owner, binding))
                    AuditOwners.Remove(label);
            _bindings.Clear(); _options.Clear();
        }
        internal static bool TryGetAuditOwner(TMP_Text text, out string owner, out string producer, out bool alreadyTranslated)
        {
            owner = producer = string.Empty; alreadyTranslated = false;
            if (!AuditOwners.TryGetValue(text, out Binding binding) || !binding.State.Owns(text.text)) return false;
            producer = binding.Producer;
            owner = producer.StartsWith("ScavPrototypeSexMod.", StringComparison.Ordinal) ? "ScavSexMod" :
                producer.StartsWith("QoL_Unknown.", StringComparison.Ordinal) ? "QoL Unknown" :
                producer.StartsWith("Krokosha", StringComparison.Ordinal) ? "KrokMP" : "Multiplayer Sprite Replacer";
            alreadyTranslated = LocaleIdentity.IsActive() && binding.State.Last != binding.State.Original;
            return true;
        }
        private static bool Alive(object? value) => value is UnityEngine.Object obj && obj != null;
        private static string Read(object target, string property) => property == "text" ? ((TMP_Text)target).text :
            property == "tipName" ? ((UITooltip)target).tipName : ((UITooltip)target).tipDesc;
        private static void Write(object target, string property, string value)
        {
            if (property == "text") ((TMP_Text)target).text = value;
            else if (property == "tipName") ((UITooltip)target).tipName = value;
            else ((UITooltip)target).tipDesc = value;
        }
    }

    // Redirects text, dropdown and tooltip writes inside the selected mod methods.
    internal static class ProducerUiTranspiler
    {
        internal static string? Sink(MemberInfo member)
        {
            if (member is MethodInfo method)
            {
                if (typeof(TMP_Text).IsAssignableFrom(method.DeclaringType) && method.Name == "set_text" &&
                    method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType == typeof(string)) return "SetText";
                if (method.DeclaringType == typeof(TMP_Dropdown) && method.Name == "AddOptions" &&
                    method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType == typeof(List<string>)) return "AddOptions";
            }
            if (member is FieldInfo field && field.DeclaringType == typeof(UITooltip) && field.FieldType == typeof(string))
                return field.Name == "tipName" ? "SetTooltipName" : field.Name == "tipDesc" ? "SetTooltipDescription" : null;
            return null;
        }

        internal static IEnumerable<CodeInstruction> Wrap(IEnumerable<CodeInstruction> instructions,
            MethodBase producer, Type patchType)
        {
            string source = producer.DeclaringType!.FullName + "::" + producer.Name;
            foreach (CodeInstruction instruction in instructions)
            {
                string? sink = (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt ||
                    instruction.opcode == OpCodes.Stfld) && instruction.operand is MemberInfo member ? Sink(member) : null;
                if (sink == null) { yield return instruction; continue; }
                // Keep the receiver and value on the stack and
                // the jump labels on the first instruction.
                instruction.opcode = OpCodes.Ldstr;
                instruction.operand = source;
                yield return instruction;
                yield return new CodeInstruction(OpCodes.Call,
                    patchType.GetMethod(sink, BindingFlags.NonPublic | BindingFlags.Static)!);
            }
        }
    }
}
