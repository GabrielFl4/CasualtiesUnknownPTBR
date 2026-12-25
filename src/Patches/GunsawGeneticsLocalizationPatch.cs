using System;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// Uso as chaves do Localization.Get do Gunsaw.
    /// Se faltar uma tradução, deixo o próprio mod resolver.
    /// </summary>
    internal static class GunsawGeneticsLocalizationPatch
    {
        private const string DefaultLanguage = "en";
        private static MethodInfo? _loadLanguage;
        private static FieldInfo? _modLanguage;
        private static string _lastRequestedLanguage = DefaultLanguage;
        private static string _aquaNativeLanguage = LocaleIdentity.Id;

        internal static void ConfigureNativeLocale(
            MethodInfo loadLanguage,
            FieldInfo modLanguage,
            string detectedVersion)
        {
            _loadLanguage = loadLanguage;
            _modLanguage = modLanguage;
            _aquaNativeLanguage = NativeLanguageForVersion(detectedVersion);
            _lastRequestedLanguage = ReadConfiguredLanguage();
        }

        // A 1.9 removeu chaves e mudou mecânicas. A 1.8 precisa do arquivo antigo.
        internal static string NativeLanguageForVersion(string detectedVersion)
        {
            return CompatibilityVersionPolicy.TryParseNumericVersion(
                    detectedVersion, out Version? version, out _) &&
                version!.Major == 1 && version.Minor <= 8
                    ? LocaleIdentity.Id + "-1.8.0"
                    : LocaleIdentity.Id;
        }

        internal static void ClearNativeLocaleConfiguration()
        {
            _loadLanguage = null;
            _modLanguage = null;
            _lastRequestedLanguage = DefaultLanguage;
            _aquaNativeLanguage = LocaleIdentity.Id;
        }

        /// <summary>
        /// Redireciono só o argumento de LoadLanguage. Ao sair do Aqua, o seletor ainda tem o en, ru
        /// ou zh que o jogador escolheu.
        /// </summary>
        private static void UseAquaNativeLocale(ref string __0)
        {
            if (!string.IsNullOrWhiteSpace(__0) &&
                !string.Equals(__0, LocaleIdentity.Id, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(__0, LocaleIdentity.Id + "-1.8.0", StringComparison.OrdinalIgnoreCase))
            {
                _lastRequestedLanguage = __0;
            }

            if (LocaleIdentity.IsActive())
            {
                __0 = _aquaNativeLanguage;
            }
        }

        internal static void RefreshNativeLocaleForCurrentGameLocale()
        {
            if (_loadLanguage == null)
            {
                return;
            }

            string language = LocaleIdentity.IsActive()
                ? _aquaNativeLanguage
                : ReadConfiguredLanguage();
            try
            {
                _loadLanguage.Invoke(null, new object[] { language });
                Plugin.Log?.LogInfo(
                    $"[PTBR] Reloaded Gunsaw locale {language}. " +
                    $"Aqua active={LocaleIdentity.IsActive()}");
            }
            catch (Exception exception)
            {
                Exception cause = exception is TargetInvocationException invocation &&
                    invocation.InnerException != null
                        ? invocation.InnerException
                        : exception;
                Plugin.Log?.LogWarning(
                    "[PTBR] Could not reload the optional Gunsaw locale. " +
                    $"{cause.GetType().Name}: {cause.Message}");
            }
        }

        private static string ReadConfiguredLanguage()
        {
            try
            {
                object? configEntry = _modLanguage?.GetValue(null);
                PropertyInfo? valueProperty = configEntry?.GetType().GetProperty(
                    "Value",
                    BindingFlags.Instance | BindingFlags.Public);
                if (valueProperty?.GetValue(configEntry) is string configured &&
                    !string.IsNullOrWhiteSpace(configured))
                {
                    _lastRequestedLanguage = configured;
                }
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    "[PTBR] Could not read Gunsaw [Settings] Language. " +
                    $"Keeping {_lastRequestedLanguage}. {exception.GetType().Name}: {exception.Message}");
            }

            return string.IsNullOrWhiteSpace(_lastRequestedLanguage)
                ? DefaultLanguage
                : _lastRequestedLanguage;
        }

        private static bool UseAquaEntry(string key, ref string __result)
        {
            if (Gunsaw19LocalizationPatch.TryGetVersionedEntry(key, out __result))
            {
                return false;
            }
            string id = "mods.GunsawGenetics." + key;
            return !ExternalLocalization.TryGet(id, out __result);
        }
    }
}
