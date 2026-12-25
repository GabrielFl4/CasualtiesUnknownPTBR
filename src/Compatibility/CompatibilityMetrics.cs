using System;

namespace CasualtiesUnknownPTBR.Compatibility
{
    /// <summary>
    /// Reservo a altura do cabeçalho e do rodapé antes de calcular quanto sobra pra tabela.
    /// </summary>
    internal static class CompatibilityMetrics
    {
        public const float PanelWidth = 880f;
        public const float MinPanelHeight = 468f;
        public const float MaxScreenFraction = 0.87f;
        public const float MinimumScreenHeight = 540f;
        public const float StaticContentHeight = 416f;
        public const float RowHeight = 52f;
        public const float GroupHeaderHeight = 40f;
        public const float MinimumTableHeight = RowHeight;
        public const float MaximumTableHeight = RowHeight * 10f;

        public const float BorderThickness = 2.5f;
        public const float HorizontalInset = 34f;
        public const float WarningSize = 72f;
        public const float TitleFontSize = 30f;
        public const float SummaryFontSize = 16f;
        public const float HeaderFontSize = 16f;
        public const float RowFontSize = 17f;
        public const float VersionFontSize = 20f;
        public const float MessageFontSize = 22f;
        public const float ContactFontSize = 17.5f;
        public const float ButtonFontSize = 20f;
        public const float FooterFontSize = 14.5f;
        public const float FooterRightInset = 10f;
        public const float NameVersionGap = 8f;
        public const float VersionWidth = 108f;
        public const float CentralDividerWidth = 2f;
        public const float ContactInlineGap = 8f;
        public const float CopyTooltipDuration = 1.6f;
        public const float CopyTooltipFontSize = 15f;
        public const float CopyTooltipHorizontalPadding = 12f;
        public const float CopyTooltipVerticalPadding = 7f;
        public const float UsernameHoverScale = 0.035f;
        // Mesmos valores do efeito de “Cloaking” do Gunsaw.
        public const float UsernameFlickerSpeed = 0.5f;
        public const float UsernameFlickerFrequency = 8f;
        public const float UsernameFlickerThreshold = 0.6f;
        public const float CompatibilityDelayAfterWelcome = 0.5f;

        public const float OpenFadeDuration = 0.16f;
        public const float CloseFadeDuration = 0.16f;
        public const float FrameTopDuration = 0.13f;
        public const float FrameSidesDuration = 0.13f;
        public const float FrameBottomDuration = 0.09f;

        public static CompatibilityLayoutPlan CalculateLayout(int rowCount, float canvasHeight, bool mixed = false)
        {
            int safeRows = Math.Max(1, rowCount);
            float safeCanvasHeight = Math.Max(MinimumScreenHeight, canvasHeight);
            float maxPanelHeight = safeCanvasHeight * MaxScreenFraction;
            float maxTableByScreen = Math.Max(
                MinimumTableHeight,
                maxPanelHeight - StaticContentHeight);
            float tableLimit = Math.Min(MaximumTableHeight, maxTableByScreen);
            float desiredTable = safeRows * RowHeight + (mixed ? GroupHeaderHeight : 0f);
            float tableHeight = Math.Min(desiredTable, tableLimit);
            float panelHeight = Math.Max(MinPanelHeight, StaticContentHeight + tableHeight);
            panelHeight = Math.Min(panelHeight, maxPanelHeight);
            bool scrolling = desiredTable > tableHeight + 0.01f;
            return new CompatibilityLayoutPlan(
                panelHeight,
                tableHeight,
                desiredTable,
                scrolling);
        }
    }

    // Se a tabela precisar rolar, a altura do conteúdo passa da área visível.
    internal readonly struct CompatibilityLayoutPlan
    {
        public CompatibilityLayoutPlan(
            float panelHeight,
            float tableHeight,
            float contentTableHeight,
            bool scrolling)
        {
            PanelHeight = panelHeight;
            TableHeight = tableHeight;
            ContentTableHeight = contentTableHeight;
            Scrolling = scrolling;
        }

        public float PanelHeight { get; }

        public float TableHeight { get; }

        public float ContentTableHeight { get; }

        public bool Scrolling { get; }
    }
}
