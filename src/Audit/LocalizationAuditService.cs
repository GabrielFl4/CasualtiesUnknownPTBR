using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using CasualtiesUnknownPTBR.Core;
using CasualtiesUnknownPTBR.Patches;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CasualtiesUnknownPTBR.Audit
{
    /// <summary>
    /// Com LocalizationAudit ligado, leio os textos da cena
    /// a cada segundo, inclusive os de objetos inativos.
    /// </summary>
    internal sealed class LocalizationAuditService : MonoBehaviour
    {
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _knownTranslations = new HashSet<string>(StringComparer.Ordinal);
        private ManualLogSource? _logger;
        private StreamWriter? _writer;
        private bool _enabled;

        public static void Attach(
            GameObject owner,
            string pluginDirectory,
            bool enabled,
            ManualLogSource logger)
        {
            if (!enabled)
            {
                return;
            }

            LocalizationAuditService service = owner.AddComponent<LocalizationAuditService>();
            service.Initialize(pluginDirectory, logger);
        }

        private void Initialize(string pluginDirectory, ManualLogSource logger)
        {
            _logger = logger;
            _enabled = true;
            foreach (string translated in ExternalLocalization.KnownTranslations)
            {
                _knownTranslations.Add(translated);
            }
            LoadKnownNativeLocale();

            try
            {
                string outputDirectory = Path.Combine(pluginDirectory, "LocalizationAudit");
                Directory.CreateDirectory(outputDirectory);
                string outputPath = Path.Combine(
                    outputDirectory,
                    $"audit-{DateTime.Now:yyyyMMdd-HHmmss}.tsv");
                _writer = new StreamWriter(outputPath, false, new UTF8Encoding(false));
                _writer.WriteLine(
                    "timestamp\tscene\thierarchy\tcomponent\tactiveSelf\tactiveInHierarchy\tenabled\ttext\towner\tproducer");
                _writer.Flush();
                logger.LogInfo($"[PTBR] Localization audit started: {outputPath}");
                StartCoroutine(ScanLoop());
            }
            catch (Exception exception)
            {
                _enabled = false;
                logger.LogError($"[PTBR] Could not start localization audit: {exception.Message}");
            }
        }

        private void LoadKnownNativeLocale()
        {
            try
            {
                string path = Path.Combine(
                    Paths.GameRootPath,
                    "CasualtiesUnknown_Data",
                    "Lang",
                    LocaleIdentity.Id + ".json");
                if (File.Exists(path))
                {
                    AddStringLeaves(JToken.Parse(File.ReadAllText(path)));
                }
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(
                    $"[PTBR] Could not index the Aqua locale for localization audit: {exception.Message}");
            }
        }

        private void AddStringLeaves(JToken token)
        {
            if (token.Type == JTokenType.String)
            {
                string? value = token.Value<string>();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    _knownTranslations.Add(value);
                }
                return;
            }

            foreach (JToken child in token.Children())
            {
                AddStringLeaves(child);
            }
        }

        private IEnumerator ScanLoop()
        {
            yield return null;
            while (_enabled)
            {
                ScanAllLoadedScenes();
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        private void ScanAllLoadedScenes()
        {
            try
            {
                foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
                {
                    ProducerUiBindings.TryGetAuditOwner(text, out string owner, out string producer, out bool alreadyTranslated);
                    // O horário do save e a versão mudam.
                    // O texto pronto nunca vai bater com o modelo do catálogo.
                    if (!alreadyTranslated) Record(text.gameObject, text.GetType().Name, text.enabled, text.text, owner, producer);
                }

                foreach (Text text in Resources.FindObjectsOfTypeAll<Text>())
                {
                    Record(text.gameObject, text.GetType().Name, text.enabled, text.text);
                }

                _writer?.Flush();
            }
            catch (Exception exception)
            {
                _logger?.LogWarning($"[PTBR] Localization audit scan failed: {exception.Message}");
            }
        }

        private void Record(GameObject gameObject, string componentType, bool componentEnabled, string text, string owner = "", string producer = "")
        {
            Scene scene = gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded ||
                !LocalizationAuditTextFilter.ShouldRecord(_enabled, text) ||
                _knownTranslations.Contains(text))
            {
                return;
            }

            string hierarchy = BuildHierarchy(gameObject.transform);
            string normalized = LocalizationAuditTextFilter.NormalizeForDeduplication(text);
            string signature = string.Join(
                "|",
                scene.name,
                hierarchy,
                componentType,
                owner,
                producer,
                normalized,
                gameObject.activeSelf,
                gameObject.activeInHierarchy);
            if (!_seen.Add(signature))
            {
                return;
            }

            _writer?.WriteLine(string.Join(
                "\t",
                DateTime.Now.ToString("O"),
                Escape(scene.name),
                Escape(hierarchy),
                Escape(componentType),
                gameObject.activeSelf,
                gameObject.activeInHierarchy,
                componentEnabled,
                Escape(text),
                Escape(owner),
                Escape(producer)));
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

        private static string Escape(string value)
        {
            return (value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\t", "\\t")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private void OnDestroy()
        {
            _enabled = false;
            _writer?.Dispose();
            _writer = null;
        }
    }
}
