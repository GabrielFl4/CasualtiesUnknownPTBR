using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Usa a família original do jogo em cada campo e escolhe a fonte da interface do Aqua.
    /// </summary>
    internal static class PixelFontResolver
    {
        public const string PortugueseGlyphs = "áàâãéêíóôõúüçÁÀÂÃÉÊÍÓÔÕÚÜÇ";
        public static readonly string RequiredCharacters =
            string.Concat(Enumerable.Range(32, 95).Select(code => (char)code)) +
            PortugueseGlyphs + "ªº°·…‘’“”\u2013\u2014█";

        internal static readonly string[] CandidateNames =
        {
            AquaPixelFontProvider.FontAssetName,
            "RetroGamingFixed",
            "Retro Gaming Extended SDF",
            "RGExtended",
            "NotoBonusLatin",
            "I-pixel-u",
            "ConsoleFont",
            "unifont-16.0.02 SDF",
            "unifont",
        };

        /// <summary>
        /// Essas fontes identificam o autor da carta ou o tipo de display. Podem aparecer no
        /// diagnóstico, mas ficam fora da troca automática.
        /// </summary>
        internal static readonly string[] ProtectedAuthorialFontNames =
        {
            "ExperimentIEatCrayons",
            "ExpSpeak",
            "MilkyOnlyYou",
            "MilkyOnlyYou-S",
            "DuneOrange_B",
            "LiquidCrystal-BoldItalic SDF",
            "ScienceUnifont",
        };

        private static readonly HashSet<string> ReplaceableFontNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Retro GamingPix",
                "RetroGamingFixed",
                "Retro Gaming SDF",
                "Retro Gaming",
                "RGExtended",
                "NotoBonusLatin",
                "I-pixel-u",
                "ConsoleFont",
                "unifont-16.0.02 SDF",
                "unifont",
                "LiberationSans SDF",
                "LiberationSans SDF - Fallback",
            };

        private static TMP_FontAsset? _preferred;
        private static readonly HashSet<string> LoggedContexts =
            new HashSet<string>(StringComparer.Ordinal);

        public static bool HasCompleteCoverage(TMP_FontAsset? font)
        {
            if (font == null) return false;
            foreach (char character in RequiredCharacters)
                if (!ContainsGlyph(font, character, new HashSet<TMP_FontAsset>())) return false;
            return true;
        }

        private static bool ContainsGlyph(TMP_FontAsset font, char character, HashSet<TMP_FontAsset> visited)
        {
            if (font == null || !visited.Add(font)) return false;
            if (font.HasCharacter((int)character)) return true;
            if (font.fallbackFontAssetTable != null)
                foreach (TMP_FontAsset fallback in font.fallbackFontAssetTable)
                    if (fallback != null && ContainsGlyph(fallback, character, visited)) return true;
            return false;
        }

        public static bool IsProtectedAuthorialFont(string? fontName)
        {
            if (string.IsNullOrEmpty(fontName))
            {
                return false;
            }

            foreach (string protectedName in ProtectedAuthorialFontNames)
            {
                if (string.Equals(fontName, protectedName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// A tela de um mod pode carregar a fonte só depois do Start.
        /// Enquanto não achar uma, volto a procurar.
        /// </summary>
        public static TMP_FontAsset? FindPreferred()
        {
            if (HasCompleteCoverage(_preferred) &&
                string.Equals(
                    _preferred!.name,
                    AquaPixelFontProvider.FontAssetName,
                    StringComparison.Ordinal))
            {
                return _preferred;
            }

            TMP_FontAsset? aquaFont = AquaPixelFontProvider.GetOrCreate();
            if (HasCompleteCoverage(aquaFont))
            {
                _preferred = aquaFont;
                return _preferred;
            }

            if (HasCompleteCoverage(_preferred))
            {
                return _preferred;
            }

            TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (string expectedName in CandidateNames)
            {
                foreach (TMP_FontAsset candidate in loaded)
                {
                    if (candidate != null &&
                        string.Equals(candidate.name, expectedName, StringComparison.Ordinal) &&
                        HasCompleteCoverage(candidate))
                    {
                        _preferred = candidate;
                        return _preferred;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Só troco as fontes da lista. As famílias do jogo
        /// recebem os glifos que faltam na própria fonte.
        /// </summary>
        public static bool TryApplyCompatiblePixelFont(TMP_Text label, string context)
        {
            if (label != null && FamilyTypography.IsNativeFamily(label.font))
            {
                if (LocaleIdentity.IsActive()) FamilyTypography.Attach(label.font);
                return true;
            }
            if (label == null || label.font == null ||
                !ReplaceableFontNames.Contains(label.font.name))
            {
                return false;
            }

            TMP_FontAsset? candidate = FindPreferred();
            if (candidate == null || ReferenceEquals(candidate, label.font))
            {
                return false;
            }

            string previous = label.font.name;
            label.font = candidate;
            label.fontSharedMaterial = candidate.material;
            if (LoggedContexts.Add(context))
            {
                Plugin.Log?.LogInfo(
                    $"[PTBR] {context} font changed from {previous} to {candidate.name}. " +
                    $"Full PT-BR coverage: {HasCompleteCoverage(candidate)}");
            }
            return true;
        }

        public static string MissingCharacters(TMP_FontAsset? font)
        {
            if (font == null)
            {
                return RequiredCharacters;
            }

            var missing = new System.Text.StringBuilder();
            foreach (char character in RequiredCharacters)
            {
                if (!ContainsGlyph(font, character, new HashSet<TMP_FontAsset>()) &&
                    missing.ToString().IndexOf(character) < 0)
                {
                    missing.Append(character);
                }
            }
            return missing.ToString();
        }
    }
}
