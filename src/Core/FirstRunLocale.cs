using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace CasualtiesUnknownPTBR.Core
{
    // Separo a escolha do idioma do marcador que identifica a primeira abertura desta instalação.
    internal interface ILocalePreferences
    {
        string GetString(string key);
        int GetInt(string key);
        void SetString(string key, string value);
        void SetInt(string key, int value);
        void DeleteKey(string key);
        void Save();
    }

    /// <summary>
    /// Tento ativar o Aqua uma vez por usuário e pasta do jogo. Atualizar a DLL ou rever as
    /// boas-vindas não reinicia essa escolha.
    /// </summary>
    internal sealed class FirstRunLocale
    {
        private readonly ILocalePreferences _preferences;
        private readonly Action<string> _info;
        private readonly Action<string> _warning;
        private readonly string _defaultLanguage;
        private readonly string _dataPath;
        private string? _manualChoice;
        private string? _lastFailure;
        private bool _firstAquaUnavailable;
        private readonly HashSet<string> _versionWarnings = new HashSet<string>(StringComparer.Ordinal);
        internal string MarkerKey { get; }
        internal bool Pending { get; private set; }
        internal string EffectiveId { get; private set; } = "EN";
        internal bool IsFallback { get; private set; }
        internal NativeLanguageRead? LastRead { get; private set; }
        internal bool RecoveredAqua => LastRead?.Ready == true &&
            string.Equals(EffectiveId, "EN", StringComparison.OrdinalIgnoreCase) &&
            (IsFallback ? string.Equals(_preferences.GetString("locale"), LocaleIdentity.Id, StringComparison.OrdinalIgnoreCase)
                : _firstAquaUnavailable);

        internal FirstRunLocale(string dataPath, ILocalePreferences preferences,
            Action<string> info, Action<string> warning, string defaultLanguage = "EN")
        {
            _preferences = preferences;
            _info = info;
            _warning = warning;
            _defaultLanguage = defaultLanguage;
            _dataPath = dataPath;
            MarkerKey = KeyForInstallation(dataPath);
        }

        internal static string KeyForInstallation(string dataPath)
        {
            string path = Path.GetFullPath(dataPath).TrimEnd(Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            if (Path.DirectorySeparatorChar == '\\') path = path.Replace('/', '\\').ToUpperInvariant();
            using (SHA256 sha = SHA256.Create())
                return Plugin.PluginGuid + ".locale-activated." +
                    BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path))).Replace("-", "");
        }

        internal Language? Prepare()
        {
            string requested = _preferences.GetString("locale");
            if (_preferences.GetInt(MarkerKey) != 1 &&
                (string.IsNullOrEmpty(requested) || NativeLanguageSchema.Read(_dataPath, requested).Ready))
            {
                NativeLanguageRead aqua = NativeLanguageSchema.Read(_dataPath, LocaleIdentity.Id);
                if (aqua.Ready)
                {
                    ReportVersionWarning(aqua);
                    _preferences.SetString("locale", LocaleIdentity.Id);
                    Pending = true;
                    _info("[PTBR][Locale] First activation prepared: " + LocaleIdentity.Id);
                }
                else
                {
                    _firstAquaUnavailable = true;
                    ReportFailure(aqua);
                }
            }
            return ResolveRequested();
        }

        internal Language? ResolveRequested()
        {
            string requested = _preferences.GetString("locale");
            string id = string.IsNullOrEmpty(requested) ? _defaultLanguage : requested;
            NativeLanguageRead selected = NativeLanguageSchema.Read(_dataPath, id);
            IsFallback = !selected.Ready;
            if (!selected.Ready)
            {
                ReportFailure(selected);
                selected = NativeLanguageSchema.Read(_dataPath, "EN");
                if (!selected.Ready) ReportFailure(selected);
            }
            LastRead = selected;
            ReportVersionWarning(selected);
            EffectiveId = selected.Id;
            return selected.Language;
        }

        private void ReportFailure(NativeLanguageRead read)
        {
            string failure = read.Id + ": " + read.Status + ": " + read.Detail;
            if (_lastFailure != failure)
            {
                _lastFailure = failure;
                _warning("[PTBR][Locale] " + failure + "; original preference preserved; only a validated fallback may run");
            }
        }

        private void ReportVersionWarning(NativeLanguageRead read)
        {
            if (read.Ready && !string.IsNullOrEmpty(read.VersionWarning) && _versionWarnings.Add(read.Id + ": " + read.VersionWarning))
                _warning("[PTBR][Locale] " + read.Id + ": " + read.VersionWarning);
        }

        internal bool TryBeginManualChoice(string id)
        {
            NativeLanguageRead read = NativeLanguageSchema.Read(_dataPath, id);
            if (!read.Ready) { ReportFailure(read); return false; }
            ReportVersionWarning(read);
            _manualChoice = id;
            _firstAquaUnavailable = false;
            return true;
        }

        internal void Complete(string activeId, Language? language)
        {
            if (!Pending && _manualChoice == null) return;
            string expected = _manualChoice ?? LocaleIdentity.Id;
            if (IsFallback || !string.Equals(activeId, expected, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(_preferences.GetString("locale"), expected, StringComparison.OrdinalIgnoreCase) || !IsUsable(language))
            {
                _warning("[PTBR][Locale] Activation not confirmed; will retry next startup");
                return;
            }
            PersistCompletion("[PTBR][Locale] Valid language choice confirmed and saved: " + activeId);
        }

        internal void RememberManualChoice()
        {
            TryBeginManualChoice(_preferences.GetString("locale"));
        }

        private void PersistCompletion(string message)
        {
            bool previouslyComplete = _preferences.GetInt(MarkerKey) == 1;
            try
            {
                _preferences.SetInt(MarkerKey, 1);
                _preferences.Save();
                Pending = false;
                _manualChoice = null;
                _info(message);
            }
            catch (Exception exception)
            {
                // Se o Save falhou, retiro a marca nova. A Unity ainda pode salvar o que ficou na
                // memória ao sair.
                if (!previouslyComplete) _preferences.DeleteKey(MarkerKey);
                _warning("[PTBR][Locale] Could not persist activation: " + exception.Message);
            }
        }

        internal static bool IsUsable(Language? language) => NativeLanguageSchema.IsUsable(language);
    }
}
