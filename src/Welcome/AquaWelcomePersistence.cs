using System;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Salvo a revisão vista na instalação e no perfil do jogador. DegradedStore indica qual cópia
    /// ficou indisponível.
    /// </summary>
    internal sealed class WelcomeStateRecord
    {
        [JsonProperty("installationId")]
        public string InstallationId { get; set; } = string.Empty;

        [JsonProperty("acknowledgedRevision")]
        public string AcknowledgedRevision { get; set; } = string.Empty;

        [JsonProperty("updatedAtUtc")]
        public string UpdatedAtUtc { get; set; } = string.Empty;

        [JsonProperty("degradedStore", NullValueHandling = NullValueHandling.Ignore)]
        public string? DegradedStore { get; set; }
    }

    /// <summary>Indica se a janela deve abrir e o motivo que vai pro log.</summary>
    internal sealed class WelcomeDecision
    {
        public WelcomeDecision(bool shouldShow, string reason, string installationId)
        {
            ShouldShow = shouldShow;
            Reason = reason;
            InstallationId = installationId;
        }

        public bool ShouldShow { get; }

        public string Reason { get; }

        public string InstallationId { get; }
    }

    /// <summary>
    /// Comparo os dois registros antes de repetir as boas-vindas.
    /// Se um deles falhar, ainda dá pra abrir o menu.
    /// </summary>
    internal sealed class AquaWelcomePersistence
    {
        private const string InstallUnavailable = "install-unavailable";
        private const string UserUnavailable = "user-unavailable";

        private readonly string _primaryInstallPath;
        private readonly string _fallbackInstallPath;
        private readonly string _userPath;
        private readonly string _revision;
        private readonly Action<string> _warning;
        private string? _activeInstallPath;
        private WelcomeStateRecord? _installRecord;
        private WelcomeStateRecord? _userRecord;

        public AquaWelcomePersistence(
            string primaryInstallPath,
            string fallbackInstallPath,
            string userPath,
            string revision,
            Action<string> warning)
        {
            _primaryInstallPath = primaryInstallPath;
            _fallbackInstallPath = fallbackInstallPath;
            _userPath = userPath;
            _revision = revision;
            _warning = warning;
        }

        public WelcomeDecision Evaluate(bool enabled, bool forceShow)
        {
            if (!enabled)
            {
                return new WelcomeDecision(false, "disabled", string.Empty);
            }

            WelcomeStateRecord? primaryInstall = ReadValid(_primaryInstallPath);
            WelcomeStateRecord? fallbackInstall = ReadValid(_fallbackInstallPath);
            bool fallbackSupersedesStalePrimary =
                primaryInstall != null &&
                fallbackInstall != null &&
                SameInstallation(primaryInstall, fallbackInstall) &&
                !RecognizesRevision(primaryInstall) &&
                RecognizesRevision(fallbackInstall);
            _installRecord = fallbackSupersedesStalePrimary ? fallbackInstall : primaryInstall;
            if (_installRecord != null && !fallbackSupersedesStalePrimary)
            {
                _activeInstallPath = _primaryInstallPath;
            }
            else
            {
                _installRecord = fallbackInstall;
                if (_installRecord != null)
                {
                    _activeInstallPath = _fallbackInstallPath;
                }
            }

            _userRecord = ReadValid(_userPath);
            if (_installRecord == null)
            {
                string inheritedId = _userRecord != null &&
                    string.Equals(_userRecord.DegradedStore, InstallUnavailable, StringComparison.Ordinal)
                    ? _userRecord.InstallationId
                    : Guid.NewGuid().ToString("D");
                _installRecord = NewRecord(inheritedId, string.Empty, null);
                if (TryWrite(_primaryInstallPath, _installRecord))
                {
                    _activeInstallPath = _primaryInstallPath;
                }
                else if (TryWrite(_fallbackInstallPath, _installRecord))
                {
                    _activeInstallPath = _fallbackInstallPath;
                }
            }

            string installationId = _installRecord.InstallationId;
            if (forceShow)
            {
                return new WelcomeDecision(true, "forced", installationId);
            }

            bool bothRecognizeRevision =
                _activeInstallPath != null &&
                _userRecord != null &&
                SameInstallation(_installRecord, _userRecord) &&
                RecognizesRevision(_installRecord) &&
                RecognizesRevision(_userRecord);
            if (bothRecognizeRevision)
            {
                return new WelcomeDecision(false, "acknowledged", installationId);
            }

            bool installationOnlyFallback =
                _activeInstallPath != null &&
                RecognizesRevision(_installRecord) &&
                string.Equals(_installRecord.DegradedStore, UserUnavailable, StringComparison.Ordinal);
            if (installationOnlyFallback)
            {
                return new WelcomeDecision(false, "acknowledged-install-only", installationId);
            }

            bool userOnlyFallback =
                _activeInstallPath == null &&
                _userRecord != null &&
                RecognizesRevision(_userRecord) &&
                string.Equals(_userRecord.DegradedStore, InstallUnavailable, StringComparison.Ordinal);
            if (userOnlyFallback)
            {
                return new WelcomeDecision(false, "acknowledged-user-only", _userRecord!.InstallationId);
            }

            return new WelcomeDecision(true, "not-acknowledged", installationId);
        }

        public bool Acknowledge(WelcomeCloseReason closeReason)
        {
            string id = _installRecord?.InstallationId ??
                _userRecord?.InstallationId ?? Guid.NewGuid().ToString("D");
            WelcomeStateRecord install = NewRecord(id, _revision, null);
            WelcomeStateRecord user = NewRecord(id, _revision, null);

            string installPath = _activeInstallPath ?? _primaryInstallPath;
            bool installWritten = TryWrite(installPath, install);
            if (!installWritten && !SamePath(installPath, _fallbackInstallPath))
            {
                installWritten = TryWrite(_fallbackInstallPath, install);
                if (installWritten)
                {
                    installPath = _fallbackInstallPath;
                }
            }
            bool userWritten = TryWrite(_userPath, user);

            if (installWritten && !userWritten)
            {
                install.DegradedStore = UserUnavailable;
                installWritten = TryWrite(installPath, install);
            }
            else if (!installWritten && userWritten)
            {
                user.DegradedStore = InstallUnavailable;
                userWritten = TryWrite(_userPath, user);
            }

            _activeInstallPath = installWritten ? installPath : null;
            _installRecord = install;
            _userRecord = userWritten ? user : null;
            return installWritten || userWritten;
        }

        private bool RecognizesRevision(WelcomeStateRecord record)
        {
            return string.Equals(record.AcknowledgedRevision, _revision, StringComparison.Ordinal);
        }

        private WelcomeStateRecord? ReadValid(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }
            try
            {
                WelcomeStateRecord? record = JsonConvert.DeserializeObject<WelcomeStateRecord>(
                    File.ReadAllText(path, Encoding.UTF8));
                if (record == null ||
                    !Guid.TryParse(record.InstallationId, out _) ||
                    !DateTime.TryParse(
                        record.UpdatedAtUtc,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out _))
                {
                    _warning("Invalid state file ignored: " + path);
                    return null;
                }
                return record;
            }
            catch (Exception exception)
            {
                _warning(
                    "Unreadable state file ignored: " + path + ". " +
                    exception.GetType().Name + ": " + exception.Message);
                return null;
            }
        }

        private bool TryWrite(string path, WelcomeStateRecord record)
        {
            string? temporaryPath = null;
            try
            {
                string? directory = Path.GetDirectoryName(path);
                if (string.IsNullOrWhiteSpace(directory))
                {
                    throw new DirectoryNotFoundException("State folder is unavailable");
                }
                Directory.CreateDirectory(directory);
                temporaryPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
                string json = JsonConvert.SerializeObject(record, Formatting.Indented);
                File.WriteAllText(temporaryPath, json + Environment.NewLine, new UTF8Encoding(false));

                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(temporaryPath, path, null);
                        temporaryPath = null;
                        return true;
                    }
                    catch (Exception exception) when (
                        exception is PlatformNotSupportedException ||
                        exception is IOException ||
                        exception is UnauthorizedAccessException)
                    {
                        // Em alguns sistemas dá pra sobrescrever o
                        // arquivo mesmo quando o File.Replace falha.
                        File.Copy(temporaryPath, path, overwrite: true);
                        File.Delete(temporaryPath);
                        temporaryPath = null;
                        return true;
                    }
                }
                File.Move(temporaryPath, path);
                temporaryPath = null;
                return true;
            }
            catch (Exception exception)
            {
                _warning(
                    "Could not write state file " + path + ". " +
                    exception.GetType().Name + ": " + exception.Message);
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(temporaryPath) && File.Exists(temporaryPath))
                {
                    try
                    {
                        File.Delete(temporaryPath);
                    }
                    catch
                    {
                        // Se sobrar um temporário, o menu ainda pode abrir.
                    }
                }
            }
        }

        private static WelcomeStateRecord NewRecord(
            string installationId,
            string acknowledgedRevision,
            string? degradedStore)
        {
            return new WelcomeStateRecord
            {
                InstallationId = installationId,
                AcknowledgedRevision = acknowledgedRevision,
                UpdatedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                DegradedStore = degradedStore,
            };
        }

        private static bool SameInstallation(WelcomeStateRecord left, WelcomeStateRecord right)
        {
            return string.Equals(left.InstallationId, right.InstallationId, StringComparison.OrdinalIgnoreCase);
        }

        private static bool SamePath(string left, string right)
        {
            return string.Equals(
                Path.GetFullPath(left),
                Path.GetFullPath(right),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
