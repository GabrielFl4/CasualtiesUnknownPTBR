using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CasualtiesUnknownPTBR.Welcome;

namespace CasualtiesUnknownPTBR.Compatibility
{
    /// <summary>
    /// Calculo a altura antes de animar a janela. Se faltar espaço, só a lista de mods rola.
    /// </summary>
    internal sealed class AquaCompatibilityView : MonoBehaviour
    {
        private readonly List<Material> _ownedMaterials = new List<Material>();

        private IReadOnlyList<CompatibilityWarningRow> _rows =
            Array.Empty<CompatibilityWarningRow>();
        private TMP_FontAsset? _font;
        private AquaWelcomeAssets? _sharedAssets;
        private AquaCompatibilityAssets? _compatibilityAssets;
        private CompatibilityLayoutPlan _layout;
        private CanvasGroup? _rootGroup;
        private CanvasGroup? _contentGroup;
        private RectTransform? _panel;
        private Image? _topBorder;
        private Image? _leftBorder;
        private Image? _rightBorder;
        private Image? _bottomBorder;
        private TextMeshProUGUI? _title;
        private TextMeshProUGUI? _summary;
        private TextMeshProUGUI? _sectionHeader;
        private TextMeshProUGUI? _modsHeader;
        private TextMeshProUGUI? _detectedHeader;
        private TextMeshProUGUI? _expectedHeader;
        private TextMeshProUGUI? _message;
        private TextMeshProUGUI? _contactPrefix;
        private TextMeshProUGUI? _contactUser;
        private TextMeshProUGUI? _contactSuffix;
        private TextMeshProUGUI? _continueLabel;
        private TextMeshProUGUI? _footer;
        private TextMeshProUGUI? _copyTooltipLabel;
        private RectTransform? _copyTooltip;
        private CanvasGroup? _copyTooltipGroup;
        private CompatibilityUsernameLink? _usernameLink;
        private Action? _closed;
        private Action? _playOpen;
        private Action? _playClose;
        private bool _animations;
        private bool _acceptInput;
        private bool _closing;
        private float _contactTop;
        private Coroutine? _copyRoutine;

        public void Initialize(
            TMP_FontAsset? font,
            bool animations,
            IReadOnlyList<CompatibilityWarningRow> rows,
            Action playOpen,
            Action playClose,
            Action closed)
        {
            _font = font;
            _animations = animations;
            _rows = CompatibilityWarningPolicy.Sort(rows);
            _playOpen = playOpen;
            _playClose = playClose;
            _closed = closed;

            _sharedAssets = AquaWelcomeAssets.Load(
                message => Plugin.Log?.LogWarning("[PTBR][Compatibility] " + message));
            _compatibilityAssets = AquaCompatibilityAssets.Load();

            RectTransform root = (RectTransform)transform;
            Stretch(root);
            Image blocker = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            blocker.sprite = null;
            blocker.color = new Color(0f, 0f, 0f, 0.22f);
            blocker.raycastTarget = true;
            gameObject.AddComponent<WelcomePanelClickBlocker>();
            _rootGroup = gameObject.AddComponent<CanvasGroup>();
            _rootGroup.interactable = true;
            _rootGroup.blocksRaycasts = true;
            MenuPointerShield.Attach(gameObject, root, modal: true);

            float canvasHeight = root.rect.height > 1f ? root.rect.height : 1080f;
            _layout = CompatibilityMetrics.CalculateLayout(_rows.Count, canvasHeight, Mixed);
            BuildPanel(root);
            RefreshForCurrentLocale();

            if (_animations)
            {
                _rootGroup.alpha = 0f;
                _contentGroup!.alpha = 0f;
                SetStableFrame(0f);
                StartCoroutine(OpenRoutine());
            }
            else
            {
                _rootGroup.alpha = 1f;
                _contentGroup!.alpha = 1f;
                SetStableFrame(1f);
                _acceptInput = true;
                _playOpen?.Invoke();
            }
        }

        public void RefreshForCurrentLocale()
        {
            if (_title == null)
            {
                return;
            }

            _title.text = CompatibilityContent.TitleFor(_rows);
            _summary!.text = GameNotice is GameVersionDifference difference
                ? CompatibilityContent.GameSummary(difference) : CompatibilityContent.ModsSummary;
            _detectedHeader!.text = CompatibilityContent.InstalledHeader;
            _expectedHeader!.text = CompatibilityContent.TestedHeader;
            _sectionHeader!.text = HasGame ? CompatibilityContent.GameHeader : CompatibilityContent.ModsHeader;
            if (_modsHeader != null) _modsHeader.text = CompatibilityContent.ModsHeader;
            _message!.text = CompatibilityContent.Message;
            _contactPrefix!.text = CompatibilityContent.ContactPrefix;
            _contactUser!.text = CompatibilityContent.ContactUser;
            _contactSuffix!.text = CompatibilityContent.ContactSuffix;
            _continueLabel!.text = "[ " + CompatibilityContent.Continue.ToUpperInvariant() + " ]";
            _footer!.text = CompatibilityContent.Footer;
            _copyTooltipLabel!.text = CompatibilityContent.Copied;
            LayoutContact();
            LayoutCopyTooltip();
            _usernameLink?.Initialize(_contactUser, ShowCopiedTooltip);
        }

        private void BuildPanel(RectTransform root)
        {
            _panel = CreateRect("Compatibility Panel", root);
            SetRect(
                _panel,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(CompatibilityMetrics.PanelWidth, _layout.PanelHeight));

            Image background = _panel.gameObject.AddComponent<Image>();
            background.sprite = _sharedAssets!.Background;
            background.color = Color.white;
            background.raycastTarget = true;

            Image scanlines = CreateImage(
                "Monitor Overlay",
                _panel,
                _sharedAssets.MonitorOverlay,
                new Color(1f, 1f, 1f, WelcomeMetrics.ScanlineStableOpacity));
            Stretch(scanlines.rectTransform);

            RectTransform contentRoot = CreateRect("Compatibility Content", _panel);
            Stretch(contentRoot);
            _contentGroup = contentRoot.gameObject.AddComponent<CanvasGroup>();

            BuildBorders(_panel);
            BuildContent(contentRoot);
        }

        private void BuildBorders(RectTransform panel)
        {
            _topBorder = CreateImage(
                "Top Border",
                panel,
                _sharedAssets!.HorizontalBorder,
                WelcomeContent.Amber);
            SetRect(
                _topBorder.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(CompatibilityMetrics.PanelWidth, CompatibilityMetrics.BorderThickness));

            _leftBorder = CreateImage(
                "Left Border",
                panel,
                _sharedAssets.VerticalBorder,
                WelcomeContent.Amber);
            SetRect(
                _leftBorder.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(CompatibilityMetrics.BorderThickness, _layout.PanelHeight));

            _rightBorder = CreateImage(
                "Right Border",
                panel,
                _sharedAssets.VerticalBorder,
                WelcomeContent.Amber);
            SetRect(
                _rightBorder.rectTransform,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(CompatibilityMetrics.BorderThickness, _layout.PanelHeight));

            _bottomBorder = CreateImage(
                "Bottom Border",
                panel,
                _sharedAssets.HorizontalBorder,
                WelcomeContent.Amber);
            SetRect(
                _bottomBorder.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(CompatibilityMetrics.PanelWidth, CompatibilityMetrics.BorderThickness));
        }

        private bool HasGame => _rows.Count > 0 && _rows[0].IsBaseGame;

        private bool Mixed => HasGame && _rows.Count > 1;

        private GameVersionDifference? GameNotice => _rows.Count == 1 ? _rows[0].GameVersion : null;

        private Color DetectedColor => WelcomeContent.AmberBright;

        private void BuildContent(RectTransform parent)
        {
            float contentWidth = CompatibilityMetrics.PanelWidth -
                CompatibilityMetrics.HorizontalInset * 2f;
            float dividerHalf = CompatibilityMetrics.CentralDividerWidth * 0.5f;
            float columnWidth = (contentWidth - CompatibilityMetrics.CentralDividerWidth) * 0.5f;
            float extra = Math.Max(
                0f,
                _layout.PanelHeight -
                (CompatibilityMetrics.StaticContentHeight + _layout.TableHeight));
            float cursor = 18f + extra * 0.5f;

            Image warning = CreateImage(
                "Warning",
                parent,
                _compatibilityAssets!.Warning,
                Color.white);
            warning.preserveAspect = true;
            PlaceTop(
                warning.rectTransform,
                0f,
                cursor,
                CompatibilityMetrics.WarningSize,
                CompatibilityMetrics.WarningSize);
            if (_compatibilityAssets.Warning == null)
            {
                TextMeshProUGUI fallback = CreateText(
                    "Warning Fallback",
                    warning.rectTransform,
                    "!",
                    CompatibilityMetrics.TitleFontSize * 2f,
                    WelcomeContent.AmberBright,
                    TextAlignmentOptions.Center);
                Stretch(fallback.rectTransform);
            }
            cursor += CompatibilityMetrics.WarningSize + 6f;

            _title = CreateText(
                "Title",
                parent,
                string.Empty,
                CompatibilityMetrics.TitleFontSize,
                WelcomeContent.WarmWhite,
                TextAlignmentOptions.Center);
            PlaceTop(_title.rectTransform, 0f, cursor, contentWidth, 42f);
            cursor += 42f + 4f;

            _summary = CreateText(
                "Issue Summary",
                parent,
                string.Empty,
                CompatibilityMetrics.SummaryFontSize,
                DetectedColor,
                TextAlignmentOptions.Center);
            PlaceTop(_summary.rectTransform, 0f, cursor, contentWidth, 26f);
            cursor += 26f + 14f;

            Image heroSeparator = CreateImage(
                "Hero Separator",
                parent,
                _sharedAssets!.HorizontalBorder,
                new Color(
                    WelcomeContent.Amber.r,
                    WelcomeContent.Amber.g,
                    WelcomeContent.Amber.b,
                    0.34f));
            PlaceTop(heroSeparator.rectTransform, 0f, cursor - 8f, contentWidth * 0.72f, 1f);

            _detectedHeader = CreateText(
                "Detected Header",
                parent,
                string.Empty,
                CompatibilityMetrics.HeaderFontSize,
                DetectedColor,
                TextAlignmentOptions.Center);
            PlaceTop(
                _detectedHeader.rectTransform,
                -(columnWidth + dividerHalf) * 0.5f,
                cursor,
                columnWidth,
                28f);
            _detectedHeader.enableWordWrapping = false;
            _detectedHeader.overflowMode = TextOverflowModes.Ellipsis;

            _sectionHeader = CreateText("Section Header", parent, string.Empty,
                CompatibilityMetrics.VersionFontSize, WelcomeContent.WarmWhite, TextAlignmentOptions.Center);
            PlaceTop(_sectionHeader.rectTransform, 0f, cursor, 150f, 28f);

            _expectedHeader = CreateText(
                "Expected Header",
                parent,
                string.Empty,
                CompatibilityMetrics.HeaderFontSize,
                CompatibilityContent.ExpectedVersion,
                TextAlignmentOptions.Center);
            PlaceTop(
                _expectedHeader.rectTransform,
                (columnWidth + dividerHalf) * 0.5f,
                cursor,
                columnWidth,
                28f);
            _expectedHeader.enableWordWrapping = false;
            _expectedHeader.overflowMode = TextOverflowModes.Ellipsis;
            cursor += 28f + 6f;

            BuildTable(parent, cursor, contentWidth, columnWidth);
            cursor += _layout.TableHeight + 16f;

            _message = CreateText(
                "Message",
                parent,
                string.Empty,
                CompatibilityMetrics.MessageFontSize,
                WelcomeContent.WarmWhite,
                TextAlignmentOptions.Center);
            PlaceTop(_message.rectTransform, 0f, cursor, contentWidth, 54f);
            _message.enableWordWrapping = true;
            _message.lineSpacing = 5f;
            _message.overflowMode = TextOverflowModes.Overflow;
            cursor += 54f + 10f;

            _contactTop = cursor;
            BuildContact(parent, cursor, contentWidth);
            cursor += 26f + 12f;

            BuildContinueButton(parent, cursor);
            cursor += 52f + 10f;

            _footer = CreateText(
                "Footer",
                parent,
                string.Empty,
                CompatibilityMetrics.FooterFontSize,
                WelcomeContent.Champagne,
                TextAlignmentOptions.Right);
            PlaceTop(_footer.rectTransform, 0f, cursor,
                CompatibilityMetrics.PanelWidth - 2f * CompatibilityMetrics.FooterRightInset, 18f);
            _footer.fontStyle = FontStyles.Bold;

            BuildCopyTooltip(parent);
        }

        private void BuildTable(
            RectTransform parent,
            float top,
            float contentWidth,
            float columnWidth)
        {
            RectTransform viewport = CreateRect("Table Viewport", parent);
            PlaceTop(viewport, 0f, top, contentWidth, _layout.TableHeight);
            Image viewportInput = viewport.gameObject.AddComponent<Image>();
            viewportInput.color = new Color(0f, 0f, 0f, 0.001f);
            viewportInput.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = CompatibilityMetrics.RowHeight;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;

            RectTransform content = CreateRect("Rows", viewport);
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(contentWidth, _layout.ContentTableHeight);
            scroll.content = content;
            scroll.enabled = _layout.Scrolling;

            if (Mixed)
            {
                float topOfGroup = CompatibilityMetrics.RowHeight;
                float height = CompatibilityMetrics.GroupHeaderHeight;
                _modsHeader = CreateText("Mods Header", content, string.Empty,
                    CompatibilityMetrics.VersionFontSize, WelcomeContent.WarmWhite, TextAlignmentOptions.Center);
                PlaceTop(_modsHeader.rectTransform, 0f, topOfGroup, 150f, height);
                float lineWidth = contentWidth * 0.5f - 76f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Color tint = WelcomeContent.Amber;
                    tint.a = 0.38f;
                    var line = CreateImage("Mods Separator", content, _sharedAssets!.HorizontalBorder, tint);
                    PlaceTop(line.rectTransform, side * (64f + lineWidth / 2f), topOfGroup + height / 2f, lineWidth, 1f);
                }
            }

            for (int index = 0; index < _rows.Count; index++)
            {
                BuildRow(content, _rows[index], index, contentWidth, columnWidth);
            }
        }

        private void BuildRow(
            RectTransform parent,
            CompatibilityWarningRow row,
            int index,
            float contentWidth,
            float columnWidth)
        {
            RectTransform rowRect = CreateRect("Compatibility Row " + (index + 1), parent);
            rowRect.anchorMin = new Vector2(0.5f, 1f);
            rowRect.anchorMax = new Vector2(0.5f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            float extra = Mixed && !row.IsBaseGame ? CompatibilityMetrics.GroupHeaderHeight : 0f;
            rowRect.anchoredPosition = new Vector2(0f, -index * CompatibilityMetrics.RowHeight - extra);
            rowRect.sizeDelta = new Vector2(contentWidth, CompatibilityMetrics.RowHeight);

            Image background = rowRect.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.16f);
            background.raycastTarget = false;

            // Alterno a intensidade de cada coluna para não misturar o amarelo com o verde.
            bool alternate = index % 2 != 0;
            Image detectedTint = CreateImage(
                "Detected Tint",
                rowRect,
                null,
                new Color(
                    DetectedColor.r,
                    DetectedColor.g,
                    DetectedColor.b,
                    alternate ? 0.105f : 0.055f));
            SetRect(
                detectedTint.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(-CompatibilityMetrics.CentralDividerWidth * 0.5f, 0f));

            Image expectedTint = CreateImage(
                "Supported Tint",
                rowRect,
                null,
                new Color(
                    CompatibilityContent.ExpectedVersion.r,
                    CompatibilityContent.ExpectedVersion.g,
                    CompatibilityContent.ExpectedVersion.b,
                    alternate ? 0.07f : 0.035f));
            SetRect(
                expectedTint.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(-CompatibilityMetrics.CentralDividerWidth * 0.5f, 0f));

            Image divider = CreateImage(
                "Divider",
                rowRect,
                _sharedAssets!.VerticalBorder,
                new Color(
                    WelcomeContent.Amber.r,
                    WelcomeContent.Amber.g,
                    WelcomeContent.Amber.b,
                    0.42f));
            SetRect(
                divider.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(
                    CompatibilityMetrics.CentralDividerWidth,
                    CompatibilityMetrics.RowHeight - 4f));

            BuildVersionCell(
                rowRect,
                "Detected",
                -columnWidth * 0.5f - CompatibilityMetrics.CentralDividerWidth * 0.25f,
                columnWidth,
                row,
                row.DetectedVersion,
                WelcomeContent.Champagne,
                DetectedColor);
            BuildVersionCell(
                rowRect,
                "Expected",
                columnWidth * 0.5f + CompatibilityMetrics.CentralDividerWidth * 0.25f,
                columnWidth,
                row,
                row.ExpectedVersion,
                WelcomeContent.Champagne,
                CompatibilityContent.ExpectedVersion);
        }

        private void BuildVersionCell(
            RectTransform parent,
            string name,
            float centerX,
            float width,
            CompatibilityWarningRow row,
            string version,
            Color modColor,
            Color versionColor)
        {
            const float edgeInset = 10f;
            if (row.IsBaseGame)
            {
                var value = CreateText(name + " Version", parent, "v." + version,
                    CompatibilityMetrics.VersionFontSize, versionColor, TextAlignmentOptions.Center);
                SetRect(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(centerX, 0f),
                    new Vector2(width - edgeInset * 2f, CompatibilityMetrics.RowHeight));
                value.enableWordWrapping = false;
                value.overflowMode = TextOverflowModes.Ellipsis;
                return;
            }

            float nameWidth = width -
                CompatibilityMetrics.VersionWidth -
                CompatibilityMetrics.NameVersionGap -
                edgeInset * 2f;
            float left = centerX - width * 0.5f + edgeInset;

            TextMeshProUGUI mod = CreateText(
                name + " Mod",
                parent,
                row.ModName + " -",
                CompatibilityMetrics.RowFontSize,
                modColor,
                TextAlignmentOptions.Left);
            SetRect(
                mod.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(left, 0f),
                new Vector2(nameWidth, CompatibilityMetrics.RowHeight));
            mod.enableWordWrapping = false;
            mod.overflowMode = TextOverflowModes.Ellipsis;

            TextMeshProUGUI versionLabel = CreateText(
                name + " Version",
                parent,
                "v." + NormalizeVersion(version),
                CompatibilityMetrics.VersionFontSize,
                versionColor,
                TextAlignmentOptions.Right);
            SetRect(
                versionLabel.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(centerX + width * 0.5f - edgeInset, 0f),
                new Vector2(CompatibilityMetrics.VersionWidth, CompatibilityMetrics.RowHeight));
            versionLabel.enableAutoSizing = true;
            versionLabel.fontSizeMax = CompatibilityMetrics.VersionFontSize;
            versionLabel.fontSizeMin = 13f;
            versionLabel.enableWordWrapping = false;
            versionLabel.overflowMode = TextOverflowModes.Ellipsis;
        }

        private void BuildContact(RectTransform parent, float top, float contentWidth)
        {
            RectTransform container = CreateRect("Contact", parent);
            PlaceTop(container, 0f, top, contentWidth, 26f);

            _contactPrefix = CreateText(
                "Contact Prefix",
                container,
                string.Empty,
                CompatibilityMetrics.ContactFontSize,
                WelcomeContent.WarmWhite,
                TextAlignmentOptions.Left);
            _contactUser = CreateText(
                "Contact Username",
                container,
                string.Empty,
                CompatibilityMetrics.ContactFontSize,
                CompatibilityContent.UserBlue,
                TextAlignmentOptions.Left);
            _contactUser.raycastTarget = true;
            _contactSuffix = CreateText(
                "Contact Suffix",
                container,
                string.Empty,
                CompatibilityMetrics.ContactFontSize,
                WelcomeContent.WarmWhite,
                TextAlignmentOptions.Left);
            _usernameLink = _contactUser.gameObject.AddComponent<CompatibilityUsernameLink>();
        }

        private void LayoutContact()
        {
            if (_contactPrefix == null || _contactUser == null || _contactSuffix == null)
            {
                return;
            }

            float prefixWidth = PreferredWidth(_contactPrefix);
            float userWidth = PreferredWidth(_contactUser);
            float suffixWidth = PreferredWidth(_contactSuffix);
            float gap = CompatibilityMetrics.ContactInlineGap;
            float total = prefixWidth + userWidth + suffixWidth + gap * 2f;
            float x = -total * 0.5f;
            SetInline(_contactPrefix.rectTransform, x, prefixWidth);
            x += prefixWidth + gap;
            SetInline(_contactUser.rectTransform, x, userWidth);
            x += userWidth + gap;
            SetInline(_contactSuffix.rectTransform, x, suffixWidth);
        }

        private void BuildContinueButton(RectTransform parent, float top)
        {
            RectTransform buttonRect = CreateRect("Continue", parent);
            PlaceTop(buttonRect, 0f, top, 276f, 52f);
            Image background = buttonRect.gameObject.AddComponent<Image>();
            background.color = new Color(0.03f, 0.025f, 0.018f, 0.96f);
            background.raycastTarget = true;
            Outline outline = buttonRect.gameObject.AddComponent<Outline>();
            outline.effectColor = WelcomeContent.Amber;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = false;

            _continueLabel = CreateText(
                "Label",
                buttonRect,
                string.Empty,
                CompatibilityMetrics.ButtonFontSize,
                WelcomeContent.Champagne,
                TextAlignmentOptions.Center);
            Stretch(_continueLabel.rectTransform);

            CompatibilityContinueButton button =
                buttonRect.gameObject.AddComponent<CompatibilityContinueButton>();
            button.Initialize(background, _continueLabel, RequestClose);
        }

        private void BuildCopyTooltip(RectTransform parent)
        {
            _copyTooltip = CreateRect("Copy Tooltip", parent);
            _copyTooltip.anchorMin = new Vector2(0.5f, 1f);
            _copyTooltip.anchorMax = new Vector2(0.5f, 1f);
            _copyTooltip.pivot = new Vector2(0.5f, 0f);
            Image background = _copyTooltip.gameObject.AddComponent<Image>();
            background.sprite = _sharedAssets!.Background;
            background.color = new Color(0.025f, 0.02f, 0.014f, 0.98f);
            background.raycastTarget = false;
            Outline outline = _copyTooltip.gameObject.AddComponent<Outline>();
            outline.effectColor = WelcomeContent.Amber;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = false;
            _copyTooltipGroup = _copyTooltip.gameObject.AddComponent<CanvasGroup>();
            _copyTooltipGroup.alpha = 0f;
            _copyTooltipGroup.interactable = false;
            _copyTooltipGroup.blocksRaycasts = false;

            _copyTooltipLabel = CreateText(
                "Copy Tooltip Label",
                _copyTooltip,
                string.Empty,
                CompatibilityMetrics.CopyTooltipFontSize,
                WelcomeContent.WarmWhite,
                TextAlignmentOptions.Center);
            Stretch(_copyTooltipLabel.rectTransform);
        }

        private void LayoutCopyTooltip()
        {
            if (_copyTooltip == null || _copyTooltipLabel == null || _contactUser == null)
            {
                return;
            }

            float width = PreferredWidth(_copyTooltipLabel) +
                CompatibilityMetrics.CopyTooltipHorizontalPadding * 2f;
            float height = CompatibilityMetrics.CopyTooltipFontSize +
                CompatibilityMetrics.CopyTooltipVerticalPadding * 2f;
            float userCenter = _contactUser.rectTransform.anchoredPosition.x +
                _contactUser.rectTransform.sizeDelta.x * 0.5f;
            _copyTooltip.anchoredPosition = new Vector2(userCenter, -_contactTop + 4f);
            _copyTooltip.sizeDelta = new Vector2(width, height);
        }

        private void ShowCopiedTooltip()
        {
            if (_copyTooltipGroup == null)
            {
                return;
            }

            if (_copyRoutine != null)
            {
                StopCoroutine(_copyRoutine);
            }
            _copyRoutine = StartCoroutine(CopyTooltipRoutine());
        }

        private IEnumerator CopyTooltipRoutine()
        {
            _copyTooltipGroup!.alpha = 1f;
            float elapsed = 0f;
            while (elapsed < CompatibilityMetrics.CopyTooltipDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            float fade = 0f;
            while (fade < 0.18f)
            {
                fade += Time.unscaledDeltaTime;
                _copyTooltipGroup.alpha = 1f - Mathf.Clamp01(fade / 0.18f);
                yield return null;
            }
            _copyTooltipGroup.alpha = 0f;
            _copyRoutine = null;
        }

        private IEnumerator OpenRoutine()
        {
            _playOpen?.Invoke();
            yield return Animate(
                CompatibilityMetrics.OpenFadeDuration,
                value => _rootGroup!.alpha = Mathf.SmoothStep(0f, 1f, value));
            yield return Animate(
                CompatibilityMetrics.FrameTopDuration,
                value => SetTop(EaseOutCubic(value)));
            yield return Animate(
                CompatibilityMetrics.FrameSidesDuration,
                value => SetSides(EaseOutCubic(value)));
            yield return Animate(
                CompatibilityMetrics.FrameBottomDuration,
                value => SetBottom(EaseOutCubic(value)));
            yield return Animate(
                CompatibilityMetrics.OpenFadeDuration,
                value => _contentGroup!.alpha = Mathf.SmoothStep(0f, 1f, value));
            _acceptInput = true;
        }

        private void Update()
        {
            if (_acceptInput && !_closing && Input.GetKeyDown(KeyCode.Escape))
            {
                RequestClose();
            }
        }

        private void RequestClose()
        {
            if (!_acceptInput || _closing)
            {
                return;
            }
            _acceptInput = false;
            _closing = true;
            if (_copyRoutine != null)
            {
                StopCoroutine(_copyRoutine);
                _copyRoutine = null;
            }
            if (_copyTooltipGroup != null)
            {
                _copyTooltipGroup.alpha = 0f;
            }
            _playClose?.Invoke();
            if (_animations)
            {
                StopAllCoroutines();
                StartCoroutine(CloseRoutine());
            }
            else
            {
                CompleteClose();
            }
        }

        private IEnumerator CloseRoutine()
        {
            yield return Animate(
                CompatibilityMetrics.CloseFadeDuration,
                value => _contentGroup!.alpha = 1f - Mathf.SmoothStep(0f, 1f, value));
            yield return Animate(
                CompatibilityMetrics.FrameBottomDuration,
                value => SetBottom(1f - EaseOutCubic(value)));
            yield return Animate(
                CompatibilityMetrics.FrameSidesDuration,
                value => SetSides(1f - EaseOutCubic(value)));
            yield return Animate(
                CompatibilityMetrics.FrameTopDuration,
                value => SetTop(1f - EaseOutCubic(value)));
            yield return Animate(
                CompatibilityMetrics.CloseFadeDuration,
                value => _rootGroup!.alpha = 1f - Mathf.SmoothStep(0f, 1f, value));
            CompleteClose();
        }

        private void CompleteClose()
        {
            MenuPointerShield.BlocksUnderlyingInput();
            Action? callback = _closed;
            _closed = null;
            callback?.Invoke();
            Destroy(gameObject);
        }

        private IEnumerator Animate(float duration, Action<float> apply)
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

        private void SetStableFrame(float amount)
        {
            SetTop(amount);
            SetSides(amount);
            SetBottom(amount);
        }

        private void SetTop(float amount)
        {
            if (_topBorder != null)
            {
                _topBorder.rectTransform.sizeDelta = new Vector2(
                    CompatibilityMetrics.PanelWidth * amount,
                    CompatibilityMetrics.BorderThickness);
            }
        }

        private void SetSides(float amount)
        {
            if (_leftBorder != null)
            {
                _leftBorder.rectTransform.sizeDelta = new Vector2(
                    CompatibilityMetrics.BorderThickness,
                    _layout.PanelHeight * amount);
                _rightBorder!.rectTransform.sizeDelta = new Vector2(
                    CompatibilityMetrics.BorderThickness,
                    _layout.PanelHeight * amount);
            }
        }

        private void SetBottom(float amount)
        {
            if (_bottomBorder != null)
            {
                _bottomBorder.rectTransform.sizeDelta = new Vector2(
                    CompatibilityMetrics.PanelWidth * amount,
                    CompatibilityMetrics.BorderThickness);
            }
        }

        private TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string value,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null)
            {
                label.font = _font;
                label.fontSharedMaterial = _font.material;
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
            var item = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, worldPositionStays: false);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            return rect;
        }

        private static void PlaceTop(
            RectTransform rect,
            float centerX,
            float top,
            float width,
            float height)
        {
            SetRect(
                rect,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(centerX, -top),
                new Vector2(width, height));
        }

        private static void SetInline(RectTransform rect, float left, float width)
        {
            SetRect(
                rect,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(left, 0f),
                new Vector2(width, 26f));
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

        private static float PreferredWidth(TMP_Text label)
        {
            label.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
            return Mathf.Ceil(label.GetPreferredValues(label.text).x + 1f);
        }

        private static string NormalizeVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
            {
                return "?";
            }
            return version.StartsWith("v.", StringComparison.OrdinalIgnoreCase)
                ? version.Substring(2)
                : version.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                    ? version.Substring(1).TrimStart('.')
                    : version;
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
            _sharedAssets?.Dispose();
            _sharedAssets = null;
            _compatibilityAssets?.Dispose();
            _compatibilityAssets = null;
        }
    }
}
