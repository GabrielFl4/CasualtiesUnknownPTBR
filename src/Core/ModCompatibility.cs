using System;
using System.Collections.Generic;
using System.Linq;

namespace CasualtiesUnknownPTBR.Core
{
    internal enum ModCompatibilityStatus
    {
        Absent,
        Compatible,
        CompatibleUntestedVersion,
        PartiallyCompatible,
        MissingCapability,
        Unsupported,
        IntegrationFailed,
    }

    internal enum CompatibilityVersionStatus
    {
        Expected,
        Untested,
        Unknown,
    }

    internal enum CompatibilityModuleStatus
    {
        Installed,
        PackAvailable,
        MissingCapability,
        IntegrationFailed,
    }

    internal enum CompatibilitySeverity
    {
        None,
        Notice,
        Warning,
        Error,
    }

    internal enum OptionalIntegrationKind
    {
        RuntimePatches,
        TranslationPackOnly,
    }

    internal enum CompatibilityWarningPolicy
    {
        MismatchOrIssue,
        IssueOnly,
        Never,
    }

    /// <summary>
    /// A versão indica o risco. O que decide se o módulo pode rodar é a API que o mod carregou.
    /// </summary>
    internal sealed class CompatibilityVersionResult
    {
        public CompatibilityVersionResult(
            string detectedVersion,
            string expectedVersion,
            CompatibilityVersionStatus status)
        {
            DetectedVersion = detectedVersion ?? string.Empty;
            ExpectedVersion = expectedVersion ?? string.Empty;
            Status = status;
        }

        public string DetectedVersion { get; }

        public string ExpectedVersion { get; }

        public CompatibilityVersionStatus Status { get; }
    }

    /// <summary>
    /// Trato 1.8 e 1.8.0 como a mesma versão.
    /// Versões com sufixo ou metadados ficam fora dessa equivalência.
    /// </summary>
    internal sealed class CompatibilityVersionPolicy
    {
        private readonly string[] _testedVersions;

        public CompatibilityVersionPolicy(string expectedVersion, params string[] testedVersions)
        {
            if (string.IsNullOrWhiteSpace(expectedVersion))
            {
                throw new ArgumentException("Expected version is required.", nameof(expectedVersion));
            }

            ExpectedVersion = expectedVersion.Trim();
            _testedVersions = (testedVersions == null || testedVersions.Length == 0
                    ? new[] { ExpectedVersion }
                    : testedVersions)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Select(item => item.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public string ExpectedVersion { get; }

        public IReadOnlyList<string> TestedVersions => _testedVersions;

        public CompatibilityVersionResult Evaluate(string? detectedVersion)
        {
            string detected = detectedVersion?.Trim() ?? string.Empty;
            if (!TryParseNumericVersion(detected, out Version? parsedDetected, out bool qualified))
            {
                return new CompatibilityVersionResult(
                    detected,
                    ExpectedVersion,
                    CompatibilityVersionStatus.Unknown);
            }

            if (!qualified)
            {
                foreach (string tested in _testedVersions)
                {
                    if (TryParseNumericVersion(tested, out Version? parsedTested, out bool testedQualified) &&
                        !testedQualified && parsedDetected == parsedTested)
                    {
                        return new CompatibilityVersionResult(
                            detected,
                            ExpectedVersion,
                            CompatibilityVersionStatus.Expected);
                    }
                }
            }

            return new CompatibilityVersionResult(
                detected,
                ExpectedVersion,
                CompatibilityVersionStatus.Untested);
        }

        internal static bool TryParseNumericVersion(
            string? value,
            out Version? version,
            out bool hasQualifier)
        {
            version = null;
            hasQualifier = false;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string text = value.Trim();
            if (text.Length > 1 && (text[0] == 'v' || text[0] == 'V'))
            {
                text = text.Substring(1);
            }

            int qualifierIndex = text.IndexOfAny(new[] { '-', '+' });
            if (qualifierIndex >= 0)
            {
                hasQualifier = true;
                text = text.Substring(0, qualifierIndex);
            }

            string[] components = text.Split('.');
            if (components.Length < 1 || components.Length > 4)
            {
                return false;
            }

            var numbers = new int[4];
            for (int index = 0; index < components.Length; index++)
            {
                if (!int.TryParse(components[index], out int number) || number < 0)
                {
                    return false;
                }
                numbers[index] = number;
            }

            version = new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
            return true;
        }
    }

    // Associa o GUID do BepInEx às versões que testei e aos módulos que posso instalar separadamente.
    internal sealed class SupportedModDescriptor
    {
        private readonly string[] _moduleIds;

        public SupportedModDescriptor(
            string guid,
            string displayName,
            CompatibilityVersionPolicy versionPolicy,
            OptionalIntegrationKind integrationKind,
            CompatibilityWarningPolicy warningPolicy,
            params string[] moduleIds)
        {
            Guid = string.IsNullOrWhiteSpace(guid)
                ? throw new ArgumentException("Plugin GUID is required.", nameof(guid))
                : guid;
            DisplayName = string.IsNullOrWhiteSpace(displayName)
                ? throw new ArgumentException("Display name is required.", nameof(displayName))
                : displayName;
            VersionPolicy = versionPolicy ?? throw new ArgumentNullException(nameof(versionPolicy));
            IntegrationKind = integrationKind;
            WarningPolicy = warningPolicy;
            _moduleIds = moduleIds?.Where(item => !string.IsNullOrWhiteSpace(item)).ToArray() ??
                Array.Empty<string>();
        }

        public string Guid { get; }

        public string DisplayName { get; }

        public CompatibilityVersionPolicy VersionPolicy { get; }

        public OptionalIntegrationKind IntegrationKind { get; }

        public CompatibilityWarningPolicy WarningPolicy { get; }

        public IReadOnlyList<string> ModuleIds => _moduleIds;
    }

    // Registro o que faltou em cada módulo pra explicar por que só parte da integração entrou.
    internal sealed class CompatibilityModuleResult
    {
        private readonly string[] _availableCapabilities;
        private readonly string[] _missingCapabilities;

        public CompatibilityModuleResult(
            string moduleId,
            string displayName,
            CompatibilityModuleStatus status,
            int installedPatchCount,
            IEnumerable<string>? availableCapabilities,
            IEnumerable<string>? missingCapabilities,
            string reason)
        {
            ModuleId = moduleId;
            DisplayName = displayName;
            Status = status;
            InstalledPatchCount = installedPatchCount;
            _availableCapabilities = Normalize(availableCapabilities);
            _missingCapabilities = Normalize(missingCapabilities);
            Reason = reason ?? string.Empty;
        }

        public string ModuleId { get; }

        public string DisplayName { get; }

        public CompatibilityModuleStatus Status { get; }

        public int InstalledPatchCount { get; }

        public IReadOnlyList<string> AvailableCapabilities => _availableCapabilities;

        public IReadOnlyList<string> MissingCapabilities => _missingCapabilities;

        public string Reason { get; }

        private static string[] Normalize(IEnumerable<string>? values)
        {
            return values?
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.Ordinal)
                .ToArray() ?? Array.Empty<string>();
        }
    }

    /// <summary>A tela lê o resultado da instalação sem ter que procurar as DLLs de novo.</summary>
    internal sealed class ModCompatibilitySnapshot
    {
        private readonly CompatibilityModuleResult[] _modules;
        private readonly string[] _availableCapabilities;
        private readonly string[] _missingCapabilities;

        public ModCompatibilitySnapshot(
            SupportedModDescriptor descriptor,
            bool isPresent,
            CompatibilityVersionResult version,
            ModCompatibilityStatus status,
            CompatibilitySeverity severity,
            IEnumerable<CompatibilityModuleResult>? modules,
            string reason)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            IsPresent = isPresent;
            Version = version ?? throw new ArgumentNullException(nameof(version));
            Status = status;
            Severity = severity;
            _modules = modules?.ToArray() ?? Array.Empty<CompatibilityModuleResult>();
            _availableCapabilities = _modules
                .SelectMany(item => item.AvailableCapabilities)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            _missingCapabilities = _modules
                .SelectMany(item => item.MissingCapabilities)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            Reason = reason ?? string.Empty;
        }

        public SupportedModDescriptor Descriptor { get; }

        public string Guid => Descriptor.Guid;

        public string DisplayName => Descriptor.DisplayName;

        public bool IsPresent { get; }

        public CompatibilityVersionResult Version { get; }

        public string DetectedVersion => Version.DetectedVersion;

        public string ExpectedVersion => Version.ExpectedVersion;

        public ModCompatibilityStatus Status { get; }

        public CompatibilitySeverity Severity { get; }

        public IReadOnlyList<CompatibilityModuleResult> Modules => _modules;

        public IReadOnlyList<string> AvailableCapabilities => _availableCapabilities;

        public IReadOnlyList<string> MissingCapabilities => _missingCapabilities;

        public string Reason { get; }

        public bool HasIssue => IsPresent && ShouldWarn(Descriptor.WarningPolicy, Status);

        public static ModCompatibilitySnapshot Absent(SupportedModDescriptor descriptor)
        {
            return new ModCompatibilitySnapshot(
                descriptor,
                isPresent: false,
                descriptor.VersionPolicy.Evaluate(null),
                ModCompatibilityStatus.Absent,
                CompatibilitySeverity.None,
                Array.Empty<CompatibilityModuleResult>(),
                string.Empty);
        }

        public static ModCompatibilitySnapshot Create(
            SupportedModDescriptor descriptor,
            string detectedVersion,
            IEnumerable<CompatibilityModuleResult> modules,
            string? integrationReason = null)
        {
            CompatibilityVersionResult version = descriptor.VersionPolicy.Evaluate(detectedVersion);
            CompatibilityModuleResult[] moduleArray = modules?.ToArray() ??
                Array.Empty<CompatibilityModuleResult>();

            CompatibilityModuleResult? failed = moduleArray.FirstOrDefault(
                item => item.Status == CompatibilityModuleStatus.IntegrationFailed);
            CompatibilityModuleResult? missing = moduleArray.FirstOrDefault(
                item => item.Status == CompatibilityModuleStatus.MissingCapability);

            ModCompatibilityStatus status;
            CompatibilitySeverity severity;
            string reason;
            if (failed != null)
            {
                status = ModCompatibilityStatus.IntegrationFailed;
                severity = CompatibilitySeverity.Error;
                reason = failed.Reason;
            }
            else if (missing != null)
            {
                bool anySupported = moduleArray.Any(item =>
                    item.Status == CompatibilityModuleStatus.Installed ||
                    item.Status == CompatibilityModuleStatus.PackAvailable);
                status = anySupported
                    ? ModCompatibilityStatus.PartiallyCompatible
                    : ModCompatibilityStatus.MissingCapability;
                severity = CompatibilitySeverity.Warning;
                reason = missing.Reason;
            }
            else if (version.Status != CompatibilityVersionStatus.Expected)
            {
                status = ModCompatibilityStatus.CompatibleUntestedVersion;
                severity = CompatibilitySeverity.Notice;
                reason = version.Status == CompatibilityVersionStatus.Unknown
                    ? "Version could not be parsed"
                    : $"Detected {version.DetectedVersion}, expected {version.ExpectedVersion}";
            }
            else
            {
                status = ModCompatibilityStatus.Compatible;
                severity = CompatibilitySeverity.None;
                reason = string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(integrationReason) &&
                status == ModCompatibilityStatus.Compatible)
            {
                status = ModCompatibilityStatus.IntegrationFailed;
                severity = CompatibilitySeverity.Error;
                reason = integrationReason!;
            }

            return new ModCompatibilitySnapshot(
                descriptor,
                isPresent: true,
                version,
                status,
                severity,
                moduleArray,
                reason);
        }

        private static bool ShouldWarn(
            CompatibilityWarningPolicy policy,
            ModCompatibilityStatus status)
        {
            if (policy == CompatibilityWarningPolicy.Never ||
                status == ModCompatibilityStatus.Absent ||
                status == ModCompatibilityStatus.Compatible)
            {
                return false;
            }

            if (policy == CompatibilityWarningPolicy.IssueOnly &&
                status == ModCompatibilityStatus.CompatibleUntestedVersion)
            {
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Publico a lista de uma vez. Se IsReady mudar antes disso, o aviso pode pular um mod.
    /// </summary>
    internal static class ModCompatibilityRegistry
    {
        private static readonly object Sync = new object();
        private static ModCompatibilitySnapshot[] _snapshots =
            Array.Empty<ModCompatibilitySnapshot>();
        private static ModCompatibilitySnapshot[] _issues =
            Array.Empty<ModCompatibilitySnapshot>();
        private static bool _isReady;

        public static bool IsReady
        {
            get
            {
                lock (Sync)
                {
                    return _isReady;
                }
            }
        }

        public static IReadOnlyList<ModCompatibilitySnapshot> Snapshots
        {
            get
            {
                lock (Sync)
                {
                    return _snapshots;
                }
            }
        }

        public static IReadOnlyList<ModCompatibilitySnapshot> Issues
        {
            get
            {
                lock (Sync)
                {
                    return _issues;
                }
            }
        }

        public static string IssueFingerprint
        {
            get
            {
                lock (Sync)
                {
                    return string.Join(
                        ";",
                        _issues.Select(item =>
                            item.Guid + "|" + item.DetectedVersion + "|" + item.Status + "|" +
                            string.Join(",", item.Modules.Select(module =>
                                module.ModuleId + ":" + module.Status))));
                }
            }
        }

        internal static void BeginEvaluation()
        {
            lock (Sync)
            {
                _snapshots = Array.Empty<ModCompatibilitySnapshot>();
                _issues = Array.Empty<ModCompatibilitySnapshot>();
                _isReady = false;
            }
        }

        internal static void Publish(IEnumerable<ModCompatibilitySnapshot> snapshots)
        {
            var supplied = (snapshots ?? Array.Empty<ModCompatibilitySnapshot>())
                .ToDictionary(item => item.Guid, StringComparer.OrdinalIgnoreCase);
            ModCompatibilitySnapshot[] complete = SupportedModManifest.All
                .Select(descriptor => supplied.TryGetValue(descriptor.Guid, out ModCompatibilitySnapshot value)
                    ? value
                    : ModCompatibilitySnapshot.Absent(descriptor))
                .ToArray();
            ModCompatibilitySnapshot[] issues = complete
                .Where(item => item.HasIssue)
                .OrderByDescending(item => item.Severity)
                .ThenBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            lock (Sync)
            {
                _snapshots = complete;
                _issues = issues;
                _isReady = true;
            }
        }

        internal static void ResetForTests()
        {
            BeginEvaluation();
        }
    }
}
