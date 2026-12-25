using System;
using System.Collections.Generic;
using System.Linq;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Relaciona cada GUID às versões testadas e aos módulos que dependem daquele mod.</summary>
    internal static class SupportedModManifest
    {
        public const string BuildVersion = "1.1.0";

        public const string GunsawGuid = "GunsawGenetics";
        public const string QolGuid = "org.bepinex.plugins.qol_unknown";
        public const string KrokMpGuid = "KrokoshaCasualtiesMP";
        public const string ProstheticsGuid = "com.HerobrinesProsthetics";
        public const string CatPatchGuid = "meow.catpatch";
        public const string MultiplayerSpriteGuid = "noah.casualtiesunknown.multiplayerspritereplacer";
        public const string ScavSexGuid = "mfs.casualtiesunknown.scavsexmod";

        private static readonly SupportedModDescriptor[] Descriptors =
        {
            new SupportedModDescriptor(
                ScavSexGuid,
                "ScavSexMod",
                new CompatibilityVersionPolicy("0.1.3", "0.1.3"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "NativeLocale", "Items", "Speech", "Console", "Ui", "ConfigMetadata"),
            new SupportedModDescriptor(
                GunsawGuid,
                "Gunsaw Genetics",
                new CompatibilityVersionPolicy("1.9.0", "1.9.0", "1.8.0"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "NativeLocale",
                "LocalizationApi",
                "InjectedSettings",
                "SpeciesPicker",
                "SpeciesInfoPanel",
                "HardcodedUi",
                "FontCompatibility",
                "ExpandedSettings",
                "SettingsSearch",
                "BaronInfoDetails",
                "ConsoleMessages"),
            new SupportedModDescriptor(
                QolGuid,
                "QoL Unknown",
                new CompatibilityVersionPolicy("1.0.4.8", "1.0.4.8"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "IntroBanner",
                "RunSetup",
                "DiscordPresence",
                "DynamicUi",
                "InjectedControls",
                "PauseQuote",
                "ModuleMenu",
                "Settings",
                "ModManagementUi",
                "PresenceEditor",
                "UpdaterUi"),
            new SupportedModDescriptor(
                MultiplayerSpriteGuid,
                "Multiplayer Sprite Replacer",
                new CompatibilityVersionPolicy("1.2.0", "1.2.0"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "SettingsUi",
                "ConfigMetadata",
                "ConsoleMessages"),
            new SupportedModDescriptor(
                KrokMpGuid,
                "KrokMP",
                new CompatibilityVersionPolicy("4.0.1", "4.0.1"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "LocalizationApi",
                "MenuUi",
                "RulesUi",
                "ConnectionUi",
                "SystemMessages",
                "GameplayUi",
                "ChatUi",
                "PromptsUi",
                "OtherUi",
                "ConsoleMetadata",
                "ConsoleDisplay",
                "UiLayout"),
            new SupportedModDescriptor(
                ProstheticsGuid,
                "Prosthetics",
                new CompatibilityVersionPolicy("1.0.1", "1.0.1"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "NativeLocale",
                "MenuSettings",
                "Cybernetics",
                "Gameplay"),
            new SupportedModDescriptor(
                CatPatchGuid,
                "CatPatch",
                new CompatibilityVersionPolicy("1.0.4", "1.0.4"),
                OptionalIntegrationKind.RuntimePatches,
                CompatibilityWarningPolicy.MismatchOrIssue,
                "NativeLocale",
                "Menus",
                "Updater",
                "Gameplay",
                "ModerationLayout"),
        };

        public static IReadOnlyList<SupportedModDescriptor> All => Descriptors;

        public static SupportedModDescriptor Get(string guid)
        {
            return Descriptors.First(item =>
                string.Equals(item.Guid, guid, StringComparison.OrdinalIgnoreCase));
        }

        public static IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            foreach (IGrouping<string, SupportedModDescriptor> duplicate in
                Descriptors.GroupBy(item => item.Guid, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1))
            {
                errors.Add("Duplicate optional mod GUID: " + duplicate.Key);
            }

            foreach (SupportedModDescriptor descriptor in Descriptors)
            {
                if (!CompatibilityVersionPolicy.TryParseNumericVersion(
                        descriptor.VersionPolicy.ExpectedVersion,
                        out _,
                        out bool qualified) || qualified)
                {
                    errors.Add(
                        descriptor.DisplayName + " has an invalid expected version: " +
                        descriptor.VersionPolicy.ExpectedVersion);
                }

                foreach (IGrouping<string, string> duplicate in descriptor.ModuleIds
                    .GroupBy(item => item, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1))
                {
                    errors.Add(
                        descriptor.DisplayName + " has a duplicate module: " + duplicate.Key);
                }
            }

            return errors;
        }
    }
}
