using System;
using System.Linq;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>Crio uma fonte própria pro Aqua com a RetroGamingFIXED que já vem no jogo.</summary>
    internal static class AquaPixelFontProvider
    {
        public const string FontAssetName = "Aqua Retro Gaming Extended SDF";

        private static readonly string[] SourceFontNames =
        {
            "RetroGamingFIXED",
            "Retro.Gaming.Extended",
            "Retro Gaming Extended",
        };

        private static TMP_FontAsset? _fontAsset;
        private static TMP_FontAsset? _symbolFont;
        private static Font[]? _resourceFonts;
        private static bool _creationFailed;
        private static bool _sourceWarningLogged;
        private static int _failedSourceId;
        private static float _nextSearch;

        // Tento de novo quando o idioma ou a cena muda. Se a fonte pronta ainda serve, reaproveito.
        internal static void RefreshDiscovery()
        { _nextSearch = 0; _failedSourceId = 0; _creationFailed = false; }

        /// <summary>Enquanto a fonte só está demorando pra carregar, o menu ainda pode esperar.</summary>
        public static bool CreationFailed => _creationFailed;

        public static TMP_FontAsset? GetOrCreate()
        {
            if (PixelFontResolver.HasCompleteCoverage(_fontAsset))
            {
                return _fontAsset;
            }
            if (Time.unscaledTime < _nextSearch) return null;
            _nextSearch = Time.unscaledTime + 0.5f;

            Font? source = FindNativeSourceFont();
            if (source == null)
            {
                if (!_sourceWarningLogged)
                {
                    _sourceWarningLogged = true;
                    Plugin.Log?.LogWarning(
                        "[PTBR] Waiting for the native RetroGamingFIXED source before creating the Aqua font");
                }
                return null;
            }
            if (source.GetInstanceID() == _failedSourceId) return null;

            try
            {
                // Nesta versão do TMP, CreateFontAsset usa tamanho 90, margem 9, SDFAA e atlas
                // dinâmico de 1024 × 1024.
                TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(source);
                if (created == null)
                {
                    throw new InvalidOperationException("TMP_FontAsset.CreateFontAsset returned null.");
                }

                created.name = FontAssetName;
                created.isMultiAtlasTexturesEnabled = true;
                if (created.material != null)
                {
                    created.material.name = FontAssetName + " Material";
                }

                created.TryAddCharacters(
                    PixelFontResolver.RequiredCharacters,
                    out string missing,
                    includeFontFeatures: false);
                if (!string.IsNullOrEmpty(missing))
                {
                    TMP_FontAsset? symbols = GetSymbolFont(missing);
                    if (symbols != null)
                    {
                        if (created.fallbackFontAssetTable == null) created.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                        created.fallbackFontAssetTable.Add(symbols);
                    }
                }
                if (LocaleIdentity.IsActive()) FamilyTypography.Attach(created);
                if (!PixelFontResolver.HasCompleteCoverage(created))
                {
                    UnityEngine.Object.Destroy(created);
                    throw new InvalidOperationException(
                        "The source font is missing required characters: " +
                        (string.IsNullOrEmpty(missing) ? "<unknown>" : missing));
                }

                UnityEngine.Object.DontDestroyOnLoad(created);
                _fontAsset = created;
                _creationFailed = false;
                Plugin.Log?.LogInfo(
                    $"[PTBR] Created {created.name} from {source.name} with full PT-BR coverage");
                return _fontAsset;
            }
            catch (Exception exception)
            {
                _creationFailed = true;
                _failedSourceId = source.GetInstanceID();
                Plugin.Log?.LogWarning(
                    "[PTBR] Could not create the Aqua pixel font. Loaded font fallbacks will be used. " +
                    $"{exception.GetType().Name}: {exception.Message}");
                return null;
            }
        }

        private static TMP_FontAsset? GetSymbolFont(string characters)
        {
            if (_symbolFont != null && characters.All(c => _symbolFont.HasCharacter(c))) return _symbolFont;
            Font? source = null;
            foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if ((font.name == "unifont" || font.name == "ScienceUnifont") && font.sourceFontFile != null)
                { source = font.sourceFontFile; break; }
            if (source == null)
                foreach (Font font in Resources.FindObjectsOfTypeAll<Font>())
                    if (font.name == "unifont-17.0.04") { source = font; break; }
            if (source == null)
            {
                // Se a Unifont ainda não apareceu na cena,
                // procuro uma vez só nos recursos do tipo Font.
                if (_resourceFonts == null) _resourceFonts = Resources.LoadAll<Font>(string.Empty);
                foreach (Font font in _resourceFonts)
                    if (font != null && font.name == "unifont-17.0.04") { source = font; break; }
            }
            if (source == null) return null;
            TMP_FontAsset symbols = _symbolFont ?? TMP_FontAsset.CreateFontAsset(source);
            symbols.name = "Aqua Unifont Symbols SDF";
            symbols.isMultiAtlasTexturesEnabled = true;
            if (!symbols.TryAddCharacters(characters, out string missing, includeFontFeatures: false) || !string.IsNullOrEmpty(missing))
            { if (_symbolFont == null) UnityEngine.Object.Destroy(symbols); return null; }
            UnityEngine.Object.DontDestroyOnLoad(symbols);
            _symbolFont = symbols;
            return symbols;
        }

        private static Font? FindNativeSourceFont()
        {
            // Uso a fonte que o próprio TMP carregou. O Path ID muda de uma versão do jogo pra outra.
            TMP_FontAsset[] assets = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (string name in new[] { "RetroGamingFixed", "RGExtended" })
            foreach (TMP_FontAsset candidate in assets)
            {
                if (candidate != null &&
                    string.Equals(candidate.name, name, StringComparison.Ordinal) &&
                    candidate.sourceFontFile != null)
                {
                    return candidate.sourceFontFile;
                }
            }

            foreach (Font candidate in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (candidate == null)
                {
                    continue;
                }
                foreach (string expectedName in SourceFontNames)
                {
                    if (string.Equals(candidate.name, expectedName, StringComparison.Ordinal))
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }
    }
}
