using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Monto a janela e animo a abertura, os atalhos e o fechamento.
    /// Quem decide quando abrir é o controller.
    /// </summary>
    internal sealed partial class AquaWelcomeView : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        private readonly List<WelcomeHoverTarget> _hoverTargets =
            new List<WelcomeHoverTarget>();
        private readonly List<Material> _ownedMaterials = new List<Material>();

        private AquaWelcomeAssets? _assets;
        private RectTransform? _topBorder;
        private RectTransform? _leftBorder;
        private RectTransform? _rightBorder;
        private RectTransform? _bottomLeftBorder;
        private RectTransform? _bottomRightBorder;
        private GameObject? _visualRoot;
        private RectTransform? _contentRoot;
        private RectTransform? _tooltipLayer;
        private Image? _interferenceLine;
        private Image? _brightnessOverlay;
        private CanvasGroup? _scanlineGroup;
        private AquaTitleGradientEffect? _titleGradient;
        private AquaSignatureShimmerEffect? _signatureShimmer;
        private Action<WelcomeCloseReason, string?>? _closed;
        private Action? _playOpen;
        private Action? _playClose;
        private Func<string?>? _findOpenedMenu;
        private bool _settings;
        private WelcomeConfiguration _configuration = null!;
        private TextMeshProUGUI? _titleLabel;
        private TextMeshProUGUI? _bodyLabel;
        private TextMeshProUGUI? _signatureLabel;
        private WelcomeHoverTarget? _protogenHover;
        private WelcomeTooltipPresenter? _discordTooltip;
        private WelcomeTooltipPresenter? _settingsTooltip;
        private WelcomeTooltipPresenter? _protogenTooltip;
        private string? _closeDetail;
        private bool _animations;
        private bool _acceptInput;
        private bool _closing;
        private bool _escapeReleased;
        private bool _communityEnabled;
        private bool _protogenSecretPending;
        private int _visibleProtogenSecret = -1;
        private Coroutine? _protogenSecretRoutine;
        private int _openedFrame;

        public void Initialize(
            TMP_FontAsset? font,
            bool animations,
            bool communityEnabled,
            string communityUrl,
            Action<WelcomeCloseReason, string?> closed,
            Action<string> openCommunity,
            bool settings,
            WelcomeConfiguration configuration,
            Action playOpen,
            Action playClose,
            Func<string?> findOpenedMenu)
        {
            _animations = animations;
            _closed = closed;
            _playOpen = playOpen;
            _playClose = playClose;
            _findOpenedMenu = findOpenedMenu;
            _settings = settings;
            _configuration = configuration;
            _communityEnabled = communityEnabled;
            _openedFrame = Time.frameCount;
            _escapeReleased = false;
            _assets = AquaWelcomeAssets.Load(
                message => Plugin.Log?.LogWarning("[PTBR][Welcome] " + message), settings);
            Plugin.Log?.LogInfo(
                "[PTBR][Welcome] Assets loaded Discord=" + (_assets.Discord != null) +
                (_settings
                    ? " RPC=" + (_assets.RichPresence != null) + " Names=" + (_assets.OriginalNames != null) +
                        " SuperBR=" + (_assets.SuperBr != null)
                    : " Settings=" + (_assets.Settings != null)) +
                " Aqua=" + (_assets.Protogen != null));

            RectTransform root = (RectTransform)transform;
            Stretch(root);
            Image outsideImage = GetComponent<Image>();
            outsideImage.color = Color.clear;
            outsideImage.raycastTarget = settings;

            RectTransform panel = CreateRect("Panel", root);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
            float top = settings && root.rect.height > 0f
                ? Mathf.Clamp(root.rect.height - PanelHeight - WelcomeMetrics.FooterInset, 0f, WelcomeMetrics.TopOffset)
                : WelcomeMetrics.TopOffset;
            panel.anchoredPosition = new Vector2(0f, -top);
            panel.sizeDelta = new Vector2(WelcomeMetrics.PanelWidth, PanelHeight);
            Image panelHitArea = panel.gameObject.AddComponent<Image>();
            panelHitArea.color = new Color(0f, 0f, 0f, 0.001f);
            panelHitArea.raycastTarget = true;
            panel.gameObject.AddComponent<WelcomePanelClickBlocker>();
            MenuPointerShield.Attach(gameObject, panel, modal: settings);

            // As dicas ficam no Canvas pra poder passar da moldura sem corte.
            _tooltipLayer = CreateRect("Floating tooltips", root);
            Stretch(_tooltipLayer);

            RectTransform visual = CreateRect("Visuals", panel);
            Stretch(visual);
            _visualRoot = visual.gameObject;
            Image background = CreateImage("Background", visual, _assets.Background, Color.white);
            Stretch(background.rectTransform);

            Image scanlines = CreateImage(
                "Peripheral monitor scanlines",
                visual,
                _assets.MonitorOverlay,
                Color.white);
            Stretch(scanlines.rectTransform);
            _scanlineGroup = scanlines.gameObject.AddComponent<CanvasGroup>();
            _scanlineGroup.blocksRaycasts = false;
            _scanlineGroup.interactable = false;

            _contentRoot = CreateRect("Content", visual);
            Stretch(_contentRoot);
            BuildTextContent(_contentRoot, font);
            BuildShortcuts(
                _contentRoot,
                font,
                communityEnabled,
                communityUrl,
                openCommunity);
            CreateCloseTarget(_contentRoot, font);

            _brightnessOverlay = CreateImage("Monitor brightness", visual, null, Color.clear);
            Stretch(_brightnessOverlay.rectTransform);
            _brightnessOverlay.raycastTarget = false;
            _interferenceLine = CreateImage(
                "Monitor interference line",
                visual,
                null,
                new Color(
                    WelcomeContent.AmberBright.r,
                    WelcomeContent.AmberBright.g,
                    WelcomeContent.AmberBright.b,
                    0f));
            SetRect(
                _interferenceLine.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(WelcomeMetrics.PanelWidth, WelcomeMetrics.InterferenceLineHeight));

            BuildFrame(panel);
            _visualRoot.SetActive(!animations);
            SetStableFrame(!animations);
            _playOpen?.Invoke();
            if (animations)
            {
                StartCoroutine(OpenRoutine());
            }
            else
            {
                _titleGradient?.Apply(0f);
                if (_scanlineGroup != null)
                {
                    _scanlineGroup.alpha = WelcomeMetrics.ScanlineStableOpacity;
                }
                _acceptInput = true;
            }
        }

        private void Update()
        {
            if (!_closing && _findOpenedMenu != null)
            {
                string? openedMenu = _findOpenedMenu();
                if (!string.IsNullOrWhiteSpace(openedMenu))
                {
                    RequestClose(WelcomeCloseReason.Menu, openedMenu);
                    return;
                }
            }

            bool escapeHeld = Input.GetKey(KeyCode.Escape);
            if (!_escapeReleased && Time.frameCount > _openedFrame && !escapeHeld)
            {
                _escapeReleased = true;
            }

            if (ShouldConsumeEscape(
                _acceptInput,
                _escapeReleased,
                _openedFrame,
                Time.frameCount,
                Input.GetKeyDown(KeyCode.Escape)))
            {
                RequestClose(WelcomeCloseReason.Escape);
            }

            float deltaTime = Time.unscaledDeltaTime;
            if (_protogenSecretPending)
            {
                // Até a próxima fala, ignoro o mouse pra cabeça
                // não encolher nem mostrar a dica anterior.
                _protogenHover?.ClearImmediately();
            }
            foreach (WelcomeHoverTarget target in _hoverTargets)
            {
                target.Tick(deltaTime);
            }
        }

        internal static bool ShouldConsumeEscape(
            bool acceptInput,
            bool escapeReleased,
            int openedFrame,
            int currentFrame,
            bool escapePressedThisFrame)
        {
            return acceptInput &&
                escapeReleased &&
                currentFrame > openedFrame &&
                escapePressedThisFrame;
        }

        internal static bool ShouldAcceptClose(
            bool acceptInput,
            bool closing,
            WelcomeCloseReason reason)
        {
            return !closing && (acceptInput || reason == WelcomeCloseReason.Menu);
        }

        private void BuildTextContent(RectTransform parent, TMP_FontAsset? font)
        {
            TextMeshProUGUI version = CreateText(
                "Version",
                parent,
                "v" + Plugin.PluginVersion,
                font,
                WelcomeMetrics.VersionFontSize,
                WelcomeContent.Champagne,
                TextAlignmentOptions.TopLeft);
            SetRect(
                version.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(WelcomeMetrics.VersionX, WelcomeMetrics.VersionY),
                new Vector2(WelcomeMetrics.VersionWidth, WelcomeMetrics.VersionHeight));

            TextMeshProUGUI title = CreateText(
                "Title",
                parent,
                WelcomeContent.Title,
                font,
                WelcomeMetrics.TitleFontSize,
                WelcomeContent.WarmWhite,
                TextAlignmentOptions.Center);
            title.enableWordWrapping = false;
            SetRect(
                title.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, WelcomeMetrics.TitleY),
                new Vector2(WelcomeMetrics.TitleWidth, WelcomeMetrics.TitleHeight));
            ApplyPrivateReadableMaterial(
                title,
                WelcomeMetrics.TitleOutlineWidth,
                WelcomeMetrics.TitleUnderlayAlpha);
            _titleGradient = title.gameObject.AddComponent<AquaTitleGradientEffect>();
            _titleGradient.Initialize(title);
            _titleLabel = title;

            if (_settings) BuildSettings(parent, font);
            else
            {
                TextMeshProUGUI body = CreateText(
                    "Body",
                    parent,
                    WelcomeContent.Body,
                    font,
                    WelcomeMetrics.BodyFontSize,
                    WelcomeContent.WarmWhite,
                    TextAlignmentOptions.Center);
                body.enableWordWrapping = false;
                body.lineSpacing = WelcomeMetrics.BodyLineSpacing;
                SetRect(
                    body.rectTransform,
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0f, WelcomeMetrics.BodyY),
                    new Vector2(WelcomeMetrics.BodyWidth, WelcomeMetrics.BodyHeight));
                ApplyPrivateReadableMaterial(
                    body,
                    WelcomeMetrics.BodyOutlineWidth,
                    WelcomeMetrics.BodyUnderlayAlpha);
                _bodyLabel = body;
            }

            TextMeshProUGUI signature = CreateText(
                "Signature",
                parent,
                WelcomeContent.Signature,
                font,
                WelcomeMetrics.SignatureFontSize,
                WelcomeContent.Champagne,
                TextAlignmentOptions.BottomRight);
            float rightInset = _assets?.Protogen != null
                ? -(WelcomeMetrics.FooterInset +
                    WelcomeMetrics.ProtogenSize +
                    WelcomeMetrics.SignatureSealGap)
                : -WelcomeMetrics.FooterInset;
            SetRect(
                signature.rectTransform,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(rightInset, WelcomeMetrics.SignatureBottom),
                new Vector2(WelcomeMetrics.SignatureWidth, WelcomeMetrics.SignatureHeight));
            _signatureLabel = signature;
            _signatureShimmer =
                signature.gameObject.AddComponent<AquaSignatureShimmerEffect>();
            _signatureShimmer.Initialize(signature);
            if (_settings) AddWelcomeLink(signature, font);

            if (_assets?.Protogen != null)
            {
                RectTransform target = CreateRect("AquaLoco protogen", parent);
                SetRect(
                    target,
                    new Vector2(1f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(WelcomeMetrics.ProtogenRight, WelcomeMetrics.ProtogenBottom),
                    new Vector2(WelcomeMetrics.ProtogenSize, WelcomeMetrics.ProtogenSize));
                Image hitArea = target.gameObject.AddComponent<Image>();
                hitArea.color = new Color(0f, 0f, 0f, 0f);
                hitArea.raycastTarget = true;
                Image light = CreateImage("Portrait light", target, _assets.CloseGlow, Color.white);
                Stretch(light.rectTransform);
                light.rectTransform.localScale = Vector3.one * WelcomeMetrics.PortraitLightScale;
                Image protogen = CreateImage("Portrait", target, _assets.Protogen, Color.white);
                Stretch(protogen.rectTransform);
                protogen.preserveAspect = true;
                protogen.raycastTarget = false;
                _protogenTooltip = CreateTooltip(
                    "Protogen tooltip",
                    target,
                    WelcomeContent.ProtogenTooltip,
                    font,
                    alignRight: true,
                    out CanvasGroup tooltipGroup,
                    richText: false);
                WelcomeHoverTarget hover = target.gameObject.AddComponent<WelcomeHoverTarget>();
                hover.Initialize(
                    target,
                    protogen,
                    light,
                    tooltipGroup,
                    HandleProtogenClick,
                    interactable: true,
                    Color.white,
                    Color.white,
                    WelcomeMetrics.PortraitLightIdle,
                    WelcomeMetrics.PortraitLightHover,
                    WelcomeMetrics.ProtogenHoverScale,
                    glowColor: WelcomeContent.WarmWhite);
                _protogenHover = hover;
                RegisterHover(hover);
            }

        }

        private void BuildShortcuts(
            RectTransform parent,
            TMP_FontAsset? font,
            bool communityEnabled,
            string communityUrl,
            Action<string> openCommunity)
        {
            if (!communityEnabled)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR][Welcome] Discord link is unavailable");
            }
            _discordTooltip = CreateShortcut(
                parent,
                WelcomeContent.DiscordLabel,
                communityEnabled
                    ? WelcomeContent.DiscordTooltip
                    : WelcomeContent.Unavailable(WelcomeContent.DiscordLabel),
                new Vector2(WelcomeMetrics.FooterInset, WelcomeMetrics.FooterBottom),
                new Vector2(
                    WelcomeMetrics.DiscordShortcutWidth,
                    WelcomeMetrics.DiscordShortcutHeight),
                _settings ? WelcomeMetrics.SettingsDiscordSize : WelcomeMetrics.DiscordVisualSize,
                _assets?.Discord,
                _assets?.DiscordOutline,
                "DC",
                font,
                WelcomeMetrics.ShortcutFallbackShortFontSize,
                communityEnabled,
                () => openCommunity(communityUrl),
                Color.white,
                Color.white,
                out _,
                out _);

            if (_settings) return;

            bool hasGear = _assets?.Settings != null;
            _settingsTooltip = CreateShortcut(
                parent, "Settings", SettingsCaption,
                new Vector2(WelcomeMetrics.FooterInset + WelcomeMetrics.DiscordShortcutWidth +
                    WelcomeMetrics.ShortcutGap, WelcomeMetrics.FooterBottom),
                new Vector2(hasGear ? WelcomeMetrics.DiscordShortcutWidth : 166f, WelcomeMetrics.DiscordShortcutHeight),
                WelcomeMetrics.DiscordVisualSize, _assets?.Settings, _assets?.SettingsOutline,
                SettingsCaption, font, 16f, true,
                () => RequestClose(WelcomeCloseReason.Settings),
                hasGear ? Color.white : WelcomeContent.Champagne,
                hasGear ? Color.white : WelcomeContent.WarmWhite, out _, out _);
            // A dica da engrenagem fica abaixo do quadro para deixar a apresentação livre.
            _settingsTooltip.SettingsPanel = _contentRoot;
        }

        private WelcomeTooltipPresenter CreateShortcut(
            RectTransform parent,
            string labelText,
            string tooltipText,
            Vector2 position,
            Vector2 targetSize,
            float visualSize,
            Sprite? sprite,
            Sprite? outlineSprite,
            string fallbackText,
            TMP_FontAsset? font,
            float fallbackFontSize,
            bool interactable,
            Action click,
            Color idleColor,
            Color hoverColor,
            out WelcomeHoverTarget hover,
            out Graphic graphic)
        {
            RectTransform target = CreateRect(labelText + " shortcut", parent);
            SetRect(
                target,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                position,
                targetSize);
            Image hitArea = target.gameObject.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            if (sprite != null)
            {
                Image icon = CreateImage("Icon", target, sprite, Color.white);
                SetRect(
                    icon.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(visualSize, visualSize));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                graphic = icon;
            }
            else
            {
                TextMeshProUGUI fallback = CreateText(
                    "Fallback",
                    target,
                    fallbackText,
                    font,
                    fallbackFontSize,
                    WelcomeContent.Champagne,
                    TextAlignmentOptions.Center);
                SetRect(
                    fallback.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(visualSize, visualSize));
                fallback.rectTransform.sizeDelta = targetSize;
                fallback.enableWordWrapping = false;
                fallback.raycastTarget = false;
                graphic = fallback;
            }

            Image? outline = null;
            if (sprite != null && outlineSprite != null)
            {
                outline = CreateImage("Hover outline", target, outlineSprite, Color.white);
                SetRect(
                    outline.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(visualSize, visualSize));
                outline.preserveAspect = true;
                outline.raycastTarget = false;
            }

            WelcomeTooltipPresenter tooltip = CreateTooltip(
                labelText + " tooltip",
                target,
                tooltipText,
                font,
                alignRight: false,
                out CanvasGroup tooltipGroup);

            hover = target.gameObject.AddComponent<WelcomeHoverTarget>();
            hover.Initialize(
                target,
                graphic,
                outline,
                tooltipGroup,
                click,
                interactable,
                idleColor,
                hoverColor,
                WelcomeMetrics.OutlineIdleAlpha,
                WelcomeMetrics.OutlineHoverAlpha,
                WelcomeMetrics.IconHoverScale,
                WelcomeMetrics.StaticIconPressScale,
                Color.white);
            RegisterHover(hover);
            return tooltip;
        }

        private WelcomeTooltipPresenter CreateTooltip(
            string name,
            RectTransform target,
            string value,
            TMP_FontAsset? font,
            bool alignRight,
            out CanvasGroup group,
            bool richText = true)
        {
            RectTransform layer = _tooltipLayer ?? (RectTransform)transform;
            RectTransform tooltip = CreateRect(name, layer);
            SetRect(
                tooltip,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(WelcomeMetrics.TooltipMinWidth, WelcomeMetrics.TooltipMinHeight));
            Image background = tooltip.gameObject.AddComponent<Image>();
            background.color = WelcomeContent.TooltipBackground;
            background.raycastTarget = false;

            CreateBoxOutline(tooltip, WelcomeContent.AmberDark, WelcomeMetrics.TooltipBorderThickness);

            TextMeshProUGUI label = CreateText(
                "Tooltip text",
                tooltip,
                value,
                font,
                WelcomeMetrics.TooltipFontSize,
                WelcomeContent.Champagne,
                TextAlignmentOptions.Center);
            label.enableWordWrapping = false;
            label.richText = richText;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(WelcomeMetrics.TooltipHorizontalPadding, 0f);
            label.rectTransform.offsetMax = new Vector2(-WelcomeMetrics.TooltipHorizontalPadding, 0f);
            group = tooltip.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            WelcomeTooltipPresenter presenter =
                tooltip.gameObject.AddComponent<WelcomeTooltipPresenter>();
            presenter.SettingsPanel = _settings ? _contentRoot : null;
            presenter.Initialize(target, layer, label, alignRight);
            return presenter;
        }

        private static void CreateBoxOutline(RectTransform rect, Color color, float thickness)
        {
            void Edge(string name, Vector2 start, Vector2 end)
            {
                var edge = CreateImage(name, rect, null, color);
                Vector2 size = start.y == end.y ? new Vector2(0f, thickness) : new Vector2(thickness, 0f);
                SetRect(edge.rectTransform, start, end, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            }

            Edge("Top border", Vector2.up, Vector2.one);
            Edge("Bottom border", Vector2.zero, Vector2.right);
            Edge("Left border", Vector2.zero, Vector2.up);
            Edge("Right border", Vector2.right, Vector2.one);
        }

        private void RegisterHover(WelcomeHoverTarget hover)
        {
            hover.SetPointerEnterHandler(() => ClearOtherHoverTargets(hover));
            _hoverTargets.Add(hover);
        }

        private void ClearOtherHoverTargets(WelcomeHoverTarget keep)
        {
            foreach (WelcomeHoverTarget hover in _hoverTargets)
            {
                if (!ReferenceEquals(hover, keep))
                {
                    hover.ClearImmediately();
                }
            }
        }

        private void ClearAllHoverTargets()
        {
            foreach (WelcomeHoverTarget hover in _hoverTargets)
            {
                hover.ClearImmediately();
            }
        }

        private void HandleProtogenClick()
        {
            if (_protogenSecretPending || _protogenHover == null || _protogenTooltip == null)
            {
                return;
            }

            _protogenSecretPending = true;
            ClearAllHoverTargets();
            if (_protogenSecretRoutine != null)
            {
                StopCoroutine(_protogenSecretRoutine);
            }
            _protogenSecretRoutine = StartCoroutine(ShowNextProtogenSecret());
        }

        private IEnumerator ShowNextProtogenSecret()
        {
            float elapsed = 0f;
            while (elapsed < WelcomeMetrics.ProtogenSecretDelay)
            {
                elapsed += Mathf.Max(0f, Time.unscaledDeltaTime);
                yield return null;
            }

            if (_closing || _protogenHover == null || _protogenTooltip == null)
            {
                _protogenSecretPending = false;
                _protogenSecretRoutine = null;
                yield break;
            }

            // O mouse pode ter entrado em outro atalho durante os 150 ms de espera.
            ClearAllHoverTargets();
            _visibleProtogenSecret = WelcomeSecretSequence.TakeNextIndex();
            _protogenTooltip.SetText(
                WelcomeSecretSequence.Resolve(_visibleProtogenSecret));
            _protogenSecretPending = false;
            _protogenHover.ShowHoverLabelImmediately();

            float visibleElapsed = 0f;
            while (visibleElapsed < WelcomeMetrics.ProtogenSecretVisibleDuration)
            {
                if (_closing)
                {
                    _protogenSecretRoutine = null;
                    yield break;
                }
                visibleElapsed += Mathf.Max(0f, Time.unscaledDeltaTime);
                yield return null;
            }

            _visibleProtogenSecret = -1;
            _protogenTooltip.SetText(WelcomeContent.ProtogenTooltip);
            _protogenHover.HideHoverLabelUntilPointerExit();
            _protogenSecretRoutine = null;
        }

        internal void RefreshForCurrentLocale()
        {
            if (_titleLabel != null)
            {
                _titleLabel.text = WelcomeContent.Title;
                _titleGradient?.Initialize(_titleLabel);
            }
            if (_bodyLabel != null)
            {
                _bodyLabel.text = WelcomeContent.Body;
            }
            if (_signatureLabel != null)
            {
                _signatureLabel.text = WelcomeContent.Signature;
                _signatureShimmer?.Initialize(_signatureLabel);
            }
            _discordTooltip?.SetText(
                _communityEnabled
                    ? WelcomeContent.DiscordTooltip
                    : WelcomeContent.Unavailable(WelcomeContent.DiscordLabel));
            _protogenTooltip?.SetText(
                _visibleProtogenSecret >= 0
                    ? WelcomeSecretSequence.Resolve(_visibleProtogenSecret)
                    : WelcomeContent.ProtogenTooltip);
            _settingsTooltip?.SetText(SettingsCaption);
            RefreshSettings();
        }

        private void CreateCloseTarget(RectTransform parent, TMP_FontAsset? font)
        {
            RectTransform target = CreateRect("Close", parent);
            SetRect(
                target,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(WelcomeMetrics.CloseRight, WelcomeMetrics.CloseTop),
                new Vector2(WelcomeMetrics.CloseHitboxWidth, WelcomeMetrics.CloseHitboxHeight));
            Image hitArea = target.gameObject.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            Image glow = CreateImage(
                "Soft amber aura",
                target,
                _assets?.CloseGlow,
                Color.clear);
            StretchWithInset(glow.rectTransform, WelcomeMetrics.CloseGlowInset);
            TextMeshProUGUI close = CreateText(
                "Glyph",
                target,
                "X",
                font,
                WelcomeMetrics.CloseFontSize,
                WelcomeContent.Champagne,
                TextAlignmentOptions.Center);
            Stretch(close.rectTransform);
            WelcomeHoverTarget hover = target.gameObject.AddComponent<WelcomeHoverTarget>();
            hover.Initialize(
                target,
                close,
                glow,
                null,
                () => RequestClose(WelcomeCloseReason.CloseButton),
                interactable: true,
                WelcomeContent.Champagne,
                WelcomeContent.CloseRed,
                WelcomeMetrics.CloseGlowIdleAlpha,
                WelcomeMetrics.CloseGlowHoverAlpha,
                WelcomeMetrics.CloseHoverScale);
            RegisterHover(hover);
        }

        private void BuildFrame(RectTransform panel)
        {
            _topBorder = CreateImage(
                "Frame top",
                panel,
                _assets!.HorizontalBorder,
                Color.white).rectTransform;
            _leftBorder = CreateImage(
                "Frame left",
                panel,
                _assets.VerticalBorder,
                Color.white).rectTransform;
            _rightBorder = CreateImage(
                "Frame right",
                panel,
                _assets.VerticalBorder,
                Color.white).rectTransform;
            _bottomLeftBorder = CreateImage(
                "Frame bottom left",
                panel,
                _assets.HorizontalBorder,
                Color.white).rectTransform;
            _bottomRightBorder = CreateImage(
                "Frame bottom right",
                panel,
                _assets.HorizontalBorder,
                Color.white).rectTransform;

            if (_settings)
            {
                _headerLeft = CreateHeaderBorder(panel, Image.OriginHorizontal.Left);
                _headerRight = CreateHeaderBorder(panel, Image.OriginHorizontal.Right);
            }

            _topBorder.anchorMin = _topBorder.anchorMax = new Vector2(0.5f, 1f);
            _topBorder.pivot = new Vector2(0.5f, 0.5f);
            _topBorder.anchoredPosition = new Vector2(
                0f,
                -WelcomeMetrics.BorderThickness * 0.5f);

            _leftBorder.anchorMin = _leftBorder.anchorMax = new Vector2(0f, 1f);
            _leftBorder.pivot = new Vector2(0.5f, 1f);
            _leftBorder.anchoredPosition = new Vector2(
                WelcomeMetrics.BorderThickness * 0.5f,
                0f);
            _rightBorder.anchorMin = _rightBorder.anchorMax = new Vector2(1f, 1f);
            _rightBorder.pivot = new Vector2(0.5f, 1f);
            _rightBorder.anchoredPosition = new Vector2(
                -WelcomeMetrics.BorderThickness * 0.5f,
                0f);

            _bottomLeftBorder.anchorMin = _bottomLeftBorder.anchorMax = new Vector2(0f, 0f);
            _bottomLeftBorder.pivot = new Vector2(0f, 0.5f);
            _bottomLeftBorder.anchoredPosition = new Vector2(
                0f,
                WelcomeMetrics.BorderThickness * 0.5f);
            _bottomRightBorder.anchorMin = _bottomRightBorder.anchorMax = new Vector2(1f, 0f);
            _bottomRightBorder.pivot = new Vector2(1f, 0.5f);
            _bottomRightBorder.anchoredPosition = new Vector2(
                0f,
                WelcomeMetrics.BorderThickness * 0.5f);
        }

        private void SetFrameSides(float height)
        {
            _leftBorder!.sizeDelta = _rightBorder!.sizeDelta = new Vector2(WelcomeMetrics.BorderThickness, height);
            if (_headerLeft == null || _headerRight == null) return;

            float progress = Mathf.InverseLerp(WelcomeMetrics.SettingsHeaderHeight, PanelHeight, height);
            _headerLeft.fillAmount = _headerRight.fillAmount = progress * 0.5f;
        }

        private IEnumerator OpenRoutine()
        {
            yield return AnimateFrameStage(WelcomeMetrics.FrameTopDuration, progress =>
            {
                _topBorder!.sizeDelta = new Vector2(
                    WelcomeMetrics.PanelWidth * EaseOutCubic(progress),
                    WelcomeMetrics.BorderThickness);
            });
            yield return AnimateFrameStage(WelcomeMetrics.FrameSidesDuration, progress =>
            {
                SetFrameSides(PanelHeight * EaseOutCubic(progress));
            });
            yield return AnimateFrameStage(WelcomeMetrics.FrameBottomDuration, progress =>
            {
                float width = WelcomeMetrics.PanelWidth * 0.5f * EaseOutCubic(progress);
                _bottomLeftBorder!.sizeDelta = new Vector2(width, WelcomeMetrics.BorderThickness);
                _bottomRightBorder!.sizeDelta = new Vector2(width, WelcomeMetrics.BorderThickness);
            });

            _visualRoot!.SetActive(true);
            _titleGradient?.Apply(0f);
            yield return InterferenceRoutine(WelcomeMetrics.OpenInterferenceDuration, closing: false);
            SetStableFrame(true);
            _acceptInput = true;
        }

        private IEnumerator CloseRoutine(WelcomeCloseReason reason)
        {
            yield return InterferenceRoutine(WelcomeMetrics.CloseInterferenceDuration, closing: true);
            _visualRoot!.SetActive(false);
            yield return AnimateFrameStage(WelcomeMetrics.CloseBottomDuration, progress =>
            {
                float width = WelcomeMetrics.PanelWidth * 0.5f * (1f - progress);
                _bottomLeftBorder!.sizeDelta = new Vector2(width, WelcomeMetrics.BorderThickness);
                _bottomRightBorder!.sizeDelta = new Vector2(width, WelcomeMetrics.BorderThickness);
            });
            yield return AnimateFrameStage(WelcomeMetrics.CloseSidesDuration, progress =>
            {
                SetFrameSides(PanelHeight * (1f - progress));
            });
            yield return AnimateFrameStage(WelcomeMetrics.CloseTopDuration, progress =>
            {
                _topBorder!.sizeDelta = new Vector2(
                    WelcomeMetrics.PanelWidth * (1f - progress),
                    WelcomeMetrics.BorderThickness);
            });
            CompleteClose(reason);
        }

        private IEnumerator AnimateFrameStage(float duration, Action<float> apply)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                apply(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            apply(1f);
        }

        private IEnumerator InterferenceRoutine(float duration, bool closing)
        {
            float elapsed = 0f;
            Vector2 restingPosition = _contentRoot!.anchoredPosition;
            _interferenceLine!.gameObject.SetActive(true);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float envelope = Mathf.Sin(progress * Mathf.PI);
                float jitter = Mathf.Sin(
                    progress * Mathf.PI * WelcomeMetrics.InterferenceCycles) *
                    envelope *
                    WelcomeMetrics.InterferenceJitter;
                _contentRoot.anchoredPosition = restingPosition + new Vector2(jitter, 0f);
                _interferenceLine.rectTransform.anchoredPosition = new Vector2(
                    0f,
                    Mathf.Lerp(
                        -PanelHeight * WelcomeMetrics.InterferenceLineTravel,
                        PanelHeight * WelcomeMetrics.InterferenceLineTravel,
                        progress));
                _interferenceLine.color = new Color(
                    WelcomeContent.AmberBright.r,
                    WelcomeContent.AmberBright.g,
                    WelcomeContent.AmberBright.b,
                    envelope * WelcomeMetrics.InterferenceLineAlpha);
                _brightnessOverlay!.color = new Color(
                    1f,
                    0.83f,
                    0.5f,
                    envelope * WelcomeMetrics.InterferenceBrightnessAlpha);
                if (_scanlineGroup != null)
                {
                    _scanlineGroup.alpha = WelcomeMetrics.ScanlineStableOpacity *
                        (closing ? 1f - progress : Mathf.SmoothStep(0f, 1f, progress));
                }
                _titleGradient?.Apply(
                    (closing ? -1f : 1f) *
                    envelope *
                    WelcomeMetrics.InterferenceGradientShift);
                yield return null;
            }
            _contentRoot.anchoredPosition = restingPosition;
            _interferenceLine.color = Color.clear;
            _interferenceLine.gameObject.SetActive(false);
            _brightnessOverlay!.color = Color.clear;
            if (_scanlineGroup != null)
            {
                _scanlineGroup.alpha = closing ? 0f : WelcomeMetrics.ScanlineStableOpacity;
            }
            _titleGradient?.Apply(0f);
        }

        private void RequestClose(WelcomeCloseReason reason, string? detail = null)
        {
            if (!ShouldAcceptClose(_acceptInput, _closing, reason))
            {
                return;
            }
            _closing = true;
            _acceptInput = false;
            _closeDetail = detail;
            _tooltipLayer?.gameObject.SetActive(false);
            _playClose?.Invoke();
            if (_animations)
            {
                StopAllCoroutines();
                StartCoroutine(CloseRoutine(reason));
            }
            else
            {
                CompleteClose(reason);
            }
        }

        private void CompleteClose(WelcomeCloseReason reason)
        {
            MenuPointerShield.BlocksUnderlyingInput();
            Action<WelcomeCloseReason, string?>? callback = _closed;
            _closed = null;
            callback?.Invoke(reason, _closeDetail);
            Destroy(gameObject);
        }

        private void SetStableFrame(bool complete)
        {
            float amount = complete ? 1f : 0f;
            if (_topBorder != null)
            {
                _topBorder.sizeDelta = new Vector2(
                    WelcomeMetrics.PanelWidth * amount,
                    WelcomeMetrics.BorderThickness);
                SetFrameSides(PanelHeight * amount);
                _bottomLeftBorder!.sizeDelta = new Vector2(
                    WelcomeMetrics.PanelWidth * 0.5f * amount,
                    WelcomeMetrics.BorderThickness);
                _bottomRightBorder!.sizeDelta = new Vector2(
                    WelcomeMetrics.PanelWidth * 0.5f * amount,
                    WelcomeMetrics.BorderThickness);
            }
        }

        private void ApplyPrivateReadableMaterial(TMP_Text label, float outlineWidth, float underlayAlpha)
        {
            if (label.font == null || label.font.material == null)
            {
                return;
            }
            Material material = new Material(label.font.material)
            {
                name = "Aqua Welcome " + label.gameObject.name + " Material",
            };
            if (material.HasProperty("_OutlineWidth"))
            {
                material.SetFloat("_OutlineWidth", outlineWidth);
            }
            if (material.HasProperty("_OutlineColor"))
            {
                material.SetColor(
                    "_OutlineColor",
                    new Color(0f, 0f, 0f, WelcomeMetrics.TextOutlineAlpha));
            }
            if (material.HasProperty("_UnderlayColor"))
            {
                material.EnableKeyword("UNDERLAY_ON");
                material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, underlayAlpha));
                material.SetFloat("_UnderlayOffsetX", WelcomeMetrics.TextUnderlayOffsetX);
                material.SetFloat("_UnderlayOffsetY", WelcomeMetrics.TextUnderlayOffsetY);
                material.SetFloat("_UnderlayDilate", WelcomeMetrics.TextUnderlayDilate);
                material.SetFloat("_UnderlaySoftness", WelcomeMetrics.TextUnderlaySoftness);
            }
            label.fontSharedMaterial = material;
            _ownedMaterials.Add(material);
        }

        private static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string value,
            TMP_FontAsset? font,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                label.font = font;
                label.fontSharedMaterial = font.material;
            }
            label.text = value;
            label.fontSize = fontSize;
            label.enableAutoSizing = false;
            label.color = color;
            label.alignment = alignment;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            Sprite? sprite,
            Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, worldPositionStays: false);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            return rect;
        }

        private static void SetRect(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void StretchWithInset(RectTransform rect, float inset)
        {
            Stretch(rect);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static float EaseOutCubic(float value)
        {
            float inverse = 1f - value;
            return 1f - inverse * inverse * inverse;
        }

        private void OnDestroy()
        {
            foreach (Material material in _ownedMaterials)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }
            _ownedMaterials.Clear();
            _assets?.Dispose();
            _assets = null;
        }
    }
}
