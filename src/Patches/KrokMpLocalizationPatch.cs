using System;
using System.Reflection;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>
    /// O KrokMP 4.0.1 embute os idiomas na DLL. Se faltar uma chave no Aqua, consulto só o inglês do
    /// próprio KrokMP.
    /// </summary>
    internal static class KrokMpLocalizationPatch
    {
        private const string NativePrefix = "krokosha_coop_";
        private static MethodInfo? _getEnglish;
        private static MethodInfo? _getOriginal;

        internal static void Configure(MethodInfo getEnglish, MethodInfo? getOriginal = null)
        {
            _getEnglish = getEnglish;
            _getOriginal = getOriginal;
        }

        internal static void ClearConfiguration()
        {
            _getEnglish = null;
            _getOriginal = null;
        }

        // Uso a posição porque a 4.0.1 mudou o nome do segundo parâmetro pra allow_null_result.
        private static bool UseAquaOrKrokEnglish(
            ref string __0,
            ref bool __1,
            ref string __result)
        {
            if (!LocaleIdentity.IsActive())
            {
                return true;
            }

            string nativeKey = __0 ?? string.Empty;
            if (nativeKey.StartsWith(NativePrefix, StringComparison.Ordinal))
            {
                nativeKey = nativeKey.Substring(NativePrefix.Length);
            }

            string id = "mods.KrokMP." + nativeKey;
            if (ExternalLocalization.TryGet(id, out string aqua))
            {
                __result = aqua;
                return false;
            }

            try
            {
                string? english = English(nativeKey);
                if (english != null)
                {
                    __result = english;
                    return false;
                }
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning(
                    $"[PTBR] KrokMP English fallback failed for '{nativeKey}'. {exception.Message}");
            }

            // Uma string vazia em inglês é válida. Se faltar a chave, respeito allow_null_result.
            __result = __1 ? null! : "ERROR_NO_LOCALE_" + Locale.currentLangName + "_" + NativePrefix + nativeKey;
            return false;
        }

        internal static string? English(string key) => _getEnglish?.Invoke(null, new object[] { key }) as string;
        private static void RememberEnglishResult(string __0, ref string __result)
        {
            if (__result == null || KrokMpText.HasExpression(__result)) return;
            string key = __0;
            __result = KrokMpText.Tag(__result, active => active ? Current(key) : English(key)!);
        }
        private static void RememberNativeResult(ref string __0, ref string __result)
        {
            if (__result == null || KrokMpText.HasExpression(__result)) return;
            string originalKey = __0 ?? string.Empty;
            string key = originalKey.StartsWith(NativePrefix, StringComparison.Ordinal) ? originalKey.Substring(NativePrefix.Length) : originalKey;
            if (English(key) == null) return;
            string saved = key;
            __result = KrokMpText.Tag(__result, active => active ? Current(saved) :
                LocaleIdentity.IsActive() ? English(saved)! : Current(saved));
        }
        internal static string Current(string key, bool allowNull = false)
        {
            if (LocaleIdentity.IsActive())
                return ExternalLocalization.TryGet("mods.KrokMP." + key, out string value) ? value :
                    English(key) ?? (allowNull ? null! : "ERROR_NO_LOCALE_" + Locale.currentLangName + "_" + NativePrefix + key);
            return _getOriginal?.Invoke(null, new object[] { key, allowNull }) as string ?? English(key)!;
        }
    }
}
