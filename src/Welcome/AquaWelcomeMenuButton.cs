using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Compatibility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// A bandeira só aceita cliques quando a introdução, os avisos e os outros menus já fecharam.
    /// </summary>
    internal sealed class AquaWelcomeMenuButton : MonoBehaviour
    {
        private PreRunScript? _menu;
        private AquaWelcomeAssets? _assets;
        private WelcomeHoverTarget? _hover;
        private WelcomeMenuMonitor? _menuMonitor;
        private CanvasGroup? _buttonGroup;
        private RectTransform? _hintRect;
        private CanvasGroup? _hintGroup;
        private TextMeshProUGUI? _hintLabel;
        private Vector2 _hintBasePosition;
        private Vector2 _lastPosition = new Vector2(float.NaN, float.NaN);
        private bool _hasFlag;
        private bool _hintRequested;
        private float _hintRemaining;
        private float _hintPhase;

        internal static void Attach(PreRunScript menu)
        {
            Canvas? canvas = menu != null ? menu.mainCanvas : null;
            if (canvas == null || canvas.GetComponentInChildren<AquaWelcomeMenuButton>(true) != null)
            {
                return;
            }

            GameObject buttonObject = new GameObject(
                "Aqua Welcome Menu Button",
                typeof(RectTransform),
                typeof(Image));
            buttonObject.transform.SetParent(canvas.transform, worldPositionStays: false);
            AquaWelcomeController.PlaceBelowMenuCover(menu, buttonObject.transform);
            AquaWelcomeMenuButton button = buttonObject.AddComponent<AquaWelcomeMenuButton>();
            button.Initialize(menu!);
        }

        internal static void RefreshAll()
        {
            foreach (AquaWelcomeMenuButton button in
                Resources.FindObjectsOfTypeAll<AquaWelcomeMenuButton>())
            {
                button?.RefreshForCurrentLocale();
            }
        }

        internal static void RequestConfigurationHint()
        {
            foreach (AquaWelcomeMenuButton button in
                Resources.FindObjectsOfTypeAll<AquaWelcomeMenuButton>())
            {
                button?.StartConfigurationHint();
            }
        }

        private void Initialize(PreRunScript menu)
        {
            _menu = menu;
            RectTransform rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(
                WelcomeMetrics.MenuFlagWidth,
                WelcomeMetrics.MenuFlagHeight);
            rect.localScale = Vector3.one;

            _assets = AquaWelcomeAssets.LoadMenuIcon(
                message => Plugin.Log?.LogWarning("[PTBR][Welcome] " + message));
            Image icon = GetComponent<Image>();
            icon.sprite = _assets.BrazilFlag;
            icon.preserveAspect = true;
            icon.color = Color.white;
            icon.raycastTarget = true;
            _hasFlag = icon.sprite != null;

            Image? outline = null;
            if (_hasFlag && _assets.BrazilFlagOutline != null)
            {
                outline = CreateImage(
                    "Brazil flag hover outline",
                    rect,
                    _assets.BrazilFlagOutline,
                    Color.white);
                Stretch(outline.rectTransform);
                outline.preserveAspect = true;
            }

            _buttonGroup = gameObject.AddComponent<CanvasGroup>();
            SetGroupVisible(_buttonGroup, visible: false);
            _hover = gameObject.AddComponent<WelcomeHoverTarget>();
            _hover.Initialize(
                rect,
                icon,
                outline,
                null,
                () =>
                {
                    if (_menu != null && AquaWelcomeController.IsMainMenuReady(_menu))
                    {
                        AquaWelcomeController.OpenManually(_menu, settings: true);
                    }
                },
                interactable: true,
                Color.white,
                Color.white,
                WelcomeMetrics.OutlineIdleAlpha,
                WelcomeMetrics.OutlineHoverAlpha,
                WelcomeMetrics.MenuFlagHoverScale,
                WelcomeMetrics.StaticIconPressScale,
                Color.white);
            RefreshForCurrentLocale();
        }

        private void Update()
        {
            _hover?.Tick(Time.unscaledDeltaTime);
            if (_menu == null || _menu.mainCanvas == null)
            {
                SetGroupVisible(_buttonGroup, visible: false);
                UpdateConfigurationHint(canShow: false);
                return;
            }

            bool menuReady = AquaWelcomeController.IsMainMenuReady(_menu);
            if (menuReady && _menuMonitor == null)
            {
                _menuMonitor = WelcomeMenuMonitor.Capture(_menu.mainCanvas);
            }
            bool anotherMenuOpen = menuReady &&
                !string.IsNullOrWhiteSpace(_menuMonitor?.FindOpenedMenu());
            bool welcomeOpen = AquaWelcomeController.IsOpen;
            bool compatibilityOpen = AquaCompatibilityController.IsOpen;
            bool flagVisible = _hasFlag &&
                menuReady &&
                !welcomeOpen &&
                !compatibilityOpen &&
                !anotherMenuOpen;
            if (!flagVisible)
            {
                _hover?.ClearImmediately();
            }
            SetGroupVisible(_buttonGroup, flagVisible);
            UpdateConfigurationHint(flagVisible);
        }

        private void LateUpdate()
        {
            if (_menu == null || _menu.mainCanvas == null) return;
            var canvas = (RectTransform)_menu.mainCanvas.transform;
            var version = _menu.versionText;
            Vector2 position = new Vector2(-398f, 44f);
            if (version != null && version.textInfo.characterCount > 0)
            {
                // O retângulo da versão é mais largo que os caracteres visíveis.
                Bounds bounds = version.textBounds;
                Vector3 top = canvas.InverseTransformPoint(version.transform.TransformPoint(
                    new Vector3(bounds.center.x, bounds.max.y, 0f)));
                position = new Vector2(top.x - canvas.rect.xMax, top.y - canvas.rect.yMin + WelcomeMetrics.MenuFlagVersionGap);
            }
            position.x -= WelcomeMetrics.MenuFlagLogoInset;
            if (position == _lastPosition) return;
            _lastPosition = position;
            ((RectTransform)transform).anchoredPosition = position;
            _hintBasePosition = new Vector2(position.x, position.y + WelcomeMetrics.MenuFlagHeight +
                WelcomeMetrics.ConfigurationHintGap);
        }

        private void StartConfigurationHint()
        {
            EnsureConfigurationHint();
            _hintRequested = true;
            _hintRemaining = WelcomeMetrics.ConfigurationHintDuration;
            _hintPhase = 0f;
        }

        private void EnsureConfigurationHint()
        {
            if (_hintRect != null || _menu?.mainCanvas == null)
            {
                return;
            }

            RectTransform hint = CreateRect("Aqua configuration hint", _menu.mainCanvas.transform);
            AquaWelcomeController.PlaceBelowMenuCover(_menu, hint);
            hint.anchorMin = hint.anchorMax = new Vector2(1f, 0f);
            hint.pivot = new Vector2(0.5f, 0f);
            hint.anchoredPosition = _hintBasePosition;

            Image background = hint.gameObject.AddComponent<Image>();
            background.color = WelcomeContent.TooltipBackground;
            background.raycastTarget = false;

            TMP_FontAsset? font = AquaPixelFontProvider.GetOrCreate() ??
                PixelFontResolver.FindPreferred() ??
                TMP_Settings.defaultFontAsset;
            _hintLabel = CreateText(
                "Hint text",
                hint,
                WelcomeContent.ConfigurationHint,
                font,
                WelcomeMetrics.ConfigurationHintFontSize,
                WelcomeContent.AmberBright);
            _hintLabel.enableWordWrapping = false;
            Stretch(_hintLabel.rectTransform);
            _hintLabel.rectTransform.offsetMin = new Vector2(
                WelcomeMetrics.ConfigurationHintHorizontalPadding,
                WelcomeMetrics.ConfigurationHintVerticalPadding);
            _hintLabel.rectTransform.offsetMax = new Vector2(
                -WelcomeMetrics.ConfigurationHintHorizontalPadding,
                -WelcomeMetrics.ConfigurationHintVerticalPadding);

            CreateHintPointer(hint);
            CreateBorder(hint, "Top border", new Vector2(0f, 1f), new Vector2(1f, 1f));
            CreateBorder(hint, "Bottom border", new Vector2(0f, 0f), new Vector2(1f, 0f));
            CreateBorder(hint, "Left border", new Vector2(0f, 0f), new Vector2(0f, 1f));
            CreateBorder(hint, "Right border", new Vector2(1f, 0f), new Vector2(1f, 1f));

            _hintRect = hint;
            _hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            _hintGroup.alpha = 0f;
            _hintGroup.blocksRaycasts = false;
            _hintGroup.interactable = false;
            RefreshHintLayout();
        }

        private void CreateHintPointer(RectTransform hint)
        {
            Sprite? pointerSprite = _assets?.CalloutPointer;
            if (pointerSprite == null)
            {
                return;
            }

            Image outer = CreateImage(
                "Pointer border",
                hint,
                pointerSprite,
                WelcomeContent.AmberBright);
            SetRect(
                outer.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                new Vector2(
                    WelcomeMetrics.ConfigurationHintPointerWidth,
                    WelcomeMetrics.ConfigurationHintPointerHeight));

            float inset = WelcomeMetrics.ConfigurationHintBorderThickness;
            Image inner = CreateImage(
                "Pointer fill",
                hint,
                pointerSprite,
                WelcomeContent.TooltipBackground);
            SetRect(
                inner.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                new Vector2(
                    WelcomeMetrics.ConfigurationHintPointerWidth - inset * 2f,
                    WelcomeMetrics.ConfigurationHintPointerHeight - inset * 2f));
            outer.rectTransform.localScale = inner.rectTransform.localScale = new Vector3(1f, -1f, 1f);
        }

        private void RefreshHintLayout()
        {
            if (_hintRect == null || _hintLabel == null)
            {
                return;
            }

            _hintLabel.text = WelcomeContent.ConfigurationHint;
            Vector2 preferred = _hintLabel.GetPreferredValues(_hintLabel.text);
            _hintRect.sizeDelta = new Vector2(
                preferred.x + WelcomeMetrics.ConfigurationHintHorizontalPadding * 2f,
                Mathf.Max(
                    WelcomeMetrics.ConfigurationHintMinHeight,
                    preferred.y + WelcomeMetrics.ConfigurationHintVerticalPadding * 2f));
        }

        private void UpdateConfigurationHint(bool canShow)
        {
            if (_hintGroup == null || _hintRect == null)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            if (_hintRequested && canShow && _hintRemaining > 0f)
            {
                _hintRemaining = Mathf.Max(0f, _hintRemaining - deltaTime);
                _hintPhase += deltaTime;
                float angle = _hintPhase / WelcomeMetrics.ConfigurationHintFloatPeriod *
                    Mathf.PI * 2f;
                _hintRect.anchoredPosition = _hintBasePosition + new Vector2(
                    0f,
                    Mathf.Sin(angle) * WelcomeMetrics.ConfigurationHintFloatAmplitude);
                _hintGroup.alpha = Mathf.MoveTowards(
                    _hintGroup.alpha,
                    1f,
                    deltaTime * WelcomeMetrics.ConfigurationHintFadeSpeed);
                if (_hintRemaining <= 0f)
                {
                    _hintRequested = false;
                }
                return;
            }

            if (!canShow)
            {
                _hintGroup.alpha = 0f;
                return;
            }

            _hintGroup.alpha = Mathf.MoveTowards(
                _hintGroup.alpha,
                0f,
                deltaTime * WelcomeMetrics.ConfigurationHintFadeSpeed);
        }

        private void RefreshForCurrentLocale()
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            RefreshHintLayout();
        }

        private static void SetGroupVisible(CanvasGroup? group, bool visible)
        {
            if (group == null)
            {
                return;
            }
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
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

        private static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string value,
            TMP_FontAsset? font,
            float fontSize,
            Color color)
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
            label.alignment = TextAlignmentOptions.Center;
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

        private static void CreateBorder(
            RectTransform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            bool horizontal = anchorMin.y == anchorMax.y;
            Image border = CreateImage(name, parent, null, WelcomeContent.AmberBright);
            SetRect(
                border.rectTransform,
                anchorMin,
                anchorMax,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                horizontal
                    ? new Vector2(0f, WelcomeMetrics.ConfigurationHintBorderThickness)
                    : new Vector2(WelcomeMetrics.ConfigurationHintBorderThickness, 0f));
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

        private void OnDestroy()
        {
            if (_hintRect != null)
            {
                Destroy(_hintRect.gameObject);
                _hintRect = null;
            }
            _assets?.Dispose();
            _assets = null;
        }
    }
}
