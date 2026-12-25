namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>As medidas das boas-vindas usam o Canvas de 1920x1080 do menu como referência.</summary>
    internal static class WelcomeMetrics
    {
        // A escala vale pro quadro e pro conteúdo. A bandeira do menu tem tamanho próprio.
        public const float WelcomeScale = 1.30f;

        public const float PanelWidth = 620f * WelcomeScale;
        public const float PanelHeight = 228f * WelcomeScale;
        public const float SettingsHeaderHeight = 95f * WelcomeScale;
        public const float SettingsRowHeight = 46f * WelcomeScale;
        public const float SettingsRowGap = 7f * WelcomeScale;
        public const float SettingsRowsTop = SettingsHeaderHeight + 2f * SettingsRowGap;
        public const float SettingsHintTop = SettingsRowsTop + 3f * SettingsRowHeight + 4f * SettingsRowGap;
        public const float SettingsHeight = SettingsHintTop + 113f * WelcomeScale;
        public const float SettingsCheckbox = 26f * WelcomeScale;
        public const float SettingsMarkInset = 4f * WelcomeScale;
        public const float PortraitLightScale = 1.35f;
        public const float PortraitLightIdle = 0.06f;
        public const float PortraitLightHover = 0.09f;
        public const float TopOffset = 126f;
        public const float BorderThickness = 2.5f * WelcomeScale;

        public const float TextHorizontalInset = 20f * WelcomeScale;
        public const float FooterInset = 10f * WelcomeScale;
        public const float FooterBottom = 8f * WelcomeScale;

        public const float VersionFontSize = 12.75f * WelcomeScale;
        public const float VersionWidth = 100f * WelcomeScale;
        public const float VersionHeight = 16f * WelcomeScale;
        public const float VersionX = 12f * WelcomeScale;
        public const float VersionY = -10f * WelcomeScale;

        public const float TitleFontSize = 24f * WelcomeScale;
        public const float TitleY = -28f * WelcomeScale;
        public const float TitleWidth = PanelWidth - TextHorizontalInset * 2f;
        public const float TitleHeight = 34f * WelcomeScale;

        public const float BodyFontSize = 15.5f * WelcomeScale;
        public const float BodyY = -71f * WelcomeScale;
        public const float BodyWidth = PanelWidth - TextHorizontalInset * 2f;
        public const float BodyHeight = 112f * WelcomeScale;
        public const float BodyLineSpacing = 1f;

        public const float SignatureFontSize = 12.25f * WelcomeScale;
        public const float SignatureWidth = 290f * WelcomeScale;
        public const float SignatureHeight = 24f * WelcomeScale;
        public const float SignatureBottom = 11f * WelcomeScale;
        public const float SignatureSealGap = 8f * WelcomeScale;
        public const float SignatureShimmerCycleSeconds = 3.6f;
        public const float SignatureShimmerPulseSpeed = 2.2f;
        public const float SignatureShimmerIntensity = 0.24f;

        public const float ProtogenSize = 52f * WelcomeScale;
        public const float ProtogenRight = -FooterInset;
        public const float ProtogenBottom = 7f * WelcomeScale;
        public const float ProtogenHoverScale = 0.1f;

        // Desconto a margem transparente de cada PNG pra igualar a largura dos desenhos nas
        // configurações.
        public const float DiscordShortcutWidth = 42f * WelcomeScale;
        public const float DiscordShortcutHeight = 42f * WelcomeScale;
        public const float DiscordVisualSize = 40f * WelcomeScale;
        public const float RpcShortcutWidth = 38f * WelcomeScale;
        public const float RpcShortcutHeight = 42f * WelcomeScale;
        public const float SettingsIconWidth = 29f * WelcomeScale;
        public const float SettingsDiscordSize = SettingsIconWidth * 600f / 552f;
        public const float RpcVisualSize = SettingsIconWidth * 600f / 456f;
        public const float OriginalNamesVisualSize = SettingsIconWidth * 600f / 507f;
        public const float SuperBrVisualSize = SettingsIconWidth * 600f / 516f;
        public const float SettingsIconCenterX = 10f + RpcVisualSize * 0.5f;
        // Com saturação zero o ícone fica cinza. Com 1 ele mantém as cores originais.
        public const float DisabledIconSaturation = 0.12f;
        public const float DisabledIconOpacity = 0.38f;
        public const float ShortcutGap = 5f * WelcomeScale;
        public const float ShortcutFallbackShortFontSize = 10.5f * WelcomeScale;
        public const float ShortcutFallbackLongFontSize = 8.5f * WelcomeScale;
        public const float RpcFontSize = 16f * WelcomeScale;

        public const float TooltipMinWidth = 80f * WelcomeScale;
        public const float TooltipMaxWidth = 360f * WelcomeScale;
        public const float TooltipMinHeight = 32f * WelcomeScale;
        public const float TooltipFontSize = 11.5f * WelcomeScale;
        public const float TooltipBorderThickness = 1.5f * WelcomeScale;
        public const float TooltipHorizontalPadding = 10f * WelcomeScale;
        public const float TooltipVerticalPadding = 5f * WelcomeScale;
        public const float TooltipVerticalGap = 7f * WelcomeScale;

        public const float MenuFlagWidth = 78f;
        public const float MenuFlagHeight = MenuFlagWidth;
        // O fim da versão avança um pouco sob a primeira letra da logo.
        public const float MenuFlagLogoInset = 5f;
        public const float MenuFlagVersionGap = 8f;
        public const float MenuFlagHoverScale = 0f;

        public const float ConfigurationHintDuration = 10f;
        public const float ConfigurationHintFontSize = 13.5f;
        public const float ConfigurationHintHorizontalPadding = 14f;
        public const float ConfigurationHintVerticalPadding = 8f;
        public const float ConfigurationHintMinHeight = 36f;
        // Deixo o balão acima da primeira linha da logo mesmo no ponto mais baixo.
        public const float ConfigurationHintGap = 28f;
        public const float ConfigurationHintBorderThickness = 2f;
        public const float ConfigurationHintPointerWidth = 22f;
        public const float ConfigurationHintPointerHeight = 12f;
        public const float ConfigurationHintFloatAmplitude = 3f;
        public const float ConfigurationHintFloatPeriod = 1.8f;
        public const float ConfigurationHintFadeSpeed = 6f;

        public const float CloseHitboxWidth = 48f * WelcomeScale;
        public const float CloseHitboxHeight = 46f * WelcomeScale;
        public const float CloseRight = -4f * WelcomeScale;
        public const float CloseTop = -4f * WelcomeScale;
        public const float CloseFontSize = 24f * WelcomeScale;
        public const float CloseGlowInset = 2f * WelcomeScale;
        public const float CloseGlowIdleAlpha = 0.08f;
        public const float CloseGlowHoverAlpha = 0.38f;
        public const float CloseHoverScale = 0.1f;

        public const float IconHoverScale = 0f;
        public const float StaticIconPressScale = 0f;
        public const float OutlineIdleAlpha = 0f;
        public const float OutlineHoverAlpha = 1f;
        public const float HoverSpeed = 9f;
        public const float PressScale = 0.035f;
        public const float DisabledAlpha = 0.34f;
        public const float ProtogenSecretDelay = 0.15f;
        public const float ProtogenSecretVisibleDuration = 4f;

        public const float TitleOutlineWidth = 0.035f;
        public const float TitleUnderlayAlpha = 0.12f;
        public const float BodyOutlineWidth = 0.025f;
        public const float BodyUnderlayAlpha = 0.09f;
        public const float TextOutlineAlpha = 0.72f;
        public const float TextUnderlayOffsetX = 0.25f;
        public const float TextUnderlayOffsetY = -0.25f;
        public const float TextUnderlayDilate = 0.05f;
        public const float TextUnderlaySoftness = 0.08f;

        public const int ProceduralBackgroundWidth = 256;
        public const int ProceduralBackgroundHeight = 128;
        public const float BackgroundMiddlePoint = 0.55f;
        public const float BackgroundEdgeWidth = 0.045f;
        public const float BackgroundEdgeAmber = 0.075f;
        public const int ScanlinePeriod = 4;
        public const float ScanlinePrimaryAlpha = 0.48f;
        public const float ScanlineSecondaryAlpha = 0.16f;
        public const float ScanlineCenterMultiplier = 0.18f;
        public const float ScanlineVignetteAlpha = 0.375f;
        public const float ScanlineNoiseAlpha = 0.015f;
        public const float ScanlineStableOpacity = 0.9f;
        public const float ScanlineHorizontalFalloff = 1.65f;
        public const float ScanlineVerticalFalloff = 1.8f;

        public const float SafeOpenDelay = 1f;
        public const float FrameTopDuration = 0.13f;
        public const float FrameSidesDuration = 0.13f;
        public const float FrameBottomDuration = 0.09f;
        public const float OpenInterferenceDuration = 0.16f;
        public const float CloseInterferenceDuration = 0.06f;
        public const float CloseBottomDuration = 0.05f;
        public const float CloseSidesDuration = 0.055f;
        public const float CloseTopDuration = 0.055f;
        public const float InterferenceLineHeight = 1.5f * WelcomeScale;
        public const float InterferenceJitter = 1.25f * WelcomeScale;
        public const float InterferenceCycles = 14f;
        public const float InterferenceLineTravel = 0.42f;
        public const float InterferenceLineAlpha = 0.42f;
        public const float InterferenceBrightnessAlpha = 0.055f;
        public const float InterferenceGradientShift = 0.018f;

        // Picos dos OGG em dBFS, -3,9 na abertura e -16,2 no fechamento.
        public const float OpenSoundVolume = 0.95f;
        public const float CloseSoundVolume = 1f;
    }
}
