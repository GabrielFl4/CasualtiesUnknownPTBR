using System;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>O nome do arquivo do Aqua também é o identificador que o Locale usa.</summary>
    internal static class LocaleIdentity
    {
        public const string Id = "pt-BR-Aqua";

        public static bool IsActive()
        {
            return string.Equals(Locale.currentLangName, Id, StringComparison.OrdinalIgnoreCase);
        }
    }
}
