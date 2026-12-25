using System;
using System.Collections;
using System.Globalization;
using System.IO;
using BepInEx;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Compatibility;
using CasualtiesUnknownPTBR.Patches;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Espero o menu ficar livre pra abrir as boas-vindas e registro a revisão que o jogador viu.
    /// </summary>
    internal sealed class AquaWelcomeController : MonoBehaviour
    {
        private static AquaWelcomeController? _activeController;
        private static bool _shownThisSession;

        private PreRunScript? _menu;
        private AquaWelcomePersistence? _persistence;
        private AquaWelcomeView? _view;
        private WelcomeMenuMonitor? _menuMonitor;
        private bool _manualOpen;
        private bool _settings;

        internal static bool IsOpen => _activeController != null;

        internal static bool IsVisible => _activeController?._view != null;

        internal static bool IsManualPresentation =>
            _activeController?._manualOpen == true;

        internal static event Action<bool>? PresentationOpened;

        internal static event Action<bool>? PresentationClosed;

        public static void TryAttach(PreRunScript menu)
        {
            Canvas? canvas = menu != null ? menu.mainCanvas : null;
            bool menuReady = canvas != null;
            if (!CanAttach(menuReady, _shownThisSession, _activeController != null))
            {
                return;
            }

            AquaWelcomeController controller = canvas!.gameObject.AddComponent<AquaWelcomeController>();
            controller._menu = menu;
            _activeController = controller;
        }

        internal static void OpenManually(PreRunScript menu, bool settings = false)
        {
            Canvas? canvas = menu != null ? menu.mainCanvas : null;
            if (canvas == null || _activeController != null || !IsMainMenuReady(menu))
            {
                return;
            }

            AquaWelcomeController controller = canvas.gameObject.AddComponent<AquaWelcomeController>();
            controller._menu = menu;
            controller._manualOpen = true;
            controller._settings = settings;
            _activeController = controller;
        }

        internal static void RefreshForCurrentLocale()
        {
            _activeController?._view?.RefreshForCurrentLocale();
            AquaWelcomeMenuButton.RefreshAll();
        }

        internal static bool CanAttach(
            bool menuReady,
            bool shownThisSession,
            bool controllerActive)
        {
            return menuReady && !shownThisSession && !controllerActive;
        }

        private IEnumerator Start()
        {
            WelcomeConfiguration? configuration = Plugin.WelcomeSettings;
            string? pluginDirectory = Plugin.PluginDirectory;
            if (configuration == null || string.IsNullOrWhiteSpace(pluginDirectory))
            {
                Plugin.Log?.LogWarning(
                    "[PTBR][Welcome] Plugin settings or path are unavailable. Window skipped.");
                Destroy(this);
                yield break;
            }

            string primaryInstallPath = Path.Combine(pluginDirectory, "State", "welcome-install.json");
            string fallbackInstallPath = Path.Combine(
                Paths.ConfigPath,
                "CasualtiesUnknownPTBR",
                "welcome-install.json");
            string userPath = Path.Combine(
                Application.persistentDataPath,
                "CasualtiesUnknownPTBR",
                "welcome-user.json");
            string revision = WelcomeContent.CurrentRevision;
            if (!_manualOpen)
            {
                _persistence = new AquaWelcomePersistence(
                    primaryInstallPath,
                    fallbackInstallPath,
                    userPath,
                    revision,
                    message => Plugin.Log?.LogWarning("[PTBR][Welcome] " + message));

                WelcomeDecision decision = _persistence.Evaluate(
                    configuration.Enabled.Value,
                    configuration.ForceShow.Value);
                Plugin.Log?.LogInfo(
                    "[PTBR][Welcome] Decision=" + decision.Reason +
                    " revision=" + revision +
                    " install=" + ShortId(decision.InstallationId));
                Plugin.Log?.LogInfo(
                    "[PTBR][Welcome] State files: install=" + primaryInstallPath +
                    " user=" + userPath);
                if (!decision.ShouldShow)
                {
                    Destroy(this);
                    yield break;
                }
            }
            else
            {
                Plugin.Log?.LogInfo(
                    "[PTBR][Welcome] Manual presentation requested revision=" + revision);
            }

            string? loggedBlocker = null;
            while (_menu != null && TryGetBlockingWarning(_menu, out string blocker))
            {
                if (!string.Equals(loggedBlocker, blocker, StringComparison.Ordinal))
                {
                    loggedBlocker = blocker;
                    Plugin.Log?.LogInfo(
                        "[PTBR][Welcome] Waiting for " + blocker);
                }
                yield return null;
            }
            if (_menu == null || _menu.mainCanvas == null)
            {
                yield break;
            }
            if (loggedBlocker != null)
            {
                Plugin.Log?.LogInfo("[PTBR][Welcome] Menu warnings cleared");
            }

            TMP_FontAsset? font = null;
            float fontWait = 0f;
            while (font == null && !AquaPixelFontProvider.CreationFailed && fontWait < 2f)
            {
                font = AquaPixelFontProvider.GetOrCreate();
                if (font == null)
                {
                    fontWait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            if (font == null)
            {
                font = PixelFontResolver.FindPreferred();
            }
            if (font == null)
            {
                font = TMP_Settings.defaultFontAsset;
            }

            bool completeCoverage = PixelFontResolver.HasCompleteCoverage(font);
            Plugin.Log?.LogInfo(
                "[PTBR][Welcome] Font=" + (font != null ? font.name : "<TMP default>") +
                " fullPTBR=" + completeCoverage);

            Canvas canvas = _menu.mainCanvas;
            AquaWelcomeAudio audio = AquaWelcomeAudio.Create(canvas.transform);
            audio.Load();

            float requiredOpenDelay = RequiredOpenDelay(_manualOpen);
            if (requiredOpenDelay > 0f)
            {
                Plugin.Log?.LogInfo(
                    "[PTBR][Welcome] Waiting " +
                    requiredOpenDelay.ToString("0.0", CultureInfo.InvariantCulture) +
                    "s before opening");
            }
            float openDelay = 0f;
            string? delayBlocker = null;
            while (openDelay < requiredOpenDelay)
            {
                if (_menu == null || _menu.mainCanvas == null)
                {
                    yield break;
                }

                bool blocked = TryGetBlockingWarning(_menu, out string blocker);
                if (blocked && !string.Equals(delayBlocker, blocker, StringComparison.Ordinal))
                {
                    delayBlocker = blocker;
                    Plugin.Log?.LogInfo("[PTBR][Welcome] Waiting for " + blocker);
                }
                else if (!blocked && delayBlocker != null)
                {
                    delayBlocker = null;
                    Plugin.Log?.LogInfo(
                        "[PTBR][Welcome] Waiting " +
                        requiredOpenDelay.ToString("0.0", CultureInfo.InvariantCulture) +
                        "s before opening");
                }

                openDelay = AdvanceOpenDelay(
                    openDelay,
                    Time.unscaledDeltaTime,
                    blocked);
                yield return null;
            }

            // Alguns mods demoram pra criar os botões. Se eu guardar a lista antes da espera, vou
            // confundir um botão novo com um menu aberto.
            _menuMonitor = WelcomeMenuMonitor.Capture(canvas);

            CanvasScaler? scaler = canvas.GetComponent<CanvasScaler>();
            Plugin.Log?.LogInfo(
                "[PTBR][Welcome] Canvas=" + HierarchyPath(canvas.transform) +
                " scaler=" + (scaler != null
                    ? scaler.uiScaleMode + "/" + scaler.referenceResolution
                    : "<none>") +
                " layout=" + WelcomeMetrics.PanelWidth + "x" +
                (_settings ? WelcomeMetrics.SettingsHeight : WelcomeMetrics.PanelHeight));

            GameObject viewObject = new GameObject(
                _settings ? "PT-BR Settings" : "Aqua Welcome",
                typeof(RectTransform),
                typeof(Image));
            viewObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            PlaceBelowMenuCover(_menu, viewObject.transform);
            _view = viewObject.AddComponent<AquaWelcomeView>();
            _view.Initialize(
                font,
                configuration.Animations.Value,
                ValidateCommunityUrl(WelcomeContent.CommunityUrl),
                WelcomeContent.CommunityUrl,
                HandleClose,
                OpenCommunity,
                _settings,
                configuration,
                audio.PlayOpen,
                audio.PlayClose,
                () => _menuMonitor?.FindOpenedMenu());
            if (!_manualOpen)
            {
                _shownThisSession = true;
            }
            PresentationOpened?.Invoke(_manualOpen);
            Plugin.Log?.LogInfo("[PTBR][Welcome] Opened");
        }

        private void HandleClose(WelcomeCloseReason reason, string? detail)
        {
            bool persisted = ShouldPersistAcknowledgement(_manualOpen) &&
                _persistence?.Acknowledge(reason) == true;
            Plugin.Log?.LogInfo(
                "[PTBR][Welcome] Closed reason=" + CloseReason(reason, detail) +
                " saved=" + persisted);
            _view = null;
            if (!_manualOpen && !AquaCompatibilityController.IsPending)
            {
                AquaWelcomeMenuButton.RequestConfigurationHint();
            }
            PresentationClosed?.Invoke(_manualOpen);
            if (ReferenceEquals(_activeController, this)) _activeController = null;
            if (_menu != null && (reason == WelcomeCloseReason.Settings || reason == WelcomeCloseReason.Presentation))
                OpenManually(_menu, settings: reason == WelcomeCloseReason.Settings);
            Destroy(this);
        }

        internal static bool ShouldPersistAcknowledgement(bool manualOpen)
        {
            return !manualOpen;
        }

        internal static float AdvanceOpenDelay(float elapsed, float deltaTime, bool blocked)
        {
            if (blocked)
            {
                return 0f;
            }
            return Math.Min(
                WelcomeMetrics.SafeOpenDelay,
                elapsed + Math.Max(0f, deltaTime));
        }

        internal static float RequiredOpenDelay(bool manualOpen)
        {
            return manualOpen ? 0f : WelcomeMetrics.SafeOpenDelay;
        }

        internal static void PlaceBelowMenuCover(PreRunScript? menu, Transform element)
        {
            if (menu == null || menu.cover == null) return;

            // Deixo a janela por baixo da camada que escurece a logo.
            Transform cover = menu.cover.transform;
            if (element.parent == cover.parent && element.GetSiblingIndex() > cover.GetSiblingIndex())
            {
                element.SetSiblingIndex(cover.GetSiblingIndex());
            }
        }

        internal static bool IsMainMenuReady(PreRunScript? menu)
        {
            return LocaleStartup.IsReady && menu != null &&
                menu.mainCanvas != null &&
                menu.mainCanvas.gameObject.activeInHierarchy &&
                !TryGetBlockingWarning(menu, out _);
        }

        internal static string CloseReason(WelcomeCloseReason reason, string? detail)
        {
            switch (reason)
            {
                case WelcomeCloseReason.CloseButton:
                    return "X";
                case WelcomeCloseReason.Escape:
                    return "Esc";
                case WelcomeCloseReason.Menu:
                    return "Menu:" + (string.IsNullOrWhiteSpace(detail) ? "Unknown" : detail);
                default:
                    return reason.ToString();
            }
        }

        private static void OpenCommunity(string url)
        {
            if (!ValidateCommunityUrl(url))
            {
                Plugin.Log?.LogWarning("[PTBR][Welcome] Discord invite is invalid");
                return;
            }
            Application.OpenURL(url);
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(_activeController, this))
            {
                _activeController = null;
            }
        }

        private static bool TryGetBlockingWarning(PreRunScript menu, out string blocker)
        {
            if (!LocaleStartup.IsReady)
            { blocker = "LanguageNotReady"; return true; }
            if (menu.runSettingsScreen != null && menu.runSettingsScreen.activeInHierarchy)
            { blocker = "RunSettingsOrCharacterSelection"; return true; }
            if (menu.creditsScreen != null && menu.creditsScreen.activeInHierarchy)
            { blocker = "Credits"; return true; }
            if (SettingsMenu.instance != null)
            { blocker = "Settings"; return true; }
            if (IsActive(menu.contentWarning))
            {
                blocker = "Warning";
                return true;
            }

            if (ScrollableText.textExists)
            {
                blocker = "Intro";
                return true;
            }
            if (IsActive(menu.tutorialWarning))
            {
                blocker = "TutorialWarning";
                return true;
            }

            Transform root = menu.mainCanvas.transform;
            Transform versionWarning = root.Find("VersionWarning");
            if (versionWarning != null && versionWarning.gameObject.activeInHierarchy)
            {
                blocker = "VersionWarning";
                return true;
            }

            // O LANGWARNING fica ativo mesmo sem erro.
            // Se eu olhar só activeInHierarchy, a janela nunca abre.
            foreach (string warningName in new[] { "LANGWARNING", "LANGOUTDATED" })
            {
            Transform languageWarning = root.Find(warningName);
            if (languageWarning != null && languageWarning.gameObject.activeInHierarchy)
            {
                Graphic graphic = languageWarning.GetComponent<Graphic>();
                if (graphic != null && graphic.enabled)
                {
                    blocker = warningName;
                    return true;
                }
            }

            }
            blocker = string.Empty;
            return false;
        }

        private static bool IsActive(GameObject? gameObject)
        {
            return gameObject != null && gameObject.activeInHierarchy;
        }

        private static bool ValidateCommunityUrl(string? value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out Uri uri) &&
                (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        }

        private static string ShortId(string id)
        {
            return string.IsNullOrEmpty(id) ? "<none>" : id.Substring(0, Math.Min(8, id.Length));
        }

        private static string HierarchyPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }
    }
}
