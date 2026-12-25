using System;
using System.Text.RegularExpressions;
using CasualtiesUnknownPTBR.Compatibility;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Core
{
    // Comparo a versão que o jogo informa com a da compilação. Se não der pra ler a versão, só
    // registro no log.
    internal static class GameRuntimeProfile
    {
        private static CompatibilityWarningRow? _pending;
        internal static CompatibilityWarningRow? Warning => LocaleIdentity.IsActive() ? _pending : null;

        internal static void Report(Action<string> info)
        {
            _pending = CheckVersion(Application.version, info);
        }

        internal static CompatibilityWarningRow? CheckVersion(string? version, Action<string> info)
        {
            string expected = BuiltGameProfile.GameRelease;
            string input = (version ?? string.Empty).Trim();
            var match = Regex.Match(input, @"\A(?:[vV]\.?\s*)?([0-9]+(?:\.[0-9]+){1,3})(-[a-zA-Z0-9._-]+)?(?:\+[a-zA-Z0-9._-]+)?\z");
            if (!match.Success || !Version.TryParse(match.Groups[1].Value, out var parsed))
            {
                info("[PTBR][Game] Detected=unknown Target=" + expected + " raw=" +
                    input.Replace('\r', ' ').Replace('\n', ' '));
                return null;
            }

            // Ignoro a revisão zero e os metadados. Mantenho sufixos como -beta.
            var number = Normalize(parsed);
            string detected = number + match.Groups[2].Value;
            int comparison = number.CompareTo(Normalize(Version.Parse(expected)));
            string diagnostic = "[PTBR][Game] Detected=" + detected + " Target=" + expected;
            if (comparison == 0 && !match.Groups[2].Success)
            {
                info(diagnostic + " status=matched");
                return null;
            }

            var difference = comparison < 0 ? GameVersionDifference.Older :
                comparison > 0 ? GameVersionDifference.Newer : GameVersionDifference.Variant;
            info(diagnostic + " status=" + difference);
            return new CompatibilityWarningRow("Casualties: Unknown", detected, expected,
                CompatibilityIssueSeverity.UntestedVersion, difference.ToString(), difference);
        }

        private static Version Normalize(Version value) => value.Revision > 0
            ? value : new Version(value.Major, value.Minor, Math.Max(0, value.Build));
    }
}
