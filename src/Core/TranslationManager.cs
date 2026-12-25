using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using CasualtiesUnknownPTBR.Adapters;
using Newtonsoft.Json;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Leio os arquivos de tradução uma vez e aplico cada
    /// um quando o mod correspondente estiver carregado.
    /// </summary>
    internal sealed class TranslationManager
    {
        private const int SupportedSchemaVersion = 1;

        private readonly ManualLogSource _logger;
        private readonly string _modsDirectory;
        private readonly string _localeId;
        private readonly ModDetector _modDetector;
        private readonly TranslationRegistry _registry = new TranslationRegistry();
        private readonly Dictionary<string, ITranslationAdapter> _adapters;
        private Language? _lastLanguageInstance;

        public TranslationManager(ManualLogSource logger, string pluginDirectory, string localeId)
        {
            _logger = logger;
            _localeId = localeId;
            _modsDirectory = Path.Combine(pluginDirectory, "Translations", "pt-BR", "Mods");
            _modDetector = new ModDetector();

            ITranslationAdapter nativeLocaleAdapter = new NativeLocaleAdapter();
            _adapters = new Dictionary<string, ITranslationAdapter>(StringComparer.OrdinalIgnoreCase)
            {
                [nativeLocaleAdapter.Id] = nativeLocaleAdapter
            };
        }

        public int IndexedPackCount => _registry.Count;

        internal bool HasPack(string guid) => _registry.Contains(guid);

        /// <summary>
        /// O mod pode reescrever as chaves na mesma instância de Language.
        /// Nesse caso, reaplico só o arquivo dele.
        /// </summary>
        internal void ReapplyForMod(string targetGuid)
        {
            if (!LocaleIdentity.IsActive() || Locale.currentLang == null)
            {
                return;
            }

            _registry.Apply(_adapters, _modDetector, _logger, out _, targetGuid);
        }

        /// <summary>
        /// Aqui ainda pode faltar o Awake de outro plugin.
        /// Deixo a consulta ao Chainloader pra hora de aplicar.
        /// </summary>
        public void LoadPacks()
        {
            if (!Directory.Exists(_modsDirectory))
            {
                _logger.LogWarning($"[PTBR] Translation pack folder not found: {_modsDirectory}");
                return;
            }

            string[] files = Directory.GetFiles(_modsDirectory, "*.json", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                LoadPack(file);
            }
        }

        /// <summary>
        /// A troca de idioma cria outra instância.
        /// Comparar só o nome faria o Aqua pular a volta pro português.
        /// </summary>
        public void ApplyToCurrentLanguage()
        {
            if (!string.Equals(Locale.currentLangName, _localeId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Language? language = Locale.currentLang;
            if (language == null || ReferenceEquals(language, _lastLanguageInstance))
            {
                return;
            }

            int translatedEntries = _registry.Apply(
                _adapters,
                _modDetector,
                _logger,
                out int appliedPackCount);
            _lastLanguageInstance = language;
            _logger.LogInfo(
                $"[PTBR] Applied {translatedEntries} mod entries from {appliedPackCount} packs " +
                $"for {_localeId}. {_registry.Count} packs indexed.");
        }

        /// <summary>O nome do arquivo precisa bater com o GUID declarado dentro dele.</summary>
        private void LoadPack(string file)
        {
            try
            {
                string json = File.ReadAllText(file);
                TranslationPackDocument? document = JsonConvert.DeserializeObject<TranslationPackDocument>(json);
                if (document == null)
                {
                    throw new JsonException("JSON document was null");
                }

                string fileGuid = Path.GetFileNameWithoutExtension(file);
                if (document.SchemaVersion != SupportedSchemaVersion)
                {
                    _logger.LogWarning(
                        $"[PTBR] Skipped {file}. Unsupported schema version {document.SchemaVersion}.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(document.TargetGuid) ||
                    !string.Equals(fileGuid, document.TargetGuid, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        $"[PTBR] Skipped {file}. targetGuid must match the file name.");
                    return;
                }

                if (!_adapters.ContainsKey(document.Adapter))
                {
                    _logger.LogWarning(
                        $"[PTBR] Skipped {file}. Unknown adapter '{document.Adapter}'.");
                    return;
                }

                _registry.Add(document, file);
                _logger.LogInfo(
                    $"[PTBR] Indexed {Path.GetFileName(file)} for {document.TargetGuid}");
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    $"[PTBR] Invalid translation JSON {file}. " +
                    $"{exception.GetType().Name}: {exception.Message}");
            }
        }
    }
}
