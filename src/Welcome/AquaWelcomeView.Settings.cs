using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Patches;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Welcome
{
    // As opções do menu usam a mesma configuração que o BepInEx salva.
    internal sealed partial class AquaWelcomeView
    {
        private static readonly System.Random MarkRandom = new System.Random();
        private readonly List<Action> _refreshSettings = new List<Action>();
        private Image? _headerLeft;
        private Image? _headerRight;
        private float PanelHeight => _settings ? WelcomeMetrics.SettingsHeight : WelcomeMetrics.PanelHeight;
        private static string SettingsCaption => TextFor("open", "Settings");

        private static string TextFor(string key, string fallback) =>
            ExternalLocalization.Get("aqua.settings." + key, fallback);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_settings || eventData.button != PointerEventData.InputButton.Left) return;
            eventData.Use();
            RequestClose(WelcomeCloseReason.Outside);
        }

        private void AddWelcomeLink(TextMeshProUGUI signature, TMP_FontAsset? font)
        {
            var link = CreateImage("AquaLoco", signature.rectTransform, null, Color.clear);
            Vector2 size = signature.GetPreferredValues(WelcomeContent.SignatureAccent);
            var corner = new Vector2(1f, 0f);
            SetRect(link.rectTransform, corner, corner, corner, Vector2.zero,
                new Vector2(size.x + 3f, signature.rectTransform.rect.height));
            link.raycastTarget = true;
            CreateTooltip("Welcome", link.rectTransform, WelcomeContent.Title, font, true, out var group);
            var hover = link.gameObject.AddComponent<WelcomeHoverTarget>();
            hover.Initialize(link.rectTransform, link, null, group,
                () => RequestClose(WelcomeCloseReason.Presentation), true, Color.clear, Color.clear, 0f, 0f, 0f, 0f);
            RegisterHover(hover);
        }

        private Image CreateHeaderBorder(RectTransform panel, Image.OriginHorizontal origin)
        {
            // As metades revelam a mesma borda inteira para o degradê não reiniciar no meio.
            var edge = CreateImage("Settings header " + origin, panel, _assets!.HorizontalBorder, Color.white);
            var top = new Vector2(0.5f, 1f);
            SetRect(edge.rectTransform, top, top, new Vector2(0.5f, 0.5f),
                new Vector2(0f, -WelcomeMetrics.SettingsHeaderHeight),
                new Vector2(WelcomeMetrics.PanelWidth, WelcomeMetrics.BorderThickness));
            edge.type = Image.Type.Filled;
            edge.fillMethod = Image.FillMethod.Horizontal;
            edge.fillOrigin = (int)origin;
            return edge;
        }

        private void BuildSettings(RectTransform parent, TMP_FontAsset? font)
        {
            var top = new Vector2(0.5f, 1f);
            var header = CreateText("Settings subtitle", parent, "", font, 19f, WelcomeContent.Champagne,
                TextAlignmentOptions.Center);
            SetRect(header.rectTransform, top, top, top, new Vector2(0f, -80f), new Vector2(700f, 31f));

            AddSetting(parent, font, 0, _configuration.TranslateRichPresence, "discord",
                _assets?.RichPresence, _assets?.RichPresenceOutline, WelcomeMetrics.RpcVisualSize,
                "Translate Discord activity", "Translates the activity shown on your Discord profile.");
            AddSetting(parent, font, 1, _configuration.OriginalNames, "names",
                _assets?.OriginalNames, _assets?.OriginalNamesOutline, WelcomeMetrics.OriginalNamesVisualSize,
                "Original character names", "Use Experiment and Milky instead of Experimento and Leitoso.");
            AddSetting(parent, font, 2, _configuration.SuperBr, "super",
                _assets?.SuperBr, _assets?.SuperBrOutline, WelcomeMetrics.SuperBrVisualSize,
                "SUPER BR mode", "I'm not responsible for this... please don't sue me </3");

            var note = CreateText("Language hint", parent, "", font, 15.5f, WelcomeContent.Champagne,
                TextAlignmentOptions.Center);
            SetRect(note.rectTransform, top, top, top, new Vector2(0f, -WelcomeMetrics.SettingsHintTop),
                new Vector2(WelcomeMetrics.BodyWidth, 46f));
            _refreshSettings.Add(() =>
            {
                header.text = TextFor("subtitle", "SETTINGS");
                note.text = TextFor("hint", "To remove the translation, go to <b>settings -> language</b>\nand select another language.");
            });
            RefreshSettings();
        }

        private void AddSetting(RectTransform parent, TMP_FontAsset? font, int index,
            ConfigEntry<bool> preference, string key, Sprite? sprite, Sprite? outlineSprite,
            float iconSize, string fallback, string description)
        {
            var top = new Vector2(0.5f, 1f);
            var row = CreateImage("Setting " + key, parent, null, Color.clear);
            var area = row.rectTransform;
            float y = WelcomeMetrics.SettingsRowsTop + index * (WelcomeMetrics.SettingsRowHeight + WelcomeMetrics.SettingsRowGap);
            SetRect(area, top, top, top, new Vector2(0f, -y),
                new Vector2(WelcomeMetrics.BodyWidth, WelcomeMetrics.SettingsRowHeight));
            row.raycastTarget = true;
            CreateBoxOutline(area, WelcomeContent.SettingsRowBorder, 1.5f);
            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);
            var label = CreateText("Label", area, "", font, WelcomeMetrics.BodyFontSize, WelcomeContent.WarmWhite,
                TextAlignmentOptions.Left);
            SetRect(label.rectTransform, left, left, left, new Vector2(72f, 0f), new Vector2(608f, 48f));
            Image? icon = null;
            Image? outline = null;
            if (sprite != null)
            {
                icon = CreateImage("Icon", area, sprite, Color.white);
                SetRect(icon.rectTransform, left, left, new Vector2(0.5f, 0.5f),
                    new Vector2(WelcomeMetrics.SettingsIconCenterX, 0f), Vector2.one * iconSize);
                icon.preserveAspect = true;
                if (outlineSprite != null)
                {
                    outline = CreateImage("Hover outline", icon.rectTransform, outlineSprite, Color.white);
                    Stretch(outline.rectTransform);
                    outline.preserveAspect = true;
                }
            }

            var box = CreateImage("Checkbox", area, null, WelcomeContent.WarmWhite);
            SetRect(box.rectTransform, right, right, right, new Vector2(-16f, 0f),
                Vector2.one * WelcomeMetrics.SettingsCheckbox);
            var inside = CreateImage("Inside", box.rectTransform, null, WelcomeContent.TooltipBackground);
            StretchWithInset(inside.rectTransform, 2f);
            var mark = CreateImage("Mark", box.rectTransform, null, WelcomeContent.WarmWhite);
            StretchWithInset(mark.rectTransform, WelcomeMetrics.SettingsMarkInset);
            mark.preserveAspect = true;
            var tooltip = CreateTooltip("Setting tooltip " + key, area, "", font, false, out var group, richText: false);
            tooltip.IsSettingRow = true;

            void Apply()
            {
                bool enabled = preference.Value;
                if (icon != null && sprite != null)
                {
                    icon.sprite = enabled ? sprite : _assets!.DisabledIcon(sprite);
                    icon.color = enabled ? Color.white : WelcomeContent.SettingIconDisabled;
                }
                if (enabled && _assets != null && _assets.Marks.Count > 0)
                    mark.sprite = _assets.Marks[MarkRandom.Next(_assets.Marks.Count)];
                mark.enabled = enabled;
            }

            void Toggle()
            {
                if (!_acceptInput || _closing) return;
                preference.Value = !preference.Value;
                Apply();
                if (preference == _configuration.TranslateRichPresence) DiscordRichPresencePatch.RefreshPresence();
            }

            _refreshSettings.Add(() =>
            {
                label.text = TextFor(key, fallback);
                tooltip.SetText(TextFor(key + ".description", description));
            });
            Apply();
            var hover = area.gameObject.AddComponent<WelcomeHoverTarget>();
            hover.Initialize(area, label, row, group, Toggle, true, WelcomeContent.WarmWhite,
                WelcomeContent.AmberBright, 0.035f, 0.115f, 0f, 0f, WelcomeContent.Amber, outline);
            RegisterHover(hover);
        }

        private void RefreshSettings()
        {
            foreach (var refresh in _refreshSettings) refresh();
        }
    }
}
