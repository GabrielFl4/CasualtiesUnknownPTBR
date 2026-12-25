using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.SceneManagement;
using CasualtiesUnknownPTBR.Audit;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Welcome;

namespace CasualtiesUnknownPTBR
{
    /// <summary>
    /// Preparo o idioma e os patches no Awake. Confirmo a escolha depois do Awake dos outros plugins.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "br.com.gabriel.casualtiesunknown.ptbr";
        public const string PluginName = "Casualties Unknown PT-BR";
        public const string PluginVersion = "1.1.0";

        // Na 1.1.0 só ativo a tradução do jogo base. As integrações continuam no projeto.
        internal static bool OptionalIntegrationsEnabled => false;
        private bool _corePatchesHealthy;
        private bool _startupComplete;
        private Harmony? _harmony;
        private PatchInstaller? _patchInstaller;
        private string? _pluginDirectory;
        private bool _localizationAuditEnabled;
        private bool _discordPresenceAuditEnabled;
        private bool _fontDiagnosticsEnabled;
        private bool _uiSnapshotsEnabled;

        internal static TranslationManager? Translations { get; private set; }

        internal static ManualLogSource? Log { get; private set; }

        internal static string? PluginDirectory { get; private set; }

        internal static string? ConfigFilePath { get; private set; }

        internal static WelcomeConfiguration? WelcomeSettings { get; private set; }

        private void Awake()
        {
            Log = Logger;
            ModCompatibilityRegistry.BeginEvaluation();
            Logger.LogInfo("[PTBR] Starting");
            RunStage("Game version", () => GameRuntimeProfile.Report(message => Logger.LogInfo(message)));
            RunStage("Assembly check", LogAssemblyIdentity);
            RunStage(
                "Chainloader check at Awake",
                () => Logger.LogInfo(OptionalIntegrationInstaller.DescribeChainloaderState("Awake")));

            _pluginDirectory = Path.GetDirectoryName(Info.Location);
            PluginDirectory = _pluginDirectory;
            ConfigFilePath = Config.ConfigFilePath;
            RunStage("Initial locale selection", LocaleStartup.Prepare);
            if (string.IsNullOrWhiteSpace(_pluginDirectory))
            {
                Logger.LogError(
                    "[PTBR] Plugin path is unavailable. Translation files and audits will be skipped.");
            }

            if (!string.IsNullOrWhiteSpace(_pluginDirectory))
            {
                RunStage("Translation manager setup", () =>
                {
                    Translations = new TranslationManager(Logger, _pluginDirectory, LocaleIdentity.Id);
                    Logger.LogInfo("[PTBR] Translation manager ready");
                });
                RunStage("Translation pack discovery", () =>
                {
                    Logger.LogInfo(
                        $"[PTBR] Translation packs found: {Translations?.IndexedPackCount ?? 0}");
                });
                RunStage("External catalog setup", () =>
                {
                    ExternalLocalization.Initialize(_pluginDirectory);
                    Logger.LogInfo(
                        $"[PTBR] English catalog entries: {ExternalLocalization.EnglishCount}");
                    Logger.LogInfo(
                        $"[PTBR] Aqua catalog entries: {ExternalLocalization.Count}");
                });
            }

            RunStage("Welcome config", () =>
            {
                WelcomeSettings = WelcomeConfiguration.Bind(Config);
                WelcomeSettings.OriginalNames.SettingChanged += Patches.CharacterSelectionPatch.OnNamesChanged;
                CharacterNames.Refresh();
            });

            RunStage("Audit config", () =>
            {
                ConfigEntry<bool> localizationAudit = Config.Bind(
                    "Localization",
                    "LocalizationAudit",
                    false,
                    "Registra textos visíveis não reconhecidos em LocalizationAudit/*.tsv. " +
                    "Modo somente diagnóstico; não traduz nem altera componentes.");
                _localizationAuditEnabled = localizationAudit.Value;

                ConfigEntry<bool> discordPresenceAudit = Config.Bind(
                    "Diagnostics",
                    "DiscordPresenceAudit",
                    false,
                    "Registra RPCManager e cada DiscordRpcClient.SetPresence para identificar o produtor final. " +
                    "Somente diagnóstico; não altera a presença.");
                _discordPresenceAuditEnabled = discordPresenceAudit.Value;

                ConfigEntry<bool> fontDiagnostics = Config.Bind(
                    "Diagnostics",
                    "FontDiagnostics",
                    false,
                    "Gera FontDiagnostics/font-audit-*.tsv com fontes, layout e cobertura PT-BR. " +
                    "Somente diagnóstico; desligado por padrão.");
                _fontDiagnosticsEnabled = fontDiagnostics.Value;
                _uiSnapshotsEnabled = Config.Bind("Diagnostics", "UiSnapshots", false,
                    "Read-only scene snapshots after startup and on F8 for UI diagnosis; writes no game preferences.").Value;
            });

            RunStage("Harmony setup", () =>
            {
                _harmony = new Harmony(PluginGuid);
                _patchInstaller = new PatchInstaller(
                    _harmony,
                    message => Logger.LogInfo(message),
                    message => Logger.LogWarning(message),
                    message => Logger.LogError(message));
                DiscordPresenceDiagnostics.Install(_harmony, _discordPresenceAuditEnabled);
            });

            if (_patchInstaller == null)
            {
                Logger.LogError("[PTBR] Core patches could not start because Harmony is unavailable");
            }
            else
            {
                RunStage("Core patch setup", () =>
                {
                    Logger.LogInfo(
                        $"[PTBR] Installing {CorePatchCatalog.PatchTypes.Length} core patch classes");
                    PatchInstallSummary summary = _patchInstaller.InstallCore(CorePatchCatalog.PatchTypes);
                    _corePatchesHealthy = summary.Failed == 0;
                    Logger.LogInfo(
                        $"[PTBR] Core patches installed: {summary.Installed}, failed: {summary.Failed}, " +
                        $"already active: {summary.AlreadyInstalled}");
                });
                RunStage("Core patch check", LogCorePatchHealth);
            }

            if (!string.IsNullOrWhiteSpace(_pluginDirectory))
            {
                RunStage("UI snapshot diagnostics", () => UiSnapshotDiagnostics.Attach(gameObject, _pluginDirectory, _uiSnapshotsEnabled, Logger));
                RunStage(
                    "Localization audit setup",
                    () => LocalizationAuditService.Attach(
                        gameObject,
                        _pluginDirectory,
                        _localizationAuditEnabled,
                        Logger));
                RunStage(
                    "Font diagnostics setup",
                    () => FontDiagnosticsService.Attach(
                        gameObject,
                        _pluginDirectory,
                        _fontDiagnosticsEnabled,
                        Logger));
            }

            SceneManager.sceneLoaded += OnFirstScene;
            Logger.LogInfo(
                $"[PTBR] {PluginName} {PluginVersion} initialized; language confirmation pending. " +
                $"Translation packs: {Translations?.IndexedPackCount ?? 0}. " +
                $"English entries: {ExternalLocalization.EnglishCount}. " +
                $"Aqua entries: {ExternalLocalization.Count}.");
        }

        // O jogo pode destruir o objeto do BepInEx antes do Start. Uso a primeira cena também e
        // finalizo uma vez só.
        private void OnFirstScene(Scene scene, LoadSceneMode mode) => FinishStartup();
        private void Start() => FinishStartup();

        private void FinishStartup()
        {
            if (_startupComplete) return;
            _startupComplete = true;
            SceneManager.sceneLoaded -= OnFirstScene;
            RunStage("Native locale synchronization", LocaleStartup.ReloadAfterPluginsAwake);
            ModCompatibilityRegistry.Publish(Array.Empty<ModCompatibilitySnapshot>());
            Logger.LogInfo("[PTBR] Aqua " + PluginVersion + " supports vanilla only; optional integrations are deferred");
            RunStage("Locale refresh", Patches.LocaleLoadPatch.RefreshForCurrentLocale);
            RunStage("Initial locale completion", LocaleStartup.Complete);
            bool catalogReady = ExternalLocalization.EnglishCount > 0 &&
                (!LocaleIdentity.IsActive() || ExternalLocalization.Count > 0);
            if (_corePatchesHealthy && LocaleStartup.IsReady && catalogReady)
                Logger.LogInfo("[PTBR] Core ready; locale=" + Locale.currentLangName + " fallback=" + LocaleStartup.IsFallback);
            else
                Logger.LogError("[PTBR] Core is degraded: inspect patch, catalog and native language diagnostics");
        }

        private void LogCorePatchHealth()
        {
            LogHealth(PatchHealthProbe.TalkerGrammar(PluginGuid));
            LogHealth(PatchHealthProbe.LocaleLoad(PluginGuid));
            LogHealth(PatchHealthProbe.LocaleOrdering(PluginGuid));
            LogHealth(PatchHealthProbe.EndingReport(PluginGuid));
            LogHealth(PatchHealthProbe.Discord(PluginGuid));

            int activeExternalTargets = 0;
            var externalTargets = PatchHealthProbe.BaseGameExternal(PluginGuid);
            foreach (PatchHealthEntry entry in externalTargets)
            {
                if (entry.Active)
                {
                    activeExternalTargets++;
                }
            }
            _corePatchesHealthy &= activeExternalTargets == externalTargets.Count;
            Logger.LogInfo(
                $"[PTBR] Base game patch targets active: " +
                $"{activeExternalTargets}/{externalTargets.Count}");
        }

        private void LogHealth(PatchHealthEntry entry)
        {
            _corePatchesHealthy &= entry.Active;
            Logger.LogInfo(
                $"[PTBR] {entry.Name} active={entry.Active} target={entry.Target} " +
                $"owners={(entry.Owners.Length == 0 ? "<none>" : entry.Owners)}");
        }

        private void LogAssemblyIdentity()
        {
            string location = Info.Location;
            var file = new FileInfo(location);
            string hash;
            using (FileStream stream = File.OpenRead(location))
            using (SHA256 sha256 = SHA256.Create())
            {
                hash = BitConverter.ToString(sha256.ComputeHash(stream)).Replace("-", string.Empty);
            }

            Version? assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version;
            Logger.LogInfo(
                $"[PTBR] Loaded assembly {assemblyVersion} from {file.FullName}. " +
                $"Size: {file.Length} bytes. SHA256: {hash}.");
        }

        private void RunStage(string stage, Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Logger.LogError(PatchInstaller.FormatException(stage, exception));
            }
        }
    }
}
