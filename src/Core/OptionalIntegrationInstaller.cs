using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using CasualtiesUnknownPTBR.Patches;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Cada módulo tem seu próprio ID no Harmony. Se a instalação falhar, o UnpatchSelf desfaz só
    /// aquele módulo.
    /// </summary>
    internal sealed partial class OptionalIntegrationInstaller
    {
        internal const string GunsawGuid = SupportedModManifest.GunsawGuid;
        internal const string QolGuid = SupportedModManifest.QolGuid;
        internal const string ProstheticsGuid = SupportedModManifest.ProstheticsGuid;
        internal const string KrokMpGuid = SupportedModManifest.KrokMpGuid;
        internal const string CatPatchGuid = SupportedModManifest.CatPatchGuid;

        private readonly PatchInstaller _patchInstaller;
        private readonly Action<string> _info;
        private readonly Action<string> _warning;

        public OptionalIntegrationInstaller(
            PatchInstaller patchInstaller,
            Action<string> info,
            Action<string> warning)
        {
            _patchInstaller = patchInstaller ?? throw new ArgumentNullException(nameof(patchInstaller));
            _info = info ?? throw new ArgumentNullException(nameof(info));
            _warning = warning ?? throw new ArgumentNullException(nameof(warning));
        }

        public void InstallAvailable()
        {
            ModCompatibilityRegistry.BeginEvaluation();
            var snapshots = new List<ModCompatibilitySnapshot>();
            try
            {
                foreach (SupportedModDescriptor descriptor in SupportedModManifest.All)
                {
                    try
                    {
                        snapshots.Add(EvaluateDescriptor(descriptor));
                    }
                    catch (Exception exception)
                    {
                        _patchInstaller.ReportOptionalFailure(
                            "Optional integration " + descriptor.DisplayName,
                            exception);
                        snapshots.Add(CreateDiscoveryFailure(descriptor, exception));
                    }
                }
            }
            finally
            {
                // Publico até se a leitura de um mod falhar. A tela espera o IsReady pra continuar.
                ModCompatibilityRegistry.Publish(snapshots);
            }
            _info(
                "[PTBR] Compatibility registry ready: " +
                ModCompatibilityRegistry.Snapshots.Count + " mods, " +
                ModCompatibilityRegistry.Issues.Count + " issues");
        }

        /// <summary>
        /// No Awake, o Aqua pode ser o primeiro da fila. No Start, os outros plugins síncronos já
        /// passaram pelo Awake.
        /// </summary>
        public static string DescribeChainloaderState(string stage)
        {
            return $"[PTBR] Chainloader at {stage}: " +
                $"Gunsaw={IsPluginLoaded(GunsawGuid)}, " +
                $"QoL={IsPluginLoaded(QolGuid)}, " +
                $"Prosthetics={IsPluginLoaded(ProstheticsGuid)}, " +
                $"CatPatch={IsPluginLoaded(CatPatchGuid)}, " +
                $"KrokMP={IsPluginLoaded(KrokMpGuid)}";
        }

        internal static bool IsPluginLoaded(string guid)
        {
            return TryGetPluginInfo(guid, out PluginInfo? info) && info?.Instance != null;
        }

        private ModCompatibilitySnapshot EvaluateDescriptor(SupportedModDescriptor descriptor)
        {
            if (!TryGetPluginInfo(descriptor.Guid, out PluginInfo? info) || info == null)
            {
                _info("[PTBR] " + descriptor.DisplayName + " not found");
                return ModCompatibilitySnapshot.Absent(descriptor);
            }

            string detectedVersion = info.Metadata?.Version?.ToString() ?? string.Empty;
            _info("[PTBR] Found " + descriptor.DisplayName + " " +
                (detectedVersion.Length == 0 ? "unknown" : detectedVersion));

            if (descriptor.IntegrationKind == OptionalIntegrationKind.TranslationPackOnly)
            {
                var pack = new CompatibilityModuleResult(
                    "TranslationPack",
                    "translation pack",
                    CompatibilityModuleStatus.PackAvailable,
                    0,
                    new[] { "External translation pack" },
                    Array.Empty<string>(),
                    string.Empty);
                ModCompatibilitySnapshot snapshot = ModCompatibilitySnapshot.Create(
                    descriptor,
                    detectedVersion,
                    new[] { pack });
                LogSnapshot(snapshot);
                return snapshot;
            }

            if (info.Instance == null)
            {
                _warning("[PTBR] " + descriptor.DisplayName +
                    " is registered but its instance is not ready");
                var unavailable = new CompatibilityModuleResult(
                    "Discovery",
                    "plugin discovery",
                    CompatibilityModuleStatus.IntegrationFailed,
                    0,
                    Array.Empty<string>(),
                    new[] { "Loaded plugin instance" },
                    "Plugin instance is not ready");
                ModCompatibilitySnapshot snapshot = ModCompatibilitySnapshot.Create(
                    descriptor,
                    detectedVersion,
                    new[] { unavailable });
                LogSnapshot(snapshot);
                return snapshot;
            }

            Assembly assembly = info.Instance.GetType().Assembly;
            ModCompatibilitySnapshot result;
            if (string.Equals(descriptor.Guid, GunsawGuid, StringComparison.OrdinalIgnoreCase))
            {
                result = EvaluateGunsaw(descriptor, detectedVersion, assembly, _patchInstaller.Harmony.Id);
            }
            else if (string.Equals(descriptor.Guid, QolGuid, StringComparison.OrdinalIgnoreCase))
            {
                result = EvaluateQol(descriptor, detectedVersion, assembly, _patchInstaller.Harmony.Id);
            }
            else if (string.Equals(descriptor.Guid, SupportedModManifest.MultiplayerSpriteGuid, StringComparison.OrdinalIgnoreCase))
            {
                result = EvaluateMultiplayerSprite(descriptor, detectedVersion, assembly, _patchInstaller.Harmony.Id);
            }
            else if (string.Equals(descriptor.Guid, KrokMpGuid, StringComparison.OrdinalIgnoreCase))
            {
                result = EvaluateKrokMp(descriptor, detectedVersion, assembly, _patchInstaller.Harmony.Id);
            }
            else if (string.Equals(descriptor.Guid, SupportedModManifest.ScavSexGuid, StringComparison.OrdinalIgnoreCase))
            {
                result = EvaluateScavSex(descriptor, detectedVersion, assembly, _patchInstaller.Harmony.Id);
            }
            else if (string.Equals(descriptor.Guid, ProstheticsGuid, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(descriptor.Guid, CatPatchGuid, StringComparison.OrdinalIgnoreCase))
            {
                result = EvaluateProstheticsCatPatch(descriptor, detectedVersion, assembly, _patchInstaller.Harmony.Id);
            }
            else
            {
                var unsupported = new CompatibilityModuleResult(
                    "Discovery",
                    "plugin discovery",
                    CompatibilityModuleStatus.MissingCapability,
                    0,
                    Array.Empty<string>(),
                    new[] { "Registered integration strategy" },
                    "No integration strategy is registered");
                result = ModCompatibilitySnapshot.Create(
                    descriptor,
                    detectedVersion,
                    new[] { unsupported });
            }

            LogSnapshot(result);
            return result;
        }

        private ModCompatibilitySnapshot EvaluateGunsaw(
            SupportedModDescriptor descriptor,
            string detectedVersion,
            Assembly assembly,
            string ownerRoot)
        {
            var modules = new List<CompatibilityModuleResult>
            {
                SafelyEvaluateModule(
                    descriptor,
                    "NativeLocale",
                    "native locale",
                    () => InstallGunsawNativeLocale(descriptor, detectedVersion, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "LocalizationApi",
                    "localization API",
                    () => InstallGunsawLocalizationApi(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "InjectedSettings",
                    "injected settings",
                    () => InstallGunsawInjectedSettings(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "SpeciesPicker",
                    "species picker",
                    () => InstallGunsawSpeciesPicker(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "SpeciesInfoPanel",
                    "SpeciesInfoPanel",
                    () => InstallGunsawSpeciesInfoPanel(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "HardcodedUi",
                    "hardcoded UI",
                    () => InstallGunsawHardcodedUi(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "FontCompatibility",
                    "font compatibility",
                    () => InstallGunsawFontCompatibility(descriptor, assembly, ownerRoot)),
            };

            AddGunsaw19Modules(descriptor, assembly, ownerRoot, modules, detectedVersion);
            GunsawGeneticsSemanticUiPatch.RefreshForCurrentLocale();
            return ModCompatibilitySnapshot.Create(descriptor, detectedVersion, modules);
        }

        private CompatibilityModuleResult InstallGunsawNativeLocale(
            SupportedModDescriptor descriptor,
            string detectedVersion,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? localization = probe.Type(
                "GunsawGenetics.Localization",
                "Localization type");
            Type? plugin = probe.Type(
                "GunsawGenetics.GunsawGeneticsPlugin",
                "Gunsaw plugin type");
            MethodInfo? loadLanguage = probe.Method(
                localization,
                "LoadLanguage",
                new[] { typeof(string) },
                "Localization.LoadLanguage(String)");
            FieldInfo? modLanguage = probe.Field(
                plugin,
                "ModLanguage",
                "GunsawGeneticsPlugin.ModLanguage");
            MethodInfo? prefix = probe.PatchMethod(
                typeof(GunsawGeneticsLocalizationPatch),
                "UseAquaNativeLocale");

            return InstallModule(
                descriptor,
                "NativeLocale",
                "native locale",
                probe,
                ownerRoot,
                harmony =>
                {
                    GunsawGeneticsLocalizationPatch.ConfigureNativeLocale(
                        loadLanguage!,
                        modLanguage!,
                        detectedVersion);
                    int patched = PatchIfMissing(harmony, loadLanguage!, prefix: prefix);
                    GunsawGeneticsLocalizationPatch.RefreshNativeLocaleForCurrentGameLocale();
                    return patched;
                },
                GunsawGeneticsLocalizationPatch.ClearNativeLocaleConfiguration);
        }

        private CompatibilityModuleResult InstallGunsawLocalizationApi(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? localization = probe.Type(
                "GunsawGenetics.Localization",
                "Localization type");
            MethodInfo? get = probe.Method(
                localization,
                "Get",
                new[] { typeof(string), typeof(string) },
                "Localization.Get(String,String)");
            MethodInfo? prefix = probe.PatchMethod(
                typeof(GunsawGeneticsLocalizationPatch),
                "UseAquaEntry");

            return InstallModule(
                descriptor,
                "LocalizationApi",
                "localization API",
                probe,
                ownerRoot,
                harmony => PatchIfMissing(harmony, get!, prefix: prefix));
        }

        private CompatibilityModuleResult InstallGunsawInjectedSettings(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? localeInject = probe.Type(
                "GunsawGenetics.GunsawLocaleInjectPatch",
                "GunsawLocaleInjectPatch type");
            MethodInfo? postfixTarget = probe.Method(
                localeInject,
                "Postfix",
                Type.EmptyTypes,
                "GunsawLocaleInjectPatch.Postfix()");
            MethodInfo? transpiler = probe.PatchMethod(
                typeof(GunsawGeneticsHardcodedUiPatch),
                "LocalizeInjectedSettings");

            return InstallModule(
                descriptor,
                "InjectedSettings",
                "injected settings",
                probe,
                ownerRoot,
                harmony =>
                {
                    int patched = PatchIfMissing(
                        harmony,
                        postfixTarget!,
                        transpiler: transpiler);
                    postfixTarget!.Invoke(null, null);
                    return patched;
                });
        }

        private CompatibilityModuleResult InstallGunsawSpeciesPicker(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? localization = probe.Type(
                "GunsawGenetics.Localization",
                "Localization type");
            Type? picker = probe.Type(
                "GunsawGenetics.SpeciesPickerUI",
                "SpeciesPickerUI type");
            Type? speciesData = probe.Type(
                "GunsawGenetics.SpeciesData",
                "SpeciesData type");
            MethodInfo? get = probe.Method(
                localization,
                "Get",
                new[] { typeof(string), typeof(string) },
                "Localization.Get(String,String)");
            MethodInfo? pickerRefresh = probe.Method(
                picker,
                "Refresh",
                Type.EmptyTypes,
                "SpeciesPickerUI.Refresh()");
            FieldInfo? speciesName = probe.Field(
                speciesData,
                "Name",
                "SpeciesData.Name");
            FieldInfo? speciesTraits = probe.Field(
                speciesData,
                "Traits",
                "SpeciesData.Traits");
            MethodInfo? transpiler = probe.PatchMethod(
                typeof(GunsawGeneticsSemanticUiPatch),
                "UseLocalizedPickerTraits");

            return InstallModule(
                descriptor,
                "SpeciesPicker",
                "species picker",
                probe,
                ownerRoot,
                harmony =>
                {
                    GunsawGeneticsSemanticUiPatch.ConfigurePicker(
                        get!,
                        picker!,
                        pickerRefresh!,
                        speciesName!,
                        speciesTraits!);
                    return PatchIfMissing(
                        harmony,
                        pickerRefresh!,
                        transpiler: transpiler);
                },
                GunsawGeneticsSemanticUiPatch.ClearPickerConfiguration);
        }

        private CompatibilityModuleResult InstallGunsawSpeciesInfoPanel(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? localization = probe.Type(
                "GunsawGenetics.Localization",
                "Localization type");
            Type? panel = probe.Type(
                "GunsawGenetics.SpeciesInfoPanel",
                "SpeciesInfoPanel type");
            Type? speciesData = probe.Type(
                "GunsawGenetics.SpeciesData",
                "SpeciesData type");
            Type? abilityEntry = probe.Type(
                "GunsawGenetics.AbilityEntry",
                "AbilityEntry type");
            MethodInfo? get = probe.Method(
                localization,
                "Get",
                new[] { typeof(string), typeof(string) },
                "Localization.Get(String,String)");
            MethodInfo? panelRefresh = probe.Method(
                panel,
                "RefreshForSpecies",
                new[] { typeof(string) },
                "SpeciesInfoPanel.RefreshForSpecies(String)");
            MethodInfo? rebuildContent = probe.Method(
                panel,
                "RebuildContent",
                Type.EmptyTypes,
                "SpeciesInfoPanel.RebuildContent()");
            FieldInfo? panelData = probe.Field(panel, "data", "SpeciesInfoPanel.data");
            FieldInfo? speciesName = probe.Field(speciesData, "Name", "SpeciesData.Name");
            FieldInfo? speciesTraits = probe.Field(speciesData, "Traits", "SpeciesData.Traits");
            FieldInfo? abilityEntries = probe.Field(
                speciesData,
                "AbilityEntries",
                "SpeciesData.AbilityEntries");
            ConstructorInfo? abilityConstructor = probe.Constructor(
                abilityEntry,
                new[] { typeof(string), typeof(string[]) },
                "AbilityEntry.ctor(String,String[])");
            MethodInfo? prefix = probe.PatchMethod(
                typeof(GunsawGeneticsSemanticUiPatch),
                "ReplaceInfoEntries");
            MethodInfo? postfix = probe.PatchMethod(
                typeof(GunsawGeneticsSemanticUiPatch),
                "RestoreInfoEntries");

            return InstallModule(
                descriptor,
                "SpeciesInfoPanel",
                "SpeciesInfoPanel",
                probe,
                ownerRoot,
                harmony =>
                {
                    GunsawGeneticsSemanticUiPatch.ConfigureSpeciesInfo(
                        get!,
                        panel!,
                        panelData!,
                        panelRefresh!,
                        speciesName!,
                        speciesTraits!,
                        abilityEntries!,
                        abilityEntry!,
                        abilityConstructor!);
                    return PatchIfMissing(
                        harmony,
                        rebuildContent!,
                        prefix: prefix,
                        postfix: postfix);
                },
                GunsawGeneticsSemanticUiPatch.ClearSpeciesInfoConfiguration);
        }

        private CompatibilityModuleResult InstallGunsawHardcodedUi(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? picker = probe.Type(
                "GunsawGenetics.SpeciesPickerUI",
                "SpeciesPickerUI type");
            Type[] panelArguments = { typeof(GameObject), typeof(float), typeof(float) };
            MethodInfo? buildUi = probe.Method(picker, "BuildUI", Type.EmptyTypes);
            MethodInfo? buildBalance = probe.Method(picker, "BuildBalancePanel", panelArguments);
            MethodInfo? buildEditor = probe.Method(picker, "BuildEditorPanel", panelArguments);
            MethodInfo? buildSlot = probe.Method(picker, "BuildSlotNoticePanel", panelArguments);
            MethodInfo? buildDelete = probe.Method(picker, "BuildDeleteConfirmPanel", panelArguments);
            MethodInfo? showSlot = probe.Method(picker, "ShowSlotNotice", new[] { typeof(int) });
            MethodInfo? buildHelp = probe.Method(picker, "BuildHelpPanel", panelArguments);
            MethodInfo? saveEditor = probe.Method(picker, "SaveEditor", Type.EmptyTypes);
            MethodInfo? update = probe.Method(picker, "Update", Type.EmptyTypes);
            MethodInfo? refreshDetail = probe.Method(picker, "RefreshCustomDetail", Type.EmptyTypes);
            MethodInfo? transpiler = probe.PatchMethod(
                typeof(GunsawGeneticsHardcodedUiPatch),
                "LocalizeRemainingLabels");

            return InstallModule(
                descriptor,
                "HardcodedUi",
                "hardcoded UI",
                probe,
                ownerRoot,
                harmony =>
                {
                    int patched = 0;
                    foreach (MethodInfo target in new[]
                    {
                        buildUi!, buildBalance!, buildEditor!, buildSlot!, buildDelete!,
                        showSlot!, buildHelp!, saveEditor!, update!, refreshDetail!,
                    })
                    {
                        patched += PatchIfMissing(harmony, target, transpiler: transpiler);
                    }
                    return patched;
                });
        }

        private CompatibilityModuleResult InstallGunsawFontCompatibility(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? picker = probe.Type(
                "GunsawGenetics.SpeciesPickerUI",
                "SpeciesPickerUI type");
            Type[] panelArguments = { typeof(GameObject), typeof(float), typeof(float) };
            MethodInfo? buildUi = probe.Method(picker, "BuildUI", Type.EmptyTypes);
            MethodInfo? buildBalance = probe.Method(picker, "BuildBalancePanel", panelArguments);
            MethodInfo? buildEditor = probe.Method(picker, "BuildEditorPanel", panelArguments);
            MethodInfo? buildSlot = probe.Method(picker, "BuildSlotNoticePanel", panelArguments);
            MethodInfo? buildDelete = probe.Method(picker, "BuildDeleteConfirmPanel", panelArguments);
            MethodInfo? showSlot = probe.Method(picker, "ShowSlotNotice", new[] { typeof(int) });
            MethodInfo? buildHelp = probe.Method(picker, "BuildHelpPanel", panelArguments);
            MethodInfo? refreshDetail = probe.Method(picker, "RefreshCustomDetail", Type.EmptyTypes);
            MethodInfo? postfix = probe.PatchMethod(
                typeof(GunsawFontCompatibilityPatch),
                "ApplyPixelFontToPicker");

            return InstallModule(
                descriptor,
                "FontCompatibility",
                "font compatibility",
                probe,
                ownerRoot,
                harmony =>
                {
                    int patched = 0;
                    foreach (MethodInfo target in new[]
                    {
                        buildUi!, buildBalance!, buildEditor!, buildSlot!,
                        buildDelete!, showSlot!, buildHelp!, refreshDetail!,
                    })
                    {
                        patched += PatchIfMissing(harmony, target, postfix: postfix);
                    }
                    return patched;
                });
        }

        private ModCompatibilitySnapshot EvaluateQol(
            SupportedModDescriptor descriptor,
            string detectedVersion,
            Assembly assembly,
            string ownerRoot)
        {
            var modules = new List<CompatibilityModuleResult>
            {
                SafelyEvaluateModule(
                    descriptor,
                    "IntroBanner",
                    "intro and banner",
                    () => InstallQolIntroBanner(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "RunSetup",
                    "run setup",
                    () => InstallQolRunSetup(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "DiscordPresence",
                    "Discord presence",
                    () => InstallQolDiscordPresence(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "DynamicUi",
                    "dynamic UI",
                    () => InstallQolDynamicUi(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "InjectedControls",
                    "injected controls",
                    () => InstallQolInjectedControls(descriptor, assembly, ownerRoot)),
                SafelyEvaluateModule(
                    descriptor,
                    "PauseQuote",
                    "pause quote",
                    () => InstallQolPauseQuote(descriptor, assembly, ownerRoot)),
            };
            AddQolSettingsModules(descriptor, assembly, ownerRoot, modules);
            return ModCompatibilitySnapshot.Create(
                descriptor,
                detectedVersion,
                modules);
        }

        private CompatibilityModuleResult InstallQolIntroBanner(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? main = probe.Type(
                "QoL_Unknown.PreRunScriptPatcher",
                "PreRunScriptPatcher type");
            MethodInfo? getString = probe.Method(
                main,
                "GetString_Prefix",
                new[] { typeof(string), typeof(string).MakeByRefType() });
            MethodInfo? tryLore = probe.Method(main, "TryLore_Prefix", Type.EmptyTypes);
            MethodInfo? introTranspiler = probe.PatchMethod(
                typeof(QolIntroHintPatch),
                "LocalizeExtendedHint");
            MethodInfo? betaPostfix = probe.PatchMethod(
                typeof(QolBetaBannerPatch),
                "LocalizeModdedBanner");

            return InstallModule(
                descriptor,
                "IntroBanner",
                "intro and banner",
                probe,
                ownerRoot,
                harmony =>
                {
                    int patched = PatchIfMissing(
                        harmony,
                        getString!,
                        transpiler: introTranspiler);
                    patched += PatchIfMissing(harmony, tryLore!, postfix: betaPostfix);
                    QolBetaBannerPatch.MarkInstalledAndRefresh();
                    return patched;
                },
                QolBetaBannerPatch.ClearInstalled);
        }

        private CompatibilityModuleResult InstallQolRunSetup(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? main = probe.Type(
                "QoL_Unknown.PreRunScriptPatcher",
                "PreRunScriptPatcher type");
            Type? renameHandler = probe.Type(
                "QoL_Unknown.PreRunScriptPatcher+CustomSettingsHeaderRenameHandler",
                "CustomSettingsHeaderRenameHandler type");
            MethodInfo? getHeader = probe.Method(
                main,
                "GetCurrentCustomSettingsHeader",
                new[] { typeof(PreRunScript) });
            MethodInfo? normalizePreset = probe.Method(
                main,
                "NormalizePresetName",
                new[] { typeof(string), typeof(int) });
            MethodInfo? createPreset = probe.Method(
                main,
                "CreatePresetControl",
                new[]
                {
                    typeof(PreRunScript), typeof(Transform), typeof(Sprite),
                    typeof(TMP_FontAsset), typeof(int), typeof(string), typeof(int), typeof(bool),
                });
            ConstructorInfo? renameConstructor = probe.Constructor(
                renameHandler,
                Type.EmptyTypes);
            MethodInfo? renameConfigure = probe.Method(
                renameHandler,
                "Configure",
                new[] { typeof(TextMeshProUGUI) });
            MethodInfo? beginRename = probe.Method(
                renameHandler,
                "BeginRename",
                Type.EmptyTypes);
            MethodInfo? finishRename = probe.Method(
                renameHandler,
                "FinishRename",
                new[] { typeof(string) });
            MethodInfo? transpiler = probe.PatchMethod(
                typeof(QolRunSetupLocalizationPatch),
                "LocalizeRunSetupLabels");

            return InstallModule(
                descriptor,
                "RunSetup",
                "run setup",
                probe,
                ownerRoot,
                harmony =>
                {
                    int patched = 0;
                    foreach (MethodInfo target in new[]
                    {
                        getHeader!, normalizePreset!, createPreset!, renameConfigure!,
                        beginRename!, finishRename!,
                    })
                    {
                        patched += PatchIfMissing(harmony, target, transpiler: transpiler);
                    }
                    patched += PatchIfMissing(
                        harmony,
                        renameConstructor!,
                        transpiler: transpiler);
                    return patched;
                });
        }

        private CompatibilityModuleResult InstallQolDiscordPresence(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? manager = probe.Type(
                "QoL_Unknown.DiscordManager",
                "DiscordManager type");
            Type? context = probe.Type(
                "QoL_Unknown.DiscordPresenceContext",
                "DiscordPresenceContext type");
            Type? preview = probe.Type(
                "QoL_Unknown.DiscordPresencePreview",
                "DiscordPresencePreview type");
            Type? settings = probe.Type(
                "QoL_Unknown.DiscordPresenceSettings",
                "DiscordPresenceSettings type");
            MethodInfo? updatePresence = probe.Method(
                manager,
                "UpdatePresence",
                Type.EmptyTypes);
            MethodInfo? render = context == null
                ? null
                : probe.Method(settings, "Render", new[] { context });
            probe.Field(manager, "<Instance>k__BackingField");
            probe.Field(context, "InWorld");
            probe.Field(context, "IsTutorial");
            probe.Field(context, "Alive");
            probe.Field(context, "Depth");
            probe.Field(context, "LayerName");
            probe.Field(context, "TutorialCourse");
            probe.Field(preview, "Details");
            probe.Field(preview, "State");
            MethodInfo? postfix = probe.PatchMethod(
                typeof(QolDiscordRichPresencePatch),
                "LocalizeRenderedPresence");

            return InstallModule(
                descriptor,
                "DiscordPresence",
                "Discord presence",
                probe,
                ownerRoot,
                harmony =>
                {
                    QolDiscordRichPresencePatch.Configure(
                        manager!,
                        context!,
                        preview!,
                        updatePresence!);
                    return PatchIfMissing(harmony, render!, postfix: postfix);
                },
                QolDiscordRichPresencePatch.ClearConfiguration);
        }

        private CompatibilityModuleResult InstallQolDynamicUi(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? saveMenu = probe.Type(
                "QoL_Unknown.SaveSaveMenuPatcher",
                "SaveSaveMenuPatcher type");
            MethodInfo? buildSaveUi = probe.Method(saveMenu, "BuildSaveUI", Type.EmptyTypes);
            MethodInfo? refreshSlots = probe.Method(saveMenu, "RefreshSlots", Type.EmptyTypes);
            MethodInfo? postfix = probe.PatchMethod(
                typeof(QolDynamicUiLocalizationPatch),
                "RefreshAfterProducer");

            return InstallModule(
                descriptor,
                "DynamicUi",
                "dynamic UI",
                probe,
                ownerRoot,
                harmony =>
                {
                    int patched = PatchIfMissing(harmony, buildSaveUi!, postfix: postfix);
                    patched += PatchIfMissing(harmony, refreshSlots!, postfix: postfix);
                    QolDynamicUiLocalizationPatch.RefreshForCurrentLocale();
                    return patched;
                });
        }

        private CompatibilityModuleResult InstallQolInjectedControls(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? inventorySort = probe.Type(
                "QoL_Unknown.InventorySortButtonPatcher",
                "InventorySortButtonPatcher type");
            Type? saveMenu = probe.Type(
                "QoL_Unknown.SaveMenuPatcher",
                "SaveMenuPatcher type");
            MethodInfo? sortProducer = probe.Method(
                inventorySort,
                "PlayerCamera_Start_Postfix",
                new[] { typeof(PlayerCamera) });
            MethodInfo? seedProducer = probe.Method(
                saveMenu,
                "CreateSeedInput",
                new[] { typeof(Transform) });
            probe.Field(typeof(UITooltip), "tipName", "UITooltip.tipName");
            probe.Field(typeof(UITooltip), "tipDesc", "UITooltip.tipDesc");
            MethodInfo? transpiler = probe.PatchMethod(
                typeof(QolInjectedControlLocalizationPatch),
                "LocalizeProducerLiterals");
            MethodInfo? postfix = probe.PatchMethod(
                typeof(QolInjectedControlLocalizationPatch),
                "RefreshAfterProducer");

            return InstallModule(
                descriptor,
                "InjectedControls",
                "injected controls",
                probe,
                ownerRoot,
                harmony =>
                {
                    QolInjectedControlLocalizationPatch.Configure(typeof(UITooltip));
                    int patched = PatchIfMissing(
                        harmony,
                        sortProducer!,
                        postfix: postfix,
                        transpiler: transpiler);
                    patched += PatchIfMissing(
                        harmony,
                        seedProducer!,
                        postfix: postfix,
                        transpiler: transpiler);
                    QolInjectedControlLocalizationPatch.RefreshForCurrentLocale();
                    return patched;
                },
                QolInjectedControlLocalizationPatch.ClearConfiguration);
        }

        private CompatibilityModuleResult InstallQolPauseQuote(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            MethodInfo? target = probe.Method(
                typeof(Locale),
                "GetPauseQuote",
                Type.EmptyTypes,
                "Locale.GetPauseQuote()");
            MethodInfo? postfix = probe.PatchMethod(
                typeof(QolPauseQuoteLocalizationPatch),
                "LocalizePauseQuote");

            return InstallModule(
                descriptor,
                "PauseQuote",
                "pause quote",
                probe,
                ownerRoot,
                harmony => PatchIfMissing(harmony, target!, postfix: postfix));
        }

        private ModCompatibilitySnapshot EvaluateKrokMp(
            SupportedModDescriptor descriptor,
            string detectedVersion,
            Assembly assembly,
            string ownerRoot)
        {
            CompatibilityModuleResult module = SafelyEvaluateModule(
                descriptor,
                "LocalizationApi",
                "localization API",
                () => InstallKrokMpLocalization(descriptor, assembly, ownerRoot));
            var modules = new List<CompatibilityModuleResult> { module };
            AddKrokMpPresentationModules(descriptor, assembly, ownerRoot, modules);
            return ModCompatibilitySnapshot.Create(descriptor, detectedVersion, modules);
        }

        private CompatibilityModuleResult InstallKrokMpLocalization(
            SupportedModDescriptor descriptor,
            Assembly assembly,
            string ownerRoot)
        {
            var probe = new CompatibilityProbe(assembly);
            Type? lang = probe.Type("KrokoshaCasualtiesMP.Lang", "Lang type");
            MethodInfo? getEnglish = probe.Method(
                lang,
                "GetEN",
                new[] { typeof(string) },
                "Lang.GetEN(String)");
            MethodInfo? get = probe.Method(
                lang,
                "Get",
                new[] { typeof(string).MakeByRefType(), typeof(bool).MakeByRefType() },
                "Lang.Get(String&,Boolean&)");
            MethodInfo? prefix = probe.PatchMethod(
                typeof(KrokMpLocalizationPatch),
                "UseAquaOrKrokEnglish");
            MethodInfo? postfix = probe.PatchMethod(typeof(KrokMpLocalizationPatch), "RememberNativeResult");
            MethodInfo? englishPostfix = probe.PatchMethod(typeof(KrokMpLocalizationPatch), "RememberEnglishResult");
            probe.Require(get?.IsStatic == true && get.ReturnType == typeof(string), "Lang.Get static String return");
            probe.Require(getEnglish?.IsStatic == true && getEnglish.ReturnType == typeof(string), "Lang.GetEN static String return");
            KrokMpPresentationPatch.ProbeModule("LocalizationApi", probe);
            var extra = ResolveKrokNativeProducers(probe);

            return InstallModule(
                descriptor,
                "LocalizationApi",
                "localization API",
                probe,
                ownerRoot,
                harmony =>
                {
                    KrokMpLocalizationPatch.Configure(getEnglish!, get!);
                    KrokMpPresentationPatch.ConfigureModule("LocalizationApi", assembly);
                    int count = PatchIfMissing(harmony, get!, prefix: prefix, postfix: postfix);
                    count += PatchIfMissing(harmony, getEnglish!, postfix: englishPostfix);
                    foreach (var target in extra)
                        count += PatchIfMissing(harmony, target.Target!, postfix: target.Postfix, transpiler: target.Transpiler);
                    KrokMpPresentationPatch.ActivateModule("LocalizationApi");
                    return count;
                },
                () => {
                    KrokMpPresentationPatch.ClearModule("LocalizationApi");
                    if (!KrokMpPresentationPatch.HasModules) KrokMpLocalizationPatch.ClearConfiguration();
                });
        }

        /// <summary>Com a DLL em mãos, uso o ID recebido como base pros IDs de cada módulo.</summary>
        internal int InstallGunsaw(Harmony harmony, Assembly assembly)
        {
            ModCompatibilitySnapshot snapshot = EvaluateGunsaw(
                SupportedModManifest.Get(GunsawGuid),
                SupportedModManifest.Get(GunsawGuid).VersionPolicy.ExpectedVersion,
                assembly,
                harmony.Id);
            return snapshot.Modules.Sum(item => item.InstalledPatchCount);
        }

        internal int InstallQol(Harmony harmony, Assembly assembly)
        {
            ModCompatibilitySnapshot snapshot = EvaluateQol(
                SupportedModManifest.Get(QolGuid),
                SupportedModManifest.Get(QolGuid).VersionPolicy.ExpectedVersion,
                assembly,
                harmony.Id);
            return snapshot.Modules.Sum(item => item.InstalledPatchCount);
        }

        internal int InstallKrokMp(Harmony harmony, Assembly assembly)
        {
            ModCompatibilitySnapshot snapshot = EvaluateKrokMp(
                SupportedModManifest.Get(KrokMpGuid),
                SupportedModManifest.Get(KrokMpGuid).VersionPolicy.ExpectedVersion,
                assembly,
                harmony.Id);
            return snapshot.Modules.Sum(item => item.InstalledPatchCount);
        }

        private CompatibilityModuleResult SafelyEvaluateModule(
            SupportedModDescriptor descriptor,
            string moduleId,
            string displayName,
            Func<CompatibilityModuleResult> evaluate)
        {
            try
            {
                return evaluate();
            }
            catch (Exception exception)
            {
                _patchInstaller.ReportOptionalFailure(
                    descriptor.DisplayName + " " + displayName + " preflight",
                    exception);
                return new CompatibilityModuleResult(
                    moduleId,
                    displayName,
                    CompatibilityModuleStatus.IntegrationFailed,
                    0,
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    exception.GetType().Name + ": " + exception.Message);
            }
        }

        private CompatibilityModuleResult InstallModule(
            SupportedModDescriptor descriptor,
            string moduleId,
            string displayName,
            CompatibilityProbe probe,
            string ownerRoot,
            Func<Harmony, int> install,
            Action? clearConfiguration = null)
        {
            string logName = ShortName(descriptor);
            if (!probe.IsCompatible)
            {
                TryClearConfiguration(
                    descriptor.DisplayName + " " + displayName,
                    clearConfiguration);
                string firstMissing = probe.MissingCapabilities.FirstOrDefault() ??
                    "unknown capability";
                _warning(
                    "[PTBR] " + logName + " " + displayName +
                    ": skipped, missing " + firstMissing);
                return new CompatibilityModuleResult(
                    moduleId,
                    displayName,
                    CompatibilityModuleStatus.MissingCapability,
                    0,
                    probe.AvailableCapabilities,
                    probe.MissingCapabilities,
                    "Missing " + firstMissing);
            }

            string owner = BuildModuleOwner(ownerRoot, logName, moduleId);
            var moduleHarmony = new Harmony(owner);
            try
            {
                int patched = install(moduleHarmony);
                _info("[PTBR] " + logName + " " + displayName + ": supported");
                return new CompatibilityModuleResult(
                    moduleId,
                    displayName,
                    CompatibilityModuleStatus.Installed,
                    patched,
                    probe.AvailableCapabilities,
                    Array.Empty<string>(),
                    string.Empty);
            }
            catch (Exception exception)
            {
                try
                {
                    moduleHarmony.UnpatchSelf();
                }
                catch (Exception rollbackException)
                {
                    _patchInstaller.ReportOptionalFailure(
                        descriptor.DisplayName + " " + displayName + " rollback",
                        rollbackException);
                }

                TryClearConfiguration(
                    descriptor.DisplayName + " " + displayName,
                    clearConfiguration);
                _patchInstaller.ReportOptionalFailure(
                    descriptor.DisplayName + " " + displayName,
                    exception);
                _warning(
                    "[PTBR] " + logName + " " + displayName +
                    ": failed, module rolled back");
                return new CompatibilityModuleResult(
                    moduleId,
                    displayName,
                    CompatibilityModuleStatus.IntegrationFailed,
                    0,
                    probe.AvailableCapabilities,
                    Array.Empty<string>(),
                    exception.GetType().Name + ": " + exception.Message);
            }
        }

        private void TryClearConfiguration(string stage, Action? clearConfiguration)
        {
            if (clearConfiguration == null)
            {
                return;
            }

            try
            {
                clearConfiguration();
            }
            catch (Exception exception)
            {
                _patchInstaller.ReportOptionalFailure(stage + " cleanup", exception);
            }
        }

        private int PatchIfMissing(
            Harmony harmony,
            MethodBase target,
            MethodInfo? prefix = null,
            MethodInfo? postfix = null,
            MethodInfo? transpiler = null)
        {
            if (prefix == null && postfix == null && transpiler == null)
            {
                throw new ArgumentException("A patch method is required.");
            }

            MethodInfo? newPrefix = prefix != null && !HasPatch(target, harmony.Id, prefix)
                ? prefix
                : null;
            MethodInfo? newPostfix = postfix != null && !HasPatch(target, harmony.Id, postfix)
                ? postfix
                : null;
            MethodInfo? newTranspiler = transpiler != null && !HasPatch(target, harmony.Id, transpiler)
                ? transpiler
                : null;
            if (newPrefix == null && newPostfix == null && newTranspiler == null)
            {
                return 0;
            }

            harmony.Patch(
                target,
                newPrefix == null ? null : new HarmonyMethod(newPrefix),
                newPostfix == null ? null : new HarmonyMethod(newPostfix),
                newTranspiler == null ? null : new HarmonyMethod(newTranspiler));
            return 1;
        }

        private static bool HasPatch(MethodBase target, string owner, MethodInfo patchMethod)
        {
            HarmonyLib.Patches? info = Harmony.GetPatchInfo(target);
            if (info == null)
            {
                return false;
            }

            foreach (Patch patch in EnumeratePatches(info))
            {
                if (string.Equals(patch.owner, owner, StringComparison.Ordinal) &&
                    patch.PatchMethod == patchMethod)
                {
                    return true;
                }
            }

            return false;
        }

        private static IEnumerable<Patch> EnumeratePatches(HarmonyLib.Patches info)
        {
            foreach (Patch patch in info.Prefixes)
            {
                yield return patch;
            }
            foreach (Patch patch in info.Postfixes)
            {
                yield return patch;
            }
            foreach (Patch patch in info.Transpilers)
            {
                yield return patch;
            }
            foreach (Patch patch in info.Finalizers)
            {
                yield return patch;
            }
        }

        private ModCompatibilitySnapshot CreateDiscoveryFailure(
            SupportedModDescriptor descriptor,
            Exception exception)
        {
            string detectedVersion = TryGetPluginInfo(descriptor.Guid, out PluginInfo? info) &&
                info != null
                    ? info.Metadata?.Version?.ToString() ?? string.Empty
                    : string.Empty;
            var failed = new CompatibilityModuleResult(
                "Discovery",
                "plugin discovery",
                CompatibilityModuleStatus.IntegrationFailed,
                0,
                Array.Empty<string>(),
                Array.Empty<string>(),
                exception.GetType().Name + ": " + exception.Message);
            return ModCompatibilitySnapshot.Create(
                descriptor,
                detectedVersion,
                new[] { failed });
        }

        private void LogSnapshot(ModCompatibilitySnapshot snapshot)
        {
            string status = snapshot.Status switch
            {
                ModCompatibilityStatus.Compatible => "compatible",
                ModCompatibilityStatus.CompatibleUntestedVersion => "untested version",
                ModCompatibilityStatus.PartiallyCompatible => "partial",
                ModCompatibilityStatus.MissingCapability => "missing capabilities",
                ModCompatibilityStatus.Unsupported => "unsupported",
                ModCompatibilityStatus.IntegrationFailed => "failed",
                _ => "absent",
            };
            string name = ShortName(snapshot.Descriptor);
            _info("[PTBR] " + name + " compatibility: " + status);

            int patches = snapshot.Modules.Sum(item => item.InstalledPatchCount);
            int skipped = snapshot.Modules.Count(item =>
                item.Status == CompatibilityModuleStatus.MissingCapability ||
                item.Status == CompatibilityModuleStatus.IntegrationFailed);
            if (snapshot.Descriptor.IntegrationKind == OptionalIntegrationKind.RuntimePatches)
            {
                _info(
                    "[PTBR] " + name + " patches installed: " + patches +
                    ", skipped modules: " + skipped);
            }
        }

        private static string ShortName(SupportedModDescriptor descriptor)
        {
            if (string.Equals(descriptor.Guid, GunsawGuid, StringComparison.OrdinalIgnoreCase))
            {
                return "Gunsaw";
            }
            if (string.Equals(descriptor.Guid, QolGuid, StringComparison.OrdinalIgnoreCase))
            {
                return "QoL";
            }
            if (string.Equals(descriptor.Guid, KrokMpGuid, StringComparison.OrdinalIgnoreCase))
            {
                return "KrokMP";
            }
            if (string.Equals(descriptor.Guid, ProstheticsGuid, StringComparison.OrdinalIgnoreCase))
            {
                return "Prosthetics";
            }
            return descriptor.DisplayName;
        }

        private static string BuildModuleOwner(
            string ownerRoot,
            string integration,
            string moduleId)
        {
            return ownerRoot + ".optional." + SanitizeOwnerPart(integration) + "." +
                SanitizeOwnerPart(moduleId);
        }

        private static string SanitizeOwnerPart(string value)
        {
            return new string(value.Where(character =>
                char.IsLetterOrDigit(character) || character == '_').ToArray());
        }

        private static bool TryGetPluginInfo(string guid, out PluginInfo? info)
        {
            foreach (KeyValuePair<string, PluginInfo> entry in Chainloader.PluginInfos)
            {
                if (string.Equals(entry.Key, guid, StringComparison.OrdinalIgnoreCase))
                {
                    info = entry.Value;
                    return true;
                }
            }

            info = null;
            return false;
        }
    }
}
