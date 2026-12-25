using System;
using System.Collections.Generic;
using System.Linq;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Compatibility
{
    internal enum CompatibilityIssueSeverity
    {
        UntestedVersion = 1,
        PartialSupport = 2,
        IntegrationFailure = 3,
    }

    internal enum GameVersionDifference { Older, Newer, Variant }

    // Cada linha compara a versão instalada do jogo ou de um mod com a que eu testei.
    internal sealed class CompatibilityWarningRow
    {
        public CompatibilityWarningRow(
            string modName,
            string detectedVersion,
            string expectedVersion,
            CompatibilityIssueSeverity severity,
            string reason,
            GameVersionDifference? gameVersion = null,
            string? modId = null)
        {
            ModName = modName ?? string.Empty;
            DetectedVersion = detectedVersion ?? string.Empty;
            ExpectedVersion = expectedVersion ?? string.Empty;
            Severity = severity;
            Reason = reason ?? string.Empty;
            GameVersion = gameVersion;
            Id = gameVersion.HasValue ? "game" : "mod/" + (modId ?? ModName).ToLowerInvariant();
        }

        public string Id { get; }

        public string ModName { get; }

        public string DetectedVersion { get; }

        public string ExpectedVersion { get; }

        public CompatibilityIssueSeverity Severity { get; }

        public string Reason { get; }

        public GameVersionDifference? GameVersion { get; }

        public bool IsBaseGame => GameVersion.HasValue;
    }

    /// <summary>
    /// O jogo aparece primeiro. Os mods seguem a gravidade do problema.
    /// </summary>
    internal static class CompatibilityWarningPolicy
    {
        public static IReadOnlyList<CompatibilityWarningRow> Sort(
            IEnumerable<CompatibilityWarningRow> rows)
        {
            return rows
                .OrderByDescending(row => row.IsBaseGame)
                .ThenByDescending(row => row.Severity)
                .ThenBy(row => row.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.DetectedVersion, StringComparer.Ordinal)
                .ToArray();
        }

        public static string VersionList(IEnumerable<CompatibilityWarningRow> rows)
        {
            // Traduzir o nome ou a explicação do problema não pode fazer o aviso voltar.
            return string.Join("\n", rows.Select(row =>
                Uri.EscapeDataString(row.Id) + "=" + Uri.EscapeDataString(InstalledVersion(row)))
                .Distinct(StringComparer.Ordinal).OrderBy(item => item, StringComparer.Ordinal));
        }

        private static string InstalledVersion(CompatibilityWarningRow row)
        {
            string version = row.DetectedVersion;
            if (row.IsBaseGame ||
                !CompatibilityVersionPolicy.TryParseNumericVersion(version, out var number, out bool qualified))
                return version;
            return number!.ToString() + (qualified ? version.Substring(version.IndexOfAny(new[] { '-', '+' })) : "");
        }
    }

    // Só o primeiro menu da sessão pode abrir o aviso, e só se a lista de versões mudou.
    internal sealed class CompatibilitySessionGate
    {
        private bool _checked;

        public bool TryReserve()
        {
            if (_checked) return false;
            _checked = true;
            return true;
        }

        public static bool NeedsNotice(string versions, string previous) =>
            versions.Length != 0 && !string.Equals(versions, previous, StringComparison.Ordinal);
    }

    // Enquanto outra janela cobre o menu, a contagem fica parada.
    internal static class CompatibilityWarningSchedule
    {
        public static float AdvancePostWelcomeDelay(
            float elapsed,
            float deltaTime,
            bool interfaceBlocked)
        {
            if (interfaceBlocked)
            {
                return elapsed;
            }

            return Math.Min(
                CompatibilityMetrics.CompatibilityDelayAfterWelcome,
                elapsed + Math.Max(0f, deltaTime));
        }

        public static bool DelayComplete(float elapsed)
        {
            return elapsed >= CompatibilityMetrics.CompatibilityDelayAfterWelcome;
        }
    }
}
