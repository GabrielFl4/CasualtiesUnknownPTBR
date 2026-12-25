using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Carrega os textos que as telas montam sem passar pelo Locale do jogo.</summary>
    internal sealed class ExternalLocalizationCatalog
    {
        private readonly Dictionary<string, string> _entries =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Action<string>? _warning;

        public ExternalLocalizationCatalog(Action<string>? warning = null)
        {
            _warning = warning;
        }

        public int Count => _entries.Count;

        public IEnumerable<string> Values => _entries.Values;

        /// <summary>Se dois arquivos definirem o mesmo ID, vale o primeiro em ordem alfabética.</summary>
        public void LoadDirectory(string rootDirectory, Func<string, bool>? includeFile = null)
        {
            _entries.Clear();
            if (!Directory.Exists(rootDirectory))
            {
                _warning?.Invoke($"External catalog folder not found: {rootDirectory}");
                return;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(rootDirectory, "*.json", SearchOption.AllDirectories);
            }
            catch (Exception exception) when (exception is IOException ||
                                              exception is UnauthorizedAccessException)
            {
                _warning?.Invoke(
                    $"Could not scan external catalog folder {rootDirectory}. " +
                    $"{exception.GetType().Name}: {exception.Message}");
                return;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                if (includeFile != null && !includeFile(file)) continue;
                LoadFile(file);
            }
        }

        public bool TryGet(string id, out string value)
        {
            if (!string.IsNullOrWhiteSpace(id) &&
                _entries.TryGetValue(id, out string? translated) &&
                !string.IsNullOrWhiteSpace(translated))
            {
                value = translated;
                return true;
            }

            value = string.Empty;
            return false;
        }

        public string Get(bool localeActive, string id, string fallback)
        {
            return localeActive && TryGet(id, out string translated)
                ? translated
                : fallback ?? string.Empty;
        }

        /// <summary>
        /// Se os marcadores da tradução estiverem errados, tento formatar o original. Se ele falhar,
        /// devolvo o texto como veio.
        /// </summary>
        public string Format(bool localeActive, string id, string fallback, params object[] args)
        {
            string selected = Get(localeActive, id, fallback);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, selected, args ?? Array.Empty<object>());
            }
            catch (FormatException exception)
            {
                _warning?.Invoke($"Invalid format for '{id}'. Using English fallback. {exception.Message}");
                try
                {
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        fallback ?? string.Empty,
                        args ?? Array.Empty<object>());
                }
                catch (FormatException)
                {
                    return fallback ?? string.Empty;
                }
            }
        }

        private void LoadFile(string file)
        {
            try
            {
                string json = File.ReadAllText(file);
                Dictionary<string, string>? document =
                    JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                if (document == null)
                {
                    throw new JsonException("JSON document was null");
                }

                foreach (KeyValuePair<string, string> entry in document)
                {
                    // O KrokMP deixa alguns títulos e dicas vazios de propósito.
                    // O GetEN já devolve o valor certo.
                    if (entry.Value == string.Empty && entry.Key.StartsWith("mods.KrokMP.", StringComparison.Ordinal) &&
                        Path.GetFileName(file) == "lang.json" && new DirectoryInfo(Path.GetDirectoryName(file)!).Name == "KrokMP") continue;
                    if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Value))
                    {
                        _warning?.Invoke($"Skipped empty external entry '{entry.Key}' in {file}");
                        continue;
                    }

                    if (_entries.ContainsKey(entry.Key))
                    {
                        _warning?.Invoke($"Skipped duplicate external ID '{entry.Key}' in {file}");
                        continue;
                    }

                    _entries.Add(entry.Key, entry.Value);
                }
            }
            catch (Exception exception) when (exception is IOException ||
                                              exception is UnauthorizedAccessException ||
                                              exception is JsonException)
            {
                _warning?.Invoke(
                    $"Invalid external catalog {file}. " +
                    $"{exception.GetType().Name}: {exception.Message}");
            }
        }
    }
}
