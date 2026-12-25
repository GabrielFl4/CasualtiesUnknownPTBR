using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx.Logging;
using CasualtiesUnknownPTBR.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CasualtiesUnknownPTBR.Audit
{
    /// <summary>
    /// Com FontDiagnostics ligado, registro a fonte de
    /// cada texto e as alternativas disponíveis na cena.
    /// </summary>
    internal sealed class FontDiagnosticsService : MonoBehaviour
    {
        private static readonly string[] RelevantPathTokens =
        {
            "EndScreen",
            "WoundView",
            "UNI-HEALTH",
            "SpeciesPicker",
            "Species",
            "CustomSpecies",
            "Terminal",
            "Genetic",
            "ClickableText",
            "ScrollableText",
            "SurvivorNote",
            "EPda",
            "PDA",
        };

        private readonly HashSet<string> _seenComponents =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<int> _seenFonts = new HashSet<int>();
        private StreamWriter? _writer;
        private ManualLogSource? _logger;

        public static bool Enabled { get; private set; }

        public static void Attach(
            GameObject owner,
            string pluginDirectory,
            bool enabled,
            ManualLogSource logger)
        {
            Enabled = enabled;
            if (!enabled)
            {
                return;
            }

            FontDiagnosticsService service = owner.AddComponent<FontDiagnosticsService>();
            service.Initialize(pluginDirectory, logger);
        }

        private void Initialize(string pluginDirectory, ManualLogSource logger)
        {
            _logger = logger;
            try
            {
                string outputDirectory = Path.Combine(pluginDirectory, "FontDiagnostics");
                Directory.CreateDirectory(outputDirectory);
                string outputPath = Path.Combine(
                    outputDirectory,
                    $"font-audit-{DateTime.Now:yyyyMMdd-HHmmss}.tsv");
                _writer = new StreamWriter(outputPath, false, new UTF8Encoding(false));
                _writer.WriteLine(
                    "kind\ttimestamp\tscene\thierarchy\ttext\tfont\tmaterial\tfallbacks\t" +
                    "fontSize\tautoSize\tfontSizeMin\tfontSizeMax\toverflow\twordWrap\t" +
                    "rectWidth\trectHeight\tpreferredWidth\tpreferredHeight\tcoveragePtBr\t" +
                    "missingCharacters\tatlasCount\tatlasWidth\tatlasHeight\tpointSize\t" +
                    "lineHeight\tsourceFontFile\tatlasPopulationMode\thideFlags\torigin");
                _writer.Flush();
                logger.LogInfo($"[PTBR] Font diagnostics started: {outputPath}");
                StartCoroutine(ScanLoop());
            }
            catch (Exception exception)
            {
                Enabled = false;
                logger.LogError($"[PTBR] Could not start font diagnostics: {exception.Message}");
            }
        }

        private IEnumerator ScanLoop()
        {
            yield return null;
            while (Enabled)
            {
                ScanCandidates();
                ScanComponents();
                _writer?.Flush();
                yield return new WaitForSecondsRealtime(3f);
            }
        }

        private void ScanCandidates()
        {
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font == null || !_seenFonts.Add(font.GetInstanceID()))
                {
                    continue;
                }

                WriteFontRow("candidate", string.Empty, string.Empty, string.Empty, font, null);
            }
        }

        private void ScanComponents()
        {
            foreach (TMP_Text label in Resources.FindObjectsOfTypeAll<TMP_Text>())
            {
                if (label == null || label.gameObject == null)
                {
                    continue;
                }

                Scene scene = label.gameObject.scene;
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    continue;
                }

                string hierarchy = BuildHierarchy(label.transform);
                string text = label.text ?? string.Empty;
                if (!IsRelevant(hierarchy, text, label.font?.name))
                {
                    continue;
                }

                string signature = scene.name + "|" + hierarchy + "|" +
                    (label.font?.name ?? string.Empty) + "|" + (label.text ?? string.Empty);
                if (_seenComponents.Add(signature))
                {
                    WriteFontRow("component", scene.name, hierarchy, text, label.font, label);
                }
            }
        }

        private void WriteFontRow(
            string kind,
            string scene,
            string hierarchy,
            string text,
            TMP_FontAsset? font,
            TMP_Text? label)
        {
            string fallbacks = font?.fallbackFontAssetTable == null
                ? string.Empty
                : string.Join(", ", font.fallbackFontAssetTable
                    .Where(item => item != null)
                    .Select(item => item.name));
            string missing = PixelFontResolver.MissingCharacters(font);
            Rect rect = label?.rectTransform.rect ?? default;
            _writer?.WriteLine(string.Join(
                "\t",
                Escape(kind),
                DateTime.Now.ToString("O"),
                Escape(scene),
                Escape(hierarchy),
                Escape(text),
                Escape(font?.name ?? string.Empty),
                Escape(label?.fontSharedMaterial?.name ?? font?.material?.name ?? string.Empty),
                Escape(fallbacks),
                Number(label?.fontSize),
                label?.enableAutoSizing.ToString() ?? string.Empty,
                Number(label?.fontSizeMin),
                Number(label?.fontSizeMax),
                label?.overflowMode.ToString() ?? string.Empty,
                label?.enableWordWrapping.ToString() ?? string.Empty,
                Number(label == null ? null : rect.width),
                Number(label == null ? null : rect.height),
                Number(label?.preferredWidth),
                Number(label?.preferredHeight),
                PixelFontResolver.HasCompleteCoverage(font),
                Escape(missing),
                font?.atlasTextures?.Length.ToString() ?? string.Empty,
                font?.atlasWidth.ToString() ?? string.Empty,
                font?.atlasHeight.ToString() ?? string.Empty,
                font?.faceInfo.pointSize.ToString() ?? string.Empty,
                Number(font?.faceInfo.lineHeight),
                Escape(font?.sourceFontFile?.name ?? string.Empty),
                font?.atlasPopulationMode.ToString() ?? string.Empty,
                font?.hideFlags.ToString() ?? string.Empty,
                label == null
                    ? "runtime asset enumerado por Resources.FindObjectsOfTypeAll"
                    : "runtime component; hierarchy identifica a tela consumidora"));
        }

        private static bool IsRelevant(string hierarchy, string text, string? fontName)
        {
            foreach (string token in RelevantPathTokens)
            {
                if (hierarchy.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (text ?? string.Empty).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return !string.IsNullOrEmpty(fontName) &&
                (fontName.StartsWith("Retro Gaming", StringComparison.Ordinal) ||
                 string.Equals(fontName, "RGExtended", StringComparison.Ordinal) ||
                 PixelFontResolver.IsProtectedAuthorialFont(fontName));
        }

        private static string BuildHierarchy(Transform transform)
        {
            var parts = new List<string>();
            Transform? current = transform;
            while (current != null)
            {
                parts.Add($"{current.name}[{current.GetSiblingIndex()}]");
                current = current.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static string Number(float? value)
        {
            return value?.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static string Escape(string? value)
        {
            return (value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\t", "\\t")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private void OnDestroy()
        {
            Enabled = false;
            _writer?.Dispose();
            _writer = null;
            _logger = null;
        }
    }
}
