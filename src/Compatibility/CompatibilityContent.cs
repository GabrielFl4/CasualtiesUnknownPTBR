using CasualtiesUnknownPTBR.Core;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Compatibility
{
    /// <summary>Reúne os textos do aviso e as cores que distinguem as versões na tabela.</summary>
    internal static class CompatibilityContent
    {
        public const string WarningAsset = "warning.png";
        public const string ContactUsername = "gabrielfl4";

        public static string Title => T(
            "aqua.compatibility.title",
            "Untested versions");

        public static string TitleFor(System.Collections.Generic.IReadOnlyList<CompatibilityWarningRow> rows) =>
            rows.Count > 1 ? Title : Untested;

        public static string GameHeader => T("aqua.compatibility.game.header", "GAME");

        public static string ModsHeader => T("aqua.compatibility.mods.header", "MODS");

        public static string ModsSummary => T("aqua.compatibility.mods.summary",
            "Unexpected versions were found in your installation.");

        public static string GameSummary(GameVersionDifference difference) =>
            difference == GameVersionDifference.Older
                ? T("aqua.compatibility.game.older", "Your game is older than the version tested with the translation")
                : difference == GameVersionDifference.Newer
                    ? T("aqua.compatibility.game.newer", "Your game is newer than the version tested with the translation")
                    : T("aqua.compatibility.game.variant", "This edition of the game differs from the version tested with the translation");

        public static string InstalledHeader => T("aqua.compatibility.game.installed", "INSTALLED");

        public static string TestedHeader => T("aqua.compatibility.game.tested", "TESTED");

        public static string Message => T(
            "aqua.compatibility.message",
            "Continue if you must, but know that dragons dwell ahead.");

        public static string ContactPrefix => T(
            "aqua.compatibility.contactPrefix",
            "Questions? Contact");

        public static string ContactUser => T(
            "aqua.compatibility.contactUser",
            ContactUsername);

        public static string ContactSuffix => T(
            "aqua.compatibility.contactSuffix",
            "in the Brazilian community on Discord.");

        public static string Copied => T(
            "aqua.compatibility.copied",
            "Text copied!");

        public static string Continue => T(
            "aqua.compatibility.continue",
            "Continue");

        public static string Footer => T(
            "aqua.compatibility.footer",
            "Hm... something is wrong...");

        public static string Untested => T(
            "aqua.compatibility.status.untested",
            "Untested version");

        public static string Partial => T(
            "aqua.compatibility.status.partial",
            "Partial support");

        public static string Unavailable => T(
            "aqua.compatibility.status.unavailable",
            "Integration unavailable");

        public static string MissingCapability => T(
            "aqua.compatibility.status.missingCapability",
            "Missing capability");

        public static readonly Color UserBlue = Hex("2F8FD8");
        public static readonly Color UserBlueBright = Hex("74D9FF");
        public static readonly Color UserSparkle = Hex("B5ECFF");
        public static readonly Color ExpectedVersion = Hex("72DC91");

        private static string T(string id, string fallback)
        {
            return ExternalLocalization.Get(id, fallback);
        }

        private static Color Hex(string rgb)
        {
            return ColorUtility.TryParseHtmlString("#" + rgb, out Color color)
                ? color
                : Color.white;
        }
    }
}
