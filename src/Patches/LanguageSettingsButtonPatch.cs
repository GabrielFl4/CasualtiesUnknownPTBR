using System;
using System.Collections;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Welcome;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Patches
{
    // Coloco o atalho de configuração do Aqua na aba de idioma do menu principal.
    [HarmonyPatch(typeof(SettingsMenu), nameof(SettingsMenu.SelectTab), new[] { typeof(Setting.SettingCategory) })]
    internal static class LanguageSettingsButtonPatch
    {
        private const string Shortcut = "PT-BR Configure";

        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void AddShortcut(SettingsMenu __instance, Setting.SettingCategory __0)
        {
            if (__0 != Setting.SettingCategory.Language || __instance.content == null) return;
            try
            {
                var menu = UnityEngine.Object.FindObjectOfType<PreRunScript>();
                if (menu == null || menu.mainCanvas == null) return;
                foreach (var label in __instance.content.GetComponentsInChildren<TextMeshProUGUI>())
                {
                    if (!IsPortugueseRow(label.text)) continue;
                    Button row = label.GetComponentInParent<Button>();
                    if (row == null || row.transform.Find(Shortcut) != null) continue;
                    AddButton(__instance, menu, row, label);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PTBR] Language shortcut unavailable. " + ex.Message);
            }
        }

        internal static bool IsPortugueseRow(string? text) =>
            text?.IndexOf("(" + LocaleIdentity.Id + ")", StringComparison.OrdinalIgnoreCase) >= 0;

        private static void AddButton(SettingsMenu settings, PreRunScript menu, Button row, TMP_Text source)
        {
            var root = new GameObject(Shortcut, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)root.transform;
            rect.SetParent(row.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-12f, 0f);
            rect.sizeDelta = new Vector2(186f, 44f);

            var button = root.GetComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            var inner = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Fill(inner.rectTransform, rect, 2f);
            inner.color = Color.black;
            inner.raycastTarget = false;

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            Fill(label.rectTransform, rect, 3f);
            label.font = source.font;
            label.fontSharedMaterial = source.fontSharedMaterial;
            label.fontSize = source.fontSize;
            label.fontSizeMax = source.fontSize;
            label.fontSizeMin = 13f;
            label.enableAutoSizing = true;
            label.enableWordWrapping = false;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = ExternalLocalization.Get("aqua.settings.configure", "Configure");

            // Só encurto o espaço do nome se ele for cobrir o botão.
            float width = ((RectTransform)row.transform).rect.width;
            if (width > 210f && source.preferredWidth > width - 412f)
            {
                var margin = source.margin;
                margin.z = 206f;
                source.margin = margin;
                source.fontSizeMax = source.fontSize;
                source.fontSizeMin = 13f;
                source.enableAutoSizing = true;
            }
            button.onClick.AddListener(() =>
            {
                if (menu == null || settings == null || AquaWelcomeController.IsOpen) return;
                settings.Close();
                menu.StartCoroutine(OpenAfterClose(menu));
            });
        }

        private static IEnumerator OpenAfterClose(PreRunScript menu)
        {
            // O jogo só remove a janela de idioma no fim do quadro.
            yield return null;
            if (menu != null && SettingsMenu.instance == null)
                AquaWelcomeController.OpenManually(menu, settings: true);
        }

        private static void Fill(RectTransform rect, Transform parent, float inset)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -rect.offsetMin;
        }
    }
}
