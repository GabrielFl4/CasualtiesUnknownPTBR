using System;
using CasualtiesUnknownPTBR.Patches;

namespace CasualtiesUnknownPTBR.Core
{
    /// <summary>
    /// Instalo primeiro os patches de idioma e gramática.
    /// Uma falha numa tela não pode derrubar a tradução.
    /// </summary>
    internal static class CorePatchCatalog
    {
        public static readonly Type[] PatchTypes =
        {
            typeof(LocaleLoadPatch),
            typeof(LocaleChoicePatch),
            typeof(FamilyTypographyPatch),
            typeof(TalkerLimbGrammarPatch),
            typeof(LocaleOrderingPatch),
            typeof(LanguageSettingsButtonPatch),
            typeof(EndingReportFontPatch),
            typeof(ConsoleLocalizationPatch),
            typeof(DiscordRichPresencePatch),
            typeof(MainMenuExternalTextPatch),
            typeof(CharacterSelectionPatch),
            typeof(MainMenuWelcomePatch),
            typeof(MainMenuPointerPatch),
            typeof(PauseTitlePatch),
            typeof(PlayerCameraStaticTextPatch),
            typeof(LastStandArtworkPatch),
            typeof(SaveErrorLocalizationPatch),
            typeof(TerminalWelcomePatch),
            typeof(WoundViewExternalTextPatch),
            typeof(ReleaseProducerTextPatch),
            typeof(ItemCustomizerTextPatch),
        };
    }
}
