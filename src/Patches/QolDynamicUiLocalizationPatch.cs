using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CasualtiesUnknownPTBR.Core;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O QoL guarda os textos dos saves antes do Start.
    /// Atualizo os rótulos que ele montou com esses valores.
    /// </summary>
    internal static class QolDynamicUiLocalizationPatch
    {
        // Guardo as duas versões pra saber se o próprio QoL atualizou o slot.
        private sealed class Snapshot
        {
            public TMP_Text Label = null!;
            public string English = string.Empty;
            public string Localized = string.Empty;
        }

        private static readonly Dictionary<int, Snapshot> Snapshots =
            new Dictionary<int, Snapshot>();

        private static readonly Dictionary<string, string> ExactIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["QoL\nSettings"] = "mods.QoLUnknown.options.header",
                ["Discord RPC\n<color=#aaaaaa><size=80%>Rich Presence integration.</size></color>"] = "mods.QoLUnknown.options.discordRpc",
                ["Line of Sight Fix\n<color=#aaaaaa><size=80%>Adjusts the LOS shader to not outline blocks in the dark</size></color>"] = "mods.QoLUnknown.options.lineOfSight",
                ["Bulk Crafting\n<color=#aaaaaa><size=80%>Adds craft amounts and auto-crafts.</size></color>"] = "mods.QoLUnknown.options.bulkCrafting",
                ["Crafting Preview\n<color=#aaaaaa><size=80%>Enhances the preview of items in the crafting menu.</size></color>"] = "mods.QoLUnknown.options.craftingPreview",
                ["Container Scroll\n<color=#aaaaaa><size=80%>Adds scroll wheel support to containers.</size></color>"] = "mods.QoLUnknown.options.containerScroll",
                ["Sort Button\n<color=#aaaaaa><size=80%>Adds a UI button for sorting.</size></color>"] = "mods.QoLUnknown.options.sortButton",
                ["Quick Stash\n<color=#aaaaaa><size=80%>Use the Quick Stash keybind to insta-pickup items.</size></color>"] = "mods.QoLUnknown.options.quickStash",
                ["Inventory Keybinds\n<color=#aaaaaa><size=80%>Adds Shift interactions and a configurable inventory interaction modifier.</size></color>"] = "mods.QoLUnknown.options.inventoryKeybinds",
                ["Water Physics\n<color=#aaaaaa><size=80%>1.5-tile water no longer pushes you.</size></color>"] = "mods.QoLUnknown.options.waterPhysics",
                ["Sound Cannon Indicator\n<color=#aaaaaa><size=80%>Warns about charging sound cannons with speech and arrows.</size></color>"] = "mods.QoLUnknown.options.soundCannon",
                ["Layer Modifiers\n<color=#aaaaaa><size=80%>Enables/disables layer modifier adjustments.</size></color>"] = "mods.QoLUnknown.options.layerModifiers",
                ["Audio Safety\n<color=#aaaaaa><size=80%>Reduces loud and high-pitched sounds.</size></color>"] = "mods.QoLUnknown.options.audioSafety",
                ["Save Menu\n<color=#aaaaaa><size=80%>Adds a save file selection menu on pause</size></color>"] = "mods.QoLUnknown.options.saveMenu",
                ["Timer\n<color=#aaaaaa><size=80%>Adds a timer to the pause menu.</size></color>"] = "mods.QoLUnknown.options.timer",
                ["Autosave\n<color=#aaaaaa><size=80%>Automatically saves the game at regular intervals.</size></color>"] = "mods.QoLUnknown.options.autosave",
                ["SAVE SLOTS"] = "mods.QoLUnknown.save.header",
                ["Corrupt"] = "mods.QoLUnknown.save.corrupt",
            };

        internal static void RefreshForCurrentLocale()
        {
            foreach (TMP_Text label in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (label == null || label.gameObject == null)
                {
                    continue;
                }

                string hierarchy = BuildHierarchy(label.transform);
                if (hierarchy.IndexOf("SaveManagerPanel", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                RefreshLabel(label);
            }
        }

        private static void RefreshAfterProducer()
        {
            RefreshForCurrentLocale();
        }

        private static void RefreshLabel(TMP_Text label)
        {
            int id = label.GetInstanceID();
            string current = label.text ?? string.Empty;
            if (!Snapshots.TryGetValue(id, out Snapshot? snapshot) ||
                !ReferenceEquals(snapshot.Label, label))
            {
                snapshot = new Snapshot { Label = label, English = current };
                Snapshots[id] = snapshot;
            }
            else if (!string.Equals(current, snapshot.Localized, StringComparison.Ordinal) &&
                     !string.Equals(current, snapshot.English, StringComparison.Ordinal))
            {
                // RefreshSlots reescreve profundidade, horário e estado do slot.
                snapshot.English = current;
            }

            if (!LocaleIdentity.IsActive())
            {
                label.text = snapshot.English;
                snapshot.Localized = string.Empty;
                return;
            }

            snapshot.Localized = LocalizeEnglish(snapshot.English);
            label.text = snapshot.Localized;
        }

        private static string LocalizeEnglish(string value)
        {
            if (ExactIds.TryGetValue(value, out string id))
            {
                return ExternalLocalization.Get(id, value);
            }

            Match match = Regex.Match(value, @"^Slot ([0-9]+)$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "mods.QoLUnknown.save.slot",
                    "Slot {0}",
                    match.Groups[1].Value);
            }

            match = Regex.Match(
                value,
                @"^<b>Slot ([0-9]+)</b>\n<size=70%><color=grey>Empty</color></size>$");
            if (match.Success)
            {
                return ExternalLocalization.Format(
                    "mods.QoLUnknown.save.emptyMarkup",
                    "<b>Slot {0}</b>\n<size=70%><color=grey>Empty</color></size>",
                    match.Groups[1].Value);
            }

            match = Regex.Match(
                value,
                @"^<b>Slot ([0-9]+)(.*?)</b> (.*?)<size=70%>\n(.*?) \| (.*?) run time</size>\n<size=60%><color=grey>(.*?)</color></size>$",
                RegexOptions.Singleline);
            if (match.Success)
            {
                string depth = Regex.Replace(
                    match.Groups[4].Value,
                    @"^([0-9]+)m Deep$",
                    item => ExternalLocalization.Format(
                        "mods.QoLUnknown.save.depth",
                        "{0}m Deep",
                        item.Groups[1].Value));
                return ExternalLocalization.Format(
                    "mods.QoLUnknown.save.filledMarkup",
                    "<b>Slot {0}{1}</b> {2}<size=70%>\n{3} | {4} run time</size>\n<size=60%><color=grey>{5}</color></size>",
                    match.Groups[1].Value,
                    match.Groups[2].Value,
                    match.Groups[3].Value,
                    depth,
                    match.Groups[5].Value,
                    match.Groups[6].Value);
            }

            return value;
        }

        private static string BuildHierarchy(Transform transform)
        {
            var parts = new List<string>();
            Transform? current = transform;
            while (current != null)
            {
                parts.Add(current.name);
                current = current.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
