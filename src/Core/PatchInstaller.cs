using System;
using System.Collections.Generic;
using HarmonyLib;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Instalo uma classe por vez. Se um patch quebrar, ainda tento os próximos.</summary>
    internal sealed class PatchInstaller
    {
        private readonly Harmony? _harmony;
        private readonly Func<Type, int> _installCoreType;
        private readonly Action<string> _info;
        private readonly Action<string> _warning;
        private readonly Action<string> _error;
        private readonly HashSet<Type> _installedCoreTypes = new HashSet<Type>();
        private readonly HashSet<string> _installedOptionalIntegrations =
            new HashSet<string>(StringComparer.Ordinal);

        public PatchInstaller(
            Harmony harmony,
            Action<string> info,
            Action<string> warning,
            Action<string> error)
        {
            _harmony = harmony ?? throw new ArgumentNullException(nameof(harmony));
            _installCoreType = patchType =>
                _harmony.CreateClassProcessor(patchType).Patch()?.Count ?? 0;
            _info = info ?? throw new ArgumentNullException(nameof(info));
            _warning = warning ?? throw new ArgumentNullException(nameof(warning));
            _error = error ?? throw new ArgumentNullException(nameof(error));
        }

        /// <summary>Este construtor dispensa o MonoMod quando o instalador roda fora da Unity.</summary>
        internal PatchInstaller(
            Func<Type, int> installCoreType,
            Action<string> info,
            Action<string> warning,
            Action<string> error)
        {
            _installCoreType = installCoreType ?? throw new ArgumentNullException(nameof(installCoreType));
            _info = info ?? throw new ArgumentNullException(nameof(info));
            _warning = warning ?? throw new ArgumentNullException(nameof(warning));
            _error = error ?? throw new ArgumentNullException(nameof(error));
        }

        public Harmony Harmony => _harmony ??
            throw new InvalidOperationException("Harmony is unavailable in this test PatchInstaller.");

        /// <summary>
        /// Só percorro o catálogo do jogo base. Varrer a DLL inteira também tentaria aplicar os
        /// patches opcionais.
        /// </summary>
        public PatchInstallSummary InstallCore(IEnumerable<Type> patchTypes)
        {
            if (patchTypes == null)
            {
                throw new ArgumentNullException(nameof(patchTypes));
            }

            int installed = 0;
            int failed = 0;
            int alreadyInstalled = 0;
            foreach (Type patchType in patchTypes)
            {
                if (_installedCoreTypes.Contains(patchType))
                {
                    alreadyInstalled++;
                    continue;
                }

                try
                {
                    _installCoreType(patchType);
                    _installedCoreTypes.Add(patchType);
                    installed++;
                    _info($"[PTBR] Patched {patchType.Name}");
                }
                catch (Exception exception)
                {
                    failed++;
                    _error(FormatException($"Core patch {patchType.FullName}", exception));
                }
            }

            return new PatchInstallSummary(installed, failed, alreadyInstalled);
        }

        /// <summary>Só marco a integração como instalada depois que pelo menos um patch entrou.</summary>
        public bool TryInstallOptional(
            string integrationId,
            string displayName,
            Func<int> install,
            out int installedPatchCount)
        {
            if (_installedOptionalIntegrations.Contains(integrationId))
            {
                installedPatchCount = 0;
                _info($"[PTBR] {displayName} is already installed");
                return true;
            }

            try
            {
                installedPatchCount = install();
                if (installedPatchCount <= 0)
                {
                    _warning($"[PTBR] {displayName} has no compatible patch targets");
                    return false;
                }

                _installedOptionalIntegrations.Add(integrationId);
                _info($"[PTBR] {displayName} installed {installedPatchCount} patches");
                return true;
            }
            catch (Exception exception)
            {
                installedPatchCount = 0;
                _error(FormatException($"Optional integration {displayName}", exception));
                _warning($"[PTBR] {displayName} could not be installed. Core patches remain active");
                return false;
            }
        }

        public static string FormatException(string stage, Exception exception)
        {
            return $"[PTBR] {stage} failed with " +
                $"{exception.GetType().FullName}: {exception.Message}{Environment.NewLine}{exception}";
        }

        /// <summary>
        /// Reservo o erro com a pilha completa pra exceções inesperadas.
        /// Uma API ausente já tem aviso próprio.
        /// </summary>
        internal void ReportOptionalFailure(string stage, Exception exception)
        {
            _error(FormatException(stage, exception));
        }
    }

    /// <summary>
    /// Conto as classes que o instalador processou. O PatchHealthProbe confere os métodos um a um.
    /// </summary>
    internal readonly struct PatchInstallSummary
    {
        public PatchInstallSummary(int installed, int failed, int alreadyInstalled)
        {
            Installed = installed;
            Failed = failed;
            AlreadyInstalled = alreadyInstalled;
        }

        public int Installed { get; }

        public int Failed { get; }

        public int AlreadyInstalled { get; }
    }
}
