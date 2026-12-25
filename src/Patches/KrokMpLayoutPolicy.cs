using System;

namespace CasualtiesUnknownPTBR.Patches
{
    /// <summary>Wrapped labels can make the row taller without moving the controls sideways.</summary>
    internal static class KrokMpLayoutPolicy
    {
        // Reserve the two gaps before splitting the remaining width between label, slider and value.
        internal readonly struct Columns
        {
            internal Columns(float width, float scale)
            {
                Width = Math.Max(1, width);
                Gap = Math.Min(4 * Math.Max(.1f, scale), Width / 20);
                Label = (Width - 2 * Gap) * .44f;
                Value = Math.Min(86 * Math.Max(.1f, scale), (Width - 2 * Gap) * .20f);
                Control = Width - 2 * Gap - Label - Value;
            }
            internal float Width { get; }
            internal float Gap { get; }
            internal float Label { get; }
            internal float Control { get; }
            internal float Value { get; }
            internal float ControlX => Label + Gap;
            internal float ValueX => ControlX + Control + Gap;
        }
        internal static float CellBudget(float panelWidth, float scale, string source, string kind, int site)
        {
            float w = Math.Max(1, panelWidth - 8 * scale);
            var c = new KrokMpLayoutPolicy.Columns(w, scale);
            if (source == "__GUI____RenderFieldsWithThatAttribute")
                return kind == "Label" ? (site == 0 ? c.Label + c.Gap : c.Value) :
                    kind == "HorizontalSlider" ? c.Control + c.Gap : w - c.Label - c.Gap;
            if (source == "_GUI____RenderRuleField")
                return kind == "Label" ? (site == 0 ? w : site == 1 ? c.Label + c.Gap : site <= 3 ? c.Value : w - c.Label - c.Gap) :
                    kind == "HorizontalSlider" ? c.Control + c.Gap : w - c.Label - c.Gap;
            if (source == "_GUI___ConnectionSecondPanel_ContentRender_RenderRulesList")
            {
                if (kind == "Label") return w * (site <= 2 ? .28f : 1);
                if (kind == "Button") return w * (site < 2 ? .21f : .25f);
                if (kind == "TextField") return w * (site == 0 ? .30f : .72f);
            }
            if (source == "_GUI___DirectConnect_DoSteamInfoo") return w * (kind == "Label" ? (site == 0 ? .64f : site == 1 ? .34f : .66f) : .66f);
            if (source == "_GUI___DirectConnect_DoSteamConnectButtons") return w * .5f;
            if (source == "_GUI___DirectConnect_DoPasswordField") return w * (kind == "Button" ? .24f : kind == "Label" && site == 0 ? .34f : .42f);
            if (source == "_GUI___DrawNameAndColorFields") return w * (kind == "Label" && site == 0 ? .28f : .36f);
            if (source == "_GUI___DirectConnect_DoColorPickerThingy") return w * (kind == "Button" ? .08f : .28f);
            if (source == "_GUI___DoServerConfig") return w * (kind == "Label" ? .44f : kind == "TextField" ? .56f : kind == "Button" ? .40f : 1);
            if (source == "_GUI__DirectConnect")
            {
                if (kind == "Label") return w * (site == 0 ? .34f : site == 1 ? .66f : site == 2 ? .28f : site <= 4 ? .45f : 1);
                if (kind == "TextField") return w * (site == 0 ? .66f : .45f);
                if (kind == "PasswordField") return w * .45f;
                if (kind == "Toggle") return w * (site == 0 ? .36f : .27f);
                if (kind == "Button") return w * (site < 3 ? 1f / 3 : .5f);
            }
            if (source == "_GUI___SettingsVOIP")
            {
                if (kind == "Label") return site == 0 ? c.Label + c.Gap : site == 1 ? (w - c.Label) * .45f : w;
                if (kind == "Button") return site == 0 ? (w - c.Label) * .55f : site <= 2 ? w - c.Label - c.Gap : site == 3 ? w * .52f : w;
            }
            if (source == "_GUI_RenderSettingsMenu" && kind == "Button") return w * (site == 0 ? .32f : .14f);
            if (source == "_GUI_DrawSideMenuWithPlayerList" && kind == "Label")
                return w * (site == 5 || site == 7 ? .70f : site == 6 || site == 8 ? .30f : 1);
            return w;
        }
        internal static float RowHeight(float measured, float minimum, float padding)
            => Math.Max(minimum, Math.Max(0, measured) + Math.Max(0, padding));
        internal static bool ShowPlaceholder(bool hasTab, bool hasRenderer) => !hasTab || !hasRenderer;
        internal static float ViewportHeight(float panelHeight, float footerHeight)
            => Math.Max(1, panelHeight - Math.Max(0, footerHeight));
        internal static float PopupCellWidth(float scale, float screenWidth)
            => Math.Max(1, Math.Min(124 * scale, (screenWidth - 16 * scale) / 3));
        internal static float PopupCellHeight(float scale) => 58 * scale;
    }
}
