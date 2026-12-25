using System;
using System.IO;
using BepInEx.Configuration;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// A janela lê e altera as mesmas opções que o BepInEx grava no arquivo de configuração.
    /// </summary>
    internal sealed class WelcomeConfiguration
    {
        internal const bool DefaultTranslateRichPresence = true;

        private WelcomeConfiguration(
            ConfigEntry<bool> enabled,
            ConfigEntry<bool> forceShow,
            ConfigEntry<bool> animations,
            ConfigEntry<bool> translateRichPresence,
            ConfigEntry<bool> originalNames,
            ConfigEntry<bool> superBr)
        {
            Enabled = enabled;
            ForceShow = forceShow;
            Animations = animations;
            TranslateRichPresence = translateRichPresence;
            OriginalNames = originalNames;
            SuperBr = superBr;
        }

        public ConfigEntry<bool> Enabled { get; }

        public ConfigEntry<bool> ForceShow { get; }

        public ConfigEntry<bool> Animations { get; }

        public ConfigEntry<bool> TranslateRichPresence { get; }
        public ConfigEntry<bool> OriginalNames { get; }
        public ConfigEntry<bool> SuperBr { get; }

        public static WelcomeConfiguration Bind(ConfigFile config)
        {
            RemoveLegacyCommunityUrl(config);
            return new WelcomeConfiguration(
                config.Bind(
                    "Welcome",
                    "Enabled",
                    true,
                    "Exibe a apresentação do mod no menu principal. Desativar não registra aceite."),
                config.Bind(
                    "Welcome",
                    "ForceShow",
                    false,
                    "Exibe a apresentação em todo boot, inclusive quando a revisão atual já foi reconhecida."),
                config.Bind(
                    "Welcome",
                    "Animations",
                    true,
                    "Ativa a montagem curta do quadro e a interferência de monitor. Desative para abertura imediata."),
                config.Bind(
                    "Discord",
                    "TranslateRichPresence",
                    DefaultTranslateRichPresence,
                    "Translate Discord Rich Presence text while the Aqua locale is active. " +
                    "Discord integration remains enabled when this option is false."),
                config.Bind("Translation", "OriginalNames", false,
                    "Usa Experiment e Milky na tradução do Aqua. Dune mantém o nome."),
                config.Bind("Translation", "SuperBR", false,
                    "Guarda a preferência pelo Modo SUPER BR."));
        }

        internal static bool ShouldTranslateRichPresence()
        {
            return DiscordTranslationPolicy.ShouldTranslate(
                Core.LocaleIdentity.IsActive(),
                Plugin.WelcomeSettings?.TranslateRichPresence.Value ?? true);
        }

        private static void RemoveLegacyCommunityUrl(ConfigFile config)
        {
            if (!ContainsLegacyCommunityUrl(config.ConfigFilePath))
            {
                return;
            }

            bool saveOnConfigSet = config.SaveOnConfigSet;
            try
            {
                config.SaveOnConfigSet = false;
                var definition = new ConfigDefinition("Welcome", "CommunityUrl");
                config.Bind(
                    definition,
                    string.Empty,
                    new ConfigDescription("Removed legacy setting"));
                config.Remove(definition);
                config.Save();
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException)
            {
                // O menu já ignora o endereço antigo mesmo se eu não conseguir removê-lo.
            }
            finally
            {
                config.SaveOnConfigSet = saveOnConfigSet;
            }
        }

        internal static bool ContainsLegacyCommunityUrl(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    return false;
                }

                string section = string.Empty;
                foreach (string rawLine in File.ReadLines(path))
                {
                    string line = rawLine.Trim();
                    if (line.Length >= 2 && line[0] == '[' && line[line.Length - 1] == ']')
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }

                    if (!string.Equals(section, "Welcome", StringComparison.OrdinalIgnoreCase) ||
                        line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int separator = line.IndexOf('=');
                    if (separator > 0 && string.Equals(
                        line.Substring(0, separator).Trim(),
                        "CommunityUrl",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException)
            {
                return false;
            }

            return false;
        }
    }

    // Só traduzo a presença do Discord com o Aqua ativo e a opção ligada.
    internal static class DiscordTranslationPolicy
    {
        internal static bool ShouldTranslate(bool aquaActive, bool enabled)
        {
            return aquaActive && enabled;
        }
    }
}
