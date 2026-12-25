using System;
using System.Collections.Generic;
using System.IO;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Fora do Aqua, os patches recebem o texto que o próprio jogo passou.</summary>
    internal static class ExternalLocalization
    {
        private static ExternalLocalizationCatalog _englishCatalog = new ExternalLocalizationCatalog();
        private static ExternalLocalizationCatalog _aquaCatalog = new ExternalLocalizationCatalog();

        public static int Count => _aquaCatalog.Count;

        public static int EnglishCount => _englishCatalog.Count;

        public static IEnumerable<string> KnownTranslations => _aquaCatalog.Values;

        public static void Initialize(string pluginDirectory)
        {
            Action<string> warning = message => Plugin.Log?.LogWarning($"[PTBR] {message}");
            _englishCatalog = new ExternalLocalizationCatalog(warning);
            _aquaCatalog = new ExternalLocalizationCatalog(warning);
            string englishRoot = Path.Combine(pluginDirectory, "Translations", "en");
            string aquaRoot = Path.Combine(pluginDirectory, "Translations", LocaleIdentity.Id);
            _englishCatalog.LoadDirectory(englishRoot,
                file => Plugin.OptionalIntegrationsEnabled || IsVanillaCatalog(englishRoot, file));
            _aquaCatalog.LoadDirectory(aquaRoot,
                file => Plugin.OptionalIntegrationsEnabled || IsVanillaCatalog(aquaRoot, file));
        }

        internal static bool IsVanillaCatalog(string root, string file)
        {
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Equals("Discord/hardcoded.json", StringComparison.OrdinalIgnoreCase)) return true;
            return relative.Split('/').Length == 2 &&
                (relative.StartsWith("BaseGame/", StringComparison.OrdinalIgnoreCase) ||
                 relative.StartsWith("Aqua/", StringComparison.OrdinalIgnoreCase));
        }

        public static string Get(string id, string fallback)
        {
            string english = _englishCatalog.Get(true, id, fallback);
            return _aquaCatalog.Get(LocaleIdentity.IsActive(), id, english);
        }

        public static string Format(string id, string fallback, params object[] args)
        {
            string english = _englishCatalog.Get(true, id, fallback);
            return _aquaCatalog.Format(LocaleIdentity.IsActive(), id, english, args);
        }

        public static bool TryGet(string id, out string value)
        {
            if (!LocaleIdentity.IsActive())
            {
                value = string.Empty;
                return false;
            }

            return _aquaCatalog.TryGet(id, out value);
        }
    }
}
