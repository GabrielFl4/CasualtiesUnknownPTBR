using System;
using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Patches
{
    // Matches the original Multiplayer Sprite Replacer labels and console help to their catalog keys.
    internal static partial class MultiplayerSpriteLocalizationPatch
    {
        internal static readonly Dictionary<string, ProducerTextRule> Rules = new Dictionary<string, ProducerTextRule>(StringComparer.Ordinal)
        {
            ["mods.MultiplayerSpriteReplacer.slot.equip"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.equip", "Equip", false),
            ["mods.MultiplayerSpriteReplacer.slot.reload"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.reload", "Reload", false),
            ["mods.MultiplayerSpriteReplacer.slot.useUrl"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.useUrl", "Use URL", false),
            ["mods.MultiplayerSpriteReplacer.slot.skinUrl"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.skinUrl", "Skin URL", false),
            ["mods.MultiplayerSpriteReplacer.slot.current"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.current", "Current slot: {0}", true),
            ["mods.MultiplayerSpriteReplacer.slot.empty"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.empty", "{0} (empty)", true),
            ["mods.MultiplayerSpriteReplacer.slot.equipped"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.slot.equipped", "{0} (equipped)", true),
            ["mods.MultiplayerSpriteReplacer.settings.verboseLogging"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.settings.verboseLogging", "Verbose logging", false),
            ["mods.MultiplayerSpriteReplacer.settings.autoRefresh"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.settings.autoRefresh", "Auto-refresh changed skins", false),
            ["mods.MultiplayerSpriteReplacer.keybind.slot"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.keybind.slot", "Keybind {0}", true),
            ["mods.MultiplayerSpriteReplacer.keybind.press"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.keybind.press", "Press key...", false),
            ["mods.MultiplayerSpriteReplacer.config.slotDescription"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.config.slotDescription", "Keybind to switch to character skin slot {0}", true),
            ["mods.MultiplayerSpriteReplacer.config.verboseDescription"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.config.verboseDescription", "Enable extra Multiplayer Sprite Replacer debug logs.", false),
            ["mods.MultiplayerSpriteReplacer.config.autoRefreshDescription"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.config.autoRefreshDescription", "Reload the current skin slot when its PNG files change while in game.", false),
            ["mods.MultiplayerSpriteReplacer.config.intervalDescription"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.config.intervalDescription", "How often to check the current skin slot for changed files.", false),
            ["mods.MultiplayerSpriteReplacer.console.usageEquip"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.usageEquip", "Usage: msr equip st1", false),
            ["mods.MultiplayerSpriteReplacer.console.missingSlot"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.missingSlot", "Skin slot not found: {0}", true),
            ["mods.MultiplayerSpriteReplacer.console.equipped"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.equipped", "Equipped {0}.", true),
            ["mods.MultiplayerSpriteReplacer.console.usageDownload"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.usageDownload", "Usage: msr download st1 https://skin.cat-bot.de/d/423", false),
            ["mods.MultiplayerSpriteReplacer.console.reloaded"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.reloaded", "Reloaded {0}.", true),
            ["mods.MultiplayerSpriteReplacer.console.usageBan"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.usageBan", "Usage: msr ban username", false),
            ["mods.MultiplayerSpriteReplacer.console.usageUnban"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.usageUnban", "Usage: msr unban username", false),
            ["mods.MultiplayerSpriteReplacer.console.banned"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.banned", "Banned skin display for {0}.", true),
            ["mods.MultiplayerSpriteReplacer.console.unbanned"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.unbanned", "Unbanned skin display for {0}.", true),
            ["mods.MultiplayerSpriteReplacer.console.bannedPlayers"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.bannedPlayers", "Banned players: {0}", true),
            ["mods.MultiplayerSpriteReplacer.console.noBans"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.noBans", "No MSR skin bans.", false),
            ["mods.MultiplayerSpriteReplacer.console.availableSlots"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.availableSlots", "Available slots: {0}", true),
            ["mods.MultiplayerSpriteReplacer.console.noSlots"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.noSlots", "No skin slots found.", false),
            ["mods.MultiplayerSpriteReplacer.console.verbose"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.verbose", "Verbose logging: {0}", true),
            ["mods.MultiplayerSpriteReplacer.console.error"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.error", "MSR error: {0}", true),
            ["mods.MultiplayerSpriteReplacer.console.invalidSlot"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.invalidSlot", "Invalid slot. Use st0 through st9.", false),
            ["mods.MultiplayerSpriteReplacer.console.missingUrl"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.missingUrl", "Missing skin URL.", false),
            ["mods.MultiplayerSpriteReplacer.console.invalidArchive"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.invalidArchive", "Downloaded archive did not contain a Body or Head folder.", false),
            ["mods.MultiplayerSpriteReplacer.console.downloaded"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.downloaded", "Downloaded skin into {0}.", true),
            ["mods.MultiplayerSpriteReplacer.console.help"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.help", "Commands: msr equip <slot>\nmsr download <slot> <url>\nmsr reload\nmsr ban <username>\nmsr unban <username>\nmsr bans\nmsr list\nmsr verbose <true|false>", false),
            ["mods.MultiplayerSpriteReplacer.console.description"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.description", "Multiplayer Sprite Replacer controls.", false),
            ["mods.MultiplayerSpriteReplacer.console.action"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.action", "action", false),
            ["mods.MultiplayerSpriteReplacer.console.value"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.value", "value", false),
            ["mods.MultiplayerSpriteReplacer.console.valueDescription"] = new ProducerTextRule("mods.MultiplayerSpriteReplacer.console.valueDescription", "slot, player, or setting value", false),
        };

        internal static readonly Dictionary<string, string[]> ProducerIds = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["MsrConfig::Bind"] = new[] { "mods.MultiplayerSpriteReplacer.config.slotDescription", "mods.MultiplayerSpriteReplacer.config.verboseDescription", "mods.MultiplayerSpriteReplacer.config.autoRefreshDescription", "mods.MultiplayerSpriteReplacer.config.intervalDescription" },
            ["MsrSettingsTab+<>c__DisplayClass9_0::<BuildSlotRow>b__0"] = new[] { "mods.MultiplayerSpriteReplacer.slot.empty", "mods.MultiplayerSpriteReplacer.slot.equipped" },
            ["MsrSettingsTab+MsrCurrentSlotLabelRefresher::Update"] = new[] { "mods.MultiplayerSpriteReplacer.slot.current" },
            ["MsrSettingsTab+MsrKeybindListener::BeginListen"] = new[] { "mods.MultiplayerSpriteReplacer.keybind.press" },
            ["MsrSettingsTab+MsrSlotRowRefresher::Update"] = new[] { "mods.MultiplayerSpriteReplacer.slot.empty", "mods.MultiplayerSpriteReplacer.slot.equipped" },
            ["MsrSettingsTab::AddButton"] = new[] { "mods.MultiplayerSpriteReplacer.slot.equip", "mods.MultiplayerSpriteReplacer.slot.reload", "mods.MultiplayerSpriteReplacer.slot.useUrl" },
            ["MsrSettingsTab::AddLabel"] = new[] { "mods.MultiplayerSpriteReplacer.slot.skinUrl", "mods.MultiplayerSpriteReplacer.slot.empty", "mods.MultiplayerSpriteReplacer.slot.equipped", "mods.MultiplayerSpriteReplacer.settings.verboseLogging", "mods.MultiplayerSpriteReplacer.settings.autoRefresh", "mods.MultiplayerSpriteReplacer.keybind.slot" },
            ["MsrSettingsTab::BuildTextRow"] = new[] { "mods.MultiplayerSpriteReplacer.slot.current" },
            ["MsrUtil::ConsoleLog"] = new[] { "mods.MultiplayerSpriteReplacer.console.usageEquip", "mods.MultiplayerSpriteReplacer.console.missingSlot", "mods.MultiplayerSpriteReplacer.console.equipped", "mods.MultiplayerSpriteReplacer.console.usageDownload", "mods.MultiplayerSpriteReplacer.console.reloaded", "mods.MultiplayerSpriteReplacer.console.usageBan", "mods.MultiplayerSpriteReplacer.console.usageUnban", "mods.MultiplayerSpriteReplacer.console.banned", "mods.MultiplayerSpriteReplacer.console.unbanned", "mods.MultiplayerSpriteReplacer.console.bannedPlayers", "mods.MultiplayerSpriteReplacer.console.noBans", "mods.MultiplayerSpriteReplacer.console.availableSlots", "mods.MultiplayerSpriteReplacer.console.noSlots", "mods.MultiplayerSpriteReplacer.console.verbose", "mods.MultiplayerSpriteReplacer.console.error", "mods.MultiplayerSpriteReplacer.console.invalidSlot", "mods.MultiplayerSpriteReplacer.console.missingUrl", "mods.MultiplayerSpriteReplacer.console.invalidArchive", "mods.MultiplayerSpriteReplacer.console.downloaded", "mods.MultiplayerSpriteReplacer.console.help" },
        };

        internal static readonly OptionalPatchTarget[] Targets =
        {
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab", "AddLabel", new[] { "UnityEngine.Transform", "System.String", "System.Single", "System.Single" }, "TMPro.TextMeshProUGUI", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab", "AddButton", new[] { "UnityEngine.Transform", "System.String", "System.Single", "System.Single" }, "UnityEngine.UI.Button", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab", "BuildTextRow", new[] { "UnityEngine.RectTransform", "System.String", "System.Single", "TMPro.FontStyles" }, "UnityEngine.GameObject", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab+MsrSlotRowRefresher", "Update", Array.Empty<string>(), "System.Void", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab+MsrCurrentSlotLabelRefresher", "Update", Array.Empty<string>(), "System.Void", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab+MsrKeybindListener", "BeginListen", Array.Empty<string>(), "System.Void", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab+MsrKeybindListener", "Update", Array.Empty<string>(), "System.Void", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("SettingsUi", "MsrSettingsTab+<>c__DisplayClass9_0", "<BuildSlotRow>b__0", Array.Empty<string>(), "System.Void", transpiler: "BindDisplayCalls"),
            new OptionalPatchTarget("ConfigMetadata", "MsrConfig", "Bind", new[] { "BepInEx.Configuration.ConfigFile" }, "System.Void", postfix: "RefreshConfigPostfix"),
            new OptionalPatchTarget("ConsoleMessages", "MsrUtil", "ConsoleLog", new[] { "System.String" }, "System.Void", prefix: "LocalizeConsole"),
            new OptionalPatchTarget("ConsoleMessages", "MsrConsoleCommands", "Postfix", Array.Empty<string>(), "System.Void", postfix: "RefreshCommandPostfix"),
        };
    }
}
