using System;
using System.Collections;
using System.Collections.Generic;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Welcome;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Compatibility
{
    /// <summary>
    /// Depois das boas-vindas automáticas, espero 500 ms com o menu livre antes de mostrar o aviso.
    /// </summary>
    internal sealed class AquaCompatibilityController : MonoBehaviour
    {
        private static readonly CompatibilitySessionGate SessionGate =
            new CompatibilitySessionGate();
        private static AquaCompatibilityController? _activeController;

        private PreRunScript? _menu;
        private WelcomeMenuMonitor? _menuMonitor;
        private AquaCompatibilityView? _view;
        private bool _automaticWelcomeWasVisible;

        internal static bool IsPending => _activeController != null;

        internal static bool IsOpen => _activeController?._view != null;

        public static void TryAttach(PreRunScript menu, bool languageWarning)
        {
            // Só avalio o primeiro menu, mesmo se a tradução falhou na abertura.
            if (!SessionGate.TryReserve() || languageWarning) return;
            Canvas? canvas = menu != null ? menu.mainCanvas : null;
            if (canvas == null || _activeController != null)
            {
                return;
            }

            AquaCompatibilityController controller =
                canvas.gameObject.AddComponent<AquaCompatibilityController>();
            controller._menu = menu;
            _activeController = controller;
        }

        internal static void RefreshForCurrentLocale()
        {
            _activeController?._view?.RefreshForCurrentLocale();
        }

        private IEnumerator Start()
        {
            while (!ModCompatibilityRegistry.IsReady)
            {
                if (!MenuExists())
                {
                    Destroy(this);
                    yield break;
                }
                yield return null;
            }

            IReadOnlyList<CompatibilityWarningRow> rows = BuildRows(
                ModCompatibilityRegistry.Issues, GameRuntimeProfile.Warning);
            string key = FirstRunLocale.KeyForInstallation(Application.dataPath) + ".untested-versions";
            string versions = CompatibilityWarningPolicy.VersionList(rows);
            string previous = PlayerPrefs.GetString(key, string.Empty);
            if (!CompatibilitySessionGate.NeedsNotice(versions, previous))
            {
                if (versions.Length == 0 && previous.Length != 0 && LocaleIdentity.IsActive())
                    RememberVersions(key, string.Empty);
                Plugin.Log?.LogInfo("[PTBR][Compatibility] " +
                    (rows.Count == 0 ? "No compatibility warning needed" : "Versions already acknowledged"));
                Destroy(this);
                yield break;
            }

            // Espero um quadro pra dar tempo de a janela de boas-vindas abrir.
            yield return null;
            while (AquaWelcomeController.IsOpen)
            {
                if (!MenuExists())
                {
                    Destroy(this);
                    yield break;
                }
                if (AquaWelcomeController.IsVisible &&
                    !AquaWelcomeController.IsManualPresentation)
                {
                    _automaticWelcomeWasVisible = true;
                }
                yield return null;
            }

            Canvas canvas = _menu!.mainCanvas;
            _menuMonitor = WelcomeMenuMonitor.Capture(canvas);
            if (_automaticWelcomeWasVisible)
            {
                float elapsed = 0f;
                while (!CompatibilityWarningSchedule.DelayComplete(elapsed))
                {
                    if (!MenuExists())
                    {
                        Destroy(this);
                        yield break;
                    }
                    bool blocked = IsInterfaceBlocked();
                    elapsed = CompatibilityWarningSchedule.AdvancePostWelcomeDelay(
                        elapsed,
                        Time.unscaledDeltaTime,
                        blocked);
                    yield return null;
                }
            }

            string? loggedBlocker = null;
            while (IsInterfaceBlocked())
            {
                if (!MenuExists())
                {
                    Destroy(this);
                    yield break;
                }

                string blocker = CurrentBlocker();
                if (!string.Equals(loggedBlocker, blocker, StringComparison.Ordinal))
                {
                    loggedBlocker = blocker;
                    Plugin.Log?.LogInfo(
                        "[PTBR][Compatibility] Waiting for " + blocker);
                }
                yield return null;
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
            font = font ?? PixelFontResolver.FindPreferred() ?? TMP_Settings.defaultFontAsset;

            AquaWelcomeAudio audio = AquaWelcomeAudio.Create(canvas.transform);
            audio.Load();
            while (IsInterfaceBlocked())
            {
                if (!MenuExists())
                {
                    Destroy(this);
                    yield break;
                }
                yield return null;
            }

            GameObject viewObject = new GameObject(
                "Aqua Compatibility Warning",
                typeof(RectTransform),
                typeof(Image));
            viewObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            AquaWelcomeController.PlaceBelowMenuCover(_menu, viewObject.transform);
            _view = viewObject.AddComponent<AquaCompatibilityView>();
            bool animations = Plugin.WelcomeSettings?.Animations.Value ?? true;
            _view.Initialize(
                font,
                animations,
                rows,
                audio.PlayOpen,
                audio.PlayClose,
                () => HandleClose(key, versions));
            Plugin.Log?.LogWarning(
                "[PTBR][Compatibility] Warning opened for " + rows.Count + " issue(s)");
        }

        internal static IReadOnlyList<CompatibilityWarningRow> BuildRows(
            IEnumerable<ModCompatibilitySnapshot> snapshots, CompatibilityWarningRow? game = null)
        {
            var rows = new List<CompatibilityWarningRow>();
            if (game != null) rows.Add(game);
            foreach (ModCompatibilitySnapshot snapshot in snapshots)
            {
                if (!snapshot.HasIssue || snapshot.Version.Status != CompatibilityVersionStatus.Untested)
                {
                    continue;
                }

                CompatibilityIssueSeverity severity;
                switch (snapshot.Status)
                {
                    case ModCompatibilityStatus.IntegrationFailed:
                    case ModCompatibilityStatus.Unsupported:
                        severity = CompatibilityIssueSeverity.IntegrationFailure;
                        break;
                    case ModCompatibilityStatus.PartiallyCompatible:
                    case ModCompatibilityStatus.MissingCapability:
                        severity = CompatibilityIssueSeverity.PartialSupport;
                        break;
                    default:
                        severity = CompatibilityIssueSeverity.UntestedVersion;
                        break;
                }

                rows.Add(new CompatibilityWarningRow(
                    snapshot.DisplayName,
                    snapshot.DetectedVersion,
                    snapshot.ExpectedVersion,
                    severity,
                    snapshot.Reason,
                    modId: snapshot.Guid));
            }
            return CompatibilityWarningPolicy.Sort(rows);
        }

        private bool IsInterfaceBlocked()
        {
            return !AquaWelcomeController.IsMainMenuReady(_menu) ||
                AquaWelcomeController.IsOpen ||
                _menuMonitor?.FindOpenedMenu() != null;
        }

        private string CurrentBlocker()
        {
            if (AquaWelcomeController.IsOpen)
            {
                return "Welcome";
            }
            string? openedMenu = _menuMonitor?.FindOpenedMenu();
            if (!string.IsNullOrWhiteSpace(openedMenu))
            {
                return openedMenu!;
            }
            return "menu warning";
        }

        private bool MenuExists()
        {
            return _menu != null && _menu.mainCanvas != null;
        }

        private static void RememberVersions(string key, string versions)
        {
            try
            {
                if (versions.Length == 0) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, versions);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException ex)
            {
                Plugin.Log?.LogWarning("[PTBR][Compatibility] Could not save version list. " + ex.Message);
            }
        }

        private void HandleClose(string key, string versions)
        {
            RememberVersions(key, versions);
            Plugin.Log?.LogInfo("[PTBR][Compatibility] Warning closed");
            _view = null;
            if (_automaticWelcomeWasVisible)
            {
                AquaWelcomeMenuButton.RequestConfigurationHint();
            }
            Destroy(this);
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(_activeController, this))
            {
                _activeController = null;
            }
        }
    }
}
