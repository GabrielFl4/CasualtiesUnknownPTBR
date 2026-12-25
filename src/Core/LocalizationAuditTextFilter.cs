using System;
using System.Text.RegularExpressions;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Só descarto o que reconheço como ruído.
    /// Até uma palavra solta pode ser uma opção que ficou em inglês.
    /// </summary>
    internal static class LocalizationAuditTextFilter
    {
        private static readonly Regex RichText = new Regex("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex PureMetric = new Regex(
            @"^[\s\d.,:;+#%°'\-\/\\|xXmMlLgGkKuUsSyY]+$",
            RegexOptions.Compiled);
        private static readonly Regex AssetOrUrl = new Regex(
            @"^(?:https?://|[A-Za-z0-9_.-]+[\\/])[A-Za-z0-9_./\\ -]+$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static bool ShouldRecord(bool auditEnabled, string? text)
        {
            if (!auditEnabled || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string visible = RichText.Replace(text, string.Empty)
                .Replace("\u200B", string.Empty)
                .Trim();
            return visible.Length > 0 &&
                !PureMetric.IsMatch(visible) &&
                !AssetOrUrl.IsMatch(visible);
        }

        public static string NormalizeForDeduplication(string text)
        {
            string visible = RichText.Replace(text ?? string.Empty, string.Empty);
            visible = Regex.Replace(visible, @"\d+(?:[.,]\d+)?", "#");
            return Regex.Replace(visible, @"\s+", " ").Trim();
        }
    }
}
